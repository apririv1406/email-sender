const json = (data, status = 200) => new Response(JSON.stringify(data), {
  status,
  headers: { "content-type": "application/json; charset=utf-8", "cache-control": "no-store" }
});

const nowIso = () => new Date().toISOString();
const randomHex = (bytes) => {
  const value = new Uint8Array(bytes);
  crypto.getRandomValues(value);
  return [...value].map(x => x.toString(16).padStart(2, "0")).join("");
};
const hash = async (value) => {
  const bytes = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(value));
  return [...new Uint8Array(bytes)].map(x => x.toString(16).padStart(2, "0")).join("");
};
const makeKey = () => {
  const raw = randomHex(16).toUpperCase();
  return "APR-" + raw.match(/.{1,4}/g).join("-");
};
const parseBody = async (request) => {
  try { return await request.json(); } catch { return null; }
};
const isAdmin = (request, env) => {
  const supplied = request.headers.get("authorization") || "";
  return !!env.ADMIN_TOKEN && supplied === `Bearer ${env.ADMIN_TOKEN}`;
};
const licenseView = (row) => ({
  id: row.id,
  customer: row.customer,
  keyPrefix: row.key_prefix,
  status: row.status,
  createdAt: row.created_at,
  activatedAt: row.activated_at,
  expiresAt: row.expires_at,
  deviceBound: !!row.device_id,
  lastSeenAt: row.last_seen_at,
  durationDays: row.duration_days
});

async function admin(request, env, url) {
  if (!isAdmin(request, env)) return json({ error: "No autorizado." }, 401);
  if (request.method === "GET" && url.pathname === "/admin/licenses") {
    const { results } = await env.DB.prepare("SELECT * FROM licenses ORDER BY created_at DESC LIMIT 500").all();
    return json({ licenses: results.map(licenseView) });
  }
  if (request.method === "POST" && url.pathname === "/admin/licenses") {
    const body = await parseBody(request);
    if (!body || !String(body.customer || "").trim()) return json({ error: "Indica el cliente." }, 400);
    const durationDays = Math.max(1, Math.min(3660, Number(body.durationDays) || 365));
    const key = makeKey();
    const id = crypto.randomUUID();
    await env.DB.prepare(
      "INSERT INTO licenses (id,key_hash,key_prefix,customer,status,created_at,duration_days) VALUES (?,?,?,?,?,?,?)"
    ).bind(id, await hash(key), key.slice(0, 8), String(body.customer).trim(), "active", nowIso(), durationDays).run();
    return json({ license: { id, customer: String(body.customer).trim(), key, durationDays, status: "active" } }, 201);
  }
  const match = url.pathname.match(/^\/admin\/licenses\/([a-f0-9-]+)\/(renew|revoke|release)$/i);
  if (request.method === "POST" && match) {
    const [, id, action] = match;
    const row = await env.DB.prepare("SELECT * FROM licenses WHERE id = ?").bind(id).first();
    if (!row) return json({ error: "Licencia no encontrada." }, 404);
    if (action === "renew") {
      const body = await parseBody(request) || {};
      const days = Math.max(1, Math.min(3660, Number(body.durationDays) || row.duration_days || 365));
      const base = row.expires_at && new Date(row.expires_at) > new Date() ? new Date(row.expires_at) : new Date();
      base.setUTCDate(base.getUTCDate() + days);
      await env.DB.prepare("UPDATE licenses SET status='active', expires_at=?, duration_days=? WHERE id=?")
        .bind(base.toISOString(), days, id).run();
    } else if (action === "revoke") {
      await env.DB.prepare("UPDATE licenses SET status='revoked' WHERE id=?").bind(id).run();
    } else if (action === "release") {
      await env.DB.prepare("UPDATE licenses SET device_id=NULL, activated_at=NULL, last_seen_at=NULL WHERE id=?").bind(id).run();
    }
    const updated = await env.DB.prepare("SELECT * FROM licenses WHERE id=?").bind(id).first();
    return json({ license: licenseView(updated) });
  }
  return json({ error: "Ruta de administración no encontrada." }, 404);
}

async function activate(request, env) {
  const body = await parseBody(request);
  const key = String(body?.key || "").trim().toUpperCase();
  const deviceId = String(body?.deviceId || "").trim();
  if (!key || !deviceId || deviceId.length > 128) return json({ error: "Clave o dispositivo no válidos." }, 400);
  const keyHash = await hash(key);
  const row = await env.DB.prepare("SELECT * FROM licenses WHERE key_hash=?").bind(keyHash).first();
  if (!row || row.status !== "active") return json({ error: "La licencia no existe o está desactivada." }, 403);
  if (row.device_id && row.device_id !== deviceId) return json({ error: "Esta licencia ya está activada en otro ordenador. Contacta con APRStudio para liberar el dispositivo anterior." }, 409);
  const now = new Date();
  const expires = row.expires_at ? new Date(row.expires_at) : new Date(now.getTime() + row.duration_days * 86400000);
  if (expires <= now) return json({ error: "La licencia ha caducado. Solicita su renovación." }, 403);
  await env.DB.prepare(
    "UPDATE licenses SET device_id=?, activated_at=COALESCE(activated_at,?), expires_at=?, last_seen_at=? WHERE id=? AND (device_id IS NULL OR device_id=?)"
  ).bind(deviceId, nowIso(), expires.toISOString(), nowIso(), row.id, deviceId).run();
  const confirmed = await env.DB.prepare("SELECT * FROM licenses WHERE id=?").bind(row.id).first();
  if (confirmed.device_id !== deviceId) return json({ error: "No se ha podido reservar esta licencia para el ordenador." }, 409);
  return json({ licenseId: row.id, expiresAt: confirmed.expires_at, serverNow: nowIso(), status: "active" });
}

async function validate(request, env) {
  const body = await parseBody(request);
  const licenseId = String(body?.licenseId || "");
  const deviceId = String(body?.deviceId || "");
  if (!licenseId || !deviceId) return json({ error: "Datos de validación incompletos." }, 400);
  const row = await env.DB.prepare("SELECT * FROM licenses WHERE id=?").bind(licenseId).first();
  const now = new Date();
  if (!row || row.status !== "active" || row.device_id !== deviceId)
    return json({ error: "La licencia no está activa para este ordenador." }, 403);
  if (!row.expires_at || new Date(row.expires_at) <= now)
    return json({ error: "La licencia ha caducado. Renueva tu licencia para continuar." }, 403);
  await env.DB.prepare("UPDATE licenses SET last_seen_at=? WHERE id=?").bind(nowIso(), licenseId).run();
  return json({ licenseId, expiresAt: row.expires_at, serverNow: nowIso(), status: "active" });
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    try {
      if (request.method === "GET" && url.pathname === "/admin") {
        return env.ASSETS.fetch(new Request(new URL("/admin.html", request.url), request));
      }
      if (url.pathname.startsWith("/admin/")) return await admin(request, env, url);
      if (request.method === "POST" && url.pathname === "/activate") return await activate(request, env);
      if (request.method === "POST" && url.pathname === "/validate") return await validate(request, env);
      return json({ error: "No encontrado." }, 404);
    } catch (error) {
      return json({ error: "Error interno del servicio de licencias." }, 500);
    }
  }
};

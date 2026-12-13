# Servicio de licencias de APRStudio Email Sender

Servicio Cloudflare Workers + D1. Una licencia permite un único dispositivo y dura 365 días desde la primera activación. La aplicación conserva una validación local protegida por DPAPI y permite hasta 7 días sin conexión.

## 1. Crear infraestructura

Desde esta carpeta, con Wrangler instalado y autenticado:

```powershell
npx wrangler d1 create email-sender-licenses
```

Copia el identificador devuelto en `wrangler.toml`, sustituyendo `REPLACE_WITH_D1_DATABASE_ID`.

```powershell
npx wrangler d1 migrations apply email-sender-licenses --remote
npx wrangler secret put ADMIN_TOKEN
npx wrangler deploy
```

Al solicitar `ADMIN_TOKEN`, introduce una contraseña aleatoria larga y guárdala en un gestor de contraseñas. No la incluyas en el repositorio ni en la aplicación.

El endpoint previsto para la aplicación es:
`https://email-sender-licenses.aprstudio.workers.dev`

Si Cloudflare asigna otro subdominio, actualiza `LicenseService.ApiBaseUrl` en la aplicación antes de publicar.

## 2. Administrar licencias

Tras desplegar el Worker, abre `https://email-sender-licenses.aprstudio.workers.dev/admin` para utilizar el panel web privado. Introduce el token de administración; permite crear claves, consultar licencias, renovar, liberar el ordenador asociado y revocar licencias. La clave completa solo se muestra al crearla.

También puedes administrar las licencias desde PowerShell. Todas las llamadas de administración requieren `Authorization: Bearer TU_ADMIN_TOKEN`.

Crear licencia anual:

```powershell
$headers = @{ Authorization = "Bearer TU_ADMIN_TOKEN" }
$body = @{ customer = "Empresa de prueba"; durationDays = 365 } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "https://email-sender-licenses.aprstudio.workers.dev/admin/licenses" -Headers $headers -ContentType "application/json" -Body $body
```

La clave aparece una sola vez en la respuesta. Entrégala al cliente y guárdala en un lugar seguro.

Listar licencias:

```powershell
Invoke-RestMethod -Uri "https://email-sender-licenses.aprstudio.workers.dev/admin/licenses" -Headers $headers
```

Renovar una licencia (sustituye el ID):

```powershell
Invoke-RestMethod -Method Post -Uri "https://email-sender-licenses.aprstudio.workers.dev/admin/licenses/ID/renew" -Headers $headers -ContentType "application/json" -Body '{"durationDays":365}'
```

Liberar el ordenador asociado (por ejemplo, al cambiar de PC):

```powershell
Invoke-RestMethod -Method Post -Uri "https://email-sender-licenses.aprstudio.workers.dev/admin/licenses/ID/release" -Headers $headers
```

Desactivar una licencia:

```powershell
Invoke-RestMethod -Method Post -Uri "https://email-sender-licenses.aprstudio.workers.dev/admin/licenses/ID/revoke" -Headers $headers
```

## Seguridad y funcionamiento

- Las claves se almacenan en D1 como hashes SHA-256; la clave completa solo se devuelve al crearla.
- Una licencia queda vinculada al identificador local del dispositivo en la primera activación.
- La aplicación valida con el servidor al arrancar. Si no hay conexión, admite el último estado correcto durante un máximo de 7 días.
- La caché local se protege con DPAPI para el usuario actual de Windows y se comprueba que el reloj no haya retrocedido respecto a la última hora del servidor.
- La caducidad se decide en el servidor. El periodo sin conexión es una tolerancia temporal, no una ampliación de la licencia.
- No se almacenan ni se transmiten credenciales SMTP, destinatarios o contenido de los correos.

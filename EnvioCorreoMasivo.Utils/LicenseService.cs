using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EnvioCorreoMasivo.Utils;

public static class LicenseService
{
    // Must match the deployed Cloudflare Worker URL.
    public const string ApiBaseUrl = "https://email-sender-licenses.aprstudio.workers.dev";
    private const int OfflineGraceDays = 7;
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(12) };
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "APR Studio", "Email Sender");
    private static string CachePath => Path.Combine(DataDirectory, "license.dat");
    private static string DevicePath => Path.Combine(DataDirectory, "device.dat");

    private sealed class LicenseCache
    {
        public string LicenseId { get; set; } = "";
        public string DeviceId { get; set; } = "";
        public DateTime ExpiresAtUtc { get; set; }
        public DateTime ServerNowUtc { get; set; }
        public DateTime LastValidatedUtc { get; set; }
    }

    private sealed class LicenseResponse
    {
        public string? LicenseId { get; set; }
        public string? ExpiresAt { get; set; }
        public string? ServerNow { get; set; }
        public string? Status { get; set; }
        public string? Error { get; set; }
    }

    public static async Task<bool> EnsureValidAsync()
    {
        var cache = LoadCache();
        if (cache is not null)
        {
            try
            {
                using var response = await Http.PostAsJsonAsync(
                    ApiBaseUrl + "/validate",
                    new { licenseId = cache.LicenseId, deviceId = cache.DeviceId });
                if (response.IsSuccessStatusCode)
                {
                    var data = await response.Content.ReadFromJsonAsync<LicenseResponse>();
                    if (data is not null && TryUpdateCache(cache, data))
                    {
                        SaveCache(cache);
                        return true;
                    }
                }
                else if ((int)response.StatusCode >= 500)
                {
                    if (IsOfflineCacheValid(cache)) return true;
                    MessageBox.Show("No se ha podido validar la licencia y ha terminado el margen de 7 días sin conexión.",
                        "Licencia no disponible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                else
                {
                    var data = await response.Content.ReadFromJsonAsync<LicenseResponse>();
                    DeleteCache();
                    MessageBox.Show(data?.Error ?? "La licencia ya no está activa. Contacta con APRStudio.",
                        "Licencia no válida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                if (IsOfflineCacheValid(cache)) return true;
                MessageBox.Show("No se ha podido contactar con el servidor de licencias y el margen de 7 días sin conexión ha terminado.\r\n\r\n" + ex.Message,
                    "No se puede validar la licencia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        using var activation = new LicenseActivationForm();
        return activation.ShowDialog() == DialogResult.OK;
    }

    public static async Task<(bool Success, string Message)> ActivateAsync(string key)
    {
        try
        {
            var deviceId = GetDeviceId();
            using var response = await Http.PostAsJsonAsync(ApiBaseUrl + "/activate", new { key, deviceId });
            var data = await response.Content.ReadFromJsonAsync<LicenseResponse>();
            if (!response.IsSuccessStatusCode)
                return (false, data?.Error ?? "No se ha podido activar la licencia.");
            if (data is null || !TryCreateCache(data, deviceId, out var cache))
                return (false, "El servidor ha devuelto una respuesta de activación no válida.");
            SaveCache(cache!);
            return (true, "Licencia activada correctamente.");
        }
        catch (TaskCanceledException)
        {
            return (false, "El servidor ha tardado demasiado en responder. Comprueba tu conexión.");
        }
        catch (HttpRequestException)
        {
            return (false, "No se puede conectar con el servidor de licencias. Comprueba tu conexión a Internet.");
        }
        catch (Exception ex)
        {
            return (false, "No se ha podido activar la licencia: " + ex.Message);
        }
    }

    private static bool TryUpdateCache(LicenseCache cache, LicenseResponse response)
    {
        if (!TryParseUtc(response.ExpiresAt, out var expires) ||
            !TryParseUtc(response.ServerNow, out var serverNow) ||
            !string.Equals(response.Status, "active", StringComparison.OrdinalIgnoreCase))
            return false;
        cache.ExpiresAtUtc = expires;
        cache.ServerNowUtc = serverNow;
        cache.LastValidatedUtc = DateTime.UtcNow;
        return true;
    }

    private static bool TryCreateCache(LicenseResponse response, string deviceId, out LicenseCache? cache)
    {
        cache = null;
        if (string.IsNullOrWhiteSpace(response.LicenseId) ||
            !TryParseUtc(response.ExpiresAt, out var expires) ||
            !TryParseUtc(response.ServerNow, out var serverNow) ||
            !string.Equals(response.Status, "active", StringComparison.OrdinalIgnoreCase))
            return false;
        cache = new LicenseCache
        {
            LicenseId = response.LicenseId,
            DeviceId = deviceId,
            ExpiresAtUtc = expires,
            ServerNowUtc = serverNow,
            LastValidatedUtc = DateTime.UtcNow
        };
        return true;
    }

    private static bool TryParseUtc(string? value, out DateTime result)
    {
        return DateTime.TryParse(value, null,
            System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
            out result);
    }

    private static bool IsOfflineCacheValid(LicenseCache cache)
    {
        var now = DateTime.UtcNow;
        if (now < cache.LastValidatedUtc.AddMinutes(-5) || now < cache.ServerNowUtc.AddMinutes(-5))
            return false;
        if (now > cache.LastValidatedUtc.AddDays(OfflineGraceDays))
            return false;
        return now < cache.ExpiresAtUtc;
    }

    private static LicenseCache? LoadCache()
    {
        try
        {
            if (!File.Exists(CachePath)) return null;
            var protectedBytes = Convert.FromBase64String(File.ReadAllText(CachePath));
            var clearBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<LicenseCache>(Encoding.UTF8.GetString(clearBytes));
        }
        catch { return null; }
    }

    private static void SaveCache(LicenseCache cache)
    {
        Directory.CreateDirectory(DataDirectory);
        var clearBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(cache));
        var protectedBytes = ProtectedData.Protect(clearBytes, null, DataProtectionScope.CurrentUser);
        File.WriteAllText(CachePath, Convert.ToBase64String(protectedBytes));
    }

    private static void DeleteCache()
    {
        try { if (File.Exists(CachePath)) File.Delete(CachePath); } catch { }
    }

    private static string GetDeviceId()
    {
        Directory.CreateDirectory(DataDirectory);
        try
        {
            if (File.Exists(DevicePath))
            {
                var protectedBytes = Convert.FromBase64String(File.ReadAllText(DevicePath));
                var clearBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
                var existing = Encoding.UTF8.GetString(clearBytes);
                if (Guid.TryParse(existing, out _)) return existing;
            }
        }
        catch { }

        var deviceId = Guid.NewGuid().ToString("N");
        var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(deviceId), null, DataProtectionScope.CurrentUser);
        File.WriteAllText(DevicePath, Convert.ToBase64String(bytes));
        return deviceId;
    }
}

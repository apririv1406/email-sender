using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EnvioCorreoMasivo.Utils;

public sealed record EmailSenderSettings(string Email, string Smtp, string Puerto, bool Ssl)
{
    public int PausaEntreCorreosSegundos { get; init; } = 2;

    public static EmailSenderSettings Default => new("", "smtp.gmail.com", "587", true);
}

public static class AppSettingsStore
{
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "APR Studio", "Email Sender");

    private static string SettingsPath => Path.Combine(DataDirectory, "settings.json");
    private static string PasswordPath => Path.Combine(DataDirectory, "smtp.credential");

    public static EmailSenderSettings Cargar()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return EmailSenderSettings.Default;
            return JsonSerializer.Deserialize<EmailSenderSettings>(File.ReadAllText(SettingsPath))
                ?? EmailSenderSettings.Default;
        }
        catch { return EmailSenderSettings.Default; }
    }

    public static void Guardar(EmailSenderSettings settings)
    {
        Directory.CreateDirectory(DataDirectory);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static string CargarPassword()
    {
        try
        {
            if (!File.Exists(PasswordPath)) return "";
            var protectedBytes = Convert.FromBase64String(File.ReadAllText(PasswordPath));
            var clearBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(clearBytes);
        }
        catch { return ""; }
    }

    public static void GuardarPassword(string password)
    {
        Directory.CreateDirectory(DataDirectory);
        if (string.IsNullOrEmpty(password))
        {
            if (File.Exists(PasswordPath)) File.Delete(PasswordPath);
            return;
        }
        var clearBytes = Encoding.UTF8.GetBytes(password);
        var protectedBytes = ProtectedData.Protect(clearBytes, null, DataProtectionScope.CurrentUser);
        File.WriteAllText(PasswordPath, Convert.ToBase64String(protectedBytes));
    }
}
using System.IO;

namespace EnvioCorreoMasivo.Utils;

public static class LogHelper
{
    private static readonly string LogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "APR Studio", "Email Sender");

    private static string LogPath => Path.Combine(LogDirectory, "activity.log");

    public static void Escribir(string mensaje)
    {
        Directory.CreateDirectory(LogDirectory);
        File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {mensaje}{Environment.NewLine}");
    }

    public static string Leer()
    {
        return File.Exists(LogPath) ? File.ReadAllText(LogPath) : "";
    }
}
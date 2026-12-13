using System;
using System.IO;
using System.Windows.Forms;

namespace EnvioCorreoMasivo.Utils;

public static class LogHelper
{
	private static readonly string rutaLog = Path.Combine(Application.StartupPath, "logs.txt");

	public static void Escribir(string mensaje)
	{
		File.AppendAllText(rutaLog, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {mensaje}\r\n");
	}

	public static string Leer()
	{
		if (!File.Exists(rutaLog))
		{
			return "";
		}
		return File.ReadAllText(rutaLog);
	}
}

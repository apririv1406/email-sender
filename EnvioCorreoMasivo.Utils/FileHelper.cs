using System;
using System.IO;

namespace EnvioCorreoMasivo.Utils;

public static class FileHelper
{
	public static string CargarPlantilla(string ruta)
	{
		if (!File.Exists(ruta))
		{
			throw new Exception("No se encontró template.html");
		}
		return File.ReadAllText(ruta);
	}
}

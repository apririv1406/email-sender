namespace EnvioCorreoMasivo.Utils;

public static class TemplateHelper
{
	public static string Personalizar(string plantilla, string nombre)
	{
		if (string.IsNullOrEmpty(plantilla))
		{
			return "";
		}
		return plantilla.Replace("{{nombre}}", nombre ?? "");
	}
}

using System.Configuration;

namespace EnvioCorreoMasivo.Utils;

public static class ConfigHelper
{
	public static string Get(string key)
	{
		return ConfigurationManager.AppSettings[key];
	}

	public static void Set(string key, string value)
	{
		Configuration configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
		configuration.AppSettings.Settings[key].Value = value;
		configuration.Save(ConfigurationSaveMode.Modified);
		ConfigurationManager.RefreshSection("appSettings");
	}
}

using System.Net.Mail;

namespace EnvioCorreoMasivo.Utils;

public static class ValidationHelper
{
	public static bool EmailValido(string email)
	{
		try
		{
			new MailAddress(email);
			return true;
		}
		catch
		{
			return false;
		}
	}
}

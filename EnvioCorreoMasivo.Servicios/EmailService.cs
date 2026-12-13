using System.Net;
using System.Net.Mail;

namespace EnvioCorreoMasivo.Servicios;

public class EmailService
{
	public bool EnviarCorreo(string smtp, int puerto, bool ssl, string email, string password, string destinatario, string copia, string asunto, string html)
	{
		try
		{
			MailMessage mail = new MailMessage();
			mail.From = new MailAddress(email);
			mail.To.Add(destinatario);
			mail.CC.Add(copia);
			mail.Subject = asunto;
			mail.Body = html;
			mail.IsBodyHtml = true;
			SmtpClient smtpClient = new SmtpClient(smtp, puerto);
			smtpClient.Credentials = new NetworkCredential(email, password);
			smtpClient.EnableSsl = ssl;
			smtpClient.Send(mail);
			return true;
		}
		catch
		{
			return false;
		}
	}
}

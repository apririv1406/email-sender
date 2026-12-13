using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EnvioCorreoMasivo.Servicios;

public class EmailService
{
    public string? UltimoError { get; private set; }

    public async Task<bool> EnviarCorreoAsync(
        string smtp, int puerto, bool ssl, string email, string password,
        string destinatario, string copia, string asunto, string html,
        CancellationToken cancellationToken = default)
    {
        UltimoError = null;
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(email, email));
            message.To.Add(MailboxAddress.Parse(destinatario));
            if (!string.IsNullOrWhiteSpace(copia))
                message.Cc.Add(MailboxAddress.Parse(copia));

            message.Subject = asunto;
            message.Body = new BodyBuilder { HtmlBody = html }.ToMessageBody();

            using var client = new SmtpClient();
            var socketOptions = !ssl
                ? SecureSocketOptions.Auto
                : puerto == 465
                    ? SecureSocketOptions.SslOnConnect
                    : SecureSocketOptions.StartTls;

            await client.ConnectAsync(smtp, puerto, socketOptions, cancellationToken);
            await client.AuthenticateAsync(email, password, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            UltimoError = ex.Message;
            return false;
        }
    }
}
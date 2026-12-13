using MailKit.Net.Smtp;
using MailKit.Security;
using System.Net.Sockets;
using MimeKit;

namespace EnvioCorreoMasivo.Servicios;

public class EmailService
{
    public string? UltimoError { get; private set; }
    public bool EsErrorTemporal { get; private set; }

    public async Task<bool> EnviarCorreoAsync(
        string smtp, int puerto, bool ssl, string email, string password,
        string destinatario, string copia, string asunto, string html,
        CancellationToken cancellationToken = default)
    {
        UltimoError = null;
        EsErrorTemporal = false;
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
            EsErrorTemporal = ex is SmtpCommandException commandException
                && (int)commandException.StatusCode >= 400
                && (int)commandException.StatusCode < 500
                || ex is IOException
                || ex is SocketException
                || ex is TimeoutException
                || ex is ServiceNotConnectedException;
            return false;
        }
    }
}
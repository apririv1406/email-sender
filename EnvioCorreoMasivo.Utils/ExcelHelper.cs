using System.Net.Mail;
using ClosedXML.Excel;

namespace EnvioCorreoMasivo.Utils;

public static class ExcelHelper
{
    public static List<(string Email, string Nombre)> LeerDestinatarios(string rutaExcel)
    {
        var destinatarios = new List<(string Email, string Nombre)>();
        var emailsVistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using var workbook = new XLWorkbook(rutaExcel);
        var worksheet = workbook.Worksheets.FirstOrDefault();

        if (worksheet is null)
        {
            return destinatarios;
        }

        var ultimaFila = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        for (var fila = 2; fila <= ultimaFila; fila++)
        {
            var email = worksheet.Cell(fila, 1).GetString().Trim();
            var nombre = worksheet.Cell(fila, 2).GetString().Trim();

            if (string.IsNullOrWhiteSpace(email))
            {
                continue;
            }

            try
            {
                _ = new MailAddress(email);
            }
            catch (FormatException)
            {
                continue;
            }

            if (emailsVistos.Add(email))
            {
                destinatarios.Add((email, nombre));
            }
        }

        return destinatarios;
    }
}
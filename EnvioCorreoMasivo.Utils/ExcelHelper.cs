using System.Collections.Generic;
using System.IO;
using OfficeOpenXml;

namespace EnvioCorreoMasivo.Utils;

public static class ExcelHelper
{
	public static List<(string Email, string Nombre)> LeerDestinatarios(string rutaExcel)
	{
		List<(string, string)> lista = new List<(string, string)>();
		using ExcelPackage package = new ExcelPackage(new FileInfo(rutaExcel));
		ExcelWorksheet ws = package.Workbook.Worksheets[0];
		int rows = ws.Dimension.Rows;
		for (int i = 2; i <= rows; i++)
		{
			string email = ws.Cells[i, 1].Text;
			string nombre = ws.Cells[i, 2].Text;
			if (!string.IsNullOrWhiteSpace(email))
			{
				lista.Add((email, nombre));
			}
		}
		return lista;
	}
}

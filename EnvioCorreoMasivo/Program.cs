using System.Windows.Forms;
using EnvioCorreoMasivo.Utils;

namespace EnvioCorreoMasivo;

internal static class Program
{
    [STAThread]
    private static async Task Main()
    {
        ApplicationConfiguration.Initialize();
        if (!await LicenseService.EnsureValidAsync()) return;
        Application.Run(new Form1());
    }
}

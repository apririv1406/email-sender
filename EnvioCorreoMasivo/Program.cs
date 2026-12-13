using System.Windows.Forms;
using EnvioCorreoMasivo.Utils;

namespace EnvioCorreoMasivo;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        if (!LicenseService.EnsureValidAsync().GetAwaiter().GetResult())
        {
            using var activation = new LicenseActivationForm();
            if (activation.ShowDialog() != DialogResult.OK) return;
        }

        Application.Run(new Form1());
    }
}

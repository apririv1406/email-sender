using System.Drawing;
using EnvioCorreoMasivo.Utils;

namespace EnvioCorreoMasivo;

internal sealed class LicenseActivationForm : Form
{
    private readonly TextBox _key = new();
    private readonly Button _activate = new();
    private readonly Label _status = new();

    public LicenseActivationForm()
    {
        Text = "Activar APRStudio Email Sender";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        ClientSize = new Size(480, 290);
        BackColor = Color.FromArgb(245, 241, 235);
        Font = new Font("Segoe UI", 9.5F);

        var title = new Label
        {
            Text = "Activa tu licencia",
            Font = new Font("Segoe UI", 19F, FontStyle.Bold),
            ForeColor = Color.FromArgb(41, 41, 41),
            AutoSize = true,
            Location = new Point(28, 24)
        };
        var description = new Label
        {
            Text = "Introduce la clave de licencia que te ha facilitado APRStudio.",
            ForeColor = Color.FromArgb(119, 115, 111),
            AutoSize = true,
            Location = new Point(30, 70)
        };
        _key.Location = new Point(30, 112);
        _key.Size = new Size(420, 34);
        _key.Font = new Font("Consolas", 12F);
        _key.PlaceholderText = "APR-XXXX-XXXX-XXXX-XXXX-XXXX-XXXX-XXXX-XXXX";
        _key.CharacterCasing = CharacterCasing.Upper;
        _key.MaxLength = 48;

        _activate.Text = "Activar licencia";
        _activate.Location = new Point(30, 164);
        _activate.Size = new Size(420, 43);
        _activate.FlatStyle = FlatStyle.Flat;
        _activate.FlatAppearance.BorderSize = 0;
        _activate.BackColor = Color.FromArgb(38, 63, 85);
        _activate.ForeColor = Color.White;
        _activate.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _activate.Cursor = Cursors.Hand;
        _activate.Click += async (_, _) => await ActivateAsync();
        _key.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _activate.PerformClick(); } };

        _status.Text = LicenseService.StartupMessage ?? "Se necesita conexión a Internet para activar.";
        _status.ForeColor = Color.FromArgb(105, 115, 128);
        _status.Location = new Point(30, 222);
        _status.Size = new Size(420, 42);

        Controls.AddRange([title, description, _key, _activate, _status]);
        AcceptButton = _activate;
    }

    private async Task ActivateAsync()
    {
        var key = _key.Text.Trim();
        if (string.IsNullOrWhiteSpace(key))
        {
            _status.ForeColor = Color.Firebrick;
            _status.Text = "Introduce tu clave de licencia.";
            return;
        }

        _activate.Enabled = false;
        _key.Enabled = false;
        _status.ForeColor = Color.FromArgb(105, 115, 128);
        _status.Text = "Comprobando licencia...";
        var result = await LicenseService.ActivateAsync(key);
        if (result.Success)
        {
            _status.ForeColor = Color.ForestGreen;
            _status.Text = result.Message;
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        _status.ForeColor = Color.Firebrick;
        _status.Text = result.Message;
        _activate.Enabled = true;
        _key.Enabled = true;
        _key.Focus();
    }
}

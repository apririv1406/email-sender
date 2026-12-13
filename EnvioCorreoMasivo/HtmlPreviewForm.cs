using System.Drawing;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;

namespace EnvioCorreoMasivo;

public sealed class HtmlPreviewForm : Form
{
    private readonly Func<string> _htmlProvider;
    private readonly WebView2 _browser = new();
    private readonly ComboBox _device = new();
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 450 };
    private bool _initialized;

    public HtmlPreviewForm(Func<string> htmlProvider)
    {
        _htmlProvider = htmlProvider;
        Text = "APR Studio | Vista previa del correo";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1120, 820);
        MinimumSize = new Size(420, 560);
        BackColor = Color.FromArgb(246, 247, 249);
        Font = new Font("Segoe UI", 9.5F);

        var toolbar = new Panel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(12), BackColor = Color.White };
        var label = new Label { Text = "Previsualizar en:", AutoSize = true, Location = new Point(14, 17) };
        _device.DropDownStyle = ComboBoxStyle.DropDownList;
        _device.Items.AddRange(["Escritorio", "Móvil"]);
        _device.SelectedIndex = 0;
        _device.Width = 150;
        _device.Location = new Point(125, 10);
        _device.SelectedIndexChanged += (_, _) => SetDeviceSize();
        toolbar.Controls.Add(label);
        toolbar.Controls.Add(_device);

        _browser.Dock = DockStyle.Fill;
        Controls.Add(_browser);
        Controls.Add(toolbar);

        _refreshTimer.Tick += (_, _) => RenderHtml();
        Shown += async (_, _) => await InitializeBrowserAsync();
    }

    private void SetDeviceSize()
    {
        if (_device.SelectedIndex == 1)
        {
            Width = 440;
            Height = 820;
        }
        else
        {
            Width = 1120;
            Height = 820;
        }
        CenterToParent();
        RefreshPreview();
    }

    private async Task InitializeBrowserAsync()
    {
        try
        {
            await _browser.EnsureCoreWebView2Async();
            _initialized = true;
            RenderHtml();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                "No se pudo iniciar el visor HTML. Comprueba que Microsoft Edge WebView2 Runtime esté instalado.\r\n\r\n" + ex.Message,
                "Visor HTML no disponible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Close();
        }
    }

    public void RefreshPreview()
    {
        if (!_initialized) return;
        _refreshTimer.Stop();
        _refreshTimer.Start();
    }

    private void RenderHtml()
    {
        _refreshTimer.Stop();
        if (!_initialized || _browser.CoreWebView2 is null) return;

        var html = _htmlProvider();
        if (string.IsNullOrWhiteSpace(html))
            html = "<html><body style='font-family:Arial;padding:24px;color:#666'>No hay contenido HTML para previsualizar.</body></html>";

        _browser.NavigateToString(html);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _refreshTimer.Stop();
        _refreshTimer.Dispose();
        _browser.Dispose();
        base.OnFormClosed(e);
    }
}

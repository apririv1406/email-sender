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
    private readonly string? _resourceDirectory;

    public HtmlPreviewForm(Func<string> htmlProvider, string? resourceDirectory = null)
    {
        _htmlProvider = htmlProvider;
        _resourceDirectory = resourceDirectory;
        Text = "APR Studio | Vista previa del correo";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1120, 820);
        MinimumSize = new Size(420, 560);
        BackColor = Color.FromArgb(245, 241, 235);
        Font = new Font("Segoe UI", 9.5F);

        var toolbar = new Panel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(12), BackColor = Color.FromArgb(250, 248, 245) };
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
            // WebView2 no debe guardar su perfil junto al ejecutable: la instalación
            // suele estar en Program Files, una ubicación sin permisos de escritura
            // para usuarios estándar.
            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "APRStudio",
                "EmailSender",
                "WebView2");

            Directory.CreateDirectory(userDataFolder);

            var environment = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: userDataFolder);

            await _browser.EnsureCoreWebView2Async(environment);
            _initialized = true;
            _browser.CoreWebView2.Settings.IsStatusBarEnabled = false;
            if (!string.IsNullOrWhiteSpace(_resourceDirectory) && Directory.Exists(_resourceDirectory))
                _browser.CoreWebView2.SetVirtualHostNameToFolderMapping("email-assets.local", _resourceDirectory, Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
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

        var viewport = "<meta name='viewport' content='width=device-width, initial-scale=1'>";
        if (!html.Contains("<html", StringComparison.OrdinalIgnoreCase))
            html = "<!doctype html><html><head><meta charset='utf-8'>" + viewport + "</head><body>" + html + "</body></html>";
        else
        {
            var head = html.IndexOf("<head", StringComparison.OrdinalIgnoreCase);
            if (head >= 0)
            {
                var end = html.IndexOf('>', head);
                if (end >= 0 && !html.Contains("name='viewport'", StringComparison.OrdinalIgnoreCase) && !html.Contains("name=\"viewport\"", StringComparison.OrdinalIgnoreCase))
                    html = html.Insert(end + 1, viewport);
                if (end >= 0 && !string.IsNullOrWhiteSpace(_resourceDirectory) && Directory.Exists(_resourceDirectory) && !html.Contains("<base ", StringComparison.OrdinalIgnoreCase))
                    html = html.Insert(end + 1, "<base href='https://email-assets.local/'>");
            }
        }
        var previewWidth = _device.SelectedIndex == 1 ? "375px" : "680px";
        var shell = "<!doctype html><html><head><meta charset='utf-8'><style>html,body{margin:0;min-height:100%;background:#F5F1EB}body{padding:24px;box-sizing:border-box;display:flex;justify-content:center;align-items:flex-start}iframe{display:block;width:100%;max-width:" + previewWidth + ";height:calc(100vh - 48px);min-height:650px;border:0;background:#fff;box-shadow:0 3px 18px rgba(38,63,85,.12)}</style></head><body><iframe sandbox='allow-same-origin allow-scripts' srcdoc='" + System.Net.WebUtility.HtmlEncode(html).Replace("&#39;", "&apos;") + "'></iframe></body></html>";
        _browser.NavigateToString(shell);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _refreshTimer.Stop();
        _refreshTimer.Dispose();
        _browser.Dispose();
        base.OnFormClosed(e);
    }
}

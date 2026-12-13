using System.Drawing;
using System.Net.Mail;
using System.Windows.Forms;
using EnvioCorreoMasivo.Servicios;
using EnvioCorreoMasivo.Utils;

namespace EnvioCorreoMasivo;

public sealed class Form1 : Form
{
    private readonly EmailService _emailService = new();
    private readonly Panel _contentHost = new();
    private readonly Panel _homePanel = new();
    private readonly Button _backButton = new();
    private Panel _footer = new();
    private readonly Dictionary<string, Panel> _pages = new();
    private string? _templateDirectory;
    private readonly ComboBox _mode = new();
    private readonly TextBox _to = new();
    private readonly TextBox _cc = new();
    private readonly TextBox _subject = new();
    private readonly TextBox _body = new();
    private readonly Button _loadHtml = new();
    private readonly Button _previewHtml = new();
    private HtmlPreviewForm? _htmlPreview;
    private readonly TextBox _excelPath = new();
    private readonly Label _recipientInfo = new();
    private readonly TextBox _smtp = new();
    private readonly TextBox _port = new();
    private readonly TextBox _account = new();
    private readonly TextBox _password = new();
    private readonly NumericUpDown _delaySeconds = new();
    private readonly CheckBox _ssl = new();
    private readonly TextBox _log = new();
    private readonly ProgressBar _progress = new();
    private readonly Label _status = new();
    private readonly Button _send = new();
    private readonly Button _cancel = new();
    private CancellationTokenSource? _sending;
    private List<(string Email, string Nombre)> _recipients = new();

    private static readonly Color Ink = Color.FromArgb(41, 41, 41);
    private static readonly Color Muted = Color.FromArgb(119, 115, 111);
    private static readonly Color Accent = Color.FromArgb(38, 63, 85);
    private static readonly Color Canvas = Color.FromArgb(245, 241, 235);

    public Form1()
    {
        Text = "APRStudio | Email Sender";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1120, 760);
        Size = new Size(1180, 820);
        BackColor = Canvas;
        Font = new Font("Segoe UI", 10F);
        BuildInterface();
        LoadSettings();
        UpdateMode();
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(18) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        Controls.Add(root);
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 248, 245), Padding = new Padding(18, 10, 18, 10) };
        var logo = new PictureBox { Size = new Size(68, 60), Location = new Point(12, 6), BackColor = Color.White, SizeMode = PictureBoxSizeMode.Zoom };
        logo.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        header.Controls.Add(logo);
        Load += (_, _) => LoadBrandLogo(logo);
        var brand = new Label { Text = "APRSTUDIO  /  EMAIL SENDER", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = Accent, AutoSize = true, Location = new Point(96, 8) };
        var title = new Label { Text = "Email Sender", Font = new Font("Segoe UI", 19F, FontStyle.Bold), ForeColor = Ink, AutoSize = true, Location = new Point(94, 28) };
        _backButton.Text = "Inicio";
        _backButton.Size = new Size(105, 34);
        _backButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _backButton.Location = new Point(header.ClientSize.Width - 125, 18);
        StyleButton(_backButton, false);
        _backButton.Click += (_, _) => ShowHome();
        header.Controls.AddRange([brand, title, _backButton]);
        header.Resize += (_, _) => _backButton.Location = new Point(header.ClientSize.Width - 125, 18);
        root.Controls.Add(header, 0, 0);
        _contentHost.Dock = DockStyle.Fill;
        _contentHost.BackColor = Color.FromArgb(250, 248, 245);
        root.Controls.Add(_contentHost, 0, 1);
        var compose = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 248, 245), Padding = new Padding(22) };
        var settings = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(22) };
        var history = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 248, 245), Padding = new Padding(16) };
        BuildCompose(compose);
        BuildSettings(settings);
        BuildHistory(history);
        _pages["compose"] = compose;
        _pages["settings"] = settings;
        _pages["history"] = history;
        BuildHome();
        _contentHost.Controls.Add(_homePanel);
        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, Padding = new Padding(0, 4, 0, 0) };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _status.Text = "Listo para empezar";
        _status.ForeColor = Muted;
        _status.Dock = DockStyle.Fill;
        _progress.Dock = DockStyle.Fill;
        _cancel.Text = "Cancelar";
        _cancel.Height = 34;
        _cancel.Dock = DockStyle.Fill;
        StyleButton(_cancel, false);
        _cancel.Enabled = false;
        _cancel.Click += (_, _) => _sending?.Cancel();
        _send.Text = "Enviar correo";
        _send.Height = 34;
        _send.Dock = DockStyle.Fill;
        StyleButton(_send, true);
        _send.Click += async (_, _) => await SendAsync();
        footer.Controls.Add(_status, 0, 0);
        footer.Controls.Add(_progress, 0, 1);
        footer.Controls.Add(_cancel, 1, 1);
        footer.Controls.Add(_send, 2, 1);
        root.Controls.Add(footer, 0, 2);
        _footer = footer;
        ShowHome();
    }

    private static void LoadBrandLogo(PictureBox view)
    {
        try
        {
            var logoPath = Path.Combine(AppContext.BaseDirectory, "Resources", "aprstudio-icon.png");
            if (!File.Exists(logoPath))
            {
                view.Visible = false;
                return;
            }

            using var stream = File.OpenRead(logoPath);
            using var image = Image.FromStream(stream);
            view.Image = new Bitmap(image);
        }
        catch
        {
            view.Visible = false;
        }
    }

    private void BuildHome()
    {
        _homePanel.Dock = DockStyle.Fill;
        _homePanel.BackColor = Canvas;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(30, 26, 30, 24),
            BackColor = Canvas
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 142));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        var hero = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 248, 245), Padding = new Padding(26, 18, 26, 16) };
        var eyebrow = new Label
        {
            Text = "APRSTUDIO  /  HERRAMIENTA DE CORREO",
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Accent,
            AutoSize = true,
            Location = new Point(116, 19)
        };
        var heading = new Label
        {
            Text = "Gestiona tus correos,\nsin complicaciones.",
            Font = new Font("Segoe UI", 21F, FontStyle.Bold),
            ForeColor = Ink,
            AutoSize = true,
            Location = new Point(114, 43)
        };
        var sub = new Label
        {
            Text = "Elige una opción para empezar.",
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Muted,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(600, 78)
        };
        hero.Controls.AddRange([eyebrow, heading, sub]);
        layout.Controls.Add(hero, 0, 0);

        var cards = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Canvas,
            Padding = new Padding(0, 18, 0, 10)
        };
        for (var i = 0; i < 3; i++)
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        AddHomeCard(cards, 0, "Enviar correo", "Redacta un mensaje individual o prepara una campaña personalizada desde Excel.", "Crear correo", () => ShowPage("compose"), true);
        AddHomeCard(cards, 1, "Configuración SMTP", "Configura tu servidor y cuenta de envío. Puedes mandar un correo de prueba.", "Configurar SMTP", () => ShowPage("settings"), false);
        AddHomeCard(cards, 2, "Historial de actividad", "Revisa los envíos realizados y consulta los mensajes de actividad.", "Consultar historial", () => { _log.Text = LogHelper.Leer(); ShowPage("history"); }, false);
        layout.Controls.Add(cards, 0, 1);

        var footnote = new Label
        {
            Text = "APRStudio Email Sender  ·  Envío individual y campañas HTML",
            Dock = DockStyle.Fill,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 8.5F),
            TextAlign = ContentAlignment.MiddleLeft
        };
        layout.Controls.Add(footnote, 0, 2);

        _homePanel.Controls.Clear();
        _homePanel.Controls.Add(layout);
    }

    private void AddHomeCard(TableLayoutPanel layout, int column, string heading, string description, string action, Action click, bool primary)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Margin = new Padding(7, 8, 7, 8),
            Padding = new Padding(22)
        };
        var accentLine = new Panel
        {
            Dock = DockStyle.Top,
            Height = 4,
            BackColor = primary ? Accent : Color.FromArgb(213, 220, 226)
        };
        var title = new Label
        {
            Text = heading,
            Font = new Font("Segoe UI", 14F, FontStyle.Bold),
            ForeColor = Ink,
            AutoSize = true,
            Location = new Point(22, 30)
        };
        var detail = new Label
        {
            Text = description,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Muted,
            AutoSize = false,
            Location = new Point(24, 68),
            Size = new Size(245, 82),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        var button = new Button
        {
            Text = action,
            Size = new Size(190, 44),
            Location = new Point(18, 166),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        StyleButton(button, primary);
        button.Click += (_, _) => click();
        card.Controls.AddRange([accentLine, title, detail, button]);
        card.Resize += (_, _) =>
        {
            detail.Width = Math.Max(150, card.ClientSize.Width - 48);
            button.Location = new Point(18, card.ClientSize.Height - 58);
            button.Width = Math.Max(120, card.ClientSize.Width - 36);
        };
        layout.Controls.Add(card, column, 0);
    }

    private void ShowHome()
    {
        _contentHost.Controls.Clear();
        _contentHost.Controls.Add(_homePanel);
        _backButton.Visible = false;
        _footer.Visible = false;
        Text = "APRStudio Email Sender";
    }

    private void ShowPage(string key)
    {
        _contentHost.Controls.Clear();
        _contentHost.Controls.Add(_pages[key]);
        _backButton.Visible = true;
        _footer.Visible = key == "compose";
        Text = "APRStudio Email Sender | " + (key == "compose" ? "Enviar correo" : key == "settings" ? "Configuración SMTP" : "Historial");
        if (key == "compose") UpdateMode();
    }

    private void BuildCompose(Panel page)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 9, AutoScroll = true };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        _mode.DropDownStyle = ComboBoxStyle.DropDownList;
        _mode.Items.AddRange(["Correo individual", "Campaña desde Excel"]);
        _mode.SelectedIndex = 0;
        _mode.SelectedIndexChanged += (_, _) => UpdateMode();
        AddRow(layout, 0, "Tipo de envío", _mode);

        _to.PlaceholderText = "destinatario@empresa.com";
        AddRow(layout, 1, "Destinatario", _to);

        var excelPanel = new Panel { Dock = DockStyle.Fill };
        _excelPath.Dock = DockStyle.Fill;
        _excelPath.ReadOnly = true;
        _excelPath.PlaceholderText = "Selecciona un archivo .xlsx";
        var browse = new Button { Text = "Elegir Excel", Dock = DockStyle.Right, Width = 155 };
        StyleButton(browse, false);
        browse.Click += (_, _) => SelectExcel();
        excelPanel.Controls.Add(_excelPath);
        excelPanel.Controls.Add(browse);
        AddRow(layout, 2, "Archivo Excel", excelPanel);

        _cc.PlaceholderText = "Copia (opcional)";
        AddRow(layout, 3, "Con copia", _cc);
        _subject.PlaceholderText = "Asunto del correo";
        AddRow(layout, 4, "Asunto", _subject);

        _loadHtml.Text = "Cargar plantilla HTML";
        _loadHtml.Width = 225;
        _loadHtml.Height = 42;
        StyleButton(_loadHtml, false);
        _loadHtml.Click += (_, _) => SelectHtmlTemplate();
        _previewHtml.Text = "Vista previa";
        _previewHtml.Width = 150;
        _previewHtml.Height = 42;
        StyleButton(_previewHtml, true);
        _previewHtml.Click += (_, _) => OpenHtmlPreview();
        var templateActions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0), Margin = new Padding(0) };
        templateActions.Controls.Add(_loadHtml);
        templateActions.Controls.Add(_previewHtml);
        AddRow(layout, 5, "Plantilla", templateActions);

        _body.Multiline = true;
        _body.ScrollBars = ScrollBars.Vertical;
        _body.AcceptsReturn = true;
        _body.Font = new Font("Consolas", 10F);
        _body.Text = "<html>\r\n<body style=\"font-family:Arial,sans-serif\">\r\n  <p>Hola {{nombre}},</p>\r\n  <p>Escribe aquí tu mensaje.</p>\r\n</body>\r\n</html>";
        _body.Dock = DockStyle.Fill;
        _body.TextChanged += (_, _) => _htmlPreview?.RefreshPreview();
        AddRow(layout, 6, "Código HTML", _body);

        _recipientInfo.Text = "En individual, escribe una dirección. En campaña, importa un Excel con el correo en la columna A y el nombre en la B.";
        _recipientInfo.ForeColor = Muted;
        _recipientInfo.Dock = DockStyle.Fill;
        layout.Controls.Add(_recipientInfo, 1, 7);
        var hint = new Label { Text = "La plantilla se envía como HTML. Usa {{nombre}} si quieres personalizar cada mensaje.", ForeColor = Muted, Dock = DockStyle.Fill };
        layout.Controls.Add(hint, 1, 8);
        page.Controls.Add(layout);
    }

    private void BuildSettings(Panel page)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, Width = 760, Height = 360, ColumnCount = 2, RowCount = 7 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 6; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));

        _account.PlaceholderText = "cuenta@dominio.com";
        AddRow(layout, 0, "Correo de envío", _account);
        _password.UseSystemPasswordChar = true;
        _password.PlaceholderText = "Contraseña o contraseña de aplicación";
        AddRow(layout, 1, "Contraseña", _password);
        _smtp.PlaceholderText = "smtp.dominio.com";
        AddRow(layout, 2, "Servidor SMTP", _smtp);
        _port.PlaceholderText = "587";
        AddRow(layout, 3, "Puerto", _port);
        _ssl.Text = "Usar conexión segura (TLS)";
        _ssl.Checked = true;
        _ssl.Dock = DockStyle.Fill;
        layout.Controls.Add(_ssl, 1, 4);

        _delaySeconds.Minimum = 1;
        _delaySeconds.Maximum = 60;
        _delaySeconds.Value = 2;
        _delaySeconds.Width = 100;
        AddRow(layout, 5, "Pausa entre correos (seg.)", _delaySeconds);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0), Margin = new Padding(0) };
        var save = new Button { Text = "Guardar configuración", Width = 235, Height = 42 };
        StyleButton(save, true);
        save.Click += (_, _) => SaveSettings();
        var test = new Button { Text = "Enviar correo de prueba", Width = 260, Height = 42 };
        StyleButton(test, false);
        test.Click += async (_, _) => await TestSmtpAsync();
        actions.Controls.AddRange([save, test]);
        layout.Controls.Add(actions, 1, 6);

        var note = new Label { Text = "La configuración se guarda en este usuario de Windows. La contraseña se protege con DPAPI. La pausa regula el ritmo, pero no garantiza evitar la carpeta de spam.", ForeColor = Muted, Dock = DockStyle.Top, Height = 55 };
        page.Controls.Add(note);
        page.Controls.Add(layout);
    }

    private void BuildHistory(Panel page)
    {
        _log.Dock = DockStyle.Fill;
        _log.Multiline = true;
        _log.ReadOnly = true;
        _log.ScrollBars = ScrollBars.Vertical;
        _log.BackColor = Color.FromArgb(245, 243, 239);
        _log.Font = new Font("Consolas", 9.5F);
        _log.Text = LogHelper.Leer();
        page.Controls.Add(_log);
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
    {
        var caption = new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Ink, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
        control.Dock = DockStyle.Fill;
        if (control is TextBox text) text.Margin = new Padding(3, 7, 18, 7);
        layout.Controls.Add(caption, 0, row);
        layout.Controls.Add(control, 1, row);
    }

    private static void StyleButton(Button button, bool primary)
    {
        button.AutoEllipsis = false;
        button.AutoSize = false;
        button.UseCompatibleTextRendering = true;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.Padding = new Padding(10, 4, 10, 4);
        button.MinimumSize = new Size(0, 42);
        button.Height = Math.Max(button.Height, 42);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Color.FromArgb(213, 220, 226);
        button.BackColor = primary ? Accent : Color.White;
        button.ForeColor = primary ? Color.White : Ink;
        button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
        button.Margin = new Padding(4);
    }

    private void UpdateMode()
    {
        var individual = _mode.SelectedIndex == 0;
        _to.Enabled = individual;
        _excelPath.Enabled = !individual;
        _recipientInfo.Text = individual
            ? "Introduce una dirección de correo. Puedes añadir una copia si lo necesitas."
            : _recipients.Count == 0
                ? "Importa un Excel (.xlsx). Columna A: email · Columna B: nombre. La primera fila contiene los encabezados."
                : $"Archivo preparado: {_recipients.Count} destinatarios válidos y sin duplicados.";
    }

    private void OpenHtmlPreview()
    {
        var sampleName = _recipients.FirstOrDefault().Nombre;
        if (string.IsNullOrWhiteSpace(sampleName)) sampleName = "María";
        if (_htmlPreview is not null && !_htmlPreview.IsDisposed)
        {
            _htmlPreview.Activate();
            _htmlPreview.RefreshPreview();
            return;
        }

        _htmlPreview = new HtmlPreviewForm(() => TemplateHelper.Personalizar(_body.Text, sampleName), _templateDirectory);
        _htmlPreview.FormClosed += (_, _) => _htmlPreview = null;
        _htmlPreview.Show(this);
    }

    private void SelectHtmlTemplate()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Plantillas HTML (*.html;*.htm)|*.html;*.htm|Todos los archivos (*.*)|*.*",
            Title = "Seleccionar plantilla HTML"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _body.Text = File.ReadAllText(dialog.FileName);
            _templateDirectory = Path.GetDirectoryName(dialog.FileName);
            SetStatus("Plantilla HTML cargada: " + Path.GetFileName(dialog.FileName));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "No se pudo cargar la plantilla HTML: " + ex.Message,
                "Error al cargar plantilla", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SelectExcel()
    {
        using var dialog = new OpenFileDialog { Filter = "Archivos Excel (*.xlsx)|*.xlsx", Title = "Seleccionar destinatarios" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _recipients = ExcelHelper.LeerDestinatarios(dialog.FileName);
            _excelPath.Text = dialog.FileName;
            _recipientInfo.Text = $"Archivo preparado: {_recipients.Count} destinatarios válidos y sin duplicados.";
            SetStatus($"{_recipients.Count} destinatarios listos");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "No se pudo leer el Excel: " + ex.Message, "APR Studio Email Sender", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task<bool> EnsureLicenseForSendingAsync()
    {
        if (await LicenseService.EnsureValidAsync()) return true;
        MessageBox.Show(this, LicenseService.StartupMessage ?? "La licencia no está activa.",
            "Licencia necesaria", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        using var activation = new LicenseActivationForm();
        return activation.ShowDialog(this) == DialogResult.OK;
    }

    private async Task TestSmtpAsync()
    {
        if (!await EnsureLicenseForSendingAsync()) return;
        if (!ValidateSmtp()) return;
        SaveSettings();
        SetBusy(true);
        try
        {
            var ok = await _emailService.EnviarCorreoAsync(_smtp.Text.Trim(), int.Parse(_port.Text), _ssl.Checked,
                _account.Text.Trim(), _password.Text, _account.Text.Trim(), "", "Prueba de conexión - APR Studio",
                "<p>La configuración SMTP de APR Studio Email Sender funciona correctamente.</p>");
            if (ok)
            {
                WriteLog("Prueba SMTP enviada correctamente.");
                MessageBox.Show(this, "El correo de prueba se ha enviado correctamente.", "Conexión correcta", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                WriteLog("Error de prueba SMTP: " + _emailService.UltimoError);
                MessageBox.Show(this, "No se pudo enviar el correo de prueba.\r\n\r\n" + _emailService.UltimoError, "Error SMTP", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally { SetBusy(false); }
    }

    private async Task SendAsync()
    {
        if (!await EnsureLicenseForSendingAsync()) return;
        if (!ValidateSmtp()) return;
        var individual = _mode.SelectedIndex == 0;
        if (string.IsNullOrWhiteSpace(_subject.Text) || string.IsNullOrWhiteSpace(_body.Text))
        {
            MessageBox.Show(this, "Escribe el asunto y el contenido del mensaje.", "Faltan datos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        List<(string Email, string Nombre)> targets;
        if (individual)
        {
            if (!IsValidEmail(_to.Text))
            {
                MessageBox.Show(this, "Introduce una dirección de correo válida.", "Destinatario no válido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            targets = [(_to.Text.Trim(), "")];
        }
        else
        {
            if (_recipients.Count == 0)
            {
                MessageBox.Show(this, "Primero selecciona un Excel con destinatarios.", "Falta el Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            targets = _recipients;
        }

        if (!string.IsNullOrWhiteSpace(_cc.Text) && !IsValidEmail(_cc.Text))
        {
            MessageBox.Show(this, "La dirección de copia no parece válida.", "Copia no válida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirmation = MessageBox.Show(this,
            individual ? $"Se enviará un correo a:\r\n{targets[0].Email}\r\n\r\n¿Continuar?" : $"Se enviará la campaña a {targets.Count} destinatarios.\r\n\r\n¿Continuar?",
            "Confirmar envío", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirmation != DialogResult.Yes) return;

        SaveSettings();
        _sending = new CancellationTokenSource();
        SetBusy(true);
        _progress.Minimum = 0;
        _progress.Maximum = targets.Count;
        _progress.Value = 0;
        var sent = 0;
        var failed = 0;
        WriteLog($"Inicio de {(individual ? "correo individual" : "campaña")}: {targets.Count} destinatario(s).");

        try
        {
            foreach (var target in targets)
            {
                _sending.Token.ThrowIfCancellationRequested();
                var html = TemplateHelper.Personalizar(_body.Text, target.Nombre);
                var ok = await _emailService.EnviarCorreoAsync(_smtp.Text.Trim(), int.Parse(_port.Text), _ssl.Checked,
                    _account.Text.Trim(), _password.Text, target.Email, _cc.Text.Trim(), _subject.Text.Trim(), html, _sending.Token);
                if (ok)
                {
                    sent++;
                    WriteLog("Aceptado por SMTP: " + target.Email);
                }
                else
                {
                    failed++;
                    WriteLog("Error con " + target.Email + ": " + _emailService.UltimoError);
                }
                _progress.Value++;
                SetStatus($"Procesados {_progress.Value} de {targets.Count} · Correctos: {sent} · Errores: {failed}");
                if (!ok && _emailService.EsErrorTemporal && !individual)
                {
                    WriteLog("Campaña detenida automáticamente por un rechazo temporal o un problema de conexión del servidor SMTP.");
                    break;
                }
                if (!individual && _progress.Value < targets.Count)
                    await Task.Delay(TimeSpan.FromSeconds((double)_delaySeconds.Value), _sending.Token);
            }
            var pending = targets.Count - _progress.Value;
            if (pending > 0)
                WriteLog($"Campaña detenida. Pendientes sin intentar: {pending}.");
            WriteLog($"Fin de envío. Aceptados: {sent}; errores: {failed}; pendientes: {pending}.");
            var summary = $"Proceso finalizado.\r\n\r\nAceptados por SMTP: {sent}\r\nErrores: {failed}\r\nPendientes sin intentar: {pending}";
            if (pending > 0)
                summary += "\r\n\r\nLa campaña se ha detenido para evitar seguir enviando tras un problema temporal del servidor.";
            MessageBox.Show(this, summary, "Resumen del envío", MessageBoxButtons.OK, pending > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
        catch (OperationCanceledException)
        {
            WriteLog($"Envío cancelado. Aceptados: {sent}; errores: {failed}.");
            MessageBox.Show(this, $"Envío cancelado.\r\nAceptados por SMTP: {sent}\r\nErrores: {failed}", "Envío cancelado", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            WriteLog("Error general: " + ex.Message);
            MessageBox.Show(this, ex.Message, "Error de envío", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _sending?.Dispose();
            _sending = null;
            SetBusy(false);
        }
    }

    private bool ValidateSmtp()
    {
        if (string.IsNullOrWhiteSpace(_account.Text) || !IsValidEmail(_account.Text) ||
            string.IsNullOrWhiteSpace(_password.Text) || string.IsNullOrWhiteSpace(_smtp.Text))
        {
            MessageBox.Show(this, "Completa una cuenta de correo válida, su contraseña y el servidor SMTP en Configuración.", "Configura tu cuenta", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        if (!int.TryParse(_port.Text, out var port) || port is < 1 or > 65535)
        {
            MessageBox.Show(this, "Introduce un puerto SMTP válido.", "Puerto no válido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        return true;
    }

    private static bool IsValidEmail(string email)
    {
        try { _ = new MailAddress(email.Trim()); return true; }
        catch { return false; }
    }

    private void LoadSettings()
    {
        var settings = AppSettingsStore.Cargar();
        _account.Text = settings.Email;
        _smtp.Text = settings.Smtp;
        _port.Text = settings.Puerto;
        _ssl.Checked = settings.Ssl;
        _password.Text = AppSettingsStore.CargarPassword();
        _delaySeconds.Value = Math.Clamp(settings.PausaEntreCorreosSegundos, 1, 60);
    }

    private void SaveSettings()
    {
        AppSettingsStore.Guardar(new EmailSenderSettings(_account.Text.Trim(), _smtp.Text.Trim(), _port.Text.Trim(), _ssl.Checked)
        {
            PausaEntreCorreosSegundos = (int)_delaySeconds.Value
        });
        AppSettingsStore.GuardarPassword(_password.Text);
        SetStatus("Configuración guardada");
    }

    private void SetBusy(bool busy)
    {
        _send.Enabled = !busy;
        _cancel.Enabled = busy;
        _mode.Enabled = !busy;
        UseWaitCursor = busy;
    }

    private void SetStatus(string message) => _status.Text = message;

    private void WriteLog(string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
        _log.AppendText(line + Environment.NewLine);
        LogHelper.Escribir(message);
    }
}
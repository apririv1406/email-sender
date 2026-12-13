using System.Drawing;
using System.Net.Mail;
using System.Windows.Forms;
using EnvioCorreoMasivo.Servicios;
using EnvioCorreoMasivo.Utils;

namespace EnvioCorreoMasivo;

public sealed class Form1 : Form
{
    private readonly EmailService _emailService = new();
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
    private readonly CheckBox _ssl = new();
    private readonly TextBox _log = new();
    private readonly ProgressBar _progress = new();
    private readonly Label _status = new();
    private readonly Button _send = new();
    private readonly Button _cancel = new();
    private CancellationTokenSource? _sending;
    private List<(string Email, string Nombre)> _recipients = new();

    private static readonly Color Ink = Color.FromArgb(35, 42, 52);
    private static readonly Color Muted = Color.FromArgb(105, 115, 128);
    private static readonly Color Accent = Color.FromArgb(130, 77, 59);
    private static readonly Color Canvas = Color.FromArgb(246, 247, 249);

    public Form1()
    {
        Text = "APR Studio | Email Sender";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 620);
        Size = new Size(1040, 720);
        BackColor = Canvas;
        Font = new Font("Segoe UI", 10F);
        BuildInterface();
        LoadSettings();
        UpdateMode();
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(18) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(22, 14, 22, 14) };
        var brand = new Label { Text = "APR STUDIO", Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Accent, AutoSize = true, Location = new Point(20, 12) };
        var title = new Label { Text = "Email Sender", Font = new Font("Segoe UI", 22F, FontStyle.Bold), ForeColor = Ink, AutoSize = true, Location = new Point(18, 30) };
        var tagline = new Label { Text = "Envía correos individuales y campañas desde un solo lugar", Font = new Font("Segoe UI", 9.5F), ForeColor = Muted, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        header.Controls.AddRange([brand, title, tagline]);
        header.Resize += (_, _) => tagline.Location = new Point(Math.Max(430, header.ClientSize.Width - tagline.Width - 22), 36);
        root.Controls.Add(header, 0, 0);

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 7) };
        var compose = new TabPage("✎  Redactar") { BackColor = Color.White, Padding = new Padding(22) };
        var settings = new TabPage("⚙  Configuración") { BackColor = Color.White, Padding = new Padding(22) };
        var history = new TabPage("◷  Actividad") { BackColor = Color.White, Padding = new Padding(16) };
        BuildCompose(compose);
        BuildSettings(settings);
        BuildHistory(history);
        tabs.TabPages.AddRange([compose, settings, history]);
        root.Controls.Add(tabs, 0, 1);

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, Padding = new Padding(0, 8, 0, 4) };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _status.Text = "Listo para empezar";
        _status.ForeColor = Muted;
        _status.Dock = DockStyle.Fill;
        _progress.Dock = DockStyle.Fill;
        _progress.Minimum = 0;
        _cancel.Text = "×  Cancelar";
        _cancel.Height = 36;
        _cancel.Dock = DockStyle.Fill;
        StyleButton(_cancel, false);
        _cancel.Enabled = false;
        _cancel.Click += (_, _) => _sending?.Cancel();
        _send.Text = "➤  Enviar";
        _send.Height = 36;
        _send.Dock = DockStyle.Fill;
        StyleButton(_send, true);
        _send.Click += async (_, _) => await SendAsync();
        footer.Controls.Add(_status, 0, 0);
        footer.Controls.Add(_progress, 0, 1);
        footer.Controls.Add(_cancel, 1, 1);
        footer.Controls.Add(_send, 2, 1);
        root.Controls.Add(footer, 0, 2);
    }

    private void BuildCompose(TabPage page)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 9, AutoScroll = true };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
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
        var browse = new Button { Text = "▤  Elegir Excel", Dock = DockStyle.Right, Width = 135 };
        StyleButton(browse, false);
        browse.Click += (_, _) => SelectExcel();
        excelPanel.Controls.Add(_excelPath);
        excelPanel.Controls.Add(browse);
        AddRow(layout, 2, "Archivo Excel", excelPanel);

        _cc.PlaceholderText = "Copia (opcional)";
        AddRow(layout, 3, "Con copia", _cc);
        _subject.PlaceholderText = "Asunto del correo";
        AddRow(layout, 4, "Asunto", _subject);

        _loadHtml.Text = "▧  Cargar plantilla HTML";
        _loadHtml.Width = 205;
        _loadHtml.Height = 34;
        StyleButton(_loadHtml, false);
        _loadHtml.Click += (_, _) => SelectHtmlTemplate();
        _previewHtml.Text = "◉  Vista previa";
        _previewHtml.Width = 130;
        _previewHtml.Height = 34;
        StyleButton(_previewHtml, true);
        _previewHtml.Click += (_, _) => OpenHtmlPreview();
        var templateActions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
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

    private void BuildSettings(TabPage page)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, Width = 760, Height = 330, ColumnCount = 2, RowCount = 7 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 6; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));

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

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var save = new Button { Text = "✓  Guardar configuración", Width = 210, Height = 38 };
        StyleButton(save, true);
        save.Click += (_, _) => SaveSettings();
        var test = new Button { Text = "➤  Enviar correo de prueba", Width = 220, Height = 38 };
        StyleButton(test, false);
        test.Click += async (_, _) => await TestSmtpAsync();
        actions.Controls.AddRange([save, test]);
        layout.Controls.Add(actions, 1, 6);

        var note = new Label { Text = "La configuración se guarda en este usuario de Windows. La contraseña se protege con DPAPI y no se comparte con otras instalaciones.", ForeColor = Muted, Dock = DockStyle.Top, Height = 55 };
        page.Controls.Add(note);
        page.Controls.Add(layout);
    }

    private void BuildHistory(TabPage page)
    {
        _log.Dock = DockStyle.Fill;
        _log.Multiline = true;
        _log.ReadOnly = true;
        _log.ScrollBars = ScrollBars.Vertical;
        _log.BackColor = Color.FromArgb(249, 250, 251);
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
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Color.FromArgb(215, 219, 225);
        button.BackColor = primary ? Accent : Color.White;
        button.ForeColor = primary ? Color.White : Ink;
        button.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
        button.Margin = new Padding(5);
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

        _htmlPreview = new HtmlPreviewForm(() => TemplateHelper.Personalizar(_body.Text, sampleName));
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

    private async Task TestSmtpAsync()
    {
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
                if (!individual && _progress.Value < targets.Count)
                    await Task.Delay(750, _sending.Token);
            }
            WriteLog($"Fin de envío. Correctos: {sent}; errores: {failed}.");
            MessageBox.Show(this, $"Proceso terminado.\r\n\r\nAceptados por SMTP: {sent}\r\nErrores: {failed}", "Resumen del envío", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
    }

    private void SaveSettings()
    {
        AppSettingsStore.Guardar(new EmailSenderSettings(_account.Text.Trim(), _smtp.Text.Trim(), _port.Text.Trim(), _ssl.Checked));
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
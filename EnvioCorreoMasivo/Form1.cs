using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using EnvioCorreoMasivo.Servicios;
using EnvioCorreoMasivo.Utils;
using OfficeOpenXml;

namespace EnvioCorreoMasivo;

public class Form1 : Form
{
	private string rutaExcel = "";

	private string plantillaHTML = "";

	private readonly EmailService emailService = new EmailService();

	private IContainer components;

	private Panel headerPanel;

	private PictureBox pictureLogo;

	private TabControl tabControl;

	private TabPage tabDatos;

	private TabPage tabMensaje;

	private TabPage tabConfig;

	private TabPage tabLogs;

	private Label lblExcel;

	private Label lblExcelHelp;

	private TextBox txtExcel;

	private Button btnCargarExcel;

	private Label lblAsunto;

	private TextBox txtAsunto;

	private TextBox txtHTML;

	private Button btnCargarPlantilla;

	private Label lblConfigHelp;

	private TextBox txtEmail;

	private TextBox txtPassword;

	private TextBox txtSMTP;

	private TextBox txtPuerto;

	private CheckBox chkSSL;

	private Button btnTestSMTP;

	private TextBox txtLogs;

	private Button btnEnviar;

	private ProgressBar progressBar;

	private Label label1;

	private Label label2;

	private TextBox txtConCopia;

	public Form1()
	{
		InitializeComponent();
		ExcelPackage.License.SetNonCommercialOrganization("EnvioCorreoMasivo");
		CargarConfiguracion();
		InicializarUI();
	}

	private void InicializarUI()
	{
		progressBar.Minimum = 0;
		progressBar.Value = 0;
		txtLogs.Text = "";
	}

	private void btnCargarExcel_Click(object sender, EventArgs e)
	{
		using OpenFileDialog ofd = new OpenFileDialog();
		ofd.Filter = "Excel (*.xlsx)|*.xlsx";
		if (ofd.ShowDialog() == DialogResult.OK)
		{
			rutaExcel = ofd.FileName;
			txtExcel.Text = rutaExcel;
			Log("Excel cargado: " + rutaExcel);
		}
	}

	private void btnCargarPlantilla_Click(object sender, EventArgs e)
	{
		using OpenFileDialog ofd = new OpenFileDialog();
		ofd.Filter = "HTML (*.html)|*.html";
		if (ofd.ShowDialog() == DialogResult.OK)
		{
			plantillaHTML = File.ReadAllText(ofd.FileName);
			txtHTML.Text = plantillaHTML;
			Log("Plantilla cargada: " + ofd.FileName);
		}
	}

	private async void btnTestSMTP_Click(object sender, EventArgs e)
	{
		try
		{
			if (await emailService.EnviarCorreoAsync(txtSMTP.Text, int.Parse(txtPuerto.Text), chkSSL.Checked, txtEmail.Text, txtPassword.Text, txtEmail.Text, txtConCopia.Text, "Test SMTP", "La configuración SMTP es correcta."))
			{
				MessageBox.Show("SMTP correcto.");
				Log("SMTP OK ✔");
			}
			else
			{
				MessageBox.Show("Error enviando correo de prueba.");
				Log("ERROR SMTP → Falló el envío de prueba");
			}
		}
		catch (Exception ex)
		{
			MessageBox.Show("Error SMTP: " + ex.Message);
			Log("ERROR SMTP → " + ex.Message);
		}
	}

	private async void btnEnviar_Click(object sender, EventArgs e)
	{
		if (!ValidarAntesDeEnviar())
		{
			return;
		}
		GuardarConfiguracion();
		Log("Iniciando envío con sistema anti‑spam (lotes + pausas)...");
		try
		{
			List<(string, string)> destinatarios = ExcelHelper.LeerDestinatarios(rutaExcel);
			int total = destinatarios.Count;
			progressBar.Maximum = total;
			progressBar.Value = 0;
			int enviados = 0;
			int fallidos = 0;
			int tamañoLote = 25;
			int pausaEntreCorreos = 2000;
			int pausaEntreLotes = 30000;
			int contador = 0;
			foreach (var d in destinatarios)
			{
				contador++;
				string htmlPersonalizado = TemplateHelper.Personalizar(plantillaHTML, d.Item2);
				if (await emailService.EnviarCorreoAsync(txtSMTP.Text, int.Parse(txtPuerto.Text), chkSSL.Checked, txtEmail.Text, txtPassword.Text, d.Item1, txtConCopia.Text, txtAsunto.Text, htmlPersonalizado))
				{
					enviados++;
					Log("✔ Enviado a " + d.Item1);
				}
				else
				{
					fallidos++;
					Log("✖ Error con " + d.Item1);
				}
				progressBar.Value++;
				Application.DoEvents();
				await Task.Delay(pausaEntreCorreos);
				if (contador % tamañoLote == 0 && contador < total)
				{
					Log($"⏳ Pausa de {pausaEntreLotes / 1000} segundos para evitar filtros antispam...");
					await Task.Delay(pausaEntreLotes);
				}
			}
			Log($"FIN DEL PROCESO → Enviados: {enviados} | Fallidos: {fallidos}");
			MessageBox.Show("Proceso finalizado.");
		}
		catch (Exception ex)
		{
			Log("ERROR GENERAL → " + ex.Message);
			MessageBox.Show("Error: " + ex.Message);
		}
	}

	private bool ValidarAntesDeEnviar()
	{
		if (string.IsNullOrWhiteSpace(rutaExcel))
		{
			MessageBox.Show("Selecciona un archivo Excel.");
			return false;
		}
		if (string.IsNullOrWhiteSpace(plantillaHTML))
		{
			MessageBox.Show("Carga una plantilla HTML.");
			return false;
		}
		if (string.IsNullOrWhiteSpace(txtEmail.Text) || string.IsNullOrWhiteSpace(txtPassword.Text) || string.IsNullOrWhiteSpace(txtSMTP.Text))
		{
			MessageBox.Show("Completa la configuración SMTP.");
			return false;
		}
		return true;
	}

	private void Log(string mensaje)
	{
		string linea = $"[{DateTime.Now:HH:mm:ss}] {mensaje}";
		txtLogs.AppendText(linea + "\r\n");
		LogHelper.Escribir(linea);
	}

	private void CargarConfiguracion()
	{
		txtEmail.Text = ConfigurationManager.AppSettings["Email"];
		txtPassword.Text = ConfigurationManager.AppSettings["Password"];
		txtSMTP.Text = ConfigurationManager.AppSettings["SMTP"];
		txtPuerto.Text = ConfigurationManager.AppSettings["Puerto"];
		chkSSL.Checked = bool.Parse(ConfigurationManager.AppSettings["SSL"]);
	}

	private void GuardarConfiguracion()
	{
		Configuration configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
		configuration.AppSettings.Settings["Email"].Value = txtEmail.Text;
		configuration.AppSettings.Settings["Password"].Value = txtPassword.Text;
		configuration.AppSettings.Settings["SMTP"].Value = txtSMTP.Text;
		configuration.AppSettings.Settings["Puerto"].Value = txtPuerto.Text;
		configuration.AppSettings.Settings["SSL"].Value = chkSSL.Checked.ToString();
		configuration.Save(ConfigurationSaveMode.Modified);
		ConfigurationManager.RefreshSection("appSettings");
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && components != null)
		{
			components.Dispose();
		}
		base.Dispose(disposing);
	}

	private void InitializeComponent()
	{
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(EnvioCorreoMasivo.Form1));
		this.headerPanel = new System.Windows.Forms.Panel();
		this.label1 = new System.Windows.Forms.Label();
		this.pictureLogo = new System.Windows.Forms.PictureBox();
		this.tabControl = new System.Windows.Forms.TabControl();
		this.tabDatos = new System.Windows.Forms.TabPage();
		this.lblExcel = new System.Windows.Forms.Label();
		this.lblExcelHelp = new System.Windows.Forms.Label();
		this.txtExcel = new System.Windows.Forms.TextBox();
		this.btnCargarExcel = new System.Windows.Forms.Button();
		this.tabMensaje = new System.Windows.Forms.TabPage();
		this.lblAsunto = new System.Windows.Forms.Label();
		this.txtAsunto = new System.Windows.Forms.TextBox();
		this.txtHTML = new System.Windows.Forms.TextBox();
		this.btnCargarPlantilla = new System.Windows.Forms.Button();
		this.tabConfig = new System.Windows.Forms.TabPage();
		this.lblConfigHelp = new System.Windows.Forms.Label();
		this.txtEmail = new System.Windows.Forms.TextBox();
		this.txtPassword = new System.Windows.Forms.TextBox();
		this.txtSMTP = new System.Windows.Forms.TextBox();
		this.txtPuerto = new System.Windows.Forms.TextBox();
		this.chkSSL = new System.Windows.Forms.CheckBox();
		this.btnTestSMTP = new System.Windows.Forms.Button();
		this.tabLogs = new System.Windows.Forms.TabPage();
		this.txtLogs = new System.Windows.Forms.TextBox();
		this.btnEnviar = new System.Windows.Forms.Button();
		this.progressBar = new System.Windows.Forms.ProgressBar();
		this.txtConCopia = new System.Windows.Forms.TextBox();
		this.label2 = new System.Windows.Forms.Label();
		this.headerPanel.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureLogo).BeginInit();
		this.tabControl.SuspendLayout();
		this.tabDatos.SuspendLayout();
		this.tabMensaje.SuspendLayout();
		this.tabConfig.SuspendLayout();
		this.tabLogs.SuspendLayout();
		base.SuspendLayout();
		this.headerPanel.BackColor = System.Drawing.Color.White;
		this.headerPanel.Controls.Add(this.label1);
		this.headerPanel.Controls.Add(this.pictureLogo);
		this.headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
		this.headerPanel.Location = new System.Drawing.Point(0, 0);
		this.headerPanel.Name = "headerPanel";
		this.headerPanel.Size = new System.Drawing.Size(900, 120);
		this.headerPanel.TabIndex = 3;
		this.label1.Font = new System.Drawing.Font("Segoe UI", 24f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.label1.Location = new System.Drawing.Point(34, 37);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(396, 46);
		this.label1.TabIndex = 1;
		this.label1.Text = "Email Sender";
		this.pictureLogo.Image = (System.Drawing.Image)resources.GetObject("pictureLogo.Image");
		this.pictureLogo.Location = new System.Drawing.Point(674, 12);
		this.pictureLogo.Name = "pictureLogo";
		this.pictureLogo.Size = new System.Drawing.Size(214, 97);
		this.pictureLogo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
		this.pictureLogo.TabIndex = 0;
		this.pictureLogo.TabStop = false;
		this.tabControl.Controls.Add(this.tabDatos);
		this.tabControl.Controls.Add(this.tabMensaje);
		this.tabControl.Controls.Add(this.tabConfig);
		this.tabControl.Controls.Add(this.tabLogs);
		this.tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
		this.tabControl.Location = new System.Drawing.Point(0, 120);
		this.tabControl.Name = "tabControl";
		this.tabControl.SelectedIndex = 0;
		this.tabControl.Size = new System.Drawing.Size(900, 502);
		this.tabControl.TabIndex = 0;
		this.tabDatos.BackColor = System.Drawing.Color.White;
		this.tabDatos.Controls.Add(this.label2);
		this.tabDatos.Controls.Add(this.txtConCopia);
		this.tabDatos.Controls.Add(this.lblExcel);
		this.tabDatos.Controls.Add(this.lblExcelHelp);
		this.tabDatos.Controls.Add(this.txtExcel);
		this.tabDatos.Controls.Add(this.btnCargarExcel);
		this.tabDatos.Location = new System.Drawing.Point(4, 29);
		this.tabDatos.Name = "tabDatos";
		this.tabDatos.Size = new System.Drawing.Size(892, 469);
		this.tabDatos.TabIndex = 0;
		this.tabDatos.Text = "Destinatarios";
		this.lblExcel.Location = new System.Drawing.Point(30, 30);
		this.lblExcel.Name = "lblExcel";
		this.lblExcel.Size = new System.Drawing.Size(100, 23);
		this.lblExcel.TabIndex = 0;
		this.lblExcel.Text = "Archivo Excel";
		this.lblExcelHelp.Location = new System.Drawing.Point(30, 55);
		this.lblExcelHelp.Name = "lblExcelHelp";
		this.lblExcelHelp.Size = new System.Drawing.Size(550, 23);
		this.lblExcelHelp.TabIndex = 1;
		this.lblExcelHelp.Text = "Selecciona un Excel con columnas: email | nombre";
		this.txtExcel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.txtExcel.Location = new System.Drawing.Point(30, 85);
		this.txtExcel.Name = "txtExcel";
		this.txtExcel.Size = new System.Drawing.Size(550, 27);
		this.txtExcel.TabIndex = 2;
		this.btnCargarExcel.BackColor = System.Drawing.Color.FromArgb(80, 80, 80);
		this.btnCargarExcel.FlatAppearance.BorderSize = 0;
		this.btnCargarExcel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.btnCargarExcel.ForeColor = System.Drawing.Color.White;
		this.btnCargarExcel.Location = new System.Drawing.Point(600, 78);
		this.btnCargarExcel.Name = "btnCargarExcel";
		this.btnCargarExcel.Size = new System.Drawing.Size(130, 43);
		this.btnCargarExcel.TabIndex = 3;
		this.btnCargarExcel.Text = "Seleccionar";
		this.btnCargarExcel.UseVisualStyleBackColor = false;
		this.btnCargarExcel.Click += new System.EventHandler(this.btnCargarExcel_Click);
		this.tabMensaje.BackColor = System.Drawing.Color.White;
		this.tabMensaje.Controls.Add(this.lblAsunto);
		this.tabMensaje.Controls.Add(this.txtAsunto);
		this.tabMensaje.Controls.Add(this.txtHTML);
		this.tabMensaje.Controls.Add(this.btnCargarPlantilla);
		this.tabMensaje.Location = new System.Drawing.Point(4, 29);
		this.tabMensaje.Name = "tabMensaje";
		this.tabMensaje.Size = new System.Drawing.Size(892, 469);
		this.tabMensaje.TabIndex = 1;
		this.tabMensaje.Text = "Mensaje";
		this.lblAsunto.Location = new System.Drawing.Point(30, 30);
		this.lblAsunto.Name = "lblAsunto";
		this.lblAsunto.Size = new System.Drawing.Size(500, 23);
		this.lblAsunto.TabIndex = 0;
		this.lblAsunto.Text = "Asunto del correo";
		this.txtAsunto.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.txtAsunto.Location = new System.Drawing.Point(30, 65);
		this.txtAsunto.Name = "txtAsunto";
		this.txtAsunto.Size = new System.Drawing.Size(500, 27);
		this.txtAsunto.TabIndex = 1;
		this.txtHTML.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.txtHTML.Enabled = false;
		this.txtHTML.Location = new System.Drawing.Point(30, 110);
		this.txtHTML.Multiline = true;
		this.txtHTML.Name = "txtHTML";
		this.txtHTML.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
		this.txtHTML.Size = new System.Drawing.Size(700, 300);
		this.txtHTML.TabIndex = 2;
		this.btnCargarPlantilla.BackColor = System.Drawing.Color.FromArgb(80, 80, 80);
		this.btnCargarPlantilla.FlatAppearance.BorderSize = 0;
		this.btnCargarPlantilla.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.btnCargarPlantilla.ForeColor = System.Drawing.Color.White;
		this.btnCargarPlantilla.Location = new System.Drawing.Point(750, 110);
		this.btnCargarPlantilla.Name = "btnCargarPlantilla";
		this.btnCargarPlantilla.Size = new System.Drawing.Size(120, 40);
		this.btnCargarPlantilla.TabIndex = 3;
		this.btnCargarPlantilla.Text = "Cargar plantilla";
		this.btnCargarPlantilla.UseVisualStyleBackColor = false;
		this.btnCargarPlantilla.Click += new System.EventHandler(this.btnCargarPlantilla_Click);
		this.tabConfig.BackColor = System.Drawing.Color.White;
		this.tabConfig.Controls.Add(this.lblConfigHelp);
		this.tabConfig.Controls.Add(this.txtEmail);
		this.tabConfig.Controls.Add(this.txtPassword);
		this.tabConfig.Controls.Add(this.txtSMTP);
		this.tabConfig.Controls.Add(this.txtPuerto);
		this.tabConfig.Controls.Add(this.chkSSL);
		this.tabConfig.Controls.Add(this.btnTestSMTP);
		this.tabConfig.Location = new System.Drawing.Point(4, 29);
		this.tabConfig.Name = "tabConfig";
		this.tabConfig.Size = new System.Drawing.Size(892, 469);
		this.tabConfig.TabIndex = 2;
		this.tabConfig.Text = "Configuración";
		this.lblConfigHelp.Location = new System.Drawing.Point(30, 30);
		this.lblConfigHelp.Name = "lblConfigHelp";
		this.lblConfigHelp.Size = new System.Drawing.Size(300, 23);
		this.lblConfigHelp.TabIndex = 0;
		this.lblConfigHelp.Text = "Configuración SMTP";
		this.txtEmail.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.txtEmail.Location = new System.Drawing.Point(30, 70);
		this.txtEmail.Name = "txtEmail";
		this.txtEmail.Size = new System.Drawing.Size(300, 27);
		this.txtEmail.TabIndex = 1;
		this.txtPassword.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.txtPassword.Location = new System.Drawing.Point(30, 110);
		this.txtPassword.Name = "txtPassword";
		this.txtPassword.Size = new System.Drawing.Size(300, 27);
		this.txtPassword.TabIndex = 2;
		this.txtPassword.UseSystemPasswordChar = true;
		this.txtSMTP.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.txtSMTP.Location = new System.Drawing.Point(30, 150);
		this.txtSMTP.Name = "txtSMTP";
		this.txtSMTP.Size = new System.Drawing.Size(300, 27);
		this.txtSMTP.TabIndex = 3;
		this.txtPuerto.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.txtPuerto.Location = new System.Drawing.Point(30, 190);
		this.txtPuerto.Name = "txtPuerto";
		this.txtPuerto.Size = new System.Drawing.Size(100, 27);
		this.txtPuerto.TabIndex = 4;
		this.chkSSL.Checked = true;
		this.chkSSL.CheckState = System.Windows.Forms.CheckState.Checked;
		this.chkSSL.Location = new System.Drawing.Point(30, 230);
		this.chkSSL.Name = "chkSSL";
		this.chkSSL.Size = new System.Drawing.Size(104, 24);
		this.chkSSL.TabIndex = 5;
		this.chkSSL.Text = "Usar SSL";
		this.btnTestSMTP.BackColor = System.Drawing.Color.FromArgb(200, 200, 200);
		this.btnTestSMTP.FlatAppearance.BorderSize = 0;
		this.btnTestSMTP.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.btnTestSMTP.Location = new System.Drawing.Point(350, 70);
		this.btnTestSMTP.Name = "btnTestSMTP";
		this.btnTestSMTP.Size = new System.Drawing.Size(160, 35);
		this.btnTestSMTP.TabIndex = 6;
		this.btnTestSMTP.Text = "Probar conexión";
		this.btnTestSMTP.UseVisualStyleBackColor = false;
		this.btnTestSMTP.Click += new System.EventHandler(this.btnTestSMTP_Click);
		this.tabLogs.BackColor = System.Drawing.Color.WhiteSmoke;
		this.tabLogs.Controls.Add(this.txtLogs);
		this.tabLogs.Location = new System.Drawing.Point(4, 29);
		this.tabLogs.Name = "tabLogs";
		this.tabLogs.Size = new System.Drawing.Size(892, 469);
		this.tabLogs.TabIndex = 3;
		this.tabLogs.Text = "Logs";
		this.txtLogs.BackColor = System.Drawing.Color.FromArgb(20, 20, 20);
		this.txtLogs.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.txtLogs.Dock = System.Windows.Forms.DockStyle.Fill;
		this.txtLogs.Font = new System.Drawing.Font("Consolas", 10f);
		this.txtLogs.ForeColor = System.Drawing.Color.FromArgb(0, 255, 0);
		this.txtLogs.Location = new System.Drawing.Point(0, 0);
		this.txtLogs.Multiline = true;
		this.txtLogs.Name = "txtLogs";
		this.txtLogs.ReadOnly = true;
		this.txtLogs.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
		this.txtLogs.Size = new System.Drawing.Size(892, 469);
		this.txtLogs.TabIndex = 0;
		this.btnEnviar.BackColor = System.Drawing.Color.FromArgb(45, 45, 48);
		this.btnEnviar.Dock = System.Windows.Forms.DockStyle.Bottom;
		this.btnEnviar.FlatAppearance.BorderSize = 0;
		this.btnEnviar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.btnEnviar.Font = new System.Drawing.Font("Segoe UI", 12f, System.Drawing.FontStyle.Bold);
		this.btnEnviar.ForeColor = System.Drawing.Color.White;
		this.btnEnviar.Location = new System.Drawing.Point(0, 640);
		this.btnEnviar.Name = "btnEnviar";
		this.btnEnviar.Size = new System.Drawing.Size(900, 60);
		this.btnEnviar.TabIndex = 2;
		this.btnEnviar.Text = "ENVIAR CORREOS";
		this.btnEnviar.UseVisualStyleBackColor = false;
		this.btnEnviar.Click += new System.EventHandler(this.btnEnviar_Click);
		this.progressBar.BackColor = System.Drawing.Color.FromArgb(230, 230, 230);
		this.progressBar.Dock = System.Windows.Forms.DockStyle.Bottom;
		this.progressBar.ForeColor = System.Drawing.Color.FromArgb(0, 120, 215);
		this.progressBar.Location = new System.Drawing.Point(0, 622);
		this.progressBar.Name = "progressBar";
		this.progressBar.Size = new System.Drawing.Size(900, 18);
		this.progressBar.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
		this.progressBar.TabIndex = 1;
		this.txtConCopia.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.txtConCopia.Location = new System.Drawing.Point(73, 127);
		this.txtConCopia.Name = "txtConCopia";
		this.txtConCopia.Size = new System.Drawing.Size(507, 27);
		this.txtConCopia.TabIndex = 4;
		this.label2.Location = new System.Drawing.Point(30, 131);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(37, 23);
		this.label2.TabIndex = 5;
		this.label2.Text = "C.C.";
		base.ClientSize = new System.Drawing.Size(900, 700);
		base.Controls.Add(this.tabControl);
		base.Controls.Add(this.progressBar);
		base.Controls.Add(this.btnEnviar);
		base.Controls.Add(this.headerPanel);
		base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.MaximizeBox = false;
		base.Name = "Form1";
		this.Text = "APR Studio - Email Sender";
		this.headerPanel.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.pictureLogo).EndInit();
		this.tabControl.ResumeLayout(false);
		this.tabDatos.ResumeLayout(false);
		this.tabDatos.PerformLayout();
		this.tabMensaje.ResumeLayout(false);
		this.tabMensaje.PerformLayout();
		this.tabConfig.ResumeLayout(false);
		this.tabConfig.PerformLayout();
		this.tabLogs.ResumeLayout(false);
		this.tabLogs.PerformLayout();
		base.ResumeLayout(false);
	}
}

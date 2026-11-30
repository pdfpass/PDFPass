using System.Windows.Forms;
using PDFPass.Controls;

namespace PDFPass.Main
{
	partial class FrmMain
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
	        components = new System.ComponentModel.Container();
	        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FrmMain));
	        groupBox1 = new System.Windows.Forms.GroupBox();
	        label4 = new System.Windows.Forms.Label();
	        btnInputBrowse = new RoundedButton();
	        txtInputFile = new GreyOutlineTextBox();
	        groupBox2 = new System.Windows.Forms.GroupBox();
	        label2 = new System.Windows.Forms.Label();
	        btnOutputBrowse = new RoundedButton();
	        txtOutputFile = new GreyOutlineTextBox();
	        groupBox3 = new System.Windows.Forms.GroupBox();
	        btnChangePassword = new RoundedButton();
	        lblOwnerPasswordSet = new System.Windows.Forms.Label();
	        lblCopied = new System.Windows.Forms.Label();
	        labelPassword = new System.Windows.Forms.Label();
	        btnPasswordGenerate = new RoundedButton();
	        txtPassword = new GreyOutlineTextBox();
	        lblPasswordLength = new System.Windows.Forms.Label();
	        btnPaste = new RoundedButton();
	        btnCopy = new RoundedButton();
	        btnDecrypt = new RoundedButton();
	        btnEncrypt = new RoundedButton();
	        btnClose = new RoundedButton();
	        dlgOpen = new System.Windows.Forms.OpenFileDialog();
	        dlgSave = new System.Windows.Forms.SaveFileDialog();
	        btnSettings = new RoundedButton();
	        lblVersion = new System.Windows.Forms.Label();
	        gbWatermark = new System.Windows.Forms.GroupBox();
	        cmbWatermark = new System.Windows.Forms.ComboBox();
	        cbWatermark = new System.Windows.Forms.CheckBox();
	        nudWatermarkOpacity = new System.Windows.Forms.NumericUpDown();
	        lblWatermarkPercent = new System.Windows.Forms.Label();
	        label1 = new System.Windows.Forms.Label();
	        btnPasteTooltip = new System.Windows.Forms.ToolTip(components);
	        watermarkOpacityTooltip = new System.Windows.Forms.ToolTip(components);
	        pbLanguage = new System.Windows.Forms.PictureBox();
	        languageToolTip = new System.Windows.Forms.ToolTip(components);
	        statusStrip = new System.Windows.Forms.StatusStrip();
	        statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
	        groupBox1.SuspendLayout();
	        groupBox2.SuspendLayout();
	        groupBox3.SuspendLayout();
	        gbWatermark.SuspendLayout();
	        ((System.ComponentModel.ISupportInitialize)nudWatermarkOpacity).BeginInit();
	        ((System.ComponentModel.ISupportInitialize)pbLanguage).BeginInit();
	        statusStrip.SuspendLayout();
	        SuspendLayout();
	        // 
	        // groupBox1
	        // 
	        groupBox1.Controls.Add(label4);
	        groupBox1.Controls.Add(btnInputBrowse);
	        groupBox1.Controls.Add(txtInputFile);
	        groupBox1.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        groupBox1.Location = new System.Drawing.Point(10, 19);
	        groupBox1.Margin = new System.Windows.Forms.Padding(2);
	        groupBox1.Name = "groupBox1";
	        groupBox1.Padding = new System.Windows.Forms.Padding(2);
	        groupBox1.Size = new System.Drawing.Size(542, 102);
	        groupBox1.TabIndex = 8;
	        groupBox1.TabStop = false;
	        groupBox1.Text = "Vstupný súbor";
	        // 
	        // label4
	        // 
	        label4.AutoSize = true;
	        label4.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        label4.Location = new System.Drawing.Point(23, 26);
	        label4.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        label4.Name = "label4";
	        label4.Size = new System.Drawing.Size(219, 21);
	        label4.TabIndex = 11;
	        label4.Text = "Vybrať súbor pre zašifrovanie:";
	        label4.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
	        // 
	        // btnInputBrowse
	        // 
	        btnInputBrowse.Image = ((System.Drawing.Image)resources.GetObject("btnInputBrowse.Image"));
	        btnInputBrowse.Location = new System.Drawing.Point(485, 47);
	        btnInputBrowse.Margin = new System.Windows.Forms.Padding(2);
	        btnInputBrowse.Name = "btnInputBrowse";
	        btnInputBrowse.Size = new System.Drawing.Size(38, 38);
	        btnInputBrowse.TabIndex = 10;
	        btnInputBrowse.UseVisualStyleBackColor = true;
	        btnInputBrowse.Click += btnInputBrowse_Click;
	        // 
	        // txtInputFile
	        // 
	        txtInputFile.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        txtInputFile.Location = new System.Drawing.Point(24, 52);
	        txtInputFile.Margin = new System.Windows.Forms.Padding(2);
	        txtInputFile.Name = "txtInputFile";
	        txtInputFile.Size = new System.Drawing.Size(448, 27);
	        txtInputFile.TabIndex = 8;
	        // 
	        // groupBox2
	        // 
	        groupBox2.Controls.Add(label2);
	        groupBox2.Controls.Add(btnOutputBrowse);
	        groupBox2.Controls.Add(txtOutputFile);
	        groupBox2.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        groupBox2.Location = new System.Drawing.Point(10, 127);
	        groupBox2.Margin = new System.Windows.Forms.Padding(2);
	        groupBox2.Name = "groupBox2";
	        groupBox2.Padding = new System.Windows.Forms.Padding(2);
	        groupBox2.Size = new System.Drawing.Size(542, 109);
	        groupBox2.TabIndex = 12;
	        groupBox2.TabStop = false;
	        groupBox2.Text = "Výstupný súbor";
	        // 
	        // label2
	        // 
	        label2.AutoSize = true;
	        label2.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        label2.Location = new System.Drawing.Point(23, 28);
	        label2.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        label2.Name = "label2";
	        label2.Size = new System.Drawing.Size(255, 21);
	        label2.TabIndex = 11;
	        label2.Text = "Vybrať cestu pre zašifrovaný súbor:";
	        label2.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
	        // 
	        // btnOutputBrowse
	        // 
	        btnOutputBrowse.Image = ((System.Drawing.Image)resources.GetObject("btnOutputBrowse.Image"));
	        btnOutputBrowse.Location = new System.Drawing.Point(485, 48);
	        btnOutputBrowse.Margin = new System.Windows.Forms.Padding(2);
	        btnOutputBrowse.Name = "btnOutputBrowse";
	        btnOutputBrowse.Size = new System.Drawing.Size(38, 38);
	        btnOutputBrowse.TabIndex = 10;
	        btnOutputBrowse.UseVisualStyleBackColor = true;
	        btnOutputBrowse.Click += btnOutputBrowse_Click;
	        // 
	        // txtOutputFile
	        // 
	        txtOutputFile.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        txtOutputFile.Location = new System.Drawing.Point(24, 54);
	        txtOutputFile.Margin = new System.Windows.Forms.Padding(2);
	        txtOutputFile.Name = "txtOutputFile";
	        txtOutputFile.Size = new System.Drawing.Size(448, 27);
	        txtOutputFile.TabIndex = 8;
	        // 
	        // groupBox3
	        // 
	        groupBox3.Controls.Add(btnChangePassword);
	        groupBox3.Controls.Add(lblOwnerPasswordSet);
	        groupBox3.Controls.Add(lblCopied);
	        groupBox3.Controls.Add(labelPassword);
	        groupBox3.Controls.Add(btnPasswordGenerate);
	        groupBox3.Controls.Add(txtPassword);
	        groupBox3.Controls.Add(lblPasswordLength);
	        groupBox3.Controls.Add(btnPaste);
	        groupBox3.Controls.Add(btnCopy);
	        groupBox3.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        groupBox3.Location = new System.Drawing.Point(12, 247);
	        groupBox3.Margin = new System.Windows.Forms.Padding(2);
	        groupBox3.Name = "groupBox3";
	        groupBox3.Padding = new System.Windows.Forms.Padding(2);
	        groupBox3.Size = new System.Drawing.Size(541, 147);
	        groupBox3.TabIndex = 13;
	        groupBox3.TabStop = false;
	        groupBox3.Text = "Heslá";
	        // 
	        // btnChangePassword
	        // 
	        btnChangePassword.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnChangePassword.Image = ((System.Drawing.Image)resources.GetObject("btnChangePassword.Image"));
	        btnChangePassword.Location = new System.Drawing.Point(21, 102);
	        btnChangePassword.Margin = new System.Windows.Forms.Padding(2);
	        btnChangePassword.Name = "btnChangePassword";
	        btnChangePassword.Size = new System.Drawing.Size(87, 32);
	        btnChangePassword.TabIndex = 17;
	        btnChangePassword.Text = "Zmeniť";
	        btnChangePassword.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
	        btnChangePassword.UseVisualStyleBackColor = true;
	        btnChangePassword.Click += btnChangePassword_Click;
	        // 
	        // lblOwnerPasswordSet
	        // 
	        lblOwnerPasswordSet.AutoSize = true;
	        lblOwnerPasswordSet.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        lblOwnerPasswordSet.ForeColor = System.Drawing.Color.FromArgb(((int)((byte)0)), ((int)((byte)192)), ((int)((byte)192)));
	        lblOwnerPasswordSet.Location = new System.Drawing.Point(112, 112);
	        lblOwnerPasswordSet.Name = "lblOwnerPasswordSet";
	        lblOwnerPasswordSet.Size = new System.Drawing.Size(153, 15);
	        lblOwnerPasswordSet.TabIndex = 16;
	        lblOwnerPasswordSet.Text = "Heslo vlastníka nastavené.";
	        lblOwnerPasswordSet.Visible = false;
	        // 
	        // lblCopied
	        // 
	        lblCopied.AutoSize = true;
	        lblCopied.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Bold);
	        lblCopied.ForeColor = System.Drawing.Color.Green;
	        lblCopied.Location = new System.Drawing.Point(24, 86);
	        lblCopied.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        lblCopied.Name = "lblCopied";
	        lblCopied.Size = new System.Drawing.Size(140, 13);
	        lblCopied.TabIndex = 13;
	        lblCopied.Text = "Skopírované do schránky.";
	        lblCopied.Visible = false;
	        // 
	        // labelPassword
	        // 
	        labelPassword.AutoSize = true;
	        labelPassword.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        labelPassword.Location = new System.Drawing.Point(21, 27);
	        labelPassword.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        labelPassword.Name = "labelPassword";
	        labelPassword.Size = new System.Drawing.Size(236, 21);
	        labelPassword.TabIndex = 11;
	        labelPassword.Text = "Heslo pre uzamknutie čítania 🔒";
	        // 
	        // btnPasswordGenerate
	        // 
	        btnPasswordGenerate.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnPasswordGenerate.Image = ((System.Drawing.Image)resources.GetObject("btnPasswordGenerate.Image"));
	        btnPasswordGenerate.Location = new System.Drawing.Point(344, 52);
	        btnPasswordGenerate.Margin = new System.Windows.Forms.Padding(2);
	        btnPasswordGenerate.Name = "btnPasswordGenerate";
	        btnPasswordGenerate.Size = new System.Drawing.Size(92, 32);
	        btnPasswordGenerate.TabIndex = 10;
	        btnPasswordGenerate.Text = "Generuj";
	        btnPasswordGenerate.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
	        btnPasswordGenerate.UseVisualStyleBackColor = true;
	        btnPasswordGenerate.Click += btnPasswordGenerate_Click;
	        // 
	        // txtPassword
	        // 
	        txtPassword.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        txtPassword.Location = new System.Drawing.Point(24, 52);
	        txtPassword.Margin = new System.Windows.Forms.Padding(2);
	        txtPassword.Name = "txtPassword";
	        txtPassword.PlaceholderText = "(zadať heslo)";
	        txtPassword.Size = new System.Drawing.Size(316, 29);
	        txtPassword.TabIndex = 8;
	        txtPassword.TextChanged += txtPassword_TextChanged;
	        txtPassword.KeyDown += txtPassword_KeyDown;
	        // 
	        // lblPasswordLength
	        // 
	        lblPasswordLength.AutoSize = true;
	        lblPasswordLength.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        lblPasswordLength.ForeColor = System.Drawing.Color.FromArgb(((int)((byte)255)), ((int)((byte)128)), ((int)((byte)0)));
	        lblPasswordLength.Location = new System.Drawing.Point(24, 86);
	        lblPasswordLength.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        lblPasswordLength.Name = "lblPasswordLength";
	        lblPasswordLength.Size = new System.Drawing.Size(350, 15);
	        lblPasswordLength.TabIndex = 14;
	        lblPasswordLength.Text = "Heslá dlhšie ako 32 znakov budú skratené podľa špecifikácie PDF.";
	        lblPasswordLength.Visible = false;
	        // 
	        // btnPaste
	        // 
	        btnPaste.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnPaste.Image = ((System.Drawing.Image)resources.GetObject("btnPaste.Image"));
	        btnPaste.Location = new System.Drawing.Point(440, 52);
	        btnPaste.Margin = new System.Windows.Forms.Padding(2);
	        btnPaste.Name = "btnPaste";
	        btnPaste.Size = new System.Drawing.Size(81, 32);
	        btnPaste.TabIndex = 18;
	        btnPaste.Text = "Prilepiť";
	        btnPaste.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
	        btnPaste.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
	        btnPaste.UseVisualStyleBackColor = true;
	        btnPaste.Click += btnPaste_Click;
	        btnPaste.MouseHover += btnPaste_MouseHover;
	        // 
	        // btnCopy
	        // 
	        btnCopy.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnCopy.Image = ((System.Drawing.Image)resources.GetObject("btnCopy.Image"));
	        btnCopy.Location = new System.Drawing.Point(440, 52);
	        btnCopy.Margin = new System.Windows.Forms.Padding(2);
	        btnCopy.Name = "btnCopy";
	        btnCopy.Size = new System.Drawing.Size(91, 32);
	        btnCopy.TabIndex = 12;
	        btnCopy.Text = "Kopírovať";
	        btnCopy.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
	        btnCopy.UseVisualStyleBackColor = true;
	        btnCopy.Click += btnCopy_Click;
	        // 
	        // btnDecrypt
	        // 
	        btnDecrypt.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnDecrypt.Image = ((System.Drawing.Image)resources.GetObject("btnDecrypt.Image"));
	        btnDecrypt.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
	        btnDecrypt.Location = new System.Drawing.Point(417, 473);
	        btnDecrypt.Margin = new System.Windows.Forms.Padding(2);
	        btnDecrypt.Name = "btnDecrypt";
	        btnDecrypt.Size = new System.Drawing.Size(130, 37);
	        btnDecrypt.TabIndex = 17;
	        btnDecrypt.Text = "Odomkni";
	        btnDecrypt.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
	        btnDecrypt.UseVisualStyleBackColor = true;
	        btnDecrypt.Click += BtnDecryptClick;
	        // 
	        // btnEncrypt
	        // 
	        btnEncrypt.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnEncrypt.Image = ((System.Drawing.Image)resources.GetObject("btnEncrypt.Image"));
	        btnEncrypt.Location = new System.Drawing.Point(417, 473);
	        btnEncrypt.Margin = new System.Windows.Forms.Padding(2);
	        btnEncrypt.Name = "btnEncrypt";
	        btnEncrypt.Size = new System.Drawing.Size(130, 37);
	        btnEncrypt.TabIndex = 14;
	        btnEncrypt.Text = "Uzamkni";
	        btnEncrypt.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
	        btnEncrypt.UseVisualStyleBackColor = true;
	        btnEncrypt.Click += BtnEncryptClick;
	        // 
	        // btnClose
	        // 
	        btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel;
	        btnClose.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnClose.Image = ((System.Drawing.Image)resources.GetObject("btnClose.Image"));
	        btnClose.Location = new System.Drawing.Point(283, 473);
	        btnClose.Margin = new System.Windows.Forms.Padding(2);
	        btnClose.Name = "btnClose";
	        btnClose.Size = new System.Drawing.Size(130, 37);
	        btnClose.TabIndex = 15;
	        btnClose.Text = "Zatvoriť";
	        btnClose.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
	        btnClose.UseVisualStyleBackColor = true;
	        btnClose.Click += btnClose_Click;
	        // 
	        // dlgOpen
	        // 
	        dlgOpen.Filter = "PDF súbory|*.pdf|Všetky súbory|*.*";
	        // 
	        // dlgSave
	        // 
	        dlgSave.Filter = "PDF súbory|*.pdf|Všetky súbory|*.*";
	        dlgSave.OverwritePrompt = false;
	        // 
	        // btnSettings
	        // 
	        btnSettings.AutoEllipsis = true;
	        btnSettings.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnSettings.Image = ((System.Drawing.Image)resources.GetObject("btnSettings.Image"));
	        btnSettings.Location = new System.Drawing.Point(12, 473);
	        btnSettings.Margin = new System.Windows.Forms.Padding(2);
	        btnSettings.Name = "btnSettings";
	        btnSettings.Size = new System.Drawing.Size(124, 37);
	        btnSettings.TabIndex = 16;
	        btnSettings.Text = "Nastavenia";
	        btnSettings.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
	        btnSettings.UseVisualStyleBackColor = true;
	        btnSettings.Click += btnSettings_Click;
	        // 
	        // lblVersion
	        // 
	        lblVersion.AutoSize = true;
	        lblVersion.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        lblVersion.Location = new System.Drawing.Point(460, 4);
	        lblVersion.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        lblVersion.Name = "lblVersion";
	        lblVersion.Size = new System.Drawing.Size(51, 15);
	        lblVersion.TabIndex = 18;
	        lblVersion.Text = "Verzia: []";
	        lblVersion.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
	        // 
	        // gbWatermark
	        // 
	        gbWatermark.Controls.Add(cmbWatermark);
	        gbWatermark.Controls.Add(cbWatermark);
	        gbWatermark.Controls.Add(nudWatermarkOpacity);
	        gbWatermark.Controls.Add(lblWatermarkPercent);
	        gbWatermark.Controls.Add(label1);
	        gbWatermark.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        gbWatermark.Location = new System.Drawing.Point(10, 411);
	        gbWatermark.Name = "gbWatermark";
	        gbWatermark.Size = new System.Drawing.Size(542, 54);
	        gbWatermark.TabIndex = 19;
	        gbWatermark.TabStop = false;
	        gbWatermark.Text = "Vodotlač";
	        // 
	        // cmbWatermark
	        // 
	        cmbWatermark.Enabled = false;
	        cmbWatermark.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
	        cmbWatermark.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        cmbWatermark.FormattingEnabled = true;
	        cmbWatermark.Items.AddRange(new object[] { "Vzor", "Kópia", "Dôverné", "Návrh" });
	        cmbWatermark.Location = new System.Drawing.Point(332, 17);
	        cmbWatermark.Name = "cmbWatermark";
	        cmbWatermark.Size = new System.Drawing.Size(198, 29);
	        cmbWatermark.TabIndex = 2;
	        // 
	        // cbWatermark
	        // 
	        cbWatermark.AutoSize = true;
	        cbWatermark.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        cbWatermark.Location = new System.Drawing.Point(24, 21);
	        cbWatermark.Name = "cbWatermark";
	        cbWatermark.Size = new System.Drawing.Size(162, 25);
	        cbWatermark.TabIndex = 0;
	        cbWatermark.Text = "Použiť vodotlač 💧";
	        cbWatermark.UseVisualStyleBackColor = true;
	        cbWatermark.CheckedChanged += cbWatermark_CheckedChanged;
	        // 
	        // nudWatermarkOpacity
	        //
	        nudWatermarkOpacity.Enabled = false;
	        nudWatermarkOpacity.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        nudWatermarkOpacity.Location = new System.Drawing.Point(202, 17);
	        nudWatermarkOpacity.Name = "nudWatermarkOpacity";
	        nudWatermarkOpacity.Size = new System.Drawing.Size(54, 29);
	        nudWatermarkOpacity.TabIndex = 1;
	        nudWatermarkOpacity.Value = 20;
	        //
	        // lblWatermarkPercent
	        //
	        lblWatermarkPercent.AutoSize = true;
	        lblWatermarkPercent.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        lblWatermarkPercent.Location = new System.Drawing.Point(258, 21);
	        lblWatermarkPercent.Name = "lblWatermarkPercent";
	        lblWatermarkPercent.Text = "%";
	        //
	        // label1
	        // 
	        label1.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        label1.Location = new System.Drawing.Point(279, 21);
	        label1.Name = "label1";
	        label1.Size = new System.Drawing.Size(53, 21);
	        label1.TabIndex = 3;
	        label1.Text = "Text:";
	        label1.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
	        // 
	        // pbLanguage
	        // 
	        pbLanguage.Image = ((System.Drawing.Image)resources.GetObject("pbLanguage.Image"));
	        pbLanguage.InitialImage = ((System.Drawing.Image)resources.GetObject("pbLanguage.InitialImage"));
	        pbLanguage.Location = new System.Drawing.Point(322, 4);
	        pbLanguage.Name = "pbLanguage";
	        pbLanguage.Size = new System.Drawing.Size(136, 18);
	        pbLanguage.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
	        pbLanguage.TabIndex = 20;
	        pbLanguage.TabStop = false;
	        pbLanguage.Click += pictureBox1_Click;
	        pbLanguage.MouseHover += pictureBox1_MouseHover;
	        // 
	        // statusStrip
	        // 
	        statusStrip.AutoSize = false;
	        statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { statusLabel });
	        statusStrip.Location = new System.Drawing.Point(0, 521);
	        statusStrip.Name = "statusStrip";
	        statusStrip.Size = new System.Drawing.Size(561, 29);
	        statusStrip.SizingGrip = false;
	        statusStrip.TabIndex = 21;
	        // 
	        // statusLabel
	        // 
	        statusLabel.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        statusLabel.Name = "statusLabel";
	        statusLabel.Size = new System.Drawing.Size(546, 24);
	        statusLabel.Spring = true;
	        statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
	        // 
	        // FrmMain
	        // 
	        AcceptButton = btnEncrypt;
	        AllowDrop = true;
	        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
	        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
	        BackColor = System.Drawing.SystemColors.Control;
	        CancelButton = btnClose;
	        ClientSize = new System.Drawing.Size(561, 550);
	        Controls.Add(statusStrip);
	        Controls.Add(pbLanguage);
	        Controls.Add(gbWatermark);
	        Controls.Add(lblVersion);
	        Controls.Add(btnSettings);
	        Controls.Add(btnClose);
	        Controls.Add(btnEncrypt);
	        Controls.Add(btnDecrypt);
	        Controls.Add(groupBox3);
	        Controls.Add(groupBox2);
	        Controls.Add(groupBox1);
	        Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        ForeColor = System.Drawing.SystemColors.ControlText;
	        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
	        Icon = ((System.Drawing.Icon)resources.GetObject("$this.Icon"));
	        Margin = new System.Windows.Forms.Padding(2);
	        MaximizeBox = false;
	        MinimizeBox = false;
	        Text = "PDFPass -  Nástroj  s otvoreným kódom pre správu PDF hesiel";
	        Load += frmMain_Load;
	        DragDrop += FrmMain_DragDrop;
	        DragEnter += FrmMain_DragEnter;
	        groupBox1.ResumeLayout(false);
	        groupBox1.PerformLayout();
	        groupBox2.ResumeLayout(false);
	        groupBox2.PerformLayout();
	        groupBox3.ResumeLayout(false);
	        groupBox3.PerformLayout();
	        gbWatermark.ResumeLayout(false);
	        gbWatermark.PerformLayout();
	        ((System.ComponentModel.ISupportInitialize)nudWatermarkOpacity).EndInit();
	        ((System.ComponentModel.ISupportInitialize)pbLanguage).EndInit();
	        statusStrip.ResumeLayout(false);
	        statusStrip.PerformLayout();
	        ResumeLayout(false);
	        PerformLayout();
        }

        private System.Windows.Forms.ToolTip languageToolTip;

        private System.Windows.Forms.PictureBox pbLanguage;

        private System.Windows.Forms.StatusStrip statusStrip;

        private System.Windows.Forms.ToolStripStatusLabel statusLabel;

        #endregion
        private System.Windows.Forms.GroupBox groupBox1;
		private System.Windows.Forms.Label label4;
		private System.Windows.Forms.Button btnInputBrowse;
		private System.Windows.Forms.GroupBox groupBox2;
		private System.Windows.Forms.Label label2;
		private System.Windows.Forms.Button btnOutputBrowse;
		private System.Windows.Forms.GroupBox groupBox3;
		private System.Windows.Forms.Label labelPassword;
		private System.Windows.Forms.Button btnPasswordGenerate;
		private System.Windows.Forms.Button btnClose;
		private System.Windows.Forms.OpenFileDialog dlgOpen;
		private System.Windows.Forms.SaveFileDialog dlgSave;
		private System.Windows.Forms.Button btnCopy;
		private System.Windows.Forms.Label lblCopied;
		private System.Windows.Forms.Button btnSettings;
        private System.Windows.Forms.Label lblPasswordLength;
        public System.Windows.Forms.TextBox txtInputFile;
        public System.Windows.Forms.TextBox txtOutputFile;
        public System.Windows.Forms.TextBox txtPassword;
        private System.Windows.Forms.Button btnEncrypt;
        public System.Windows.Forms.Label lblOwnerPasswordSet;
        private System.Windows.Forms.Button btnDecrypt;
        private System.Windows.Forms.Label lblVersion;
        private System.Windows.Forms.Button btnChangePassword;
        private System.Windows.Forms.GroupBox gbWatermark;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.ComboBox cmbWatermark;
        private System.Windows.Forms.CheckBox cbWatermark;
        private System.Windows.Forms.NumericUpDown nudWatermarkOpacity;
        private System.Windows.Forms.Label lblWatermarkPercent;
        private System.Windows.Forms.Button btnPaste;
        private ToolTip btnPasteTooltip;
        private ToolTip watermarkOpacityTooltip;
    }
}

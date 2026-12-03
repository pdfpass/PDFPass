using PDFPass.Controls;

namespace PDFPass.Preferences
{
	partial class FrmSettings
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
	        label1 = new System.Windows.Forms.Label();
	        dlgOpen = new System.Windows.Forms.OpenFileDialog();
	        btnOK = new RoundedButton();
	        btnCancel = new RoundedButton();
	        groupBox1 = new System.Windows.Forms.GroupBox();
	        label6 = new System.Windows.Forms.Label();
	        txtArguments = new GreyOutlineTextBox();
	        chkOpen = new System.Windows.Forms.CheckBox();
	        chkShowFolder = new System.Windows.Forms.CheckBox();
	        chkCloseAfterCompletion = new System.Windows.Forms.CheckBox();
	        chkConfirmationDialog = new System.Windows.Forms.CheckBox();
	        btnRunBrowse = new RoundedButton();
	        txtRun = new GreyOutlineTextBox();
	        chkRun = new System.Windows.Forms.CheckBox();
	        label5 = new System.Windows.Forms.Label();
	        groupBox2 = new System.Windows.Forms.GroupBox();
	        grpPermissions = new System.Windows.Forms.GroupBox();
	        chkAlwaysDefaultOwnerPassword = new System.Windows.Forms.CheckBox();
	        txtOwnerPassword = new PasswordTextBox();
	        label4 = new System.Windows.Forms.LinkLabel();
	        chkDegradedPrinting = new System.Windows.Forms.CheckBox();
	        chkAssembly = new System.Windows.Forms.CheckBox();
	        chkScreenreaders = new System.Windows.Forms.CheckBox();
	        chkForms = new System.Windows.Forms.CheckBox();
	        chkNotations = new System.Windows.Forms.CheckBox();
	        chkModifying = new System.Windows.Forms.CheckBox();
	        chkCopying = new System.Windows.Forms.CheckBox();
	        chkPrinting = new System.Windows.Forms.CheckBox();
	        chkEncryptMetadata = new System.Windows.Forms.CheckBox();
	        cboEncryptionType = new System.Windows.Forms.ComboBox();
	        chkPasswordConfirmation = new System.Windows.Forms.CheckBox();
	        lblOwnerPassword = new System.Windows.Forms.Label();
	        label3 = new System.Windows.Forms.Label();
	        linkDonate = new System.Windows.Forms.LinkLabel();
	        groupBox1.SuspendLayout();
	        groupBox2.SuspendLayout();
	        grpPermissions.SuspendLayout();
	        SuspendLayout();
	        // 
	        // label1
	        // 
	        label1.Anchor = System.Windows.Forms.AnchorStyles.None;
	        label1.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        label1.Location = new System.Drawing.Point(56, 514);
	        label1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        label1.Name = "label1";
	        label1.Size = new System.Drawing.Size(373, 15);
	        label1.TabIndex = 1;
	        label1.Text = "Copyright 2026. Licencované podľa AGPL.";
	        label1.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
	        // 
	        // dlgOpen
	        // 
	        dlgOpen.Filter = ("Spustiteľné súbory (*.exe, *.bat, *.com)|*.exe;*.bat;*.com|Všetky súbory (*.*)|*." + "*");
	        // 
	        // btnOK
	        // 
	        btnOK.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnOK.Location = new System.Drawing.Point(484, 21);
	        btnOK.Margin = new System.Windows.Forms.Padding(2);
	        btnOK.Name = "btnOK";
	        btnOK.Size = new System.Drawing.Size(85, 32);
	        btnOK.TabIndex = 8;
	        btnOK.Text = "Potvrdiť";
	        btnOK.UseVisualStyleBackColor = true;
	        btnOK.Click += btnOK_Click;
	        // 
	        // btnCancel
	        // 
	        btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
	        btnCancel.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnCancel.Location = new System.Drawing.Point(484, 65);
	        btnCancel.Margin = new System.Windows.Forms.Padding(2);
	        btnCancel.Name = "btnCancel";
	        btnCancel.Size = new System.Drawing.Size(85, 32);
	        btnCancel.TabIndex = 9;
	        btnCancel.Text = "Stornovať";
	        btnCancel.UseVisualStyleBackColor = true;
	        btnCancel.Click += btnCancel_Click;
	        // 
	        // groupBox1
	        // 
	        groupBox1.Controls.Add(label6);
	        groupBox1.Controls.Add(txtArguments);
	        groupBox1.Controls.Add(chkOpen);
	        groupBox1.Controls.Add(chkShowFolder);
	        groupBox1.Controls.Add(chkCloseAfterCompletion);
	        groupBox1.Controls.Add(chkConfirmationDialog);
	        groupBox1.Controls.Add(btnRunBrowse);
	        groupBox1.Controls.Add(txtRun);
	        groupBox1.Controls.Add(chkRun);
	        groupBox1.Controls.Add(label5);
	        groupBox1.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        groupBox1.Location = new System.Drawing.Point(13, 331);
	        groupBox1.Margin = new System.Windows.Forms.Padding(2);
	        groupBox1.Name = "groupBox1";
	        groupBox1.Padding = new System.Windows.Forms.Padding(2);
	        groupBox1.Size = new System.Drawing.Size(457, 170);
	        groupBox1.TabIndex = 17;
	        groupBox1.TabStop = false;
	        groupBox1.Text = " Po úspešnom zašifrovaní ";
	        // 
	        // label6
	        // 
	        label6.Anchor = System.Windows.Forms.AnchorStyles.None;
	        label6.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        label6.ForeColor = System.Drawing.Color.FromArgb(((int)((byte)255)), ((int)((byte)128)), ((int)((byte)0)));
	        label6.Location = new System.Drawing.Point(18, 137);
	        label6.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
	        label6.Name = "label6";
	        label6.Size = new System.Drawing.Size(408, 24);
	        label6.TabIndex = 27;
	        label6.Text = "(Cesta výstupného súboru je pridaná ako posledný parameter)";
	        label6.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
	        // 
	        // txtArguments
	        // 
	        txtArguments.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        txtArguments.Location = new System.Drawing.Point(132, 107);
	        txtArguments.Margin = new System.Windows.Forms.Padding(2);
	        txtArguments.Name = "txtArguments";
	        txtArguments.PlaceholderText = "(parametre programu)";
	        txtArguments.Size = new System.Drawing.Size(253, 23);
	        txtArguments.TabIndex = 20;
	        // 
	        // chkOpen
	        // 
	        chkOpen.AutoSize = true;
	        chkOpen.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkOpen.Location = new System.Drawing.Point(238, 28);
	        chkOpen.Margin = new System.Windows.Forms.Padding(2);
	        chkOpen.Name = "chkOpen";
	        chkOpen.Size = new System.Drawing.Size(148, 19);
	        chkOpen.TabIndex = 19;
	        chkOpen.Text = "Otvoriť výstupný súbor";
	        chkOpen.UseVisualStyleBackColor = true;
	        // 
	        // chkShowFolder
	        // 
	        chkShowFolder.AutoSize = true;
	        chkShowFolder.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkShowFolder.Location = new System.Drawing.Point(18, 28);
	        chkShowFolder.Margin = new System.Windows.Forms.Padding(2);
	        chkShowFolder.Name = "chkShowFolder";
	        chkShowFolder.Size = new System.Drawing.Size(185, 19);
	        chkShowFolder.TabIndex = 18;
	        chkShowFolder.Text = "Otvoriť súbor v Priekumníkovi";
	        chkShowFolder.UseVisualStyleBackColor = true;
	        // 
	        // chkCloseAfterCompletion
	        // 
	        chkCloseAfterCompletion.AutoSize = true;
	        chkCloseAfterCompletion.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkCloseAfterCompletion.Location = new System.Drawing.Point(18, 53);
	        chkCloseAfterCompletion.Margin = new System.Windows.Forms.Padding(2);
	        chkCloseAfterCompletion.Name = "chkCloseAfterCompletion";
	        chkCloseAfterCompletion.Size = new System.Drawing.Size(115, 19);
	        chkCloseAfterCompletion.TabIndex = 17;
	        chkCloseAfterCompletion.Text = "Zatvoriť PDFPass";
	        chkCloseAfterCompletion.UseVisualStyleBackColor = true;
	        // 
	        // chkConfirmationDialog
	        //
	        chkConfirmationDialog.AutoSize = true;
	        chkConfirmationDialog.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkConfirmationDialog.Location = new System.Drawing.Point(238, 53);
	        chkConfirmationDialog.Margin = new System.Windows.Forms.Padding(2);
	        chkConfirmationDialog.Name = "chkConfirmationDialog";
	        chkConfirmationDialog.Size = new System.Drawing.Size(180, 19);
	        chkConfirmationDialog.TabIndex = 21;
	        chkConfirmationDialog.Text = "Open Encryption Success Dialog";
	        chkConfirmationDialog.UseVisualStyleBackColor = true;
	        //
	        // btnRunBrowse
	        // 
	        btnRunBrowse.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        btnRunBrowse.Location = new System.Drawing.Point(394, 69);
	        btnRunBrowse.Margin = new System.Windows.Forms.Padding(2);
	        btnRunBrowse.Name = "btnRunBrowse";
	        btnRunBrowse.Size = new System.Drawing.Size(32, 32);
	        btnRunBrowse.TabIndex = 16;
	        btnRunBrowse.Text = "...";
	        btnRunBrowse.UseVisualStyleBackColor = true;
	        btnRunBrowse.Click += btnRunBrowse_Click;
	        // 
	        // txtRun
	        // 
	        txtRun.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        txtRun.Location = new System.Drawing.Point(132, 75);
	        txtRun.Margin = new System.Windows.Forms.Padding(2);
	        txtRun.Name = "txtRun";
	        txtRun.PlaceholderText = "(cesta k programu)";
	        txtRun.Size = new System.Drawing.Size(253, 23);
	        txtRun.TabIndex = 15;
	        // 
	        // chkRun
	        // 
	        chkRun.AutoSize = true;
	        chkRun.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkRun.Location = new System.Drawing.Point(18, 78);
	        chkRun.Margin = new System.Windows.Forms.Padding(2);
	        chkRun.Name = "chkRun";
	        chkRun.Size = new System.Drawing.Size(115, 19);
	        chkRun.TabIndex = 14;
	        chkRun.Text = "Spustiť program:";
	        chkRun.UseVisualStyleBackColor = true;
	        // 
	        // label5
	        // 
	        label5.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
	        label5.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        label5.ImageAlign = System.Drawing.ContentAlignment.MiddleRight;
	        label5.Location = new System.Drawing.Point(17, 110);
	        label5.Margin = new System.Windows.Forms.Padding(2, 0, 0, 0);
	        label5.Name = "label5";
	        label5.Size = new System.Drawing.Size(114, 17);
	        label5.TabIndex = 21;
	        label5.Text = "Parametre:";
	        label5.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
	        // 
	        // groupBox2
	        // 
	        groupBox2.Controls.Add(chkAlwaysDefaultOwnerPassword);
	        groupBox2.Controls.Add(txtOwnerPassword);
	        groupBox2.Controls.Add(chkEncryptMetadata);
	        groupBox2.Controls.Add(cboEncryptionType);
	        groupBox2.Controls.Add(chkPasswordConfirmation);
	        groupBox2.Controls.Add(lblOwnerPassword);
	        groupBox2.Controls.Add(label3);
	        groupBox2.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        groupBox2.Location = new System.Drawing.Point(13, 12);
	        groupBox2.Margin = new System.Windows.Forms.Padding(2);
	        groupBox2.Name = "groupBox2";
	        groupBox2.Padding = new System.Windows.Forms.Padding(2);
	        groupBox2.Size = new System.Drawing.Size(457, 140);
	        groupBox2.TabIndex = 15;
	        groupBox2.TabStop = false;
	        groupBox2.Text = " Možnosti šifrovania ";
	        //
	        // grpPermissions
	        //
	        grpPermissions.Controls.Add(label4);
	        grpPermissions.Controls.Add(chkDegradedPrinting);
	        grpPermissions.Controls.Add(chkAssembly);
	        grpPermissions.Controls.Add(chkScreenreaders);
	        grpPermissions.Controls.Add(chkForms);
	        grpPermissions.Controls.Add(chkNotations);
	        grpPermissions.Controls.Add(chkModifying);
	        grpPermissions.Controls.Add(chkCopying);
	        grpPermissions.Controls.Add(chkPrinting);
	        grpPermissions.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        grpPermissions.Location = new System.Drawing.Point(13, 161);
	        grpPermissions.Margin = new System.Windows.Forms.Padding(2);
	        grpPermissions.Name = "grpPermissions";
	        grpPermissions.Padding = new System.Windows.Forms.Padding(2);
	        grpPermissions.Size = new System.Drawing.Size(457, 151);
	        grpPermissions.TabIndex = 16;
	        grpPermissions.TabStop = false;
	        grpPermissions.Text = "Oprávnenia";
	        // 
	        // chkAlwaysDefaultOwnerPassword
	        // 
	        chkAlwaysDefaultOwnerPassword.AutoSize = true;
	        chkAlwaysDefaultOwnerPassword.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        chkAlwaysDefaultOwnerPassword.Location = new System.Drawing.Point(117, 115);
	        chkAlwaysDefaultOwnerPassword.Name = "chkAlwaysDefaultOwnerPassword";
	        chkAlwaysDefaultOwnerPassword.Size = new System.Drawing.Size(139, 19);
	        chkAlwaysDefaultOwnerPassword.TabIndex = 4;
	        chkAlwaysDefaultOwnerPassword.Text = "Nastaviť automaticky";
	        chkAlwaysDefaultOwnerPassword.UseVisualStyleBackColor = true;
	        // 
	        // txtOwnerPassword
	        // 
	        txtOwnerPassword.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        txtOwnerPassword.Location = new System.Drawing.Point(128, 87);
	        txtOwnerPassword.Margin = new System.Windows.Forms.Padding(2);
	        txtOwnerPassword.MaxLength = 32;
	        txtOwnerPassword.Name = "txtOwnerPassword";
	        txtOwnerPassword.PlaceholderText = "(trvalé heslo vlastníka)";
	        txtOwnerPassword.Size = new System.Drawing.Size(319, 23);
	        txtOwnerPassword.TabIndex = 3;
	        // 
	        // label4
	        // 
	        label4.Anchor = System.Windows.Forms.AnchorStyles.None;
	        label4.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        label4.ForeColor = System.Drawing.Color.FromArgb(((int)((byte)255)), ((int)((byte)128)), ((int)((byte)0)));
	        label4.Location = new System.Drawing.Point(15, 125);
	        label4.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
	        label4.Name = "label4";
	        label4.Size = new System.Drawing.Size(430, 15);
	        label4.TabIndex = 8;
	        label4.TabStop = true;
	        label4.Text = "Dodržiavanie oprávnení PDF nie je zaručené.";
	        label4.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
	        label4.LinkClicked += label4_LinkClicked;
	        // 
	        // chkDegradedPrinting
	        // 
	        chkDegradedPrinting.AutoSize = true;
	        chkDegradedPrinting.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkDegradedPrinting.Location = new System.Drawing.Point(235, 28);
	        chkDegradedPrinting.Margin = new System.Windows.Forms.Padding(2);
	        chkDegradedPrinting.Name = "chkDegradedPrinting";
	        chkDegradedPrinting.Size = new System.Drawing.Size(176, 19);
	        chkDegradedPrinting.TabIndex = 1;
	        chkDegradedPrinting.Text = "Povoliť tlač (nízke rozlíšenie)";
	        chkDegradedPrinting.UseVisualStyleBackColor = true;
	        // 
	        // chkAssembly
	        // 
	        chkAssembly.AutoSize = true;
	        chkAssembly.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkAssembly.Location = new System.Drawing.Point(12, 104);
	        chkAssembly.Margin = new System.Windows.Forms.Padding(2);
	        chkAssembly.Name = "chkAssembly";
	        chkAssembly.Size = new System.Drawing.Size(177, 19);
	        chkAssembly.TabIndex = 6;
	        chkAssembly.Text = "Povoliť usporiadanie stránok";
	        chkAssembly.UseVisualStyleBackColor = true;
	        // 
	        // chkScreenreaders
	        // 
	        chkScreenreaders.AutoSize = true;
	        chkScreenreaders.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkScreenreaders.Location = new System.Drawing.Point(235, 104);
	        chkScreenreaders.Margin = new System.Windows.Forms.Padding(2);
	        chkScreenreaders.Name = "chkScreenreaders";
	        chkScreenreaders.Size = new System.Drawing.Size(188, 19);
	        chkScreenreaders.TabIndex = 7;
	        chkScreenreaders.Text = "Povoliť asistenčné technológie";
	        chkScreenreaders.UseVisualStyleBackColor = true;
	        // 
	        // chkForms
	        // 
	        chkForms.AutoSize = true;
	        chkForms.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkForms.Location = new System.Drawing.Point(235, 78);
	        chkForms.Margin = new System.Windows.Forms.Padding(2);
	        chkForms.Name = "chkForms";
	        chkForms.Size = new System.Drawing.Size(153, 19);
	        chkForms.TabIndex = 5;
	        chkForms.Text = "Povoliť vyplniť formulár";
	        chkForms.UseVisualStyleBackColor = true;
	        // 
	        // chkNotations
	        // 
	        chkNotations.AutoSize = true;
	        chkNotations.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkNotations.Location = new System.Drawing.Point(235, 53);
	        chkNotations.Margin = new System.Windows.Forms.Padding(2);
	        chkNotations.Name = "chkNotations";
	        chkNotations.Size = new System.Drawing.Size(155, 19);
	        chkNotations.TabIndex = 3;
	        chkNotations.Text = "Povoliť pridanie anotácií";
	        chkNotations.UseVisualStyleBackColor = true;
	        // 
	        // chkModifying
	        // 
	        chkModifying.AutoSize = true;
	        chkModifying.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkModifying.Location = new System.Drawing.Point(12, 53);
	        chkModifying.Margin = new System.Windows.Forms.Padding(2);
	        chkModifying.Name = "chkModifying";
	        chkModifying.Size = new System.Drawing.Size(168, 19);
	        chkModifying.TabIndex = 2;
	        chkModifying.Text = "Povoliť úpravy dokumentu";
	        chkModifying.UseVisualStyleBackColor = true;
	        // 
	        // chkCopying
	        // 
	        chkCopying.AutoSize = true;
	        chkCopying.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkCopying.Location = new System.Drawing.Point(12, 78);
	        chkCopying.Margin = new System.Windows.Forms.Padding(2);
	        chkCopying.Name = "chkCopying";
	        chkCopying.Size = new System.Drawing.Size(171, 19);
	        chkCopying.TabIndex = 4;
	        chkCopying.Text = "Povoliť kopírovanie obsahu";
	        chkCopying.UseVisualStyleBackColor = true;
	        // 
	        // chkPrinting
	        // 
	        chkPrinting.AutoSize = true;
	        chkPrinting.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkPrinting.Location = new System.Drawing.Point(12, 28);
	        chkPrinting.Margin = new System.Windows.Forms.Padding(2);
	        chkPrinting.Name = "chkPrinting";
	        chkPrinting.Size = new System.Drawing.Size(185, 19);
	        chkPrinting.TabIndex = 0;
	        chkPrinting.Text = "Povoliť tlač (vysoké rozlíšenie)";
	        chkPrinting.UseVisualStyleBackColor = true;
	        // 
	        // chkEncryptMetadata
	        // 
	        chkEncryptMetadata.AutoSize = true;
	        chkEncryptMetadata.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkEncryptMetadata.Location = new System.Drawing.Point(235, 28);
	        chkEncryptMetadata.Margin = new System.Windows.Forms.Padding(2);
	        chkEncryptMetadata.Name = "chkEncryptMetadata";
	        chkEncryptMetadata.Size = new System.Drawing.Size(132, 19);
	        chkEncryptMetadata.TabIndex = 1;
	        chkEncryptMetadata.Text = "Zašifrovať metadáta";
	        chkEncryptMetadata.UseVisualStyleBackColor = true;
	        // 
	        // cboEncryptionType
	        // 
	        cboEncryptionType.Cursor = System.Windows.Forms.Cursors.Default;
	        cboEncryptionType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
	        cboEncryptionType.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        cboEncryptionType.FormattingEnabled = true;
	        cboEncryptionType.Location = new System.Drawing.Point(127, 55);
	        cboEncryptionType.Margin = new System.Windows.Forms.Padding(2);
	        cboEncryptionType.Name = "cboEncryptionType";
	        cboEncryptionType.Size = new System.Drawing.Size(320, 23);
	        cboEncryptionType.TabIndex = 2;
	        // 
	        // chkPasswordConfirmation
	        // 
	        chkPasswordConfirmation.AutoSize = true;
	        chkPasswordConfirmation.Font = new System.Drawing.Font("Segoe UI", 9F);
	        chkPasswordConfirmation.Location = new System.Drawing.Point(12, 28);
	        chkPasswordConfirmation.Margin = new System.Windows.Forms.Padding(2);
	        chkPasswordConfirmation.Name = "chkPasswordConfirmation";
	        chkPasswordConfirmation.Size = new System.Drawing.Size(100, 19);
	        chkPasswordConfirmation.TabIndex = 0;
	        chkPasswordConfirmation.Text = "Potvrdiť heslo";
	        chkPasswordConfirmation.UseVisualStyleBackColor = true;
	        // 
	        // lblOwnerPassword
	        // 
	        lblOwnerPassword.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
	        lblOwnerPassword.Font = new System.Drawing.Font("Segoe UI", 9F);
	        lblOwnerPassword.ImageAlign = System.Drawing.ContentAlignment.MiddleRight;
	        lblOwnerPassword.Location = new System.Drawing.Point(12, 88);
	        lblOwnerPassword.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        lblOwnerPassword.Name = "lblOwnerPassword";
	        lblOwnerPassword.Size = new System.Drawing.Size(115, 20);
	        lblOwnerPassword.TabIndex = 27;
	        lblOwnerPassword.Text = "Heslo vlastníka:";
	        lblOwnerPassword.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
	        // 
	        // label3
	        // 
	        label3.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
	        label3.Font = new System.Drawing.Font("Segoe UI", 9F);
	        label3.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
	        label3.Location = new System.Drawing.Point(15, 58);
	        label3.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        label3.Name = "label3";
	        label3.Size = new System.Drawing.Size(113, 15);
	        label3.TabIndex = 15;
	        label3.Text = "Algoritmus:";
	        label3.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
	        // 
	        // linkDonate
	        // 
	        linkDonate.Anchor = System.Windows.Forms.AnchorStyles.None;
	        linkDonate.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)0));
	        linkDonate.LinkColor = System.Drawing.Color.MediumSlateBlue;
	        linkDonate.Location = new System.Drawing.Point(17, 529);
	        linkDonate.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
	        linkDonate.Name = "linkDonate";
	        linkDonate.Size = new System.Drawing.Size(457, 19);
	        linkDonate.TabIndex = 18;
	        linkDonate.TabStop = true;
	        linkDonate.Text = "Autora môžete dobrovoľne podporiť malou sumou! 💳";
	        linkDonate.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
	        linkDonate.LinkClicked += linkDonate_LinkClicked;
	        // 
	        // 
	        // FrmSettings
	        // 
	        AcceptButton = btnOK;
	        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
	        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
	        CancelButton = btnCancel;
	        ClientSize = new System.Drawing.Size(576, 568);
	        Controls.Add(linkDonate);
	        Controls.Add(groupBox2);
	        Controls.Add(grpPermissions);
	        Controls.Add(groupBox1);
	        Controls.Add(btnCancel);
	        Controls.Add(btnOK);
	        Controls.Add(label1);
	        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
	        Margin = new System.Windows.Forms.Padding(2);
	        ShowInTaskbar = false;
	        MaximizeBox = false;
	        MinimizeBox = false;
	        Text = "Nastavenia";
	        Load += frmSettings_Load;
	        groupBox1.ResumeLayout(false);
	        groupBox1.PerformLayout();
	        groupBox2.ResumeLayout(false);
	        groupBox2.PerformLayout();
	        grpPermissions.ResumeLayout(false);
	        grpPermissions.PerformLayout();
	        ResumeLayout(false);
        }

        #endregion
        private System.Windows.Forms.Label label1;
		private System.Windows.Forms.OpenFileDialog dlgOpen;
		private System.Windows.Forms.Button btnOK;
		private System.Windows.Forms.Button btnCancel;
		private System.Windows.Forms.GroupBox groupBox1;
		private System.Windows.Forms.CheckBox chkShowFolder;
		private System.Windows.Forms.CheckBox chkCloseAfterCompletion;
		private System.Windows.Forms.CheckBox chkConfirmationDialog;
		private System.Windows.Forms.Button btnRunBrowse;
		private System.Windows.Forms.TextBox txtRun;
		private System.Windows.Forms.CheckBox chkRun;
		private System.Windows.Forms.GroupBox groupBox2;
		private System.Windows.Forms.GroupBox grpPermissions;
		private System.Windows.Forms.CheckBox chkPrinting;
		private System.Windows.Forms.CheckBox chkEncryptMetadata;
		private System.Windows.Forms.Label label3;
		private System.Windows.Forms.ComboBox cboEncryptionType;
		private System.Windows.Forms.CheckBox chkPasswordConfirmation;
		private System.Windows.Forms.CheckBox chkOpen;
		private System.Windows.Forms.CheckBox chkDegradedPrinting;
		private System.Windows.Forms.CheckBox chkAssembly;
		private System.Windows.Forms.CheckBox chkScreenreaders;
		private System.Windows.Forms.CheckBox chkForms;
		private System.Windows.Forms.CheckBox chkNotations;
		private System.Windows.Forms.CheckBox chkModifying;
		private System.Windows.Forms.CheckBox chkCopying;
        private System.Windows.Forms.LinkLabel label4;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.TextBox txtArguments;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.LinkLabel linkDonate;
        private PasswordTextBox txtOwnerPassword;
        private System.Windows.Forms.Label lblOwnerPassword;
        private System.Windows.Forms.CheckBox chkAlwaysDefaultOwnerPassword;
    }
}

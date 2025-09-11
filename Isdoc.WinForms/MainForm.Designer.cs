namespace Isdoc.WinForms
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtFolder;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.TextBox txtConnection;
        private System.Windows.Forms.TextBox txtLoadedBy;
        private System.Windows.Forms.Button btnImport;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Label lblFolder;
        private System.Windows.Forms.Label lblConn;
        private System.Windows.Forms.Label lblLoadedBy;
        private System.Windows.Forms.TextBox txtLog;
        private System.Windows.Forms.Label lblLog;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            txtFolder = new TextBox();
            btnBrowse = new Button();
            txtConnection = new TextBox();
            txtLoadedBy = new TextBox();
            btnImport = new Button();
            btnCancel = new Button();
            lblFolder = new Label();
            lblConn = new Label();
            lblLoadedBy = new Label();
            txtLog = new TextBox();
            lblLog = new Label();
            btnClearLog = new Button();
            tabControl1 = new TabControl();
            tabPage1 = new TabPage();
            tabPage2 = new TabPage();
            label9 = new Label();
            txtDefUcet = new TextBox();
            btnExport = new Button();
            btnCancelExport = new Button();
            btnExportBrowse = new Button();
            txtExportPath = new TextBox();
            label4 = new Label();
            label3 = new Label();
            dtTill = new DateTimePicker();
            label2 = new Label();
            dtFrom = new DateTimePicker();
            label1 = new Label();
            cboIssuer = new ComboBox();
            tabControl1.SuspendLayout();
            tabPage1.SuspendLayout();
            tabPage2.SuspendLayout();
            SuspendLayout();
            // 
            // txtFolder
            // 
            txtFolder.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtFolder.Location = new Point(88, 8);
            txtFolder.Name = "txtFolder";
            txtFolder.Size = new Size(264, 23);
            txtFolder.TabIndex = 3;
            // 
            // btnBrowse
            // 
            btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowse.Location = new Point(358, 6);
            btnBrowse.Name = "btnBrowse";
            btnBrowse.Size = new Size(75, 25);
            btnBrowse.TabIndex = 4;
            btnBrowse.Text = "Browse…";
            btnBrowse.UseVisualStyleBackColor = true;
            btnBrowse.Click += btnBrowse_Click;
            // 
            // txtConnection
            // 
            txtConnection.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtConnection.Location = new Point(131, 12);
            txtConnection.Name = "txtConnection";
            txtConnection.Size = new Size(341, 23);
            txtConnection.TabIndex = 1;
            txtConnection.Text = "Server=10.0.0.182;Database=VirtualOfficeDB;Trusted_Connection=False;User ID=vb;Password=vb;Encrypt=False;";
            // 
            // txtLoadedBy
            // 
            txtLoadedBy.Location = new Point(88, 39);
            txtLoadedBy.Name = "txtLoadedBy";
            txtLoadedBy.Size = new Size(120, 23);
            txtLoadedBy.TabIndex = 5;
            txtLoadedBy.Text = "-1";
            // 
            // btnImport
            // 
            btnImport.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnImport.Location = new Point(323, 37);
            btnImport.Name = "btnImport";
            btnImport.Size = new Size(110, 25);
            btnImport.TabIndex = 7;
            btnImport.Text = "Start Import";
            btnImport.UseVisualStyleBackColor = true;
            btnImport.Click += btnImport_Click;
            // 
            // btnCancel
            // 
            btnCancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCancel.Enabled = false;
            btnCancel.Location = new Point(208, 37);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(110, 25);
            btnCancel.TabIndex = 6;
            btnCancel.Text = "Cancel";
            btnCancel.UseVisualStyleBackColor = true;
            btnCancel.Click += btnCancel_Click;
            // 
            // lblFolder
            // 
            lblFolder.AutoSize = true;
            lblFolder.Location = new Point(10, 11);
            lblFolder.Name = "lblFolder";
            lblFolder.Size = new Size(80, 15);
            lblFolder.TabIndex = 6;
            lblFolder.Text = "Import folder:";
            // 
            // lblConn
            // 
            lblConn.AutoSize = true;
            lblConn.Location = new Point(20, 15);
            lblConn.Name = "lblConn";
            lblConn.Size = new Size(105, 15);
            lblConn.TabIndex = 7;
            lblConn.Text = "Connection string:";
            // 
            // lblLoadedBy
            // 
            lblLoadedBy.AutoSize = true;
            lblLoadedBy.Location = new Point(10, 42);
            lblLoadedBy.Name = "lblLoadedBy";
            lblLoadedBy.Size = new Size(62, 15);
            lblLoadedBy.TabIndex = 8;
            lblLoadedBy.Text = "LoadedBy:";
            // 
            // txtLog
            // 
            txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtLog.Location = new Point(20, 236);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Size = new Size(452, 109);
            txtLog.TabIndex = 31;
            // 
            // lblLog
            // 
            lblLog.AutoSize = true;
            lblLog.Location = new Point(29, 211);
            lblLog.Name = "lblLog";
            lblLog.Size = new Size(30, 15);
            lblLog.TabIndex = 1;
            lblLog.Text = "Log:";
            // 
            // btnClearLog
            // 
            btnClearLog.Location = new Point(65, 205);
            btnClearLog.Name = "btnClearLog";
            btnClearLog.Size = new Size(75, 25);
            btnClearLog.TabIndex = 30;
            btnClearLog.Text = "Clear log";
            btnClearLog.UseVisualStyleBackColor = true;
            btnClearLog.Click += btnClearLog_Click;
            // 
            // tabControl1
            // 
            tabControl1.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            tabControl1.Controls.Add(tabPage1);
            tabControl1.Controls.Add(tabPage2);
            tabControl1.Location = new Point(25, 41);
            tabControl1.Name = "tabControl1";
            tabControl1.SelectedIndex = 0;
            tabControl1.Size = new Size(447, 158);
            tabControl1.TabIndex = 2;
            // 
            // tabPage1
            // 
            tabPage1.BackColor = SystemColors.Control;
            tabPage1.Controls.Add(btnBrowse);
            tabPage1.Controls.Add(txtFolder);
            tabPage1.Controls.Add(txtLoadedBy);
            tabPage1.Controls.Add(btnImport);
            tabPage1.Controls.Add(lblLoadedBy);
            tabPage1.Controls.Add(btnCancel);
            tabPage1.Controls.Add(lblFolder);
            tabPage1.Location = new Point(4, 24);
            tabPage1.Name = "tabPage1";
            tabPage1.Padding = new Padding(3);
            tabPage1.Size = new Size(439, 130);
            tabPage1.TabIndex = 0;
            tabPage1.Text = "Import";
            // 
            // tabPage2
            // 
            tabPage2.BackColor = SystemColors.Control;
            tabPage2.Controls.Add(label9);
            tabPage2.Controls.Add(txtDefUcet);
            tabPage2.Controls.Add(btnExport);
            tabPage2.Controls.Add(btnCancelExport);
            tabPage2.Controls.Add(btnExportBrowse);
            tabPage2.Controls.Add(txtExportPath);
            tabPage2.Controls.Add(label4);
            tabPage2.Controls.Add(label3);
            tabPage2.Controls.Add(dtTill);
            tabPage2.Controls.Add(label2);
            tabPage2.Controls.Add(dtFrom);
            tabPage2.Controls.Add(label1);
            tabPage2.Controls.Add(cboIssuer);
            tabPage2.Location = new Point(4, 24);
            tabPage2.Name = "tabPage2";
            tabPage2.Padding = new Padding(3);
            tabPage2.Size = new Size(439, 130);
            tabPage2.TabIndex = 1;
            tabPage2.Text = "Export";
            // 
            // label9
            // 
            label9.AutoSize = true;
            label9.Location = new Point(300, 44);
            label9.Name = "label9";
            label9.Size = new Size(52, 15);
            label9.TabIndex = 25;
            label9.Text = "DefUcet:";
            // 
            // txtDefUcet
            // 
            txtDefUcet.Location = new Point(358, 39);
            txtDefUcet.Name = "txtDefUcet";
            txtDefUcet.Size = new Size(74, 23);
            txtDefUcet.TabIndex = 11;
            txtDefUcet.Text = "60210";
            // 
            // btnExport
            // 
            btnExport.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnExport.Location = new Point(322, 97);
            btnExport.Name = "btnExport";
            btnExport.Size = new Size(110, 25);
            btnExport.TabIndex = 19;
            btnExport.Text = "Export";
            btnExport.UseVisualStyleBackColor = true;
            btnExport.Click += btnExport_Click;
            // 
            // btnCancelExport
            // 
            btnCancelExport.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCancelExport.Location = new Point(206, 97);
            btnCancelExport.Name = "btnCancelExport";
            btnCancelExport.Size = new Size(110, 25);
            btnCancelExport.TabIndex = 18;
            btnCancelExport.Text = "Cancel";
            btnCancelExport.UseVisualStyleBackColor = true;
            // 
            // btnExportBrowse
            // 
            btnExportBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnExportBrowse.Location = new Point(357, 66);
            btnExportBrowse.Name = "btnExportBrowse";
            btnExportBrowse.Size = new Size(75, 25);
            btnExportBrowse.TabIndex = 17;
            btnExportBrowse.Text = "Browse…";
            btnExportBrowse.UseVisualStyleBackColor = true;
            btnExportBrowse.Click += btnExportBrowse_Click;
            // 
            // txtExportPath
            // 
            txtExportPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtExportPath.Location = new Point(91, 68);
            txtExportPath.Name = "txtExportPath";
            txtExportPath.Size = new Size(256, 23);
            txtExportPath.TabIndex = 16;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(13, 71);
            label4.Name = "label4";
            label4.Size = new Size(78, 15);
            label4.TabIndex = 14;
            label4.Text = "Export folder:";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(184, 44);
            label3.Name = "label3";
            label3.Size = new Size(21, 15);
            label3.TabIndex = 11;
            label3.Text = "to:";
            // 
            // dtTill
            // 
            dtTill.Format = DateTimePickerFormat.Short;
            dtTill.Location = new Point(211, 39);
            dtTill.Name = "dtTill";
            dtTill.Size = new Size(83, 23);
            dtTill.TabIndex = 10;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(6, 44);
            label2.Name = "label2";
            label2.Size = new Size(72, 15);
            label2.TabIndex = 9;
            label2.Text = "Issued from:";
            // 
            // dtFrom
            // 
            dtFrom.Format = DateTimePickerFormat.Short;
            dtFrom.Location = new Point(91, 38);
            dtFrom.Name = "dtFrom";
            dtFrom.Size = new Size(83, 23);
            dtFrom.TabIndex = 9;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(6, 9);
            label1.Name = "label1";
            label1.Size = new Size(40, 15);
            label1.TabIndex = 7;
            label1.Text = "Issuer:";
            // 
            // cboIssuer
            // 
            cboIssuer.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cboIssuer.FormattingEnabled = true;
            cboIssuer.Location = new Point(91, 9);
            cboIssuer.Name = "cboIssuer";
            cboIssuer.Size = new Size(341, 23);
            cboIssuer.TabIndex = 8;
            // 
            // MainForm
            // 
            ClientSize = new Size(484, 361);
            Controls.Add(tabControl1);
            Controls.Add(btnClearLog);
            Controls.Add(lblLog);
            Controls.Add(txtLog);
            Controls.Add(lblConn);
            Controls.Add(txtConnection);
            MinimumSize = new Size(500, 400);
            Name = "MainForm";
            Text = "ISDOC Importer";
            Click += btnExport_Click;
            tabControl1.ResumeLayout(false);
            tabPage1.ResumeLayout(false);
            tabPage1.PerformLayout();
            tabPage2.ResumeLayout(false);
            tabPage2.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }
        private Button btnClearLog;
        private TabControl tabControl1;
        private TabPage tabPage1;
        private TabPage tabPage2;
        private ComboBox cboIssuer;
        private Label label1;
        private Button btnExport;
        private Button btnCancelExport;
        private Button btnExportBrowse;
        private TextBox txtExportPath;
        private Label label4;
        private Label label3;
        private DateTimePicker dtTill;
        private Label label2;
        private DateTimePicker dtFrom;
        private Label label9;
        private TextBox txtDefUcet;
    }
}

namespace OnixHubUpdater
{
    partial class UpdaterApp
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(UpdaterApp));
            rootLayout = new TableLayoutPanel();
            fileGroup = new GroupBox();
            fileLayout = new TableLayoutPanel();
            fileNameTextBox = new TextBox();
            browseButton = new Button();
            fileHubCaption = new Label();
            fileHubLabel = new Label();
            fileHwRevCaption = new Label();
            fileHwRevLabel = new Label();
            fileFwVerCaption = new Label();
            fileFwVerLabel = new Label();
            hubGroup = new GroupBox();
            hubLayout = new TableLayoutPanel();
            controllerCaption = new Label();
            controllerPanel = new FlowLayoutPanel();
            driverComboBox = new ComboBox();
            hostIndexCaption = new Label();
            hostIndexUpDown = new NumericUpDown();
            portCaption = new Label();
            portPanel = new FlowLayoutPanel();
            portComboBox = new ComboBox();
            connectButton = new Button();
            hubCaption = new Label();
            hubLabel = new Label();
            hubHwRevCaption = new Label();
            hubHwRevLabel = new Label();
            hubFwVerCaption = new Label();
            hubFwVerLabel = new Label();
            hubSafeFwVerCaption = new Label();
            hubSafeFwVerLabel = new Label();
            hubModeCaption = new Label();
            hubModeLabel = new Label();
            hubVoltageCaption = new Label();
            hubVoltageLabel = new Label();
            statusLabel = new Label();
            writeWarningLabel = new Label();
            progressBar = new ProgressBar();
            buttonPanel = new FlowLayoutPanel();
            updateButton = new Button();
            rootLayout.SuspendLayout();
            fileGroup.SuspendLayout();
            fileLayout.SuspendLayout();
            hubGroup.SuspendLayout();
            hubLayout.SuspendLayout();
            controllerPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)hostIndexUpDown).BeginInit();
            portPanel.SuspendLayout();
            buttonPanel.SuspendLayout();
            SuspendLayout();
            //
            // rootLayout
            //
            rootLayout.ColumnCount = 1;
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.Controls.Add(fileGroup, 0, 0);
            rootLayout.Controls.Add(hubGroup, 0, 1);
            rootLayout.Controls.Add(statusLabel, 0, 3);
            rootLayout.Controls.Add(writeWarningLabel, 0, 4);
            rootLayout.Controls.Add(progressBar, 0, 5);
            rootLayout.Controls.Add(buttonPanel, 0, 6);
            rootLayout.Dock = DockStyle.Fill;
            rootLayout.Location = new Point(0, 0);
            rootLayout.Name = "rootLayout";
            rootLayout.Padding = new Padding(9);
            rootLayout.RowCount = 7;
            rootLayout.RowStyles.Add(new RowStyle());
            rootLayout.RowStyles.Add(new RowStyle());
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            rootLayout.RowStyles.Add(new RowStyle());
            rootLayout.Size = new Size(760, 760);
            rootLayout.TabIndex = 0;
            //
            // fileGroup
            //
            fileGroup.AutoSize = true;
            fileGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            fileGroup.Controls.Add(fileLayout);
            fileGroup.Dock = DockStyle.Fill;
            fileGroup.Name = "fileGroup";
            fileGroup.Padding = new Padding(9);
            fileGroup.TabIndex = 0;
            fileGroup.TabStop = false;
            fileGroup.Text = "Firmware file";
            //
            // fileLayout
            //
            fileLayout.AutoSize = true;
            fileLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            fileLayout.ColumnCount = 3;
            fileLayout.ColumnStyles.Add(new ColumnStyle());
            fileLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            fileLayout.ColumnStyles.Add(new ColumnStyle());
            fileLayout.Controls.Add(fileNameTextBox, 0, 0);
            fileLayout.Controls.Add(browseButton, 2, 0);
            fileLayout.Controls.Add(fileHubCaption, 0, 1);
            fileLayout.Controls.Add(fileHubLabel, 1, 1);
            fileLayout.Controls.Add(fileHwRevCaption, 0, 2);
            fileLayout.Controls.Add(fileHwRevLabel, 1, 2);
            fileLayout.Controls.Add(fileFwVerCaption, 0, 3);
            fileLayout.Controls.Add(fileFwVerLabel, 1, 3);
            fileLayout.Dock = DockStyle.Fill;
            fileLayout.Name = "fileLayout";
            fileLayout.RowCount = 4;
            fileLayout.RowStyles.Add(new RowStyle());
            fileLayout.RowStyles.Add(new RowStyle());
            fileLayout.RowStyles.Add(new RowStyle());
            fileLayout.RowStyles.Add(new RowStyle());
            fileLayout.TabIndex = 0;
            //
            // fileNameTextBox
            //
            fileLayout.SetColumnSpan(fileNameTextBox, 2);
            fileNameTextBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            fileNameTextBox.Name = "fileNameTextBox";
            fileNameTextBox.PlaceholderText = "Choose a firmware file (.onix)";
            fileNameTextBox.TabIndex = 0;
            fileNameTextBox.KeyDown += fileNameTextBox_KeyDown;
            fileNameTextBox.Validating += fileNameTextBox_Validating;
            //
            // browseButton
            //
            browseButton.AutoSize = true;
            browseButton.CausesValidation = false;
            browseButton.Name = "browseButton";
            browseButton.Padding = new Padding(6, 3, 6, 3);
            browseButton.TabIndex = 1;
            browseButton.Text = "Browse...";
            browseButton.UseVisualStyleBackColor = true;
            browseButton.Click += browseButton_Click;
            //
            // fileHubCaption
            //
            fileHubCaption.Anchor = AnchorStyles.Left;
            fileHubCaption.AutoSize = true;
            fileHubCaption.Margin = new Padding(3, 6, 3, 6);
            fileHubCaption.Name = "fileHubCaption";
            fileHubCaption.Text = "Headstage:";
            //
            // fileHubLabel
            //
            fileLayout.SetColumnSpan(fileHubLabel, 2);
            fileHubLabel.Anchor = AnchorStyles.Left;
            fileHubLabel.AutoSize = true;
            fileHubLabel.Margin = new Padding(3, 6, 3, 6);
            fileHubLabel.Name = "fileHubLabel";
            //
            // fileHwRevCaption
            //
            fileHwRevCaption.Anchor = AnchorStyles.Left;
            fileHwRevCaption.AutoSize = true;
            fileHwRevCaption.Margin = new Padding(3, 6, 3, 6);
            fileHwRevCaption.Name = "fileHwRevCaption";
            fileHwRevCaption.Text = "Hardware revision:";
            //
            // fileHwRevLabel
            //
            fileLayout.SetColumnSpan(fileHwRevLabel, 2);
            fileHwRevLabel.Anchor = AnchorStyles.Left;
            fileHwRevLabel.AutoSize = true;
            fileHwRevLabel.Margin = new Padding(3, 6, 3, 6);
            fileHwRevLabel.Name = "fileHwRevLabel";
            //
            // fileFwVerCaption
            //
            fileFwVerCaption.Anchor = AnchorStyles.Left;
            fileFwVerCaption.AutoSize = true;
            fileFwVerCaption.Margin = new Padding(3, 6, 3, 6);
            fileFwVerCaption.Name = "fileFwVerCaption";
            fileFwVerCaption.Text = "Firmware version:";
            //
            // fileFwVerLabel
            //
            fileLayout.SetColumnSpan(fileFwVerLabel, 2);
            fileFwVerLabel.Anchor = AnchorStyles.Left;
            fileFwVerLabel.AutoSize = true;
            fileFwVerLabel.Margin = new Padding(3, 6, 3, 6);
            fileFwVerLabel.Name = "fileFwVerLabel";
            //
            // hubGroup
            //
            hubGroup.AutoSize = true;
            hubGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            hubGroup.Controls.Add(hubLayout);
            hubGroup.Dock = DockStyle.Fill;
            hubGroup.Name = "hubGroup";
            hubGroup.Padding = new Padding(9);
            hubGroup.TabIndex = 1;
            hubGroup.TabStop = false;
            hubGroup.Text = "Connected headstage";
            //
            // hubLayout
            //
            hubLayout.AutoSize = true;
            hubLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            hubLayout.ColumnCount = 2;
            hubLayout.ColumnStyles.Add(new ColumnStyle());
            hubLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            hubLayout.Controls.Add(controllerCaption, 0, 0);
            hubLayout.Controls.Add(controllerPanel, 1, 0);
            hubLayout.Controls.Add(portCaption, 0, 1);
            hubLayout.Controls.Add(portPanel, 1, 1);
            hubLayout.Controls.Add(hubCaption, 0, 2);
            hubLayout.Controls.Add(hubLabel, 1, 2);
            hubLayout.Controls.Add(hubHwRevCaption, 0, 3);
            hubLayout.Controls.Add(hubHwRevLabel, 1, 3);
            hubLayout.Controls.Add(hubFwVerCaption, 0, 4);
            hubLayout.Controls.Add(hubFwVerLabel, 1, 4);
            hubLayout.Controls.Add(hubSafeFwVerCaption, 0, 5);
            hubLayout.Controls.Add(hubSafeFwVerLabel, 1, 5);
            hubLayout.Controls.Add(hubModeCaption, 0, 6);
            hubLayout.Controls.Add(hubModeLabel, 1, 6);
            hubLayout.Controls.Add(hubVoltageCaption, 0, 7);
            hubLayout.Controls.Add(hubVoltageLabel, 1, 7);
            hubLayout.Dock = DockStyle.Fill;
            hubLayout.Name = "hubLayout";
            hubLayout.RowCount = 8;
            hubLayout.RowStyles.Add(new RowStyle());
            hubLayout.RowStyles.Add(new RowStyle());
            hubLayout.RowStyles.Add(new RowStyle());
            hubLayout.RowStyles.Add(new RowStyle());
            hubLayout.RowStyles.Add(new RowStyle());
            hubLayout.RowStyles.Add(new RowStyle());
            hubLayout.RowStyles.Add(new RowStyle());
            hubLayout.RowStyles.Add(new RowStyle());
            hubLayout.TabIndex = 0;
            // 
            // controllerCaption
            // 
            controllerCaption.Anchor = AnchorStyles.Left;
            controllerCaption.AutoSize = true;
            controllerCaption.Margin = new Padding(3, 6, 3, 6);
            controllerCaption.Name = "controllerCaption";
            controllerCaption.Text = "Controller driver:";
            // 
            // controllerPanel
            // 
            controllerPanel.Anchor = AnchorStyles.Left;
            controllerPanel.AutoSize = true;
            controllerPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            controllerPanel.Controls.Add(driverComboBox);
            controllerPanel.Controls.Add(hostIndexCaption);
            controllerPanel.Controls.Add(hostIndexUpDown);
            controllerPanel.Margin = new Padding(0);
            controllerPanel.Name = "controllerPanel";
            controllerPanel.TabIndex = 0;
            controllerPanel.WrapContents = false;
            // 
            // driverComboBox
            // 
            driverComboBox.Anchor = AnchorStyles.Left;
            driverComboBox.FormattingEnabled = true;
            driverComboBox.Items.AddRange(new object[] { "riffa" });
            driverComboBox.Name = "driverComboBox";
            driverComboBox.Size = new Size(130, 33);
            driverComboBox.TabIndex = 0;
            driverComboBox.Text = "riffa";
            // 
            // hostIndexCaption
            // 
            hostIndexCaption.Anchor = AnchorStyles.Left;
            hostIndexCaption.AutoSize = true;
            hostIndexCaption.Margin = new Padding(12, 6, 3, 6);
            hostIndexCaption.Name = "hostIndexCaption";
            hostIndexCaption.Text = "Host index:";
            // 
            // hostIndexUpDown
            // 
            hostIndexUpDown.Anchor = AnchorStyles.Left;
            hostIndexUpDown.Maximum = new decimal(new int[] { 255, 0, 0, 0 });
            hostIndexUpDown.Name = "hostIndexUpDown";
            hostIndexUpDown.Size = new Size(80, 31);
            hostIndexUpDown.TabIndex = 1;
            //
            // portCaption
            //
            portCaption.Anchor = AnchorStyles.Left;
            portCaption.AutoSize = true;
            portCaption.Margin = new Padding(3, 6, 3, 6);
            portCaption.Name = "portCaption";
            portCaption.Text = "Port:";
            //
            // portPanel
            //
            portPanel.Anchor = AnchorStyles.Left;
            portPanel.AutoSize = true;
            portPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            portPanel.Controls.Add(portComboBox);
            portPanel.Controls.Add(connectButton);
            portPanel.Margin = new Padding(0);
            portPanel.Name = "portPanel";
            portPanel.TabIndex = 1;
            portPanel.WrapContents = false;
            //
            // portComboBox
            //
            portComboBox.Anchor = AnchorStyles.Left;
            portComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            portComboBox.FormattingEnabled = true;
            portComboBox.Items.AddRange(new object[] { "A", "B" });
            portComboBox.Name = "portComboBox";
            portComboBox.Size = new Size(90, 33);
            portComboBox.TabIndex = 0;
            //
            // connectButton
            //
            connectButton.Anchor = AnchorStyles.Left;
            connectButton.AutoSize = true;
            connectButton.Enabled = false;
            connectButton.Margin = new Padding(12, 3, 3, 3);
            connectButton.MinimumSize = new Size(130, 0);
            connectButton.Name = "connectButton";
            connectButton.Padding = new Padding(6, 3, 6, 3);
            connectButton.TabIndex = 1;
            connectButton.Text = "Connect";
            connectButton.UseVisualStyleBackColor = true;
            connectButton.Click += connectButton_Click;
            //
            // hubCaption
            //
            hubCaption.Anchor = AnchorStyles.Left;
            hubCaption.AutoSize = true;
            hubCaption.Margin = new Padding(3, 6, 3, 6);
            hubCaption.Name = "hubCaption";
            hubCaption.Text = "Headstage:";
            //
            // hubLabel
            //
            hubLabel.Anchor = AnchorStyles.Left;
            hubLabel.AutoSize = true;
            hubLabel.Margin = new Padding(3, 6, 3, 6);
            hubLabel.Name = "hubLabel";
            //
            // hubHwRevCaption
            //
            hubHwRevCaption.Anchor = AnchorStyles.Left;
            hubHwRevCaption.AutoSize = true;
            hubHwRevCaption.Margin = new Padding(3, 6, 3, 6);
            hubHwRevCaption.Name = "hubHwRevCaption";
            hubHwRevCaption.Text = "Hardware revision:";
            //
            // hubHwRevLabel
            //
            hubHwRevLabel.Anchor = AnchorStyles.Left;
            hubHwRevLabel.AutoSize = true;
            hubHwRevLabel.Margin = new Padding(3, 6, 3, 6);
            hubHwRevLabel.Name = "hubHwRevLabel";
            //
            // hubFwVerCaption
            //
            hubFwVerCaption.Anchor = AnchorStyles.Left;
            hubFwVerCaption.AutoSize = true;
            hubFwVerCaption.Margin = new Padding(3, 6, 3, 6);
            hubFwVerCaption.Name = "hubFwVerCaption";
            hubFwVerCaption.Text = "Firmware version:";
            //
            // hubFwVerLabel
            //
            hubFwVerLabel.Anchor = AnchorStyles.Left;
            hubFwVerLabel.AutoSize = true;
            hubFwVerLabel.Margin = new Padding(3, 6, 3, 6);
            hubFwVerLabel.Name = "hubFwVerLabel";
            //
            // hubSafeFwVerCaption
            //
            hubSafeFwVerCaption.Anchor = AnchorStyles.Left;
            hubSafeFwVerCaption.AutoSize = true;
            hubSafeFwVerCaption.Margin = new Padding(3, 6, 3, 6);
            hubSafeFwVerCaption.Name = "hubSafeFwVerCaption";
            hubSafeFwVerCaption.Text = "Backup firmware version:";
            //
            // hubSafeFwVerLabel
            //
            hubSafeFwVerLabel.Anchor = AnchorStyles.Left;
            hubSafeFwVerLabel.AutoSize = true;
            hubSafeFwVerLabel.Margin = new Padding(3, 6, 3, 6);
            hubSafeFwVerLabel.Name = "hubSafeFwVerLabel";
            //
            // hubModeCaption
            //
            hubModeCaption.Anchor = AnchorStyles.Left;
            hubModeCaption.AutoSize = true;
            hubModeCaption.Margin = new Padding(3, 6, 3, 6);
            hubModeCaption.Name = "hubModeCaption";
            hubModeCaption.Text = "Running:";
            //
            // hubModeLabel
            //
            hubModeLabel.Anchor = AnchorStyles.Left;
            hubModeLabel.AutoSize = true;
            hubModeLabel.Margin = new Padding(3, 6, 3, 6);
            hubModeLabel.Name = "hubModeLabel";
            //
            // hubVoltageCaption
            //
            hubVoltageCaption.Anchor = AnchorStyles.Left;
            hubVoltageCaption.AutoSize = true;
            hubVoltageCaption.Margin = new Padding(3, 6, 3, 6);
            hubVoltageCaption.Name = "hubVoltageCaption";
            hubVoltageCaption.Text = "Port voltage:";
            //
            // hubVoltageLabel
            //
            hubVoltageLabel.Anchor = AnchorStyles.Left;
            hubVoltageLabel.AutoSize = true;
            hubVoltageLabel.Margin = new Padding(3, 6, 3, 6);
            hubVoltageLabel.Name = "hubVoltageLabel";
            //
            // statusLabel
            //
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.Name = "statusLabel";
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            //
            // writeWarningLabel
            //
            writeWarningLabel.Dock = DockStyle.Fill;
            writeWarningLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, 0);
            writeWarningLabel.ForeColor = Color.Firebrick;
            writeWarningLabel.Name = "writeWarningLabel";
            writeWarningLabel.TextAlign = ContentAlignment.MiddleLeft;
            writeWarningLabel.Visible = false;
            //
            // progressBar
            //
            progressBar.Dock = DockStyle.Fill;
            progressBar.Name = "progressBar";
            progressBar.TabIndex = 2;
            //
            // buttonPanel
            //
            buttonPanel.AutoSize = true;
            buttonPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonPanel.Controls.Add(updateButton);
            buttonPanel.Dock = DockStyle.Fill;
            buttonPanel.FlowDirection = FlowDirection.RightToLeft;
            buttonPanel.Margin = new Padding(0, 6, 0, 0);
            buttonPanel.Name = "buttonPanel";
            buttonPanel.TabIndex = 3;
            buttonPanel.WrapContents = false;
            //
            // updateButton
            //
            updateButton.AutoSize = true;
            updateButton.Enabled = false;
            updateButton.MinimumSize = new Size(200, 0);
            updateButton.Name = "updateButton";
            updateButton.Padding = new Padding(9, 6, 9, 6);
            updateButton.TabIndex = 0;
            updateButton.Text = "Update firmware";
            updateButton.UseVisualStyleBackColor = true;
            updateButton.Click += updateButton_Click;
            //
            // UpdaterApp
            //
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(760, 760);
            Controls.Add(rootLayout);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "UpdaterApp";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "ONIX Hub Updater";
            Load += UpdaterApp_Load;
            rootLayout.ResumeLayout(false);
            rootLayout.PerformLayout();
            fileGroup.ResumeLayout(false);
            fileGroup.PerformLayout();
            fileLayout.ResumeLayout(false);
            fileLayout.PerformLayout();
            hubGroup.ResumeLayout(false);
            hubGroup.PerformLayout();
            hubLayout.ResumeLayout(false);
            hubLayout.PerformLayout();
            controllerPanel.ResumeLayout(false);
            controllerPanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)hostIndexUpDown).EndInit();
            portPanel.ResumeLayout(false);
            portPanel.PerformLayout();
            buttonPanel.ResumeLayout(false);
            buttonPanel.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel rootLayout;
        private GroupBox fileGroup;
        private TableLayoutPanel fileLayout;
        private TextBox fileNameTextBox;
        private Button browseButton;
        private Label fileHubCaption;
        private Label fileHubLabel;
        private Label fileHwRevCaption;
        private Label fileHwRevLabel;
        private Label fileFwVerCaption;
        private Label fileFwVerLabel;
        private GroupBox hubGroup;
        private TableLayoutPanel hubLayout;
        private Label controllerCaption;
        private FlowLayoutPanel controllerPanel;
        private ComboBox driverComboBox;
        private Label hostIndexCaption;
        private NumericUpDown hostIndexUpDown;
        private Label portCaption;
        private FlowLayoutPanel portPanel;
        private ComboBox portComboBox;
        private Button connectButton;
        private Label hubCaption;
        private Label hubLabel;
        private Label hubHwRevCaption;
        private Label hubHwRevLabel;
        private Label hubFwVerCaption;
        private Label hubFwVerLabel;
        private Label hubSafeFwVerCaption;
        private Label hubSafeFwVerLabel;
        private Label hubModeCaption;
        private Label hubModeLabel;
        private Label hubVoltageCaption;
        private Label hubVoltageLabel;
        private Label statusLabel;
        private Label writeWarningLabel;
        private ProgressBar progressBar;
        private FlowLayoutPanel buttonPanel;
        private Button updateButton;
    }
}

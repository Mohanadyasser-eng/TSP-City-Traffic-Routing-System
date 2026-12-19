namespace TSP_City_Traffic_Routing_System
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;
        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            mapCanvas = new MapCanvas();
            panelSide = new Panel();
            lblTitle = new Label();
            lblFromCaption = new Label();
            cmbFrom = new ComboBox();
            lblToCaption = new Label();
            clbDestinations = new CheckedListBox();
            btnSelectAll = new Button();
            btnFindRoute = new Button();
            btnClear = new Button();
            chkCalibration = new CheckBox();
            lblFromSelected = new Label();
            lblToSelected = new Label();
            lblStatus = new Label();
            lblHint = new Label();
            panelSide.SuspendLayout();
            SuspendLayout();
            // 
            // Form1
            // 
            mapCanvas.BackColor = Color.FromArgb(237, 241, 247);
            mapCanvas.Dock = DockStyle.Fill;
            mapCanvas.Location = new Point(0, 0);
            mapCanvas.Name = "mapCanvas";
            mapCanvas.Size = new Size(880, 760);
            mapCanvas.TabIndex = 0;
           
            panelSide.BackColor = Color.White;
            panelSide.Controls.Add(lblHint);
            panelSide.Controls.Add(lblStatus);
            panelSide.Controls.Add(lblToSelected);
            panelSide.Controls.Add(lblFromSelected);
            panelSide.Controls.Add(chkCalibration);
            panelSide.Controls.Add(btnClear);
            panelSide.Controls.Add(btnFindRoute);
            panelSide.Controls.Add(btnSelectAll);
            panelSide.Controls.Add(clbDestinations);
            panelSide.Controls.Add(lblToCaption);
            panelSide.Controls.Add(cmbFrom);
            panelSide.Controls.Add(lblFromCaption);
            panelSide.Controls.Add(lblTitle);
            panelSide.Dock = DockStyle.Right;
            panelSide.Location = new Point(880, 0);
            panelSide.Name = "panelSide";
            panelSide.AutoScroll = true;
            panelSide.Size = new Size(320, 760);
            panelSide.TabIndex = 1;
           
            lblTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblTitle.Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(24, 40, 68);
            lblTitle.Location = new Point(16, 16);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(288, 32);
            lblTitle.Text = "Route planner";
            
            lblFromCaption.AutoSize = true;
            lblFromCaption.ForeColor = Color.FromArgb(90, 100, 120);
            lblFromCaption.Location = new Point(16, 62);
            lblFromCaption.Name = "lblFromCaption";
            lblFromCaption.Text = "From";
           
            cmbFrom.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cmbFrom.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbFrom.FormattingEnabled = true;
            cmbFrom.Location = new Point(16, 86);
            cmbFrom.Name = "cmbFrom";
            cmbFrom.Size = new Size(288, 31);
            cmbFrom.TabIndex = 0;
            cmbFrom.SelectedIndexChanged += cmbFrom_SelectedIndexChanged;
           
            lblToCaption.AutoSize = true;
            lblToCaption.ForeColor = Color.FromArgb(90, 100, 120);
            lblToCaption.Location = new Point(16, 130);
            lblToCaption.Name = "lblToCaption";
            lblToCaption.Text = "Destinations (tick one or more)";
            
            clbDestinations.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            clbDestinations.BorderStyle = BorderStyle.FixedSingle;
            clbDestinations.CheckOnClick = true;
            clbDestinations.FormattingEnabled = true;
            clbDestinations.IntegralHeight = false;
            clbDestinations.Location = new Point(16, 154);
            clbDestinations.Name = "clbDestinations";
            clbDestinations.Size = new Size(288, 200);
            clbDestinations.TabIndex = 1;
            clbDestinations.ItemCheck += clbDestinations_ItemCheck;
            
            btnSelectAll.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnSelectAll.BackColor = Color.White;
            btnSelectAll.Cursor = Cursors.Hand;
            btnSelectAll.FlatAppearance.BorderColor = Color.FromArgb(200, 208, 222);
            btnSelectAll.FlatStyle = FlatStyle.Flat;
            btnSelectAll.ForeColor = Color.FromArgb(24, 40, 68);
            btnSelectAll.Location = new Point(16, 362);
            btnSelectAll.Name = "btnSelectAll";
            btnSelectAll.Size = new Size(288, 34);
            btnSelectAll.TabIndex = 2;
            btnSelectAll.Text = "Select all other governorates";
            btnSelectAll.UseVisualStyleBackColor = false;
            btnSelectAll.Click += btnSelectAll_Click;
            
            btnFindRoute.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnFindRoute.BackColor = Color.FromArgb(37, 99, 235);
            btnFindRoute.Cursor = Cursors.Hand;
            btnFindRoute.FlatAppearance.BorderSize = 0;
            btnFindRoute.FlatStyle = FlatStyle.Flat;
            btnFindRoute.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            btnFindRoute.ForeColor = Color.White;
            btnFindRoute.Location = new Point(16, 408);
            btnFindRoute.Name = "btnFindRoute";
            btnFindRoute.Size = new Size(288, 42);
            btnFindRoute.TabIndex = 3;
            btnFindRoute.Text = "Find route";
            btnFindRoute.UseVisualStyleBackColor = false;
            btnFindRoute.Click += btnFindRoute_Click;
            
            btnClear.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnClear.BackColor = Color.White;
            btnClear.Cursor = Cursors.Hand;
            btnClear.FlatAppearance.BorderColor = Color.FromArgb(200, 208, 222);
            btnClear.FlatStyle = FlatStyle.Flat;
            btnClear.ForeColor = Color.FromArgb(24, 40, 68);
            btnClear.Location = new Point(16, 456);
            btnClear.Name = "btnClear";
            btnClear.Size = new Size(288, 38);
            btnClear.TabIndex = 4;
            btnClear.Text = "Clear selection";
            btnClear.UseVisualStyleBackColor = false;
            btnClear.Click += btnClear_Click;
  
            chkCalibration.AutoSize = true;
            chkCalibration.ForeColor = Color.FromArgb(90, 100, 120);
            chkCalibration.Location = new Point(16, 506);
            chkCalibration.Name = "chkCalibration";
            chkCalibration.TabIndex = 5;
            chkCalibration.Text = "Calibration mode";
            chkCalibration.UseVisualStyleBackColor = true;
            chkCalibration.CheckedChanged += chkCalibration_CheckedChanged;
        
            lblFromSelected.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblFromSelected.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblFromSelected.ForeColor = Color.FromArgb(22, 163, 74);
            lblFromSelected.Location = new Point(16, 542);
            lblFromSelected.Name = "lblFromSelected";
            lblFromSelected.Size = new Size(288, 26);
            lblFromSelected.Text = "From: —";
            
         
            lblToSelected.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblToSelected.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblToSelected.ForeColor = Color.FromArgb(220, 38, 38);
            lblToSelected.Location = new Point(16, 568);
            lblToSelected.Name = "lblToSelected";
            lblToSelected.Size = new Size(288, 26);
            lblToSelected.Text = "Destinations: —";
      
            lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblStatus.BackColor = Color.FromArgb(237, 241, 247);
            lblStatus.ForeColor = Color.FromArgb(24, 40, 68);
            lblStatus.Location = new Point(16, 604);
            lblStatus.Name = "lblStatus";
            lblStatus.Padding = new Padding(10, 8, 10, 8);
            lblStatus.Size = new Size(288, 80);
            lblStatus.Text = "Ready.";

            lblHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblHint.Font = new Font("Segoe UI", 9F);
            lblHint.ForeColor = Color.FromArgb(120, 130, 150);
            lblHint.Location = new Point(16, 694);
            lblHint.Name = "lblHint";
            lblHint.Size = new Size(288, 76);
            lblHint.Text = "Tip: click a dot to pick the start, then click more dots to add or remove destinations. Right-click a dot to change the start.";

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(237, 241, 247);
            ClientSize = new Size(1200, 780);
            Controls.Add(mapCanvas);
            Controls.Add(panelSide);
            Font = new Font("Segoe UI", 10F);
            MinimumSize = new Size(900, 620);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "TSP City Traffic Routing System";
            Load += Form1_Load;
            panelSide.ResumeLayout(false);
            panelSide.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private MapCanvas mapCanvas;
        private Panel panelSide;
        private Label lblTitle;
        private Label lblFromCaption;
        private ComboBox cmbFrom;
        private Label lblToCaption;
        private CheckedListBox clbDestinations;
        private Button btnSelectAll;
        private Button btnFindRoute;
        private Button btnClear;
        private CheckBox chkCalibration;
        private Label lblFromSelected;
        private Label lblToSelected;
        private Label lblStatus;
        private Label lblHint;
    }
}

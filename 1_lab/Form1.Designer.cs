namespace Lab1
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblValue;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.GroupBox grp1;
        private System.Windows.Forms.GroupBox grp2;
        private System.Windows.Forms.Button btn1Start, btn1Suspend, btn1Resume, btn1Join, btn1Abort, btn1Interrupt;
        private System.Windows.Forms.Button btn2Start, btn2Suspend, btn2Resume, btn2Join, btn2Abort, btn2Interrupt;
        private System.Windows.Forms.Button btnReset;
        private System.Windows.Forms.TextBox txtLog;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblValue = new System.Windows.Forms.Label();
            this.grp1 = new System.Windows.Forms.GroupBox();
            this.grp2 = new System.Windows.Forms.GroupBox();
            this.btnReset = new System.Windows.Forms.Button();
            this.txtLog = new System.Windows.Forms.TextBox();

            this.btn1Start = new System.Windows.Forms.Button();
            this.btn1Suspend = new System.Windows.Forms.Button();
            this.btn1Resume = new System.Windows.Forms.Button();
            this.btn1Join = new System.Windows.Forms.Button();
            this.btn1Abort = new System.Windows.Forms.Button();
            this.btn1Interrupt = new System.Windows.Forms.Button();

            this.btn2Start = new System.Windows.Forms.Button();
            this.btn2Suspend = new System.Windows.Forms.Button();
            this.btn2Resume = new System.Windows.Forms.Button();
            this.btn2Join = new System.Windows.Forms.Button();
            this.btn2Abort = new System.Windows.Forms.Button();
            this.btn2Interrupt = new System.Windows.Forms.Button();

            this.SuspendLayout();

            // lblTitle
            this.lblTitle.AutoSize = true;
            this.lblTitle.Location = new System.Drawing.Point(12, 9);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(120, 13);
            this.lblTitle.Text = "Глобальная переменная:";

            // lblValue
            this.lblValue.AutoSize = true;
            this.lblValue.Font = new System.Drawing.Font("Microsoft Sans Serif", 14F);
            this.lblValue.Location = new System.Drawing.Point(12, 28);
            this.lblValue.Name = "lblValue";
            this.lblValue.Size = new System.Drawing.Size(20, 24);
            this.lblValue.Text = "0";

            // grp1 — Поток 1
            this.grp1.Location = new System.Drawing.Point(12, 60);
            this.grp1.Name = "grp1";
            this.grp1.Size = new System.Drawing.Size(280, 90);
            this.grp1.Text = "Поток 1 (увеличивает)";
            int x = 8, y = 22, w = 75, h = 25, pad = 4;
            this.btn1Start.Text = "Start"; this.btn1Start.Bounds = new System.Drawing.Rectangle(x, y, w, h); x += w + pad;
            this.btn1Suspend.Text = "Suspend"; this.btn1Suspend.Bounds = new System.Drawing.Rectangle(x, y, w + 10, h); x += w + 10 + pad;
            this.btn1Resume.Text = "Resume"; this.btn1Resume.Bounds = new System.Drawing.Rectangle(x, y, w + 10, h); x = 8; y += h + 4;
            this.btn1Join.Text = "Join"; this.btn1Join.Bounds = new System.Drawing.Rectangle(x, y, w, h); x += w + pad;
            this.btn1Abort.Text = "Abort"; this.btn1Abort.Bounds = new System.Drawing.Rectangle(x, y, w, h); x += w + pad;
            this.btn1Interrupt.Text = "Interrupt"; this.btn1Interrupt.Bounds = new System.Drawing.Rectangle(x, y, w + 25, h);
            this.grp1.Controls.AddRange(new System.Windows.Forms.Control[] {
                this.btn1Start, this.btn1Suspend, this.btn1Resume, this.btn1Join, this.btn1Abort, this.btn1Interrupt });

            // grp2 — Поток 2
            this.grp2.Location = new System.Drawing.Point(12, 156);
            this.grp2.Name = "grp2";
            this.grp2.Size = new System.Drawing.Size(280, 90);
            this.grp2.Text = "Поток 2 (уменьшает)";
            x = 8; y = 22;
            this.btn2Start.Text = "Start"; this.btn2Start.Bounds = new System.Drawing.Rectangle(x, y, w, h); x += w + pad;
            this.btn2Suspend.Text = "Suspend"; this.btn2Suspend.Bounds = new System.Drawing.Rectangle(x, y, w + 10, h); x += w + 10 + pad;
            this.btn2Resume.Text = "Resume"; this.btn2Resume.Bounds = new System.Drawing.Rectangle(x, y, w + 10, h); x = 8; y += h + 4;
            this.btn2Join.Text = "Join"; this.btn2Join.Bounds = new System.Drawing.Rectangle(x, y, w, h); x += w + pad;
            this.btn2Abort.Text = "Abort"; this.btn2Abort.Bounds = new System.Drawing.Rectangle(x, y, w, h); x += w + pad;
            this.btn2Interrupt.Text = "Interrupt"; this.btn2Interrupt.Bounds = new System.Drawing.Rectangle(x, y, w + 25, h);
            this.grp2.Controls.AddRange(new System.Windows.Forms.Control[] {
                this.btn2Start, this.btn2Suspend, this.btn2Resume, this.btn2Join, this.btn2Abort, this.btn2Interrupt });

            // btnReset
            this.btnReset.Location = new System.Drawing.Point(12, 252);
            this.btnReset.Name = "btnReset";
            this.btnReset.Size = new System.Drawing.Size(120, 28);
            this.btnReset.Text = "Сброс";
            this.btnReset.UseVisualStyleBackColor = true;

            // txtLog
            this.txtLog.Location = new System.Drawing.Point(300, 12);
            this.txtLog.Multiline = true;
            this.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtLog.Size = new System.Drawing.Size(280, 268);
            this.txtLog.ReadOnly = true;

            // Form
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(590, 290);
            this.Controls.Add(this.lblTitle);
            this.Controls.Add(this.lblValue);
            this.Controls.Add(this.grp1);
            this.Controls.Add(this.grp2);
            this.Controls.Add(this.btnReset);
            this.Controls.Add(this.txtLog);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Text = "Лаб. 1 — Методы класса Thread";
            this.ResumeLayout(false);
            this.PerformLayout();

            // Events
            this.btn1Start.Click += btn1Start_Click;
            this.btn1Suspend.Click += btn1Suspend_Click;
            this.btn1Resume.Click += btn1Resume_Click;
            this.btn1Join.Click += btn1Join_Click;
            this.btn1Abort.Click += btn1Abort_Click;
            this.btn1Interrupt.Click += btn1Interrupt_Click;
            this.btn2Start.Click += btn2Start_Click;
            this.btn2Suspend.Click += btn2Suspend_Click;
            this.btn2Resume.Click += btn2Resume_Click;
            this.btn2Join.Click += btn2Join_Click;
            this.btn2Abort.Click += btn2Abort_Click;
            this.btn2Interrupt.Click += btn2Interrupt_Click;
            this.btnReset.Click += btnReset_Click;
        }
    }
}

namespace Clinora.UI.Shell;

partial class SplashForm
{
    private System.ComponentModel.IContainer components = null;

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
        this.components = new System.ComponentModel.Container();
        this.labelTitle = new DevExpress.XtraEditors.LabelControl();
        this.progressPanel = new DevExpress.XtraWaitForm.ProgressPanel();
        this.SuspendLayout();
        this.labelTitle.Appearance.Font = new System.Drawing.Font("Segoe UI", 20F);
        this.labelTitle.Appearance.Options.UseFont = true;
        this.labelTitle.Location = new System.Drawing.Point(32, 28);
        this.labelTitle.Name = "labelTitle";
        this.labelTitle.Text = "Clinora";
        this.progressPanel.Appearance.BackColor = System.Drawing.Color.Transparent;
        this.progressPanel.Appearance.Options.UseBackColor = true;
        this.progressPanel.Caption = "Lütfen bekleyin";
        this.progressPanel.Description = "Veritabanı hazırlanıyor...";
        this.progressPanel.Location = new System.Drawing.Point(24, 108);
        this.progressPanel.Name = "progressPanel";
        this.progressPanel.Size = new System.Drawing.Size(330, 66);
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(420, 200);
        this.Controls.Add(this.labelTitle);
        this.Controls.Add(this.progressPanel);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "SplashForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "Clinora";
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    private DevExpress.XtraEditors.LabelControl labelTitle;
    private DevExpress.XtraWaitForm.ProgressPanel progressPanel;
}

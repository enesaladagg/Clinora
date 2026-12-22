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
        this.view = new Clinora.UI.Shell.SplashView();
        this.btnRetry = new DevExpress.XtraEditors.SimpleButton();
        this.btnSettings = new DevExpress.XtraEditors.SimpleButton();
        this.btnQuit = new DevExpress.XtraEditors.SimpleButton();
        this.view.SuspendLayout();
        this.SuspendLayout();
        this.view.Controls.Add(this.btnRetry);
        this.view.Controls.Add(this.btnSettings);
        this.view.Controls.Add(this.btnQuit);
        this.view.Dock = System.Windows.Forms.DockStyle.Fill;
        this.view.Name = "view";
        this.btnQuit.Location = new System.Drawing.Point(40, 244);
        this.btnQuit.Name = "btnQuit";
        this.btnQuit.Size = new System.Drawing.Size(90, 34);
        this.btnQuit.TabIndex = 2;
        this.btnQuit.Text = "Çıkış";
        this.btnSettings.Location = new System.Drawing.Point(196, 244);
        this.btnSettings.Name = "btnSettings";
        this.btnSettings.Size = new System.Drawing.Size(146, 34);
        this.btnSettings.TabIndex = 1;
        this.btnSettings.Text = "Bağlantı Ayarları";
        this.btnRetry.Location = new System.Drawing.Point(350, 244);
        this.btnRetry.Name = "btnRetry";
        this.btnRetry.Size = new System.Drawing.Size(130, 34);
        this.btnRetry.TabIndex = 0;
        this.btnRetry.Text = "Yeniden Dene";
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(520, 300);
        this.Controls.Add(this.view);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
        this.Name = "SplashForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "Clinora";
        this.view.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private Clinora.UI.Shell.SplashView view;
    private DevExpress.XtraEditors.SimpleButton btnRetry;
    private DevExpress.XtraEditors.SimpleButton btnSettings;
    private DevExpress.XtraEditors.SimpleButton btnQuit;
}

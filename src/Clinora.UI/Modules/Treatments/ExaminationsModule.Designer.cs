namespace Clinora.UI.Modules.Treatments;

partial class ExaminationsModule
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
        this.tabs = new DevExpress.XtraTab.XtraTabControl();
        this.pageLaboratory = new DevExpress.XtraTab.XtraTabPage();
        this.pageImaging = new DevExpress.XtraTab.XtraTabPage();
        ((System.ComponentModel.ISupportInitialize)(this.tabs)).BeginInit();
        this.tabs.SuspendLayout();
        this.SuspendLayout();
        this.pageLaboratory.Name = "pageLaboratory";
        this.pageLaboratory.Text = "Laboratuvar";
        this.pageImaging.Name = "pageImaging";
        this.pageImaging.Text = "Görüntüleme";
        this.tabs.Dock = System.Windows.Forms.DockStyle.Fill;
        this.tabs.Name = "tabs";
        this.tabs.TabPages.AddRange(new DevExpress.XtraTab.XtraTabPage[] { this.pageLaboratory, this.pageImaging });
        this.tabs.SelectedTabPage = this.pageLaboratory;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.Size = new System.Drawing.Size(1100, 640);
        this.Controls.Add(this.tabs);
        this.Name = "ExaminationsModule";
        ((System.ComponentModel.ISupportInitialize)(this.tabs)).EndInit();
        this.tabs.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private DevExpress.XtraTab.XtraTabControl tabs;
    private DevExpress.XtraTab.XtraTabPage pageLaboratory;
    private DevExpress.XtraTab.XtraTabPage pageImaging;
}

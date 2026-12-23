namespace Clinora.UI.Modules.Treatments;

partial class ImagingViewerForm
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
        this.layoutMain = new DevExpress.XtraLayout.LayoutControl();
        this.layoutMainRoot = new DevExpress.XtraLayout.LayoutControlGroup();
        this.btnZoomIn = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnZoomIn = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnZoomOut = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnZoomOut = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnFit = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnFit = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnClose = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnClose = new DevExpress.XtraLayout.LayoutControlItem();
        this.pictureImage = new DevExpress.XtraEditors.PictureEdit();
        this.itemPictureImage = new DevExpress.XtraLayout.LayoutControlItem();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnZoomIn)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnZoomOut)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnFit)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnClose)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.pictureImage.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemPictureImage)).BeginInit();
        this.layoutMain.SuspendLayout();
        this.SuspendLayout();
        this.btnZoomIn.Name = "btnZoomIn";
        this.btnZoomIn.Text = "Yakınlaştır";
        this.btnZoomIn.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnZoomIn);
        this.btnZoomOut.Name = "btnZoomOut";
        this.btnZoomOut.Text = "Uzaklaştır";
        this.btnZoomOut.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnZoomOut);
        this.btnFit.Name = "btnFit";
        this.btnFit.Text = "Sığdır";
        this.btnFit.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnFit);
        this.btnClose.Name = "btnClose";
        this.btnClose.Text = "Kapat";
        this.btnClose.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnClose);
        this.pictureImage.Name = "pictureImage";
        this.pictureImage.Properties.SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom;
        this.pictureImage.Properties.ShowMenu = false;
        this.pictureImage.Properties.ReadOnly = true;
        this.pictureImage.Properties.ShowScrollBars = true;
        this.pictureImage.Properties.AllowScrollViaMouseDrag = true;
        this.pictureImage.BackColor = System.Drawing.Color.Black;
        this.pictureImage.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.pictureImage);
        this.itemBtnZoomIn.Control = this.btnZoomIn;
        this.itemBtnZoomIn.Name = "itemBtnZoomIn";
        this.itemBtnZoomIn.TextVisible = false;
        this.itemBtnZoomIn.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnZoomIn.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemBtnZoomOut.Control = this.btnZoomOut;
        this.itemBtnZoomOut.Name = "itemBtnZoomOut";
        this.itemBtnZoomOut.TextVisible = false;
        this.itemBtnZoomOut.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnZoomOut.OptionsTableLayoutItem.ColumnIndex = 1;
        this.itemBtnFit.Control = this.btnFit;
        this.itemBtnFit.Name = "itemBtnFit";
        this.itemBtnFit.TextVisible = false;
        this.itemBtnFit.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnFit.OptionsTableLayoutItem.ColumnIndex = 2;
        this.itemBtnClose.Control = this.btnClose;
        this.itemBtnClose.Name = "itemBtnClose";
        this.itemBtnClose.TextVisible = false;
        this.itemBtnClose.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnClose.OptionsTableLayoutItem.ColumnIndex = 4;
        this.itemPictureImage.Control = this.pictureImage;
        this.itemPictureImage.Name = "itemPictureImage";
        this.itemPictureImage.TextVisible = false;
        this.itemPictureImage.OptionsTableLayoutItem.RowIndex = 1;
        this.itemPictureImage.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemPictureImage.OptionsTableLayoutItem.ColumnSpan = 5;
        this.layoutMainRoot.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.layoutMainRoot.GroupBordersVisible = false;
        this.layoutMainRoot.Name = "layoutMainRoot";
        this.layoutMainRoot.TextVisible = false;
        this.layoutMainRoot.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Clear();
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 140D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 140D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 110D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Width = 100D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 110D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 36D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Height = 100D });
        this.layoutMainRoot.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.itemBtnZoomIn, this.itemBtnZoomOut, this.itemBtnFit, this.itemBtnClose, this.itemPictureImage });
        this.layoutMain.Dock = System.Windows.Forms.DockStyle.Fill;
        this.layoutMain.Name = "layoutMain";
        this.layoutMain.Root = this.layoutMainRoot;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(1000, 760);
        this.Controls.Add(this.layoutMain);
        this.Name = "ImagingViewerForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Görüntü";
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnZoomIn)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnZoomOut)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnFit)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnClose)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.pictureImage.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemPictureImage)).EndInit();
        this.layoutMain.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private DevExpress.XtraLayout.LayoutControl layoutMain;
    private DevExpress.XtraLayout.LayoutControlGroup layoutMainRoot;
    private DevExpress.XtraEditors.SimpleButton btnZoomIn;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnZoomIn;
    private DevExpress.XtraEditors.SimpleButton btnZoomOut;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnZoomOut;
    private DevExpress.XtraEditors.SimpleButton btnFit;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnFit;
    private DevExpress.XtraEditors.SimpleButton btnClose;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnClose;
    private DevExpress.XtraEditors.PictureEdit pictureImage;
    private DevExpress.XtraLayout.LayoutControlItem itemPictureImage;
}

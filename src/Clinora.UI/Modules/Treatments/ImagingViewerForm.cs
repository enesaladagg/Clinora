using Clinora.UI.Common;
using DevExpress.XtraEditors.Controls;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Shows one picture as large as the window; the wheel and the buttons zoom, dragging moves it.</summary>
public partial class ImagingViewerForm : BaseEditForm
{
    private const int LongestSide = 5000;
    private const double Step = 1.25;

    public ImagingViewerForm(PictureTarget target)
    {
        InitializeComponent();
        Text = $"{target.FileName} · Clinora";
        pictureImage.Image = ImagingPictures.Decode(target.Content, LongestSide);
        pictureImage.MouseWheel += (_, e) =>
        {
            Zoom(e.Delta > 0 ? Step : 1 / Step);
            ((DevExpress.Utils.DXMouseEventArgs)e).Handled = true;
        };
        btnZoomIn.Click += (_, _) => Zoom(Step);
        btnZoomOut.Click += (_, _) => Zoom(1 / Step);
        btnFit.Click += (_, _) => pictureImage.Properties.SizeMode = PictureSizeMode.Zoom;
        btnClose.DialogResult = DialogResult.Cancel;
        CancelButton = btnClose;
        FormClosed += (_, _) => pictureImage.Image?.Dispose();
    }

    protected override bool HasHeader => false;

    private void Zoom(double factor)
    {
        if (pictureImage.Image is not { } image)
        {
            return;
        }

        // Leaving the fitted view starts from the size the picture has on the screen now.
        var current = pictureImage.Properties.SizeMode == PictureSizeMode.Zoom
            ? 100 * Math.Min((double)pictureImage.Width / image.Width, (double)pictureImage.Height / image.Height)
            : pictureImage.Properties.ZoomPercent;
        pictureImage.Properties.SizeMode = PictureSizeMode.Clip;
        pictureImage.Properties.ZoomPercent = Math.Clamp(current * factor, 5, 800);
    }
}

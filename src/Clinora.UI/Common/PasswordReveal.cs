using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace Clinora.UI.Common;

/// <summary>The eye button that shows or hides a typed password.</summary>
internal sealed class PasswordReveal
{
    private readonly ButtonEdit _edit;
    private readonly EditorButton _button = new(ButtonPredefines.Glyph);

    public PasswordReveal(ButtonEdit edit)
    {
        _edit = edit;
        _button.ImageOptions.SvgImageSize = new Size(18, 18);
        edit.Properties.Buttons.Clear();
        edit.Properties.Buttons.Add(_button);
        edit.ButtonClick += (_, e) =>
        {
            if (e.Button == _button)
            {
                Show(edit.Properties.UseSystemPasswordChar);
            }
        };
        Show(false);
    }

    public void Show(bool visible)
    {
        _edit.Properties.UseSystemPasswordChar = !visible;
        _button.ImageOptions.SvgImage = Icons.Get(visible ? "eye-off" : "eye", ClinoraTheme.Muted);
        _button.ToolTip = visible ? "Parolayı gizle" : "Parolayı göster";
    }
}

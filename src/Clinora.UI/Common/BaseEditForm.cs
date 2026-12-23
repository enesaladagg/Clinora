using System.ComponentModel;
using Clinora.Business.Dtos;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using Clinora.Entities.Exceptions;
using FluentValidation;

namespace Clinora.UI.Common;

/// <summary>Identifies the record an edit dialog works on; a null id means a new record.</summary>
public sealed record EditTarget(Guid? Id);

/// <summary>Load, save and validation display shared by the edit dialogs.</summary>
public class BaseEditForm : XtraForm
{
    private readonly UiOperation _operation;
    private const string ProgramName = "Clinora";
    private const int PatientStripHeight = 40;
    private readonly InlineBanner _banner = new() { Dock = DockStyle.Top, Visible = false };
    private DialogHeader? _header;
    private LabelControl? _patient;
    private ExceptionPresenter? _presenter;

    public BaseEditForm()
    {
        _operation = new UiOperation(this);
        IconOptions.Icon = Branding.AppIcon;
    }

    [Browsable(false)]
    public bool IsBusy => _operation.IsBusy;

    /// <summary>Set when the session ends: the window then closes without asking about unsaved work.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool DiscardsChanges { get; set; }

    protected void Attach(ExceptionPresenter presenter) => _presenter = presenter;

    protected virtual Task LoadDataAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>One line under the title that says what the dialog is for.</summary>
    [Browsable(false)]
    protected virtual string HeaderHint => string.Empty;

    /// <summary>Windows with their own heading switch the common one off.</summary>
    [Browsable(false)]
    protected virtual bool HasHeader => true;

    /// <summary>True for a window that must always say which patient it is about.</summary>
    [Browsable(false)]
    protected virtual bool NamesPatient => false;

    /// <summary>False for a window whose rows are laid out by hand.</summary>
    [Browsable(false)]
    protected virtual bool RelaxRows => true;

    private static IEnumerable<Control> Descendants(Control root)
        => root.Controls.Cast<Control>().SelectMany(c => Descendants(c).Prepend(c));

    /// <summary>Confirmation shown at the corner of the main window after a successful save.</summary>
    [Browsable(false)]
    protected virtual string SavedText => "Değişiklikler kaydedildi";

    protected override void OnLoad(EventArgs e)
    {
        Icons.Decorate(this);
        ClinoraTheme.Apply(this);
        var added = 0;
        foreach (var layout in Controls.OfType<DevExpress.XtraLayout.LayoutControl>())
        {
            ClinoraTheme.ArrangeDialogButtons(layout);
            added += RelaxRows ? ClinoraTheme.Relax(layout) : 0;
        }

        if (RelaxRows)
        {
            // Layouts inside tab pages have a stretching row that absorbs the extra height.
            foreach (var page in Descendants(this).OfType<DevExpress.XtraLayout.LayoutControl>().Where(l => l.Parent != this))
            {
                ClinoraTheme.Relax(page);
            }
        }

        // Dialogs with a button bar of their own get the same order: leave first, the main action last.
        var buttons = Descendants(this).OfType<SimpleButton>().ToList();
        if (buttons.Find(b => b.Name == "btnSave") is { Parent: PanelControl } save
            && buttons.Find(b => b.Name == "btnCancel") is { } cancel && cancel.Parent == save.Parent && save.Left < cancel.Left)
        {
            (save.Left, cancel.Left) = (cancel.Right - save.Width, save.Left);
        }

        // On the left the error sign would push the typed text aside.
        foreach (var editor in Descendants(this).OfType<BaseEdit>())
        {
            editor.ErrorIconAlignment = ErrorIconAlignment.MiddleRight;
        }

        Grow(added);

        if (HasHeader && !DesignMode)
        {
            AddHeader();
        }

        base.OnLoad(e);
    }

    /// <summary>Puts a star beside the fields that cannot be left empty, before anybody has to find out by saving.</summary>
    protected static void MarkRequired(params Control[] editors)
    {
        foreach (var editor in editors)
        {
            if ((editor.Parent as DevExpress.XtraLayout.LayoutControl)?.GetItemByControl(editor) is { } item)
            {
                item.Text += " *";
            }
        }
    }

    private void AddHeader()
    {
        _header = new DialogHeader
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(DialogHeader.LogicalHeight),
            Title = Text,
            Hint = HeaderHint,
        };
        // The heading names the dialog; the caption bar only says which program it belongs to.
        TextChanged += (_, _) => MoveTitle();
        MoveTitle();
        Controls.Add(_banner);
        Controls.Add(_header);
        // The last control in the z-order docks first, so the heading sits above the banner and the fields.
        _banner.SendToBack();
        var added = _header.Height;
        if (NamesPatient)
        {
            _patient = new LabelControl
            {
                Name = "labelPatient",
                Text = " ",
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Dock = DockStyle.Top,
                MinimumSize = new Size(0, LogicalToDeviceUnits(PatientStripHeight)),
            };
            Controls.Add(_patient);
            _patient.SendToBack();
            added += _patient.Height;
        }

        _header.SendToBack();
        Grow(added);
    }

    /// <summary>Fills the strip under the heading; a long profile gets as many lines as it needs.</summary>
    protected void ShowPatient(TreatmentDetail detail)
    {
        if (_patient is null)
        {
            return;
        }

        var before = _patient.Height;
        PatientStrip.Show(_patient, detail.Profile, detail.PatientName);
        var gap = LogicalToDeviceUnits(9);
        _patient.Padding = new Padding(_patient.Padding.Left, gap, _patient.Padding.Right, gap);
        Grow(_patient.Height - before);
    }

    /// <summary>Replaces the line under the title once the record is known.</summary>
    protected void SetHint(string hint)
    {
        if (_header is not null)
        {
            _header.Hint = hint;
        }
    }

    private void MoveTitle()
    {
        if (_header is not null && Text != ProgramName)
        {
            _header.Title = Text;
            Text = ProgramName;
        }
    }

    /// <summary>Makes room for a band without squeezing the fields, and keeps the window on the screen.</summary>
    private void Grow(int height)
    {
        if (height == 0 || WindowState != FormWindowState.Normal)
        {
            return;
        }

        var area = Screen.FromControl(Owner ?? (Control)this).WorkingArea;
        Height = Math.Min(Height + height, area.Height);
        Top = Math.Max(area.Top, Math.Min(Top - height / 2, area.Bottom - Height));
    }

    /// <summary>Shows a problem inside the dialog, or hides the band when the text is empty.</summary>
    protected void ShowBanner(string message)
    {
        var before = _banner.Visible ? _banner.Height : 0;
        _banner.Message = message;
        var after = message.Length == 0 ? 0 : _banner.HeightFor(ClientSize.Width);
        _banner.Height = after;
        _banner.Visible = after > 0;
        if (after != before)
        {
            Grow(after - before);
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_presenter is not null)
        {
            // A dialog whose data cannot be loaded is closed instead of saving over it.
            _ = _operation.RunAsync(LoadDataAsync, _presenter, exception =>
            {
                _presenter.Present(exception, this);
                Close();
            });
        }
    }

    /// <summary>Runs work behind the wait overlay without closing the window.</summary>
    protected void Execute(Func<CancellationToken, Task> work)
    {
        if (_presenter is not null)
        {
            // Errors are handled inside, so the task never faults.
            _ = _operation.RunAsync(work, _presenter);
        }
    }

    /// <summary>Runs the save and closes the dialog when it succeeds.</summary>
    protected void Save(
        DXErrorProvider errors,
        IReadOnlyDictionary<string, Control> fields,
        Func<CancellationToken, Task> save)
    {
        if (_presenter is null)
        {
            return;
        }

        errors.ClearErrors();
        ShowBanner(string.Empty);
        _ = _operation.RunAsync(
            async cancellationToken =>
            {
                await save(cancellationToken);
                DialogResult = DialogResult.OK;
                Toast.Success(Owner, SavedText);
            },
            _presenter,
            exception => Report(exception, errors, fields));
    }

    /// <summary>
    /// Marks the fields and explains the rest in the band. Only an unexpected failure opens a box.
    /// </summary>
    private void Report(Exception exception, DXErrorProvider errors, IReadOnlyDictionary<string, Control> fields)
    {
        switch (exception)
        {
            case ValidationException validation:
                Control? first = null;
                foreach (var error in validation.Errors)
                {
                    if (fields.TryGetValue(error.PropertyName, out var control))
                    {
                        errors.SetError(control, error.ErrorMessage);
                        first ??= control;
                    }
                }

                ShowBanner(string.Join(Environment.NewLine, validation.Errors.Select(e => e.ErrorMessage).Distinct()));
                first?.Select();
                return;

            case DomainException:
                ShowBanner(exception.Message);
                return;

            default:
                _presenter?.Present(exception, this);
                return;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _operation.Dispose();
        }

        base.Dispose(disposing);
    }
}

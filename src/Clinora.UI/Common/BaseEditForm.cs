using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using FluentValidation;

namespace Clinora.UI.Common;

/// <summary>Identifies the record an edit dialog works on; a null id means a new record.</summary>
public sealed record EditTarget(Guid? Id);

/// <summary>Load, save and validation display shared by the edit dialogs.</summary>
public class BaseEditForm : XtraForm
{
    private readonly UiOperation _operation;
    private ExceptionPresenter? _presenter;

    public BaseEditForm()
    {
        _operation = new UiOperation(this);
        IconOptions.Icon = Branding.AppIcon;
    }

    [Browsable(false)]
    public bool IsBusy => _operation.IsBusy;

    protected void Attach(ExceptionPresenter presenter) => _presenter = presenter;

    protected virtual Task LoadDataAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override void OnLoad(EventArgs e)
    {
        Icons.Decorate(this);
        Theme.Apply(this);
        foreach (var layout in Controls.OfType<DevExpress.XtraLayout.LayoutControl>())
        {
            Theme.ArrangeDialogButtons(layout);
        }
        base.OnLoad(e);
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
        _ = _operation.RunAsync(
            async cancellationToken =>
            {
                await save(cancellationToken);
                DialogResult = DialogResult.OK;
            },
            _presenter,
            exception =>
            {
                if (exception is ValidationException validation)
                {
                    foreach (var error in validation.Errors)
                    {
                        if (fields.TryGetValue(error.PropertyName, out var control))
                        {
                            errors.SetError(control, error.ErrorMessage);
                        }
                    }
                }

                _presenter.Present(exception, this);
            });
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

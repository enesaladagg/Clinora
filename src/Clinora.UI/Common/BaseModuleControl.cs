using System.ComponentModel;
using DevExpress.XtraEditors;

namespace Clinora.UI.Common;

/// <summary>
/// A document of the main window. Not abstract and parameterless so that the Visual Studio
/// designer can open derived modules.
/// </summary>
public class BaseModuleControl : XtraUserControl
{
    private readonly UiOperation _operation;
    private ExceptionPresenter? _presenter;
    private bool _loaded;

    public BaseModuleControl() => _operation = new UiOperation(this);

    [Browsable(false)]
    public bool IsBusy => _operation.IsBusy;

    protected void Attach(ExceptionPresenter presenter) => _presenter = presenter;

    /// <summary>Loads or reloads the module data.</summary>
    protected virtual Task LoadDataAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected void Execute(Func<CancellationToken, Task> work)
    {
        if (_presenter is not null)
        {
            // Errors are handled inside, so the task never faults.
            _ = _operation.RunAsync(work, _presenter);
        }
    }

    protected void Reload() => Execute(LoadDataAsync);

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!_loaded && !DesignMode)
        {
            _loaded = true;
            // Deferred so that the host can select this module before the wait overlay opens.
            BeginInvoke(Reload);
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

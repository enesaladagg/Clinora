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
    private bool _reloadRequested;
    private DateTime _loadedAt = DateTime.MinValue;
    private static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(20);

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

    /// <summary>
    /// Loads the latest choice of the user. A request arriving while data is loading is not
    /// dropped, otherwise the screen could keep showing rows of the previous selection.
    /// </summary>
    protected void Reload()
    {
        if (IsBusy)
        {
            _reloadRequested = true;
            return;
        }

        Execute(async cancellationToken =>
        {
            do
            {
                _reloadRequested = false;
                await LoadDataAsync(cancellationToken);
                _loadedAt = DateTime.UtcNow;
            }
            while (_reloadRequested);
        });
    }

    /// <summary>The F5 key.</summary>
    internal void RefreshNow() => Reload();

    /// <summary>A screen that keeps its own state, such as expanded rows, can refuse to be reloaded on return.</summary>
    protected virtual bool RefreshOnActivate => true;

    /// <summary>
    /// Called when the user returns to this tab: other screens may have changed the data meanwhile.
    /// A tab that was just loaded is left alone.
    /// </summary>
    internal void RefreshIfStale()
    {
        if (_loaded && RefreshOnActivate && !IsBusy && _loadedAt != DateTime.MinValue
            && DateTime.UtcNow - _loadedAt > StaleAfter)
        {
            Reload();
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        Icons.Decorate(this);
        ClinoraTheme.Apply(this);
        BackColor = ClinoraTheme.Canvas;
        foreach (var layout in Controls.OfType<DevExpress.XtraLayout.LayoutControl>())
        {
            layout.BackColor = ClinoraTheme.Canvas;
            ClinoraTheme.Relax(layout);
        }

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

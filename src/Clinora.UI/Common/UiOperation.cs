using DevExpress.XtraSplashScreen;
using DevExpress.XtraWaitForm;

namespace Clinora.UI.Common;

/// <summary>
/// Runs asynchronous work for a window or control: shows a wait overlay, ignores repeated clicks
/// and routes every error to the presenter. Owned and cancelled by that window or control.
/// </summary>
internal sealed class UiOperation : IDisposable
{
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Control _owner;
    private bool _busy;
    private bool _disposed;

    public UiOperation(Control owner) => _owner = owner;

    public bool IsBusy => _busy;

    public async Task RunAsync(
        Func<CancellationToken, Task> work, ExceptionPresenter presenter, Action<Exception>? onError = null)
    {
        if (_busy || _disposed)
        {
            return;
        }

        _busy = true;
        var indicator = ShowWait();
        Exception? failure = null;
        try
        {
            await work(_lifetime.Token);
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            indicator?.Dispose();
            _busy = false;
        }

        if (failure is not null && !_owner.IsDisposed)
        {
            if (onError is not null)
            {
                onError(failure);
            }
            else
            {
                presenter.Present(failure, _owner.FindForm());
            }
        }
    }

    /// <summary>
    /// Dialogs are covered by an overlay. Modules in tabs only get a thin line: a closing overlay
    /// takes the focus back, which pulled the user to a tab they had already left.
    /// </summary>
    private IDisposable? ShowWait()
    {
        if (!_owner.IsHandleCreated || !_owner.Visible)
        {
            return null;
        }

        if (_owner is not BaseModuleControl)
        {
            return new Overlay(SplashScreenManager.ShowOverlayForm(_owner));
        }

        // A thin line at the top: the list below stays readable while it refreshes.
        var line = new DevExpress.XtraEditors.MarqueeProgressBarControl { TabStop = false, AccessibleName = "Yükleniyor" };
        line.Properties.ShowTitle = false;
        line.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        line.Properties.StartColor = ClinoraTheme.Primary;
        line.Properties.EndColor = ClinoraTheme.Primary;
        line.AutoSizeInLayoutControl = false;
        line.Properties.AutoHeight = false;
        line.SetBounds(0, 0, _owner.Width, _owner.LogicalToDeviceUnits(3));
        _owner.Controls.Add(line);
        line.BringToFront();
        return line;
    }

    private sealed class Overlay(IOverlaySplashScreenHandle handle) : IDisposable
    {
        public void Dispose() => SplashScreenManager.CloseOverlayForm(handle);
    }

    public void Dispose()
    {
        // Windows Forms may dispose a form twice: on close and by the owner's using block.
        if (!_disposed)
        {
            _disposed = true;
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
    }
}

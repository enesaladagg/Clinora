using DevExpress.XtraSplashScreen;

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
        var overlay = _owner.IsHandleCreated && _owner.Visible
            ? SplashScreenManager.ShowOverlayForm(_owner)
            : null;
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
            if (overlay is not null)
            {
                SplashScreenManager.CloseOverlayForm(overlay);
            }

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

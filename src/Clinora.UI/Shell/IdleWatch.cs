namespace Clinora.UI.Shell;

/// <summary>Notices when nobody has used the keyboard or mouse in this application for a while.</summary>
internal sealed class IdleWatch : IMessageFilter, IDisposable
{
    private const int KeyFirst = 0x0100;
    private const int KeyLast = 0x0109;
    private const int MouseMove = 0x0200;
    private const int MouseLast = 0x020E;
    private const int NonClientMouseMove = 0x00A0;
    private const int NonClientMouseLast = 0x00AD;

    private readonly TimeProvider _time;
    private readonly TimeSpan _limit;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 5_000 };
    private DateTimeOffset _lastInput;
    private Point _lastPosition;

    /// <summary>A limit of zero or less switches the watch off.</summary>
    public IdleWatch(TimeSpan limit, TimeProvider time)
    {
        _limit = limit;
        _time = time;
        _lastInput = time.GetUtcNow();
        _timer.Tick += (_, _) =>
        {
            if (Expired)
            {
                Idle?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    public event EventHandler? Idle;

    public bool Expired => _limit > TimeSpan.Zero && _time.GetUtcNow() - _lastInput >= _limit;

    public void Start()
    {
        if (_limit <= TimeSpan.Zero)
        {
            return;
        }

        Touch();
        Application.AddMessageFilter(this);
        _timer.Start();
    }

    public void Touch() => _lastInput = _time.GetUtcNow();

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg is MouseMove or NonClientMouseMove)
        {
            // Windows also sends this when a window opens under a resting mouse.
            if (Control.MousePosition is var position && position != _lastPosition)
            {
                _lastPosition = position;
                Touch();
            }
        }
        else if (m.Msg is (>= KeyFirst and <= KeyLast) or (> MouseMove and <= MouseLast)
            or (> NonClientMouseMove and <= NonClientMouseLast))
        {
            Touch();
        }

        return false;
    }

    public void Dispose()
    {
        Application.RemoveMessageFilter(this);
        _timer.Dispose();
    }
}

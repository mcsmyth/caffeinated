namespace Amphetamine;

internal sealed class KeepAwakeSession : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer;
    private long? _endsAtTickMs;
    private bool _keepDisplayOn;
    private bool _active;
    private int _reassertTicks;

    public KeepAwakeSession()
    {
        _timer = new System.Windows.Forms.Timer { Interval = 1000 };
        _timer.Tick += OnTick;
    }

    public event EventHandler? Changed;
    public event EventHandler<SessionEndedEventArgs>? Ended;

    public bool IsActive => _active;
    public bool IsIndefinite => _active && _endsAtTickMs is null;
    public bool KeepDisplayOn => _keepDisplayOn;
    public DateTime? EndsAtUtc => Remaining is { } left ? DateTime.UtcNow.Add(left) : null;

    public TimeSpan? Remaining
    {
        get
        {
            if (!_active || _endsAtTickMs is null)
            {
                return null;
            }

            long leftMs = _endsAtTickMs.Value - Environment.TickCount64;
            return leftMs <= 0 ? TimeSpan.Zero : TimeSpan.FromMilliseconds(leftMs);
        }
    }

    public void Start(TimeSpan? duration, bool keepDisplayOn)
    {
        if (duration is { } value && value <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be greater than zero.");
        }

        _keepDisplayOn = keepDisplayOn;
        _endsAtTickMs = duration is null
            ? null
            : Environment.TickCount64 + (long)Math.Ceiling(duration.Value.TotalMilliseconds);
        _active = true;
        _reassertTicks = 0;
        ApplyPowerRequest();
        _timer.Start();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SetKeepDisplayOn(bool keepDisplayOn)
    {
        _keepDisplayOn = keepDisplayOn;
        if (_active)
        {
            ApplyPowerRequest();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        if (!_active)
        {
            PowerApi.AllowSleep();
            return;
        }

        EndSession(timedOut: false);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
        if (_active)
        {
            PowerApi.AllowSleep();
            _active = false;
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (!_active)
        {
            return;
        }

        if (_endsAtTickMs is not null && Environment.TickCount64 >= _endsAtTickMs.Value)
        {
            EndSession(timedOut: true);
            return;
        }

        _reassertTicks++;
        if (_reassertTicks >= 30)
        {
            _reassertTicks = 0;
            ApplyPowerRequest();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void EndSession(bool timedOut)
    {
        _timer.Stop();
        _active = false;
        _endsAtTickMs = null;
        PowerApi.AllowSleep();
        Changed?.Invoke(this, EventArgs.Empty);
        Ended?.Invoke(this, new SessionEndedEventArgs(timedOut));
    }

    private void ApplyPowerRequest()
    {
        PowerApi.KeepAwake(_keepDisplayOn);
    }
}

internal sealed class SessionEndedEventArgs : EventArgs
{
    public SessionEndedEventArgs(bool timedOut)
    {
        TimedOut = timedOut;
    }

    public bool TimedOut { get; }
}

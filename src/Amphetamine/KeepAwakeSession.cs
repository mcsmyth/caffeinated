namespace Amphetamine;

internal sealed class KeepAwakeSession : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer;
    private DateTime? _endsAtUtc;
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
    public bool IsIndefinite => _active && _endsAtUtc is null;
    public bool KeepDisplayOn => _keepDisplayOn;
    public DateTime? EndsAtUtc => _endsAtUtc;

    public TimeSpan? Remaining
    {
        get
        {
            if (!_active || _endsAtUtc is null)
            {
                return null;
            }

            TimeSpan left = _endsAtUtc.Value - DateTime.UtcNow;
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }
    }

    public void Start(TimeSpan? duration, bool keepDisplayOn)
    {
        if (duration is { } value && value <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be greater than zero.");
        }

        _keepDisplayOn = keepDisplayOn;
        _endsAtUtc = duration is null ? null : DateTime.UtcNow.Add(duration.Value);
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

        if (_endsAtUtc is not null && DateTime.UtcNow >= _endsAtUtc.Value)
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
        _endsAtUtc = null;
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

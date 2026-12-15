using System.Windows.Threading;

namespace UniDesk.Services;

public class ClockService : IClockService
{
    private readonly DispatcherTimer _timer = new();
    private DateTime _currentTime = DateTime.Now;
    private bool _isRunning;

    public event Action? TimeChanged;

    public DateTime CurrentTime => _currentTime;

    public ClockService()
    {
        _timer.Tick += OnTick;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _currentTime = DateTime.Now;
        ScheduleNextMinuteBoundary(_currentTime);
        TimeChanged?.Invoke();
    }

    private void ScheduleNextMinuteBoundary(DateTime now)
    {
        var elapsedInMinuteMs = (now.Second * 1000) + now.Millisecond;
        var remainingMs = Math.Clamp(60_050 - elapsedInMinuteMs, 250, 60_050);
        _timer.Interval = TimeSpan.FromMilliseconds(remainingMs);
    }

    public void Start()
    {
        _currentTime = DateTime.Now;
        ScheduleNextMinuteBoundary(_currentTime);
        if (!_isRunning)
        {
            _isRunning = true;
            _timer.Start();
        }
    }

    public void Stop()
    {
        if (!_isRunning)
        {
            return;
        }

        _isRunning = false;
        _timer.Stop();
    }
}

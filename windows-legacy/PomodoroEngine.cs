using System.Diagnostics;

namespace PomodoroTimer;

public enum PomodoroState
{
    Work,
    Break
}

public class PomodoroEngine
{
    private static readonly bool FastMode =
        Environment.GetEnvironmentVariable("PT_FAST_MODE") == "1";

    private static TimeSpan WorkDuration =>
        FastMode ? TimeSpan.FromSeconds(8) : TimeSpan.FromMinutes(25);

    private static TimeSpan BreakDuration =>
        FastMode ? TimeSpan.FromSeconds(4) : TimeSpan.FromMinutes(5);

    private readonly Stopwatch _stopwatch = new();

    public PomodoroState State { get; private set; } = PomodoroState.Work;
    public int SessionNumber { get; private set; } = 1;
    public TimeSpan Total { get; private set; } = WorkDuration;
    public bool IsRunning { get; private set; }

    public TimeSpan Remaining
    {
        get
        {
            var remaining = Total - _stopwatch.Elapsed;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    public double ElapsedFraction
    {
        get
        {
            var fraction = _stopwatch.Elapsed.TotalSeconds / Total.TotalSeconds;
            return Math.Clamp(fraction, 0.0, 1.0);
        }
    }

    /// <summary>Fired on every poll while running, for UI refresh.</summary>
    public event Action? Tick;

    /// <summary>Fired exactly once when a period (Work or Break) completes.</summary>
    public event Action<PomodoroState>? PeriodEnded;

    public void Start()
    {
        IsRunning = true;
        SessionNumber = 1;
        BeginPeriod(PomodoroState.Work);
    }

    public void Poll()
    {
        if (!IsRunning) return;

        if (_stopwatch.Elapsed >= Total)
        {
            var finished = State;
            PeriodEnded?.Invoke(finished);

            if (finished == PomodoroState.Work)
            {
                BeginPeriod(PomodoroState.Break);
            }
            else
            {
                SessionNumber++;
                BeginPeriod(PomodoroState.Work);
            }
        }

        Tick?.Invoke();
    }

    private void BeginPeriod(PomodoroState state)
    {
        State = state;
        Total = state == PomodoroState.Work ? WorkDuration : BreakDuration;
        _stopwatch.Restart();
    }
}

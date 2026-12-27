namespace Terra.Play.Loading;

/// <summary>
/// Does a long work in turns: <see cref="Go"/> once in each picture, or <see cref="Finish"/> for all at once. Both do the
/// same steps in the same order.
/// </summary>
/// <param name="steps">The work.</param>
/// <param name="clock">The seconds of now.</param>
public sealed class StepRun(IEnumerable<WorkStep> steps, Func<double> clock) : IDisposable
{
    private readonly IEnumerator<WorkStep> _steps = steps.GetEnumerator();
    private Task? _wait;
    private bool _isDone;

    /// <summary>A step ended, with its seconds. The time of a <see cref="WorkStep.Wait"/> does not count.</summary>
    public event Action<WorkStep, double>? Ended;

    /// <summary>The next step waits for another thread.</summary>
    public bool IsWaiting => _wait is { IsCompleted: false };

    /// <summary>
    /// Works for about this time. One step is never cut, so the longest one decides how long a picture stands still. It is
    /// true when all is done.
    /// </summary>
    public bool Go(double seconds)
    {
        var end = clock() + seconds;
        while (!_isDone && !IsWaiting)
        {
            Next();
            if (clock() >= end)
            {
                break;
            }
        }
        return _isDone;
    }

    /// <summary>Does all that is left, and waits for the other threads.</summary>
    /// <param name="between">While this thread waits, another one can need it. This helps it.</param>
    public void Finish(Action between)
    {
        while (!_isDone)
        {
            while (_wait is { IsCompleted: false } wait)
            {
                between();
                Task.WaitAny([wait], 1);
            }
            Next();
        }
    }

    public void Dispose() => _steps.Dispose();

    private void Next()
    {
        // An error of the other thread belongs to the caller.
        _wait?.GetAwaiter().GetResult();
        _wait = null;
        var from = clock();
        if (!_steps.MoveNext())
        {
            _isDone = true;
            return;
        }
        _wait = _steps.Current.Wait;
        Ended?.Invoke(_steps.Current, clock() - from);
    }
}

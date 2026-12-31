namespace Terra.Play.Inspect;

/// <summary>The times of the pictures of the last seconds. It has a fixed size, so it makes no garbage.</summary>
public sealed class FrameLog
{
    public const double Window = 5;

    // Five seconds at 240 pictures each second.
    private const int Most = 1_200;

    private readonly double[] _times = new double[Most];
    private readonly double[] _sorted = new double[Most];
    private int _next;
    private int _count;

    public void Add(double seconds)
    {
        _times[_next] = seconds;
        _next = (_next + 1) % Most;
        _count = Math.Min(Most, _count + 1);
    }

    public void Clear() => (_next, _count) = (0, 0);

    /// <summary>The pictures each second, the same of the slowest 1%, and the longest picture in milliseconds.</summary>
    public (double Fps, double Slowest, double Longest) Read()
    {
        var (total, taken) = (0d, 0);
        while (taken < _count && total < Window)
        {
            var time = _times[(_next - 1 - taken + Most) % Most];
            (_sorted[taken++], total) = (time, total + time);
        }
        if (total <= 0)
        {
            return (0, 0, 0);
        }
        Array.Sort(_sorted, 0, taken);
        var worst = Math.Max(1, taken / 100);
        var slow = 0d;
        for (var i = taken - worst; i < taken; i++)
        {
            slow += _sorted[i];
        }
        return (taken / total, worst / slow, _sorted[taken - 1] * 1000);
    }
}

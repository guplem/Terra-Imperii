using System.Globalization;

namespace Terra.Play.Loading;

/// <summary>
/// How much of a loading is done, from 0 to 1. It learns how long each part takes on this computer, so it moves evenly from the
/// second time on. It never goes back, and only <see cref="End"/> makes it full.
/// </summary>
public sealed class LoadingBar
{
    /// <summary>The rules of the new city. Another thread makes or opens them.</summary>
    public const string Rules = "rules";

    /// <summary>The old city goes away.</summary>
    public const string Old = "old";

    /// <summary>The ground, the water and the plants.</summary>
    public const string Land = "land";

    /// <summary>The buildings, the people and the panels.</summary>
    public const string City = "city";

    /// <summary>The first pictures, below the curtain. They make the shaders ready.</summary>
    public const string Picture = "picture";

    // A part that takes longer than the last time comes near to its end, and never to it.
    private const double Even = 0.8;
    private const double MostSeconds = 600;

    // The share of the last time in what the bar knows. One slow start must not change all.
    private const double New = 0.6;

    /// <summary>The parts in their order.</summary>
    public static readonly IReadOnlyList<string> Parts = [Rules, Old, Land, City, Picture];

    // Measured on a laptop with Intel Arc. They count only the first time.
    private static readonly double[] Usual = [1.2, 0.3, 2.5, 1.5, 1];

    private readonly double[] _expected;
    private readonly bool[] _isKnown = new bool[Parts.Count];
    private readonly double[] _passed = new double[Parts.Count];
    private int _part;

    /// <param name="memory">The <see cref="Memory"/> of the last loading, or an empty text.</param>
    public LoadingBar(string memory)
    {
        _expected = [.. Usual];
        foreach (var word in memory.Split(' '))
        {
            if (word.Split('=') is [var name, var text] && Parts.ToList().IndexOf(name) is >= 0 and var part
                && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) && seconds is >= 0 and <= MostSeconds)
            {
                // A part with no time would jump.
                (_expected[part], _isKnown[part]) = (Math.Max(seconds, 0.02), true);
            }
        }
    }

    public double Share { get; private set; }

    /// <summary>What the next bar must know.</summary>
    public string Memory => string.Join(' ', Parts.Select((part, i) => string.Create(CultureInfo.InvariantCulture, $"{part}={Learned(i):F2}")));

    /// <summary>The work goes on with this part. An earlier part changes nothing.</summary>
    public void Enter(string part)
    {
        _part = Math.Max(_part, Parts.ToList().IndexOf(part));
        Follow();
    }

    /// <summary>So many seconds passed.</summary>
    public void Pass(double seconds)
    {
        _passed[_part] += seconds;
        Follow();
    }

    /// <summary>All is ready.</summary>
    public void End() => Share = 1;

    // The first city of a program has no old city. That says nothing about the next time.
    private double Learned(int part) => _passed[part] == 0 ? _expected[part]
        : _isKnown[part] ? (_passed[part] * New) + (_expected[part] * (1 - New))
        : _passed[part];

    private void Follow()
    {
        if (Share >= 1)
        {
            return;
        }
        var way = _passed[_part] / _expected[_part];
        var done = way < Even ? way : 1 - ((1 - Even) * Math.Exp(-(way - Even) / (1 - Even)));
        Share = Math.Max(Share, Math.Min(0.999, (_expected[.._part].Sum() + (_expected[_part] * done)) / _expected.Sum()));
    }
}

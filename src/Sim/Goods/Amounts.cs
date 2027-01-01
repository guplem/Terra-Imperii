using Terra.Sim.Saves;

namespace Terra.Sim.Goods;

/// <summary>A number for each good. It never changes: <see cref="With"/> gives a new one.</summary>
public sealed class Amounts : IEquatable<Amounts>
{
    [ByName(typeof(Good))]
    private readonly int[] _of;

    private Amounts(int[] of) => _of = of;

    public static Amounts Empty { get; } = new(new int[GoodKinds.Count]);

    public int this[Good good] => _of[(int)good];

    public int Total => _of.Sum();

    public static Amounts Of(params (Good Good, int Amount)[] items) =>
        items.Aggregate(Empty, (all, item) => all.With(item.Good, item.Amount));

    public Amounts With(Good good, int change)
    {
        var next = (int[])_of.Clone();
        next[(int)good] += change;
        ArgumentOutOfRangeException.ThrowIfNegative(next[(int)good], good.ToString());
        return new(next);
    }

    public Amounts Times(int count) => new([.. _of.Select(amount => amount * count)]);

    /// <summary>One of so many equal parts. The rest is lost.</summary>
    public Amounts Part(int parts) => new([.. _of.Select(amount => amount / parts)]);

    public Amounts Plus(Amounts other) => new([.. _of.Select((amount, good) => amount + other._of[good])]);

    public Amounts Minus(Amounts other) => new([.. _of.Select((amount, good) => amount - other._of[good])]);

    public bool Equals(Amounts? other) => other != null && _of.AsSpan().SequenceEqual(other._of);

    public override bool Equals(object? obj) => Equals(obj as Amounts);

    public override int GetHashCode() => _of.Aggregate(17, (all, amount) => (all * 31) + amount);

    public override string ToString() =>
        string.Join(' ', GoodKinds.All.Where(good => this[good] != 0).Select(good => $"{good}:{this[good]}"));
}

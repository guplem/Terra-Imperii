using Terra.Sim.Goods;

namespace Terra.Play.Goods;

/// <summary>The goods that the player wants to see all the time. They stand alone at the end of the top bar.</summary>
public sealed class PinnedGoods
{
    public const int Most = 3;

    private readonly List<Good> _goods = [];

    public PinnedGoods()
        : this("")
    {
    }

    /// <param name="state">The <see cref="State"/> of a save. A name that this game does not know has no place.</param>
    public PinnedGoods(string state)
    {
        foreach (var name in state.Split(','))
        {
            if (GoodKinds.All.FirstOrDefault(good => $"{good}" == name) is var good and not Good.None && !_goods.Contains(good))
            {
                Toggle(good);
            }
        }
    }

    public IReadOnlyList<Good> Goods => _goods;

    public bool IsFull => _goods.Count >= Most;

    public string State => string.Join(',', _goods);

    public bool Has(Good good) => _goods.Contains(good);

    /// <summary>Puts a good in the bar, or takes it away. It is false when there is no place for it.</summary>
    public bool Toggle(Good good)
    {
        if (_goods.Remove(good))
        {
            return true;
        }
        if (IsFull || BarGroups.IsAlone(BarGroups.Of(good)))
        {
            return false;
        }
        _goods.Add(good);
        return true;
    }
}

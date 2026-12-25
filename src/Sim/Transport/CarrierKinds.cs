using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Paths;

namespace Terra.Sim.Transport;

/// <summary>Everything that carries goods and is no person: carts today, and later animals and boats.</summary>
public enum CarrierType : byte
{
    HandCart,
}

public enum Puller : byte
{
    /// <summary>The leader pulls it, so a strong body goes faster, and both hands are on the poles.</summary>
    Person,
}

/// <summary>One row of the table of carriers.</summary>
/// <param name="Loads">The load, as a number of full loads of a very strong person.</param>
/// <param name="Pace">The speed with no load, in percent of the speed of the one who pulls.</param>
/// <param name="Travel">Where it can go: each kind of travel has its own ways.</param>
/// <param name="Puller">Who leads or pulls it.</param>
/// <param name="Eats">Its food, or None.</param>
/// <param name="Rest">The role of the building where it belongs. Each ready one has a carrier of this row.</param>
/// <param name="Pole">From the leader to the middle of the carrier, in millimetres.</param>
public sealed record CarrierKind(int Loads, int Pace, Travel Travel, Puller Puller, Good Eats, Role Rest, int Pole)
{
    /// <summary>The most units of a good.</summary>
    public int Capacity(Good good) => Loads * GoodKinds.Of(good).MostInLoad;
}

/// <summary>The table of the carriers. A people says in its own table which ones it has.</summary>
public static class CarrierKinds
{
    private static readonly CarrierKind[] Kinds =
    [
        // HandCart: two wheels and two poles
        new(4, 90, Travel.Wheels, Puller.Person, Good.None, Role.Store, 1_400),
    ];

    public static CarrierKind Of(CarrierType type) => Kinds[(int)type];
}

using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;

namespace Terra.Sim.Transport;

/// <summary>Everything that carries goods and is no person: carts and animals today, and later boats.</summary>
public enum CarrierType : byte
{
    HandCart,

    /// <summary>A donkey with a pack saddle. It goes where people go, so also over hills and through a wood.</summary>
    Donkey,

    /// <summary>Two oxen under one yoke, with a heavy cart.</summary>
    OxCart,
}

public enum Puller : byte
{
    /// <summary>The leader pulls it, so a strong body goes faster, and both hands are on the poles.</summary>
    Person,

    /// <summary>An animal, and the leader walks beside its head. It gets a <see cref="Beast"/>.</summary>
    Animal,
}

/// <summary>
/// The place of an animal at its stable, in millimetres from the middle of the building. "Aside" goes to the right of
/// somebody who looks at the front, and "ahead" goes out of the front. `art/buildings/stable.py` has the same places.
/// </summary>
/// <param name="wheels">Where the carrier stands outside.</param>
/// <param name="leader">Where the leader stands then.</param>
/// <param name="bed">Where the animal eats and sleeps, below the roof.</param>
public sealed class Stall((int Aside, int Ahead) wheels, (int Aside, int Ahead) leader, (int Aside, int Ahead) bed)
{
    public (int Aside, int Ahead) Wheels => wheels;

    public (int Aside, int Ahead) Leader => leader;

    public (int Aside, int Ahead) Bed => bed;
}

/// <summary>One row of the table of carriers.</summary>
/// <remarks>It is a class and not a record, because a record is a part of the saves.</remarks>
/// <param name="loads">The load, as a number of full loads of a very strong person.</param>
/// <param name="pace">The speed with no load, in percent of the speed of the one who pulls.</param>
/// <param name="travel">Where it can go: each kind of travel has its own ways.</param>
/// <param name="puller">Who leads or pulls it.</param>
/// <param name="eats">Its food, or None.</param>
/// <param name="rest">The role of the building where it belongs. Each ready one has a carrier of this row.</param>
/// <param name="pole">From the leader to the middle of the carrier, in millimetres.</param>
public sealed class CarrierKind(int loads, int pace, Travel travel, Puller puller, Good eats, Role rest, int pole)
{
    public int Loads => loads;

    public int Pace => pace;

    public Travel Travel => travel;

    // The steps of a person with a load, in millimetres for each tick.
    private const int Stroll = 130;

    public Puller Puller => puller;

    public Good Eats => eats;

    public Role Rest => rest;

    public int Pole => pole;

    /// <summary>The leader walks so far to the left of the line of the carrier, beside the animal.</summary>
    public int Side { get; init; }

    /// <summary>What a full load takes from the speed, in percent.</summary>
    public int Drag { get; init; } = 40;

    /// <summary>From the middle of the carrier to the middle of its animals.</summary>
    public int Yoke { get; init; }

    public int Animals { get; init; }

    /// <summary>Its place at the stable, or null for a cart that people pull.</summary>
    public Stall? Stall { get; init; }

    /// <summary>From the leader to the middle of the carrier in a straight line.</summary>
    public int Apart => Side == 0 ? Pole : (int)WholeMath.Root(((long)Pole * Pole) + ((long)Side * Side));

    /// <summary>The ticks for the way between the leader and the bed and back, with one load. The poles of a hand cart are beside its bed.</summary>
    public int Carry => Side == 0 ? 0 : Apart * 2 / Stroll;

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

        // Donkey: a bag on each side
        new(3, 95, Travel.Feet, Puller.Animal, Good.Straw, Role.Stable, 1_600)
        {
            Side = 400,
            Drag = 10,
            Animals = 1,
            Stall = new((-3_100, 5_300), (-1_500, 4_900), (-3_100, -700)),
        },

        // OxCart: the leader walks beside the neck of the left ox
        new(12, 75, Travel.Wheels, Puller.Animal, Good.Straw, Role.Stable, 3_200)
        {
            Side = 1_250,
            Drag = 15,
            Yoke = 2_400,
            Animals = 2,
            Stall = new((2_900, 8_300), (1_650, 5_100), (2_900, -300)),
        },
    ];

    public static CarrierKind Of(CarrierType type) => Kinds[(int)type];
}

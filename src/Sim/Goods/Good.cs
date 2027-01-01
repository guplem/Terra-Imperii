using System.Collections.Immutable;
using Terra.Sim.Civilizations;
using Terra.Sim.Moods;

namespace Terra.Sim.Goods;

public enum Good : byte
{
    None,
    Wood,
    Stone,
    Grain,
    Flour,
    Bread,
    Water,

    // The tools. Each kind with its material is one good, and its row says what it does.
    StoneAxe,
    StonePick,
    WoodSpade,
    WoodFieldTools,
    StoneFieldTools,

    // The arms. A weapon is the load of one hand, and a shield takes the place of the tool.
    Spear,
    Sword,
    Sling,
    Shield,

    Wool,

    /// <summary>A warm tunic and a cloak for one person.</summary>
    Clothes,

    /// <summary>Berries, and the fruit of wild trees.</summary>
    Berries,

    /// <summary>What the land gives in spring: early leaves, roots and eggs.</summary>
    Greens,

    /// <summary>Dry high grass or reeds, for roofs and walls.</summary>
    Straw,

    /// <summary>Soft wet earth for pots, ovens and bricks.</summary>
    Clay,

    /// <summary>A jar of burned clay with a lid. Food stays good in it.</summary>
    Pot,

    /// <summary>From wild animals. It stays good only for some time.</summary>
    Meat,

    // The spears of the hunt. A hunter needs a free hand for the meat, so they are tools and no arms.
    WoodSpear,
    StoneSpear,

    /// <summary>The weapon of a hamlet: a pole with a point that the fire made hard. The last weapon is the weakest one.</summary>
    HardenedSpear,

    /// <summary>A stone with flat sides, as large as one person can carry. A small stone is no help in a wall of them.</summary>
    Block,
    /// <summary>Burned clay for walls and roofs. One unit has some bricks and some tiles.</summary>
    Bricks,

    // The metal of a people, such as the iron of Rome. Another people can say another word for it.
    /// <summary>Heavy rock with metal in it, from a mine.</summary>
    Ore,

    /// <summary>Wood that burned slowly under earth. Only its fire is hot enough to melt ore.</summary>
    Charcoal,

    /// <summary>A bar that a smith works on.</summary>
    Metal,

    MetalAxe,
    MetalPick,
    MetalSpade,
    MetalFieldTools,

    /// <summary>A bowl from the pot of a family: one or two foods, cooked with water. It stays in the home.</summary>
    Stew,
}

/// <summary>How the homes keep a good.</summary>
public enum HomeUse : byte
{
    None,

    /// <summary>Food that is ready to eat. A home has it for one day.</summary>
    EachDay,

    /// <summary>Food that a home takes only while the city has nothing better.</summary>
    WorseTimes,

    /// <summary>Food that the land gives only for some time. A home has a little of it beside the daily food.</summary>
    Fresh,

    /// <summary>It burns in the fire, so a home fills up in autumn.</summary>
    Winter,

    /// <summary>A thing for the house. A home takes one and keeps it.</summary>
    Kept,
}

/// <summary>What a good is for. The screen joins the goods of a group, and a store can keep more of one group than of another.</summary>
public enum GoodGroup : byte
{
    None,

    /// <summary>People eat or drink it.</summary>
    Food,

    /// <summary>The builders use it.</summary>
    Building,

    /// <summary>A workshop makes something else from it.</summary>
    Raw,

    /// <summary>A person has it for a long time: tools and clothes.</summary>
    Tools,

    Arms,

    /// <summary>It makes a home or a store better, and nobody works with it.</summary>
    House,
}

/// <summary>What a soldier does with a good.</summary>
public enum Arm : byte
{
    None,
    Weapon,
    Shield,
}

/// <summary>What it is to eat a good.</summary>
/// <param name="feeds">The food in one unit. An adult uses up <see cref="Living.Needs.FoodPerDay"/> in a day.</param>
/// <param name="cause">The word for it in the reasons of the mood.</param>
/// <param name="mood">What it adds to the mood. People eat the food with the best mood first.</param>
public sealed class Meal(int feeds, MoodCause cause, int mood)
{
    public int Feeds => feeds;

    public MoodCause Cause => cause;

    public int Mood => mood;
}

/// <summary>A good that grows in the fields.</summary>
/// <param name="peoples">The peoples whose farms grow it. With no name, it is for all who have no crop of their own.</param>
public sealed class Crop(params ImmutableArray<Civilization> peoples)
{
    public ImmutableArray<Civilization> Peoples => peoples;
}

/// <summary>What a good is like. All rules read it from here, so a new good is one new row.</summary>
/// <remarks>It is a class and not a record, because a record is a part of the saves: each new column would need a step there.</remarks>
/// <param name="weight">The weight of one unit, in kilograms.</param>
/// <param name="hands">The hands that a load of it needs.</param>
/// <param name="mostInLoad">The most units in one load, for a very strong person.</param>
/// <param name="stored">A store keeps it. Water stays at the well.</param>
public sealed class GoodKind(int weight, int hands, int mostInLoad, bool stored)
{
    public int Weight => weight;

    public int Hands => hands;

    public int MostInLoad => mostInLoad;

    public bool Stored => stored;

    public GoodGroup Group { get; init; }

    /// <summary>The special store that keeps it is the one for this group. The flour and the pots lie with the food, and the clothes with neither tools nor arms.</summary>
    public GoodGroup Shelf { get => _shelf ?? Group; init => _shelf = value; }

    private readonly GoodGroup? _shelf;

    /// <summary>What one unit is worth. A full load of each good is worth about the same, so both hands are full on both ways.</summary>
    public int Price { get; init; } = 1;

    /// <summary>What a family pays for one unit, in coins, in a city with coins. With 0, nobody sells it to a family.</summary>
    public int HomePrice { get; init; }

    /// <summary>Neighbors offer it, ask for it and give it as a present.</summary>
    public bool IsTraded { get; init; }

    /// <summary>Null for a good that nobody eats.</summary>
    public Meal? Meal { get; init; }

    public HomeUse Home { get; init; }

    /// <summary>Null for a good that does not grow in a field.</summary>
    public Crop? Crop { get; init; }

    public Arm Arm { get; init; }

    /// <summary>Null for a good that is no tool.</summary>
    public ToolKind? Tool { get; init; }

    /// <summary>It comes only for some time in the year. A store takes a little of it, and then people do other work.</summary>
    public bool IsFresh => Home == HomeUse.Fresh;

    /// <summary>In a store, one unit makes room for so many more units of each fresh food.</summary>
    public int KeepsFresh { get; init; }

    /// <summary>
    /// Nobody needs it, and it makes life nicer. A family buys it from its savings, in the order of <see cref="PeopleKind.Comforts"/>.
    /// </summary>
    public bool IsComfort { get; init; }

    /// <summary>People take it from a store and put it on.</summary>
    public bool IsWorn { get; init; }
}

public static class GoodKinds
{
    private static readonly GoodKind[] Kinds =
    [
        new(0, 0, 0, false),

        // Wood: a log
        new(20, 2, 2, true) { Group = GoodGroup.Building, Price = 6, HomePrice = 8, IsTraded = true, Home = HomeUse.Winter },

        // Stone: small stones in a basket
        new(10, 2, 2, true) { Group = GoodGroup.Building, Price = 7, IsTraded = true },

        // Grain: a sack. It gives more as bread than as porridge.
        new(15, 1, 3, true) { Group = GoodGroup.Food, Price = 4, HomePrice = 12, IsTraded = true, Meal = new(500, MoodCause.Porridge, -5), Home = HomeUse.WorseTimes, Crop = new() },

        // Flour: a sack
        new(15, 1, 3, true) { Group = GoodGroup.Raw, Shelf = GoodGroup.Food, Price = 4 },

        // Bread: a loaf, in a basket
        new(1, 1, 12, true) { Group = GoodGroup.Food, HomePrice = 4, IsTraded = true, Meal = new(150, MoodCause.Bread, 10), Home = HomeUse.EachDay },

        // Water: a jar
        new(12, 1, 2, false) { Group = GoodGroup.Food },

        // The tools. An axe and a pick begin with a head of stone, because wood cuts no tree and breaks no rock.
        new(4, 1, 1, true) { Group = GoodGroup.Tools, Price = 15, Tool = new(ToolUse.Axe, Good.Stone, 100, 8) },
        new(4, 1, 1, true) { Group = GoodGroup.Tools, Price = 15, Tool = new(ToolUse.Pick, Good.Stone, 100, 8) },
        new(3, 1, 1, true) { Group = GoodGroup.Tools, Price = 8, Tool = new(ToolUse.Spade, Good.Wood, 70, 4) },
        new(3, 1, 1, true) { Group = GoodGroup.Tools, Price = 8, Tool = new(ToolUse.Field, Good.Wood, 70, 4) },
        new(4, 1, 1, true) { Group = GoodGroup.Tools, Price = 15, Tool = new(ToolUse.Field, Good.Stone, 100, 8) { IsByHand = false } },

        // Spear, sword, sling and shield: only a training ground keeps the arms.
        new(2, 1, 1, false) { Group = GoodGroup.Arms, Arm = Arm.Weapon },
        new(1, 1, 1, false) { Group = GoodGroup.Arms, Arm = Arm.Weapon },
        new(1, 1, 1, false) { Group = GoodGroup.Arms, Arm = Arm.Weapon },
        new(6, 1, 1, false) { Group = GoodGroup.Arms, Arm = Arm.Shield },

        // Wool: a bundle
        new(5, 1, 6, true) { Group = GoodGroup.Raw },

        // Clothes: a folded set
        new(4, 1, 6, true) { Group = GoodGroup.Tools, Shelf = GoodGroup.House, HomePrice = 40, IsWorn = true, IsComfort = true },

        // Berries and greens: a bowl, in a basket
        new(2, 1, 6, true) { Group = GoodGroup.Food, Price = 2, HomePrice = 8, IsTraded = true, Meal = new(300, MoodCause.Berries, 10), Home = HomeUse.Fresh },
        new(2, 1, 6, true) { Group = GoodGroup.Food, Price = 2, HomePrice = 8, IsTraded = true, Meal = new(300, MoodCause.Greens, 8), Home = HomeUse.Fresh },

        // Straw: a bundle
        new(5, 2, 4, true) { Group = GoodGroup.Building, Price = 3, IsTraded = true },

        // Clay: wet lumps in a basket
        new(10, 2, 2, true) { Group = GoodGroup.Building, Price = 6, IsTraded = true },

        // Pot
        new(4, 2, 2, true) { Group = GoodGroup.House, Shelf = GoodGroup.Food, Price = 7, HomePrice = 16, IsTraded = true, Home = HomeUse.Kept, KeepsFresh = 3, IsComfort = true },

        // Meat: a piece in the skin. A whole deer lies over one shoulder.
        new(2, 1, 12, true) { Group = GoodGroup.Food, Price = 2, HomePrice = 12, IsTraded = true, Meal = new(300, MoodCause.Meat, 10), Home = HomeUse.Fresh, IsComfort = true },

        // The spears of the hunt: a pointed pole, and one with a head of flint
        new(2, 1, 1, true) { Group = GoodGroup.Tools, Price = 8, Tool = new(ToolUse.Spear, Good.Wood, 70, 4) { Hits = 50 } },
        new(2, 1, 1, true) { Group = GoodGroup.Tools, Price = 15, Tool = new(ToolUse.Spear, Good.Stone, 100, 8) { Hits = 67, IsByHand = false } },

        // The hardened spear: an arm, so only a place to train keeps it
        new(2, 1, 1, false) { Group = GoodGroup.Arms, Arm = Arm.Weapon },

        // Block: a normal adult lifts 45 kg, and each load of a cart goes through the hands. So a heavier one would never move.
        new(30, 2, 1, true) { Group = GoodGroup.Building, Price = 14, IsTraded = true },
        // Bricks and tiles: a small stack on a board
        new(6, 2, 4, true) { Group = GoodGroup.Building, Price = 4, IsTraded = true },

        // Ore: heavy lumps in a basket
        new(10, 2, 2, true) { Group = GoodGroup.Raw, Shelf = GoodGroup.Building, Price = 7, IsTraded = true },

        // Charcoal: light black pieces in a basket
        new(4, 2, 6, true) { Group = GoodGroup.Raw, Shelf = GoodGroup.Building, Price = 3, IsTraded = true },

        // Metal: one bar. It has the work of four people in it.
        new(8, 1, 2, true) { Group = GoodGroup.Raw, Shelf = GoodGroup.Building, Price = 14, IsTraded = true },

        // The tools of metal. Only a smith makes them, with a handle from a log.
        MetalTool(ToolUse.Axe),
        MetalTool(ToolUse.Pick),
        MetalTool(ToolUse.Spade),
        MetalTool(ToolUse.Field),

        // Stew: a bowl. Its mood comes on top of the food that is in it: see Supper.
        new(1, 1, 10, false) { Group = GoodGroup.Food, Meal = new(100, MoodCause.WarmMeal, 5) },
    ];

    private static GoodKind MetalTool(ToolUse use) =>
        new(4, 1, 1, true) { Group = GoodGroup.Tools, Price = 30, Tool = new(use, Good.Metal, 140, 20) { Handle = Good.Wood, IsByHand = false } };

    /// <summary>The number of rows, with <see cref="Good.None"/>.</summary>
    public static int Count => Kinds.Length;

    /// <summary>Each good, without <see cref="Good.None"/>. A loop over it makes no object.</summary>
    public static ImmutableArray<Good> All { get; } = [.. Enumerable.Range(1, Kinds.Length - 1).Select(good => (Good)good)];

    /// <summary>All that people eat, the best one first.</summary>
    public static ImmutableArray<Good> Foods { get; } = [.. All.Where(good => Of(good).Meal != null).OrderByDescending(good => Of(good).Meal!.Mood)];

    /// <summary>The same with the plainest one first: the one that gives the least joy. Equal ones keep the order of the table.</summary>
    public static ImmutableArray<Good> PlainFoods { get; } = [.. All.Where(good => Of(good).Meal != null).OrderBy(good => Of(good).Meal!.Mood)];

    public static ImmutableArray<Good> Traded { get; } = [.. All.Where(good => Of(good).IsTraded)];

    /// <summary>What a person can put on.</summary>
    public static ImmutableArray<Good> Worn { get; } = [.. All.Where(good => Of(good).IsWorn)];

    /// <summary>The weapons, the best one first: the order of the names.</summary>
    public static ImmutableArray<Good> Weapons { get; } = [.. All.Where(IsWeapon)];

    public static ImmutableArray<Good> Shields { get; } = [.. All.Where(IsShield)];

    /// <summary>The tools, the best one of each use first.</summary>
    public static ImmutableArray<Good> Tools { get; } = [.. All.Where(IsTool).OrderByDescending(good => Of(good).Tool!.Speed).ThenBy(good => good)];

    private static readonly ImmutableArray<Good>[] ByUse = [.. Enum.GetValues<ToolUse>().Select(use => Tools.Where(tool => Of(tool).Tool!.Use == use).ToImmutableArray())];

    /// <summary>The tools for this work, the best one first.</summary>
    public static ImmutableArray<Good> ToolsFor(ToolUse use) => ByUse[(int)use];

    public static GoodKind Of(Good good) => Kinds[(int)good];

    /// <summary>What the farms of a people grow.</summary>
    public static Good CropOf(Civilization people)
    {
        var shared = Good.None;
        foreach (var good in All)
        {
            if (Of(good).Crop is not { } crop)
            {
                continue;
            }
            if (crop.Peoples.Contains(people))
            {
                return good;
            }
            shared = crop.Peoples.IsEmpty && shared == Good.None ? good : shared;
        }
        return shared;
    }

    public static bool IsTool(Good good) => Of(good).Tool is not null;

    /// <summary>A weapon or a shield.</summary>
    public static bool IsArm(Good good) => Of(good).Arm != Arm.None;

    public static bool IsWeapon(Good good) => Of(good).Arm == Arm.Weapon;

    /// <summary>It takes the place of the tool in the hand.</summary>
    public static bool IsShield(Good good) => Of(good).Arm == Arm.Shield;
}

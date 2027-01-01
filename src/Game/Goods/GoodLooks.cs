using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;

namespace Terra.Game.Goods;

/// <summary>How the units of a good lie on each other.</summary>
internal enum Heap : byte
{
    /// <summary>In layers, each unit right above another one.</summary>
    Boxes,

    /// <summary>Along X, each one in the gap of two others.</summary>
    Logs,

    /// <summary>The foot of a sack stands between the necks of four others.</summary>
    Sacks,
}

/// <summary>
/// Everything that the player sees and hears of a good. The foot of the thing is at zero, and it lies along X.
/// </summary>
/// <param name="draw">Makes one piece from code.</param>
/// <param name="size">The room of one piece, with a little air around it. One layer is as high as Y.</param>
/// <param name="loose">The form of a pile on the ground.</param>
/// <param name="load">What a person carries.</param>
/// <param name="down">The sound when the hands take it or put it down.</param>
internal sealed class GoodLook(Action<Sculpt> draw, Vector3 size, Form loose, Load load, Sound down)
{
    private ArrayMesh? _mesh;

    public Action<Sculpt> Draw => draw;

    public Vector3 Size => size;

    public Form Loose => loose;

    public Load Load => load;

    public Sound Down => down;

    public Heap Heap { get; init; }

    /// <summary>The units that one piece stands for.</summary>
    public int Units { get; init; } = 1;

    /// <summary>The most turn of a piece around the up axis. Nobody sees the turn of a round thing.</summary>
    public float Turn { get; init; } = Mathf.Tau;

    /// <summary>The thing on a small button, when the piece of the world does not say enough there.</summary>
    public Action<Sculpt>? Photo { get; init; }

    /// <summary>How far the camera of the photo looks down.</summary>
    public float Tilt { get; init; } = 0.55f;

    public ArrayMesh Mesh => _mesh ??= Built(draw);

    public static ArrayMesh Built(Action<Sculpt> draw)
    {
        var sculpt = new Sculpt();
        draw(sculpt);
        return sculpt.Build();
    }
}

/// <summary>
/// One row for each good. A people can have its own row for a good, and then its city shows that one. A test finds a good
/// with no row.
/// </summary>
internal static class GoodLooks
{
    private const float Log = GoodMeshes.LogRadius * 2;
    private static readonly Vector3 Soft = new(0.52f, 0.47f, 0.46f);
    private static readonly Color Linen = new("dcc79b");
    private static readonly Color White = new("efe9da");

    private static readonly Dictionary<Good, GoodLook> Shared = new()
    {
        [Good.Wood] = new(GoodMeshes.Log, new(2.04f, Log, Log), new(5, 1, 5), Load.Log, Sound.LogDown) { Heap = Heap.Logs },
        [Good.Stone] = Heaped(GatheredMeshes.Stones, Load.StoneBasket, 2, Sound.StoneDown, GatheredMeshes.StoneSign),
        [Good.Block] = new(BlockMeshes.Block, BlockMeshes.Room, new(3, 2, 3), Load.Block, Sound.StoneDown) { Turn = 0.05f, Photo = BlockMeshes.Sign, Tilt = 0.35f },
        [Good.Clay] = Heaped(GatheredMeshes.Clay, Load.ClayBasket, 2, Sound.SackDown, GatheredMeshes.ClaySign),
        [Good.Berries] = Heaped(GatheredMeshes.Berries, Load.BerryBasket, 6, Sound.BasketDown, GatheredMeshes.BerrySign),
        [Good.Greens] = Heaped(GatheredMeshes.Greens, Load.GreensBasket, 6, Sound.BasketDown, GatheredMeshes.GreensSign),
        [Good.Straw] = new(GatheredMeshes.StrawBundle, new(1.12f, 0.32f, 0.36f), new(3, 2, 4), Load.Straw, Sound.SackDown) { Turn = 0.06f, Photo = GatheredMeshes.StrawSign, Tilt = 0.2f },

        // In the world both are a sack. On a small button, the two sacks would look the same.
        [Good.Grain] = Sack(Linen, new("e8b64c"), GoodMeshes.Ears),
        [Good.Flour] = Sack(White, new("fffdf4"), GoodSigns.FlourSack, 0.2f),
        [Good.Bread] = Basket(GoodMeshes.RomanBread, GoodSigns.Loaf, 0.25f),
        [Good.Water] = new(GoodMeshes.Jar, new(0.47f, 0.62f, 0.44f), new(3, 3, 1), Load.Amphora, Sound.JarDown) { Photo = GoodMeshes.Drop, Tilt = 0.2f },

        [Good.Pot] = new(PotMeshes.Pot, new(0.42f, 0.44f, 0.42f), new(3, 3, 1), Load.Amphora, Sound.JarDown) { Photo = PotMeshes.Sign, Tilt = 0.25f },

        // One pot for all the bowls of a supper. It stands at the fire of the home.
        [Good.Stew] = new(PotMeshes.Cooking, new(0.5f, 0.5f, 0.5f), new(3, 3, 1), Load.Amphora, Sound.JarDown) { Photo = PotMeshes.Stew, Tilt = 0.5f },

        // Bricks and tiles in each piece, because one fire makes both.
        [Good.Bricks] = new(BrickMeshes.Pile, new(0.5f, 0.26f, 0.36f), new(3, 2, 4), Load.Bricks, Sound.StoneDown) { Turn = 0.05f, Photo = BrickMeshes.Sign, Tilt = 0.4f },

        [Good.Ore] = Heaped(GatheredMeshes.Ore, Load.StoneBasket, 2, Sound.StoneDown, GatheredMeshes.OreSign),
        [Good.Charcoal] = Heaped(GatheredMeshes.Charcoal, Load.StoneBasket, 6, Sound.BasketDown, GatheredMeshes.CharcoalSign),
        [Good.Metal] = new(GatheredMeshes.Bar, new(0.5f, 0.09f, 0.16f), new(2, 3, 4), Load.Bricks, Sound.Tool) { Turn = 0.05f, Photo = GatheredMeshes.BarSign, Tilt = 0.4f },
        [Good.MetalAxe] = Tool(ToolMeshes.IronAxe, GoodSigns.IronAxe),
        [Good.MetalPick] = Tool(ToolMeshes.IronPick, GoodSigns.IronPick),
        [Good.MetalSpade] = Tool(ToolMeshes.IronSpade, GoodSigns.IronSpade),
        [Good.MetalFieldTools] = Tool(ToolMeshes.IronField, GoodSigns.IronFieldTools),

        [Good.Meat] = Heaped(HuntMeshes.Legs, Load.MeatBasket, 5, Sound.BasketDown, HuntMeshes.LegSign),

        // They have their own place in the hands, and they are no load.
        [Good.StoneAxe] = Tool(ToolMeshes.Axe, GoodSigns.StoneAxe),
        [Good.StonePick] = Tool(ToolMeshes.Pick, GoodSigns.StonePick),
        [Good.WoodSpade] = Tool(ToolMeshes.Spade, GoodSigns.WoodSpade),
        [Good.WoodFieldTools] = Tool(ToolMeshes.WoodField, GoodSigns.WoodFieldTools),
        [Good.StoneFieldTools] = Tool(ToolMeshes.StoneField, GoodSigns.StoneFieldTools),

        [Good.WoodSpear] = Long(HuntMeshes.WoodSpear, HuntMeshes.WoodSpearSign),
        [Good.StoneSpear] = Long(HuntMeshes.StoneSpear, HuntMeshes.StoneSpearSign),

        // The arms of a soldier. The body holds them, so they are no load either.
        [Good.Spear] = new(ArmMeshes.Spear, new(2, 0.055f, 0.2f), new(1, 10, 1), Load.None, Sound.Tool) { Turn = 0.03f, Photo = GoodSigns.Spears, Tilt = 0.2f },
        [Good.HardenedSpear] = Long(HuntMeshes.WoodSpear, GoodSigns.HardenedSpears),
        [Good.Sword] = new(ArmMeshes.Sword, new(0.76f, 0.055f, 0.24f), new(1, 3, 6), Load.None, Sound.Tool) { Turn = 0.12f, Photo = GoodSigns.Sword, Tilt = 0.2f },
        [Good.Sling] = new(ArmMeshes.Sling, new(0.42f, 0.045f, 0.28f), new(1, 3, 6), Load.None, Sound.Tool) { Turn = 0.12f, Photo = GoodSigns.Sling, Tilt = 0.2f },
        [Good.Shield] = new(ArmMeshes.Shield, new(0.74f, 0.085f, 0.74f), new(2, 1, 6), Load.None, Sound.Tool) { Turn = 0.12f, Tilt = 1.2f },

        [Good.Wool] = new(GoodMeshes.Bundle, Soft, new(3, 2, 2), Load.Sack, Sound.SackDown) { Turn = 0.12f, Photo = GoodSigns.WoolBall, Tilt = 0.2f },
        [Good.Clothes] = new(GoodMeshes.Folded, Soft, new(3, 2, 2), Load.Basket, Sound.SackDown) { Units = 5, Turn = 0.05f, Photo = GoodSigns.Tunic, Tilt = 0.2f },
    };

    private static readonly Dictionary<(Civilization, Good), GoodLook> Own = new()
    {
        [(Civilization.Egypt, Good.Bread)] = Basket(GoodMeshes.FlatBread, GoodMeshes.FlatLoaves),
    };

    /// <summary>The log of a tree, before any people has it. All logs have this size, because the trunks break into them.</summary>
    public static GoodLook Wood => Shared[Good.Wood];

    /// <summary>How this people makes the good. Always ask for the people, or its own row does nothing.</summary>
    public static GoodLook Of(Good good, Civilization people) => Own.TryGetValue((people, good), out var own) ? own
        : Shared.TryGetValue(good, out var look) ? look
        : throw new NotSupportedException($"{good} has no look. Give it a row in {nameof(GoodLooks)}.");

    private static GoodLook Tool(Action<Sculpt> draw, Action<Sculpt> photo) =>
        new(draw, ToolMeshes.Room, new(1, 3, 6), Load.None, Sound.Tool) { Turn = 0.04f, Photo = photo, Tilt = 0.2f };

    private static GoodLook Long(Action<Sculpt> draw, Action<Sculpt> photo) =>
        new(draw, HuntMeshes.Room, new(1, 5, 4), Load.None, Sound.Tool) { Turn = 0.02f, Photo = photo, Tilt = 0.2f };

    /// <summary>A sack of any crop or meal.</summary>
    /// <param name="content">The color of what the open neck shows.</param>
    private static GoodLook Sack(Color cloth, Color content, Action<Sculpt> photo, float tilt = 0.55f) =>
        new(sculpt => GoodMeshes.Sack(sculpt, cloth, content), Soft, new(3, 2, 2), Load.Sack, Sound.SackDown) { Heap = Heap.Sacks, Photo = photo, Tilt = tilt };

    /// <summary>A basket with many small things.</summary>
    private static GoodLook Heaped(Action<Sculpt> content, Load load, int units, Sound down, Action<Sculpt> photo) =>
        new(sculpt => GoodMeshes.Basket(sculpt, content), new(0.68f, 0.43f, 0.68f), new(3, 2, 2), load, down) { Units = units, Photo = photo, Tilt = 0.3f };

    /// <summary>A basket with six units of a food.</summary>
    private static GoodLook Basket(Action<Sculpt> content, Action<Sculpt> photo, float tilt = 0.55f) =>
        new(sculpt => GoodMeshes.Basket(sculpt, content), new(0.68f, 0.43f, 0.68f), new(3, 2, 2), Load.BreadBasket, Sound.BasketDown) { Units = 6, Photo = photo, Tilt = tilt };
}

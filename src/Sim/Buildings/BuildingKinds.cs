using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Money;

namespace Terra.Sim.Buildings;

public enum BuildingType : byte
{
    Hut,
    Store,
    WoodCamp,
    Quarry,
    Farm,
    Mill,
    Bakery,
    Well,
    Road,
    BrickHouse,
    Temple,
    Market,
    School,
    TrainingGround,
    Sheepfold,
    Weaver,
    Canal,
    Footbridge,
    GatherersCamp,
    ToolBench,
    Stable,

    // The first stage of Rome: mud, branches and straw.
    Shelter,
    FieldChest,
    ChoppingPlace,
    DugWell,
    Shrine,

    ClayPit,
    Potter,

    /// <summary>A dome of clay that bakes the bread.</summary>
    Oven,

    /// <summary>A roof of branches with a rack for spears and a pole for the game.</summary>
    HuntersCamp,

    /// <summary>Round arches on piers, wide enough for two carts.</summary>
    StoneBridge,

    /// <summary>Trodden ground with a post, a figure of straw and a rack for some spears.</summary>
    TrainingClearing,

    /// <summary>Trodden earth with a banner, where the city deals with its neighbors.</summary>
    Square,

    // The second stage of Rome: posts and beams, with mud between them.
    TimberHouse,
    TimberTemple,

    // The town of brick.
    /// <summary>A tall oven that burns bricks and tiles.</summary>
    Kiln,
    Warehouse,

    /// <summary>A large farm around a yard.</summary>
    EstateFarm,
}

public static class BuildingKinds
{
    private static readonly BuildingKind[] Kinds =
    [
        // Hut
        new(3, 3, Amounts.Of((Good.Wood, 8)), 60_000, 1_500) { Role = Role.Home, Stage = 1, Home = new(5, 0) },
        // Store
        new(5, 6, Amounts.Of((Good.Wood, 12), (Good.Stone, 4)), 100_000, 2_500)
        {
            Role = Role.Store,
            Stage = 2,
            Jobs = 6, // The city gives only some of them: see StoreWork.
            Pay = new(0, 0) { Bring = 7 },
            ShelfLimit = 80,
        },
        // WoodCamp
        new(5, 4, Amounts.Of((Good.Wood, 4)), 30_000, 3_000)
        {
            Role = Role.Wood,
            Stage = 2,
            Jobs = 3,
            Pay = new(2, 7),
            Skill = Skill.Woodcutting,
            Tool = ToolUse.Axe,
            Gathers = Good.Wood,
            OutputLimit = 30,
        },
        // Quarry
        new(6, 5, Amounts.Of((Good.Wood, 6)), 50_000, 6_000)
        {
            Role = Role.Stone,
            Stage = 2,
            Jobs = 3,
            Pay = new(2, 7),
            Skill = Skill.Quarrying,
            Tool = ToolUse.Pick,
            Recipes = [new(Deed.Dig, Amounts.Empty, Good.Stone, 1, 40_000)],
            OutputLimit = 12,
        },
        // Farm
        new(6, 5, Amounts.Of((Good.Wood, 5)), 30_000, 2_500)
        {
            Role = Role.Farm,
            Stage = 2,
            Jobs = 3,
            Pay = new(3, 6) { ForSeed = 25 },
            Skill = Skill.Farming,
            Tool = ToolUse.Field,
            Gathers = Good.Grain, // A people can have its own crop: see PeopleKind.Grow.
            MostPlots = 80, // Three people cannot work more. A larger field of an old save stays.
            OutputLimit = 40,
        },
        // Mill
        new(6, 5, Amounts.Of((Good.Wood, 8), (Good.Stone, 8)), 90_000, 2_500)
        {
            Role = Role.Mill,
            Stage = 2,
            Jobs = 1,
            Pay = new(4, 7),
            Skill = Skill.Milling,
            Recipes = [new(Deed.Grind, Amounts.Of((Good.Grain, 1)), Good.Flour, 1, 20_000)],
            OutputLimit = 12,
        },
        // Bakery
        new(6, 4, Amounts.Of((Good.Wood, 6), (Good.Stone, 8)), 80_000, 2_500)
        {
            Role = Role.Kitchen,
            Stage = 3,
            Jobs = 1,
            Pay = new(12, 5),
            Skill = Skill.Baking,
            Recipes = [new(Deed.Bake, Amounts.Of((Good.Flour, 1), (Good.Water, 1)), Good.Bread, 8, 30_000)],
            OutputLimit = 36,
        },
        // Well: the winch lifts a large bucket, which fills two jars. A second job would only take a pair of hands away, because a
        // city is seldom short of water.
        new(2, 2, Amounts.Of((Good.Stone, 6)), 40_000, 1_000)
        {
            Role = Role.Water,
            Stage = 2,
            Jobs = 1,
            Pay = new(4, 3),
            Recipes = [new(Deed.DrawWater, Amounts.Empty, Good.Water, 2, 8_000)],
            OutputLimit = 12,
        },
        // Road: one cell
        new(1, 1, Amounts.Of((Good.Stone, 1)), 3_000, 2_000) { Role = Role.Road, Stage = 2, Open = true },
        // BrickHouse
        new(5, 4, Amounts.Of((Good.Wood, 8), (Good.Stone, 12)), 120_000, 2_000) { Role = Role.Home, Stage = 3, Home = new(6, 20) },
        // Temple: a room for the god and its people. The price is large, so the joy is too.
        new(5, 6, Amounts.Of((Good.Wood, 8), (Good.Stone, 30)), 240_000, 2_500) { Role = Role.Temple, Stage = 4, Reach = 100, Guests = new(16, 25) },
        // Market
        new(5, 4, Amounts.Of((Good.Wood, 14), (Good.Stone, 6)), 80_000, 2_500) { Role = Role.Market, Stage = 3, Reach = 100, Counter = 80, Guests = new(12, 10) { Hosts = 4 } },
        // School: one lesson makes no good. It teaches the city.
        new(4, 4, Amounts.Of((Good.Wood, 12), (Good.Stone, 6)), 100_000, 2_000)
        {
            Role = Role.School,
            Stage = 2,
            Jobs = 1,
            // The teacher brings the goods alone, so a lesson takes little and lasts long.
            Recipes = [new(Deed.Teach, Amounts.Of((Good.Bread, 1), (Good.Wood, 1)), Good.None, 0, 480_000)],
            Batches = 8,
        },
        // TrainingGround: a yard with a fence, posts and wooden swords
        new(7, 6, Amounts.Of((Good.Wood, 14), (Good.Stone, 4)), 70_000, 1_500)
        {
            Role = Role.Training,
            Stage = 2,
            Jobs = 4,
            Skill = Skill.Fighting,
            Drill = new(
                8,
                Amounts.Of((Good.Spear, 4), (Good.Sword, 4), (Good.Sling, 4), (Good.Shield, 4)),

                // The spears of a clearing find a place here.
                Amounts.Of((Good.Spear, 12), (Good.Sword, 12), (Good.Sling, 12), (Good.Shield, 12), (Good.HardenedSpear, 8))) { SendsSoldiers = true },

            // The arms of wood and wool. A sword needs iron.
            Recipes =
            [
                new(Deed.Carve, Amounts.Of((Good.Wood, 1)), Good.Spear, 1, 60_000),
                new(Deed.Carve, Amounts.Of((Good.Wool, 1)), Good.Sling, 1, 40_000),
                new(Deed.Carve, Amounts.Of((Good.Wood, 1), (Good.Wool, 1)), Good.Shield, 1, 90_000),
            ],
        },
        // Sheepfold: one batch is the wool of one sheep, and only in spring.
        new(7, 6, Amounts.Of((Good.Wood, 10)), 50_000, 2_500)
        {
            Role = Role.Herd,
            Stage = 2,
            Jobs = 1,
            Pay = new(10, 10) { First = PayWay.Day },
            Skill = Skill.Herding,
            Recipes = [new(Deed.Shear, Amounts.Empty, Good.Wool, Flocks.WoolOfASheep, 12_000)],
            OutputLimit = 40,
        },
        // Weaver
        new(5, 4, Amounts.Of((Good.Wood, 10), (Good.Stone, 4)), 80_000, 2_500)
        {
            Role = Role.Weaver,
            Stage = 2,
            Jobs = 1,
            Pay = new(2, 8),
            Skill = Skill.Weaving,
            Recipes = [new(Deed.Weave, Amounts.Of((Good.Wool, 1)), Good.Clothes, 1, 20_000)],
            OutputLimit = 12,
        },
        // Canal: one cell. It takes no goods, only the work to dig it. Bare hands need much longer than a spade.
        new(1, 1, Amounts.Empty, 4_200, 1_000) { Role = Role.Canal, Stage = 1, Open = true },
        // Footbridge: two logs carry the boards of 2 m. Four builders need less than a minute and a half for a river of
        // 12 m. This is the time in which `DeckCrew` can carry each log and board to its place at a brisk walk.
        new(1, 1, Amounts.Of((Good.Wood, 2)), 50_000, 0)
        {
            Role = Role.Bridge,
            Stage = 1,
            Open = true,
            Deck = new(10, 1, 45, 700, false),

            // People carry each log back over the floor that gets shorter, so fewer of them can work at the same time.
            Down = 1_200,
        },
        // GatherersCamp: a roof of straw on posts, with baskets
        new(3, 3, Amounts.Of((Good.Wood, 2), (Good.Straw, 2)), 15_000, 2_500) { Role = Role.Gather, Stage = 1, Jobs = 2, Pay = new(1, 7) { IsForLoads = true } },
        // ToolBench: a thick log to work on, below a roof of straw. Somebody works here only while a tool is missing.
        new(3, 3, Amounts.Of((Good.Wood, 4), (Good.Straw, 2)), 25_000, 2_500)
        {
            Role = Role.Tools,
            Stage = 1,
            Jobs = 1,
            Pay = new(2, 7),
            Recipes = [ToolAtBench(Good.StoneAxe), ToolAtBench(Good.StonePick), ToolAtBench(Good.WoodSpade), ToolAtBench(Good.WoodFieldTools), ToolAtBench(Good.StoneFieldTools), ToolAtBench(Good.WoodSpear), ToolAtBench(Good.StoneSpear)],
            OutputLimit = 4,
        },
        // Stable: an open roof with a stall for a donkey and one for two oxen. It has no job: whoever carries takes the animals.
        new(5, 3, Amounts.Of((Good.Wood, 14), (Good.Stone, 4), (Good.Straw, 2)), 90_000, 1_500)
        {
            Role = Role.Stable,
            Stage = 2,
            Fodder = Amounts.Of((Good.Straw, 8)),
        },
        // Shelter: a long roof of straw on forked trunks. The logs and the stones lie beside it.
        new(5, 4, Amounts.Of((Good.Wood, 6), (Good.Straw, 4)), 45_000, 2_500)
        {
            Role = Role.Store,
            Stage = 1,
            Jobs = 4,
            Pay = new(0, 0) { Bring = 7 },
            ShelfLimit = 30,
            BuildersShelfLimit = 80,
        },
        // FieldChest: a chest of woven sticks beside the field
        new(3, 3, Amounts.Of((Good.Wood, 2)), 15_000, 2_500)
        {
            Role = Role.Farm,
            Stage = 1,
            Jobs = 2,
            Pay = new(3, 6) { ForSeed = 25 },
            Skill = Skill.Farming,
            Tool = ToolUse.Field,
            Gathers = Good.Grain,
            MostPlots = 40, // Two people cannot work more.
            OutputLimit = 15,
        },
        // ChoppingPlace: a block, a trunk on crossed branches, and a roof of bark
        new(3, 3, Amounts.Of((Good.Wood, 2)), 15_000, 3_000)
        {
            Role = Role.Wood,
            Stage = 1,
            Jobs = 2,
            Pay = new(2, 7),
            Skill = Skill.Woodcutting,
            Tool = ToolUse.Axe,
            Gathers = Good.Wood,
            OutputLimit = 20,
        },
        // DugWell: a hole with a ring of field stones
        new(2, 2, Amounts.Of((Good.Wood, 2), (Good.Stone, 4)), 40_000, 1_000)
        {
            Role = Role.Water,
            Stage = 1,
            Jobs = 1,
            Pay = new(4, 4),
            Recipes = [new(Deed.DrawWater, Amounts.Empty, Good.Water, 1, 8_000)],
            OutputLimit = 8,
        },
        // Shrine: a figure of oak below a roof of straw, and a stone for the gifts
        new(4, 4, Amounts.Of((Good.Wood, 6), (Good.Straw, 4), (Good.Stone, 4)), 60_000, 2_000) { Role = Role.Temple, Stage = 1, Reach = 60, Guests = new(9, 15) },
        // ClayPit: a shallow hole in the red ground, with a roof of straw for the wet clay
        new(5, 4, Amounts.Of((Good.Wood, 3), (Good.Straw, 2)), 20_000, 2_500)
        {
            Role = Role.Clay,
            Stage = 1,
            Jobs = 2,
            Pay = new(2, 3),
            Skill = Skill.Quarrying,
            Tool = ToolUse.Spade,
            Recipes = [new(Deed.Dig, Amounts.Empty, Good.Clay, 1, 12_000)],
            OutputLimit = 12,
        },
        // Potter: an open roof with a table, and a small kiln
        new(5, 4, Amounts.Of((Good.Wood, 4), (Good.Straw, 4), (Good.Clay, 6)), 50_000, 2_500)
        {
            Role = Role.Potter,
            Stage = 2,
            Jobs = 1,
            Pay = new(2, 9),
            Skill = Skill.Pottery,
            Recipes = [new(Deed.Shape, Amounts.Of((Good.Clay, 1)), Good.Pot, 1, 30_000)],
            OutputLimit = 6,
            LogTicks = Calendar.TicksPerDay / 4,
        },
        // Oven: a dome of clay below a roof of straw, with a table for the dough
        new(4, 4, Amounts.Of((Good.Wood, 4), (Good.Clay, 8)), 50_000, 2_500)
        {
            Role = Role.Kitchen,
            Stage = 2,
            Jobs = 1,
            Pay = new(12, 5),
            Skill = Skill.Baking,
            Recipes = [new(Deed.Bake, Amounts.Of((Good.Flour, 1), (Good.Water, 1)), Good.Bread, 8, 30_000)],
            OutputLimit = 24,
            LogTicks = Calendar.TicksPerDay / 4,
        },
        // HuntersCamp: a low roof of branches against a pole, open to the front
        new(4, 3, Amounts.Of((Good.Wood, 4), (Good.Straw, 2)), 20_000, 2_500)
        {
            Role = Role.Hunt,
            Stage = 1,
            Jobs = 2,
            Pay = new(6, 6),
            Skill = Skill.Hunting,
            Tool = ToolUse.Spear,
            Gathers = Good.Meat,
            OutputLimit = 20, // Two deer, or one wild pig.
        },
        // StoneBridge: the wood holds each new arch, so it comes back at the end. Four builders need over two days
        // for a river of 16 m. This is the time in which `DeckCrew` can lay each stone.
        new(2, 1, Amounts.Of((Good.Wood, 1), (Good.Stone, 4)), 450_000, 0)
        {
            Role = Role.Bridge,
            Stage = 4,
            Open = true,
            Deck = new(12, 2, 45, 700, true) { Style = DeckStyle.Arches },
            GivesBack = Amounts.Of((Good.Wood, 1)),
            Down = 1_350,
        },
        // TrainingClearing: a post, a figure of straw and a rack. Two logs of the price are the first spears.
        new(4, 4, Amounts.Of((Good.Wood, 5), (Good.Straw, 2)), 20_000, 1_500)
        {
            Role = Role.Training,
            Stage = 1,
            Jobs = 2,
            Skill = Skill.Fighting,
            Drill = new(2, Amounts.Of((Good.HardenedSpear, 2)), Amounts.Of((Good.HardenedSpear, 4))) { With = Good.HardenedSpear },
            Recipes = [new(Deed.Carve, Amounts.Of((Good.Wood, 1)), Good.HardenedSpear, 1, 40_000)],
        },
        // Square: a post with the cloth of the city in a foot of stone, and two benches. One thing of its pay is one walk to a neighbor.
        new(5, 5, Amounts.Of((Good.Wood, 3), (Good.Stone, 1)), 15_000, 1_500) { Role = Role.Square, Stage = 1, Jobs = 3, Pay = new(1, 25) { Bring = 5 } },
        // TimberHouse: a frame of beams on field stones, with a bed for each child too
        new(4, 4, Amounts.Of((Good.Wood, 12), (Good.Straw, 6), (Good.Stone, 4)), 90_000, 2_000) { Role = Role.Home, Stage = 2, Home = new(6, 8) },
        // TimberTemple: a room for the god behind four trunks, on a base of stones. It is between the shrine and the temple of stone in all.
        new(5, 5, Amounts.Of((Good.Wood, 14), (Good.Stone, 20), (Good.Clay, 8)), 150_000, 2_500) { Role = Role.Temple, Stage = 2, Reach = 80, Guests = new(12, 20) },
        // Kiln: a tall oven, and a roof where the wet bricks dry. One fire burns a whole stack, so a batch is four units.
        new(5, 5, Amounts.Of((Good.Wood, 6), (Good.Clay, 12)), 60_000, 2_500)
        {
            Role = Role.Kiln,
            Stage = 3,
            Jobs = 1,
            Pay = new(6, 9),
            Skill = Skill.Pottery,
            Recipes = [new(Deed.Shape, Amounts.Of((Good.Clay, 2)), Good.Bricks, 4, 30_000)],
            OutputLimit = 24,
            LogTicks = Calendar.TicksPerDay / 4,
        },
        // Warehouse: thick walls of brick keep the food dry, and a cart comes to its ramp
        new(6, 8, Amounts.Of((Good.Wood, 10), (Good.Bricks, 24)), 160_000, 2_500)
        {
            Role = Role.Store,
            Stage = 3,
            Jobs = 6,
            Pay = new(0, 0) { Bring = 7 },
            ShelfLimit = 160,
        },
        // EstateFarm: a house and a barn around a yard
        new(7, 6, Amounts.Of((Good.Wood, 10), (Good.Bricks, 20)), 150_000, 2_500)
        {
            Role = Role.Farm,
            Stage = 3,
            Jobs = 4,
            Pay = new(3, 6) { ForSeed = 25 },
            Skill = Skill.Farming,
            Tool = ToolUse.Field,
            Gathers = Good.Grain,
            MostPlots = 120, // One more person works half as much land again.
            OutputLimit = 60,
        },
    ];

    private static Recipe ToolAtBench(Good tool) => new(Deed.Carve, Amounts.Of((GoodKinds.Of(tool).Tool!.From, 1)), tool, 1, 40_000);

    /// <summary>The numbers of a building as these people make it.</summary>
    public static BuildingKind Of(BuildingType type, Civilization builders, int length = 0) => PeopleKinds.Of(builders).Of(type, length);

    /// <summary>It lies open on the ground, such as a road. This is the same for each people.</summary>
    public static bool IsOpen(BuildingType type) => Shared(type).Open;

    /// <summary>What the building is for the city.</summary>
    public static Role RoleOf(BuildingType type) => Shared(type).Role;

    /// <summary>The simplest building of the role in the shared table.</summary>
    internal static BuildingType Simplest(Role role) => First[(int)role];

    // The search for a canal asks at each cell, so each answer is made once.
    private static readonly BuildingType[] First = [.. Enum.GetValues<Role>()
        .Select(role => Enum.GetValues<BuildingType>().Where(type => RoleOf(type) == role).OrderBy(type => Shared(type).Stage).FirstOrDefault())];

    /// <summary>
    /// The row that a people can take or change. Only their tables read it: a price or a job always belongs to a people.
    /// </summary>
    internal static BuildingKind Shared(BuildingType type) => Kinds[(int)type];
}

using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Herding;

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

    // The first stage of Rome: mud, branches and straw.
    Shelter,
    FieldChest,
    ChoppingPlace,
    DugWell,
    Shrine,
}

/// <summary>
/// What a building is for the city. The rules ask for the role and never for one building, so a role can have many of them,
/// such as three homes. All peoples share the roles, and each one has its own buildings for them.
/// </summary>
public enum Role : byte
{
    None,
    Home,
    Store,

    /// <summary>Its people cut trees.</summary>
    Wood,

    /// <summary>Its people dig stone.</summary>
    Stone,

    Farm,
    Mill,

    /// <summary>It makes the food that people eat from what the mill or the farm gives.</summary>
    Kitchen,

    Water,
    Road,
    Canal,
    Bridge,
    Temple,
    Market,
    School,

    /// <summary>People learn to fight here.</summary>
    Training,

    /// <summary>It keeps animals.</summary>
    Herd,

    Weaver,

    /// <summary>Its people gather what the land gives.</summary>
    Gather,

    /// <summary>Free people make tools here for all.</summary>
    Tools,
}

/// <summary>What a home gives.</summary>
/// <param name="Beds">The most people who live here.</param>
/// <param name="Comfort">What it adds to the mood. A family moves to a better home when it is free.</param>
public sealed record HomeKind(int Beds, int Comfort);

/// <summary>What the workers of a building make in it.</summary>
/// <param name="Deed">The work that a person does with the body.</param>
/// <param name="In">The goods for one batch. They go away when the batch is ready.</param>
/// <param name="Out">The goods of one batch.</param>
/// <param name="Amount">The number of units in one batch.</param>
/// <param name="Work">The work for one batch. An average adult does 100 in a tick.</param>
public sealed record Recipe(Deed Deed, Amounts In, Good Out, int Amount, int Work);

/// <summary>
/// A floor over the ground, such as the one of a bridge. The player drags it to its length, and its row gives the cost and
/// the work of one cell of the length. People come on it only at its two ends.
/// </summary>
/// <param name="Most">The most cells of water that it crosses.</param>
/// <param name="Ramp">The dry cells at each end, where the floor rises from the ground.</param>
/// <param name="Rise">How much its middle is over its ends, in thousandths of its length.</param>
/// <param name="BankRise">The largest difference of height between its ends, in millimetres.</param>
/// <param name="TakesWheels">Carts can use it too.</param>
public sealed record Deck(int Most, int Ramp, int Rise, int BankRise, bool TakesWheels);

/// <summary>One row of the table of buildings.</summary>
/// <param name="Width">The cells along the front.</param>
/// <param name="Depth">The cells from the front to the back.</param>
/// <param name="Cost">The goods that carriers bring to the site.</param>
/// <param name="Work">The work to build it.</param>
/// <param name="MostRise">The largest difference of height under it, in millimetres.</param>
public sealed record BuildingKind(int Width, int Depth, Amounts Cost, int Work, int MostRise)
{
    /// <summary>The shared table gives it. It is the same for each people, because the plans and the screen ask before they know the builders.</summary>
    public Role Role { get; init; }

    /// <summary>
    /// How far the craft of the city is, from 1 to 5. In Rome: straw and mud, timber and clay, brick, cut stone and iron, the
    /// rich city. It is a label and opens nothing. It sorts the buildings of one role, the simplest first.
    /// </summary>
    public int Stage { get; init; }

    /// <summary>What it gives to its people, or null when nobody sleeps in it.</summary>
    public HomeKind? Home { get; init; }

    /// <summary>The homes within so many metres have it near, such as a temple. With 0, the distance does not count.</summary>
    public int Reach { get; init; }

    public int Jobs { get; init; }

    public Skill Skill { get; init; }

    /// <summary>The workers take a tool of this kind here. Without one, they work slowly.</summary>
    public ToolUse Tool { get; init; }

    public bool NeedsTool => Tool != ToolUse.None;

    /// <summary>What people can make in it. With several, the lines of the player or the city say what comes now: see <c>AskRules</c>.</summary>
    public IReadOnlyList<Recipe> Recipes
    {
        get => _recipes;
        init
        {
            _recipes = [.. value];
            In = GoodKinds.All.Aggregate(Amounts.Empty, (all, good) => all.With(good, value.Select(recipe => recipe.In[good]).DefaultIfEmpty().Max()));
        }
    }

    private readonly Recipe[] _recipes = [];

    /// <summary>The one recipe, or null for a building with none or with several. <c>AskRules.Now</c> gives the one of this moment.</summary>
    public Recipe? Recipe => _recipes.Length == 1 ? _recipes[0] : null;

    /// <summary>The materials for one batch. With several recipes, it is the most that one of them takes of each good.</summary>
    public Amounts In { get; private init; } = Amounts.Empty;

    /// <summary>How its people make this good, or null.</summary>
    public Recipe? RecipeFor(Good good)
    {
        foreach (var recipe in _recipes)
        {
            if (recipe.Out == good)
            {
                return recipe;
            }
        }
        return null;
    }

    /// <summary>Its people make the good in it, or bring it from the land.</summary>
    public bool Makes(Good good) => good != Good.None && (Gathers == good || RecipeFor(good) is not null);

    /// <summary>The good that the workers bring here from outside, such as the grain of the fields.</summary>
    public Good Gathers { get; init; }

    /// <summary>The most units of each finished good. The work stops at this number.</summary>
    public int OutputLimit { get; init; }

    /// <summary>For a farm: the most plots of its field.</summary>
    public int MostPlots { get; init; } = Farming.Farms.MostCells;

    /// <summary>For a store: the most units of each good.</summary>
    public int ShelfLimit { get; init; }

    /// <summary>For a store: the most units of a good that builders use. With 0, it is the same as for the others.</summary>
    public int BuildersShelfLimit { get; init; }

    /// <summary>For a store: the most units of this good. A place for logs is only free ground, but food needs a dry floor.</summary>
    public int ShelfLimitOf(Good good) => BuildersShelfLimit > 0 && GoodKinds.Of(good).Group == GoodGroup.Building ? BuildersShelfLimit : ShelfLimit;

    /// <summary>What it takes out of the ground, or nothing. It stands only in a zone that has it.</summary>
    public Good Digs => Recipe is { Deed: Deed.Dig } recipe ? recipe.Out : Good.None;

    /// <summary>People walk over it.</summary>
    public bool Open { get; init; }

    /// <summary>The floor that people walk on, when it is over the ground.</summary>
    public Deck? Deck { get; init; }

    /// <summary>The work to take it down, in thousandths of the work to build it.</summary>
    public int Down { get; init; } = 500;

    /// <summary>The same row for a building of this length.</summary>
    internal BuildingKind Along(int length) => this with { Depth = length, Cost = Cost.Times(length), Work = Work * length };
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
            Jobs = 4, // The city gives only some of them: see StoreWork.
            ShelfLimit = 80,
        },
        // WoodCamp
        new(5, 4, Amounts.Of((Good.Wood, 4)), 30_000, 3_000)
        {
            Role = Role.Wood,
            Stage = 2,
            Jobs = 3,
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
            Skill = Skill.Farming,
            Tool = ToolUse.Field,
            Gathers = Good.Grain, // A people can have its own crop: see PeopleKind.Grow.
            OutputLimit = 40,
        },
        // Mill
        new(6, 5, Amounts.Of((Good.Wood, 8), (Good.Stone, 8)), 90_000, 2_500)
        {
            Role = Role.Mill,
            Stage = 2,
            Jobs = 1,
            Skill = Skill.Milling,
            Recipes = [new(Deed.Grind, Amounts.Of((Good.Grain, 1)), Good.Flour, 1, 20_000)],
            OutputLimit = 12,
        },
        // Bakery
        new(6, 4, Amounts.Of((Good.Wood, 6), (Good.Stone, 8)), 80_000, 2_500)
        {
            Role = Role.Kitchen,
            Stage = 2,
            Jobs = 1,
            Skill = Skill.Baking,
            Recipes = [new(Deed.Bake, Amounts.Of((Good.Flour, 1), (Good.Water, 1)), Good.Bread, 6, 30_000)],
            OutputLimit = 36,
        },
        // Well
        new(2, 2, Amounts.Of((Good.Stone, 6)), 40_000, 1_000)
        {
            Role = Role.Water,
            Stage = 2,
            Jobs = 1,
            Recipes = [new(Deed.DrawWater, Amounts.Empty, Good.Water, 1, 8_000)],
            OutputLimit = 8,
        },
        // Road: one cell
        new(1, 1, Amounts.Of((Good.Stone, 1)), 3_000, 2_000) { Role = Role.Road, Stage = 2, Open = true },
        // BrickHouse
        new(5, 4, Amounts.Of((Good.Wood, 8), (Good.Stone, 12)), 120_000, 2_000) { Role = Role.Home, Stage = 3, Home = new(6, 20) },
        // Temple
        new(5, 6, Amounts.Of((Good.Wood, 8), (Good.Stone, 30)), 240_000, 2_500) { Role = Role.Temple, Stage = 4, Reach = 100 },
        // Market
        new(5, 4, Amounts.Of((Good.Wood, 14), (Good.Stone, 6)), 80_000, 2_500) { Role = Role.Market, Stage = 3, Reach = 100 },
        // School: one lesson makes no good. It teaches the city.
        new(4, 4, Amounts.Of((Good.Wood, 12), (Good.Stone, 6)), 100_000, 2_000)
        {
            Role = Role.School,
            Stage = 2,
            Jobs = 1,
            Recipes = [new(Deed.Teach, Amounts.Of((Good.Bread, 3), (Good.Wood, 1)), Good.None, 0, 240_000)],
        },
        // TrainingGround: a yard with a fence, posts and wooden swords
        new(7, 6, Amounts.Of((Good.Wood, 14), (Good.Stone, 4)), 70_000, 1_500)
        {
            Role = Role.Training,
            Stage = 2,
            Jobs = 4,
            Skill = Skill.Fighting,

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
        new(3, 3, Amounts.Of((Good.Wood, 2), (Good.Straw, 2)), 15_000, 2_500) { Role = Role.Gather, Stage = 1, Jobs = 2 },
        // ToolBench: a thick log to work on, below a roof of straw. It has no job: a free person comes when a tool is missing.
        new(3, 3, Amounts.Of((Good.Wood, 4), (Good.Straw, 2)), 25_000, 2_500)
        {
            Role = Role.Tools,
            Stage = 1,
            Recipes = [ToolAtBench(Good.StoneAxe), ToolAtBench(Good.StonePick), ToolAtBench(Good.WoodSpade), ToolAtBench(Good.WoodFieldTools), ToolAtBench(Good.StoneFieldTools)],
            OutputLimit = 4,
        },
        // Shelter: a long roof of straw on forked trunks. The logs and the stones lie beside it.
        new(5, 4, Amounts.Of((Good.Wood, 6), (Good.Straw, 4)), 45_000, 2_500)
        {
            Role = Role.Store,
            Stage = 1,
            Jobs = 2,
            ShelfLimit = 30,
            BuildersShelfLimit = 80,
        },
        // FieldChest: a chest of woven sticks beside the field
        new(3, 3, Amounts.Of((Good.Wood, 2)), 15_000, 2_500)
        {
            Role = Role.Farm,
            Stage = 1,
            Jobs = 2,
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
            Recipes = [new(Deed.DrawWater, Amounts.Empty, Good.Water, 1, 8_000)],
            OutputLimit = 8,
        },
        // Shrine: a figure of oak below a roof of straw, and a stone for the gifts
        new(4, 4, Amounts.Of((Good.Wood, 6), (Good.Straw, 4), (Good.Stone, 4)), 60_000, 2_000) { Role = Role.Temple, Stage = 1, Reach = 60 },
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

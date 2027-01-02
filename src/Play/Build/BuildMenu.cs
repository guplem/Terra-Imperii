using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Play.Build;

/// <summary>A type of buildings: one tab at the side of the menu, in this order. The first one has what a city builds most.</summary>
public enum MenuType : byte
{
    Essentials,
    Food,
    Materials,
    Workshops,
    Ways,
    Community,
    Military,
}

/// <summary>
/// One place of the grid for one job of the city, such as the home. Its key is the same in each stage, and a better building
/// for the job takes the place of the simpler one.
/// </summary>
/// <param name="Type">The tab.</param>
/// <param name="Key">The key at the start, as the left hand lies on the keyboard.</param>
/// <param name="Designs">The buildings for this job, the simplest first. All of them have the same key.</param>
public sealed record MenuCell(MenuType Type, char Key, params IReadOnlyList<Design> Designs);

/// <summary>
/// The menu of buildings is a table: the types at the side and the stages of the city at the top. A page shows only the
/// buildings of one type and one stage. <see cref="CityStage"/> says which building comes with which stage.
/// </summary>
public static class BuildMenu
{
    public const string Keys = "QWERASDFZXCV";
    public const int Columns = 4;

    /// <summary>
    /// All cells. Two buildings for one job that come with the same stage need two cells. A building that a city can learn from
    /// another people has a cell in the last row, because it takes the place of no own one.
    /// </summary>
    public static IReadOnlyList<MenuCell> Cells { get; } =
    [
        new(MenuType.Essentials, 'Q', BuildingType.Hut, BuildingType.TimberHouse),
        new(MenuType.Essentials, 'W', BuildingType.Shelter, BuildingType.Store, BuildingType.Warehouse),
        new(MenuType.Essentials, 'E', BuildingType.DugWell, BuildingType.Well),

        // A special store stands beside the general one, and it takes the place of none.
        new(MenuType.Essentials, 'R', BuildingType.Yard),
        new(MenuType.Essentials, 'S', BuildingType.Granary),

        // It comes with the same stage as the house of timber, so it has a cell of its own below it.
        new(MenuType.Essentials, 'A', BuildingType.BrickHouse),
        new(MenuType.Essentials, 'X', new Design(BuildingType.TimberHouse, Civilization.Rome)),
        new(MenuType.Essentials, 'Z', new(BuildingType.BrickHouse, Civilization.Rome), new(BuildingType.BrickHouse, Civilization.Egypt)),

        new(MenuType.Food, 'Q', BuildingType.FieldChest, BuildingType.Farm, BuildingType.EstateFarm),
        new(MenuType.Food, 'W', BuildingType.GatherersCamp),
        new(MenuType.Food, 'E', BuildingType.HuntersCamp),
        new(MenuType.Food, 'A', BuildingType.Mill),
        new(MenuType.Food, 'S', BuildingType.Oven, BuildingType.Bakery),

        new(MenuType.Materials, 'Q', BuildingType.ChoppingPlace, BuildingType.WoodCamp),
        new(MenuType.Materials, 'W', BuildingType.Quarry),
        new(MenuType.Materials, 'E', BuildingType.ClayPit),
        new(MenuType.Materials, 'R', BuildingType.Sheepfold),

        // It gives another good than the pit, and a town wants both. So it has a cell of its own below it.
        new(MenuType.Materials, 'S', BuildingType.BlockQuarry),
        new(MenuType.Materials, 'D', BuildingType.Mine),
        new(MenuType.Materials, 'Z', new Design(BuildingType.BlockQuarry, Civilization.Rome)),

        new(MenuType.Workshops, 'Q', BuildingType.ToolBench, BuildingType.Smithy),
        new(MenuType.Workshops, 'W', BuildingType.Potter),
        new(MenuType.Workshops, 'E', BuildingType.Weaver),
        new(MenuType.Workshops, 'R', BuildingType.Kiln),
        new(MenuType.Workshops, 'S', BuildingType.CharcoalMound),
        new(MenuType.Workshops, 'D', BuildingType.Smelter),
        new(MenuType.Workshops, 'Z', new Design(BuildingType.Kiln, Civilization.Rome)),

        new(MenuType.Ways, 'Q', BuildingType.Road),
        new(MenuType.Ways, 'W', BuildingType.Canal),
        new(MenuType.Ways, 'E', BuildingType.Footbridge),
        new(MenuType.Ways, 'R', BuildingType.Stable),

        // It is for carts and for wide rivers. A small city by a stream still wants the bridge of wood, so both stay.
        new(MenuType.Ways, 'A', BuildingType.StoneBridge),
        new(MenuType.Ways, 'Z', new Design(BuildingType.StoneBridge, Civilization.Rome)),

        new(MenuType.Community, 'Q', BuildingType.Shrine, BuildingType.TimberTemple, BuildingType.Temple),
        new(MenuType.Community, 'W', BuildingType.School),
        new(MenuType.Community, 'E', BuildingType.Market),
        new(MenuType.Community, 'A', BuildingType.Square),
        new(MenuType.Community, 'X', new Design(BuildingType.TimberTemple, Civilization.Rome)),
        new(MenuType.Community, 'Z', new(BuildingType.Temple, Civilization.Rome), new(BuildingType.Temple, Civilization.Egypt)),

        new(MenuType.Military, 'Q', BuildingType.TrainingClearing, BuildingType.TrainingGround),
        new(MenuType.Military, 'W', BuildingType.Armory),
    ];

    /// <summary>The place of a building, or null when it is in no menu.</summary>
    public static MenuCell? CellOf(Design design) => Cells.FirstOrDefault(cell => cell.Designs.Contains(design));

    /// <summary>
    /// The buildings of one type and one stage, with their first keys. A building stays in the later stages until a better one
    /// has its cell. One of another people is here only while the city knows it.
    /// </summary>
    public static IReadOnlyList<(char Key, Design Design)> Shown(World world, MenuType type, int stage)
    {
        List<(char Key, Design Design)> shown = [];
        foreach (var cell in Cells.Where(cell => cell.Type == type))
        {
            var all = cell.Designs.Where(design => IsHere(world, design) && StageRules.Of(world, design) <= stage).ToArray();
            if (all.Length > 0)
            {
                shown.Add((cell.Key, all[^1]));
            }
        }
        return shown;
    }

    private static bool IsHere(World world, Design design) => design.People is { } people
        ? people != Culture.Of(world) && KnowledgeRules.Check(world, design, Ownership.FirstCity) == Refusal.None
        : Culture.PeopleOf(world).Builds(design.Type) && StageRules.LandGives(world, design.Type);

    /// <summary>The city has nothing of this type in this stage. The tab keeps its place, and it is pale.</summary>
    public static bool IsEmpty(World world, MenuType type, int stage) => Shown(world, type, stage).Count == 0;

    /// <summary>The first stage with a building of this type, or null when these people have none.</summary>
    public static int? FirstStage(World world, MenuType type) =>
        Enumerable.Range(0, Culture.PeopleOf(world).Stages.Count).Select(stage => (int?)stage).FirstOrDefault(stage => !IsEmpty(world, type, stage!.Value));

    /// <summary>The next better building for the same job that this land can give, or null.</summary>
    public static BuildingType? BetterThan(World world, BuildingType type) => Culture.PeopleOf(world).Alike(type)
        .SkipWhile(other => other != type).Skip(1).Where(other => StageRules.LandGives(world, other)).Select(other => (BuildingType?)other).FirstOrDefault();

    /// <summary>
    /// The material that opens this building: the city has none, and no place that digs or burns it. It is null for a material of
    /// the start, such as stone. The player can build anyway, and the site waits. A building of another people can need a material
    /// that nobody here makes.
    /// </summary>
    public static Good? LacksMaterial(World world, Design design)
    {
        var cost = KindOf(world, design).Cost;
        var people = Culture.PeopleOf(world);
        foreach (var good in GoodKinds.All)
        {
            if (cost[good] > 0 && (IsMade(world, good) || (design.People is { } inventors && PeopleKinds.Of(inventors).Buildings.Any(type => IsFrom(BuildingKinds.Of(type, inventors), good))))
                && people.Start.InTheStore[good] == 0 && Goods.CityGoods.Of(world, Ownership.FirstCity)[good] == 0
                && !world.Ours<Building>().Any(item => IsFrom(item.Component.Kind, good) && Storage.IsReady(world, item.Entity)))
            {
                return good;
            }
        }
        return null;
    }

    /// <summary>What to do for the material that opens this building, or null when nothing is missing. See <see cref="LacksMaterial"/>.</summary>
    public static string? LackWords(World world, Texts texts, Design design) => LacksMaterial(world, design) is not { } material ? null
        : IsMade(world, material) ? texts[$"missing.{material}"] : texts["missing.no-maker", texts[$"good.{material}"]];

    // The city can have the workplace, and one for each good that it needs. A kiln with no clay in reach is no help.
    private static bool IsMade(World world, Good good)
    {
        BuildingKind[] all = [.. OpenDesigns.Kinds(world)];
        return all.Any(kind => kind.RecipeFor(good) is { } recipe && GoodKinds.All.All(need => recipe.In[need] == 0 || all.Any(maker => IsFrom(maker, need))));
    }

    // Straw and logs lie on the land, so they are no such material.
    private static bool IsFrom(BuildingKind maker, Good good) => maker.RecipeFor(good) is not null;

    /// <summary>The simplest building of the role that this land can give.</summary>
    internal static BuildingType First(World world, Role role)
    {
        var people = Culture.PeopleOf(world);
        return people.All(role).Where(type => StageRules.LandGives(world, type)).Append(people.First(role)).First();
    }

    /// <summary>What the city learned from others. An open menu draws itself again when this changes.</summary>
    public static string Learned(World world) => string.Join(',', Cells.SelectMany(cell => cell.Designs).Where(design => design.People is not null && IsHere(world, design)));

    /// <summary>All buildings that the menu can show in this city.</summary>
    public static IEnumerable<Design> All(World world) => Cells.SelectMany(cell => cell.Designs).Where(design => IsHere(world, design));

    /// <summary>The same buildings that the player has now, also those that are not ready.</summary>
    public static IEnumerable<int> Same(World world, Design design) => world.Ours<Building>()
        .Where(item => item.Component.Type == design.Type && item.Component.Builders == (design.People ?? Culture.Of(world))).Select(item => item.Entity.Id);

    /// <summary>The numbers of a building as this city makes it.</summary>
    public static BuildingKind KindOf(World world, Design design) => OpenDesigns.KindOf(world, design);

    /// <summary>The units that the city does not have now. The player can build anyway, and the site waits.</summary>
    public static Amounts Missing(World world, Design design, int copies = 1) => Missing(world, KindOf(world, design).Cost, copies);

    /// <summary>The same for a plan that has its own price, such as a long bridge.</summary>
    public static Amounts Missing(World world, Amounts cost, int copies = 1)
    {
        var there = Goods.CityGoods.Free(world);
        return GoodKinds.All.Aggregate(
            Amounts.Empty,
            (all, good) => all.With(good, Math.Max(0, (cost[good] * copies) - there[good])));
    }
}

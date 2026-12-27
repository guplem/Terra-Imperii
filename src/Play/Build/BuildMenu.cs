using Terra.Sim.Buildings;
using Terra.Play.Cities;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Play.Build;

/// <summary>One page of the menu. Its keys are a grid, as the left hand lies on them.</summary>
/// <param name="Name">The key of the text is <c>menu.</c> and this name.</param>
public sealed record MenuPage(string Name, IReadOnlyList<(char Key, Design Design)> Entries)
{
    public Design? Of(char key) =>
        Entries.Where(entry => entry.Key == key).Select(entry => (Design?)entry.Design).FirstOrDefault();
}

/// <summary>
/// The buildings of the menu, each with its key. The menu always opens on the first page, so a building of a village
/// is two keys and a building of a town is three, and the fingers can learn them.
/// </summary>
public static class BuildMenu
{
    public const string Keys = "QWERASDFZXCV";
    public const int Columns = 4;

    /// <summary>The page with the buildings of other peoples.</summary>
    public const string LearnedPage = "Learned";

    /// <summary>These wait for their controls. With them, they get a key.</summary>
    public static IReadOnlyList<BuildingType> NotYet { get; } = [];

    /// <summary>The pages with the buildings of all peoples. A building has the same key everywhere.</summary>
    public static IReadOnlyList<MenuPage> Pages { get; } =
    [
        // What hands can make from mud, straw, branches and field stones. A better building for the same work has the same key
        // on the next page. First row: home and water. Second row: material and grain. Third row: tools and ways.
        new("Village",
        [
            ('Q', BuildingType.Hut),
            ('W', BuildingType.Shelter),
            ('E', BuildingType.DugWell),

            // The key of the road, because the player also draws it.
            ('R', BuildingType.Canal),
            ('A', BuildingType.ChoppingPlace),
            ('S', BuildingType.GatherersCamp),
            ('D', BuildingType.FieldChest),
            ('F', BuildingType.Shrine),
            ('Z', BuildingType.ToolBench),

            // The player drags it too, from bank to bank.
            ('X', BuildingType.Footbridge),
            ('C', BuildingType.ClayPit),
            ('V', BuildingType.HuntersCamp),
        ]),
        new("Town",
        [
            ('Q', BuildingType.BrickHouse),
            ('W', BuildingType.Store),
            ('E', BuildingType.Well),
            ('R', BuildingType.Road),
            ('A', BuildingType.WoodCamp),
            ('S', BuildingType.Quarry),
            ('D', BuildingType.Farm),
            ('F', BuildingType.Sheepfold),
            ('Z', BuildingType.Mill),
            ('X', BuildingType.Oven),
            ('C', BuildingType.School),
            ('V', BuildingType.Potter),
        ]),
        new("City",
        [
            ('E', BuildingType.Market),
            ('D', BuildingType.TrainingGround),
            ('F', BuildingType.Temple),

            // For far places, when the hand cart is too small.
            ('Z', BuildingType.Stable),

            // The oven of clay has this key on the page before.
            ('X', BuildingType.Bakery),

            // The player drags it from bank to bank, as the bridge of wood.
            ('A', BuildingType.StoneBridge),

            // Clothes are for a city that has its bread.
            ('V', BuildingType.Weaver),
        ]),

        // What a city can learn from other peoples. It is empty until the first one.
        new(LearnedPage, [.. Keys.Zip(PieceKinds.All.SelectMany(kind => kind.Opens).Where(design => design.People is not null))]),
    ];

    /// <summary>A page with only what this city builds: all of its own people, and of others only what it learned.</summary>
    public static MenuPage PageOf(World world, int page) => Pages[page] with
    {
        Entries = [.. Pages[page].Entries.Where(entry => entry.Design.People is { } people
            ? people != Culture.Of(world) && KnowledgeRules.Check(world, entry.Design, Ownership.FirstCity) == Refusal.None
            : Culture.PeopleOf(world).Builds(entry.Design.Type) && LandGives(world, entry.Design.Type))],
    };

    /// <summary>The number of the page with this building, or -1.</summary>
    public static int PageWith(Design design) => Pages.Index().FirstOrDefault(page => page.Item.Entries.Any(entry => entry.Design == design), (-1, null!)).Index;

    /// <summary>The key of the text about the pages. It speaks of other peoples only after the city learned from one.</summary>
    public static string PagesHelp(World world) => PageOf(world, Pages.Count - 1).Entries.Count > 0 ? "menu.page.help.learned" : "menu.page.help";

    /// <summary>
    /// The material that opens this building: the city has none, and no place that digs it. It is null for a material of the
    /// start, such as stone. The player can build anyway, and the site waits.
    /// </summary>
    public static Good? LacksMaterial(World world, Design design)
    {
        var cost = KindOf(world, design).Cost;
        var people = Culture.PeopleOf(world);
        foreach (var good in GoodKinds.All)
        {
            if (cost[good] > 0 && people.Buildings.Any(type => people.Of(type).Digs == good) && people.Start.InTheStore[good] == 0 && Goods.CityGoods.Of(world, Ownership.FirstCity)[good] == 0
                && !world.Ours<Building>().Any(item => item.Component.Kind.Digs == good && Storage.IsReady(world, item.Entity)))
            {
                return good;
            }
        }
        return null;
    }

    /// <summary>
    /// This land can give each material of the building. On a land from an old save, nobody can dig clay, so nothing there may
    /// ask for it: the bakery is the first kitchen.
    /// </summary>
    internal static bool LandGives(World world, BuildingType type)
    {
        var (kind, people) = (KindOf(world, new(type)), Culture.PeopleOf(world));
        if (kind.Digs != Good.None)
        {
            return Digging.Exists(world, kind.Digs);
        }
        return !GoodKinds.All.Any(good => kind.Cost[good] > 0 && people.Buildings.Any(place => people.Of(place).Digs == good) && !Digging.Exists(world, good));
    }

    /// <summary>The simplest building of the role that this land can give.</summary>
    internal static BuildingType First(World world, Role role)
    {
        var people = Culture.PeopleOf(world);
        return people.All(role).Where(type => LandGives(world, type)).Append(people.First(role)).First();
    }

    /// <summary>What the city learned from others. An open menu draws itself again when this changes.</summary>
    public static string Learned(World world) => string.Join(',', PageOf(world, Pages.Count - 1).Entries.Select(entry => entry.Design));

    /// <summary>This page, or the next one with a building for the people of this city. After the last page comes the first one.</summary>
    public static int Next(World world, int page) =>
        Enumerable.Range(page, Pages.Count).Select(number => number % Pages.Count).First(number => PageOf(world, number).Entries.Count > 0);

    /// <summary>The numbers of a building as this city makes it.</summary>
    public static BuildingKind KindOf(World world, Design design) => BuildingKinds.Of(design.Type, design.People ?? Culture.Of(world));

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

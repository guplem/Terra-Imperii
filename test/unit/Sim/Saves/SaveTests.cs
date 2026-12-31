using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Saves;

public sealed partial class SaveTests
{
    private static readonly SaveHeader Header = new() { City = 77, Version = "1.2.3", SavedAt = 1_800_000_000, Played = 754, People = 14 };

    // What the systems remember between two ticks. All of it is a cache: a loaded game starts without it and goes on in
    // the same way. Something that the rules need after a load must be a component, not a new line here.
    // The rows of `Mayor`, `Plans` and `Wish` are tables of the program. Who leads a city comes from the caller, as the list of systems.
    private static readonly string[] Caches =
    [
        "ActionSystem._territory", "ActionSystem.ways", "Blocks.*", "CombatSystem.ways", "CostMap.*", "DiplomacySystem._land", "DiplomacySystem.ways", "Eyes.*", "FightSystem.ways", "FirstLogs.borders", "FirstLogs.trees", "FirstLogs.ways", "FlockSystem.ways", "FlowField.*", "Foraging._borders", "Foraging._map", "Foraging.ways", "ForestSystem.ways",
        "GraveSystem._territory", "GraveSystem.ways", "HireSystem._firstLogs", "HireSystem._foraging", "HireSystem._hunting", "HireSystem._walks", "HireSystem._woods", "HireSystem.ways", "HomeChanges._foraging", "HomeChanges.ways", "HomeSystem._changes", "HomeSystem._springs", "HomeSystem.ways", "HuntPlan._borders", "HuntPlan.ways", "KnownBorders.*", "LandWatch._borders", "MapSystem.ways", "Mayor.*", "MayorSystem._borders", "MayorSystem._woods", "MayorSystem.leaders", "MayorSystem.ways", "MigrationSystem.ways",
        "MoneySystem.ways", "NoticeSystem._near", "NoticeSystem._territory", "NoticeSystem._woods", "OpenLand.*", "OrderSystem._changes", "OrderSystem._homes", "OrderSystem.ways", "Pastures.*", "PlanSystem._borders", "PlanSystem._foraging", "PlanSystem._hunting", "PlanSystem._pastures", "PlanSystem._springs", "PlanSystem._trees", "PlanSystem.ways",
        "Plans.*", "SightSystem._eyes", "SitePlanSystem.ways", "StageSystem.ways",
        "Springs._banks", "Springs._floors", "Springs._nearest", "Springs._seen", "Springs._wells", "Springs._world", "Springs.ways",
        "Territory.*",
        "TrailSystem.ways", "TransportSystem.ways", "TravellerSystem.ways", "TreeMap._seen", "TreeMap._trees", "TreeMap._world", "WaterSystem._canals", "WaterSystem._seen", "WaterSystem._world", "WaySystem.ways", "WetSystem.ways",
        "WildHerdSystem._land", "WildHerdSystem._people",
        "WildMap._all", "WildMap._seen", "WildMap._world",
        "Ways._around", "Ways._blocks", "Ways._changes", "Ways._cleanedAt", "Ways._fields", "Ways._fresh", "Ways._map", "Ways._others", "Ways._pages", "Ways._seen", "Ways._spare", "Ways._swims", "Ways._told", "Ways._world", "Ways.travel",
        "Wish.*", "WoodNear._borders", "WoodNear._trees", "WoodNear.ways", "Woods._borders", "Woods._known", "Woods._trees", "Woods.ways", "WorkWalks._now", "WorkWalks._walks", "WorkWalks.ways",
    ];

    [GeneratedRegex(@"\b(?:All|Get|TryGet|Has|Remove|Set|Revision)<([\w.]+)>\(")]
    private static partial Regex Use();

    private static Assembly Rules => typeof(World).Assembly;

    // The records of the save itself are not a part of a world.
    internal static Type[] Records =>
        [.. Rules.GetTypes().Where(type => type.GetMethod("<Clone>$") != null && !type.IsAbstract && type.Namespace != typeof(SaveFile).Namespace)];

    public static TheoryData<string> RecordNames => [.. Records.Select(type => type.FullName!)];

    internal static byte[] Written(World world) => SaveFile.Write(world, Header, [1, 2, 3]);

    private static World Again(World world) => SaveFile.Read(Written(world), GameRules.Systems());

    internal static SmallTown Town()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 28, 28, 0, (Good.Wood, 40), (Good.Stone, 20), (Good.StoneAxe, 8), (Good.StonePick, 8), (Good.StoneFieldTools, 8));
        town.Farm(20, 34, 20);
        for (var i = 0; i < 20; i++)
        {
            town.Tree(40 + (i % 5), 40 + (i / 5));
        }
        for (var i = 0; i < 9; i++)
        {
            town.Person(26 + i, 36);
        }
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.WoodCamp, 34, 40, 0));
        OrderSystem.Give(town.World, new PlaceRoad(new(Enumerable.Range(32, 6).Select(r => new Cell(31, r)))), 50);
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.Hut, 40, 28, 1), 900);
        return town;
    }

    [Fact]
    public void A_loaded_game_is_the_same_and_stays_the_same()
    {
        var town = Town();
        town.Run(700);
        var loaded = Again(town.World);
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
        for (var i = 0; i < 2_000; i++)
        {
            town.World.Tick();
            loaded.Tick();
        }
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
        Assert.Contains(loaded.All<Building>(), item => item.Component.Type == BuildingType.Hut);
    }

    // Hunger, sleep, families, wells and wood camps: each has a cache or a memory that a load can lose.
    [Fact]
    public void A_village_that_lives_goes_on_in_the_same_way_after_each_load()
    {
        var world = NewGame.Create(GameChoices.Land(12), GameRules.Systems());
        var start = Cell.Of(world.All<Land>()[0].Component.Start);
        List<World> loaded = [];
        for (var tick = 0; tick < 6_000; tick++)
        {
            if (tick is 500 or 2_500 or 4_800)
            {
                var order = new PlaceBuilding(tick == 500 ? BuildingType.WoodCamp : BuildingType.Hut, start.C - 14 + (tick / 250), start.R + 9, 0);
                foreach (var each in loaded.Prepend(world))
                {
                    OrderSystem.Give(each, order);
                }
                if (tick > 500)
                {
                    loaded.Add(Again(world));
                }
            }
            world.Tick();
            loaded.ForEach(other => other.Tick());
        }
        Assert.All(loaded, other => Assert.Equal(world.StateHash(), other.StateHash()));
        Assert.True(world.All<Building>().Count > 6);
    }

    // The world does not change with them, so the end of a game looks here if it must save again.
    [Fact]
    public void Each_choice_that_the_rules_do_not_know_asks_for_a_new_save()
    {
        SaveHeader[] others = [Header with { Wins = "a" }, Header with { Wish = "a" }, Header with { Pins = "a" }, Header with { MenuStage = 1 }];
        Assert.All(others, other => Assert.NotEqual(Header.Choices, other.Choices));
        Assert.Equal(Header.Choices, (Header with { Played = 900 }).Choices);
    }

    [Fact]
    public void A_new_game_with_its_real_land_comes_back()
    {
        var world = NewGame.Create(GameChoices.Land(3), []);
        Assert.Equal(world.StateHash(), Again(world).StateHash());
    }

    [Theory]
    [MemberData(nameof(RecordNames))]
    public void The_save_keeps_each_field_of_each_record(string name)
    {
        // Each number is different, so a lost or exchanged field changes the bytes of the second save.
        var number = 0;
        var sample = Samples.Of(Rules.GetType(name)!, ref number);
        var world = new World(1, []);
        Put(world, sample);
        var loaded = Again(world);
        Assert.Equal(Samples.Text(sample), Samples.Text(loaded.Stores.Single().Items().Single().Component));
        Assert.Equal(Written(world), Written(loaded));
    }

    [Fact]
    public void Each_component_of_the_rules_is_a_record()
    {
        var known = Records.Select(type => type.Name).ToHashSet();
        var used = Directory.EnumerateFiles(Path.Combine(Here(), "../../../../src/Sim"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(file => Use().Matches(File.ReadAllText(file)).Select(match => match.Groups[1].Value.Split('.')[^1]))
            .Where(name => name != "T").Distinct().ToArray();
        Assert.True(used.Length > 10);
        Assert.Equal([], used.Where(name => !known.Contains(name)));
    }

    [Fact]
    public void A_system_keeps_nothing_that_the_save_does_not_have()
    {
        List<string> found = [];
        HashSet<Type> seen = [];
        void Look(Type type)
        {
            if (type.IsArray || type.IsGenericType)
            {
                foreach (var part in type.IsArray ? [type.GetElementType()!] : type.GetGenericArguments())
                {
                    Look(part);
                }
                return;
            }
            if (type.Assembly != Rules || type.IsValueType || type == typeof(World) || Records.Contains(type) || !seen.Add(type))
            {
                return;
            }
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var name = $"{type.Name}.{field.Name.Trim('<', '>').Split('>')[0]}";
                found.Add(Caches.Contains($"{type.Name}.*") ? $"{type.Name}.*" : name);
                Look(field.FieldType);
            }
        }
        foreach (var system in Rules.GetTypes().Where(type => type.IsClass && typeof(ISystem).IsAssignableFrom(type)))
        {
            Look(system);
        }
        Assert.Equal(Caches.Order(StringComparer.Ordinal), found.Distinct().Order(StringComparer.Ordinal));

        // The world itself, and what is common to all worlds of the program.
        Assert.Equal(
            ["<Now>k__BackingField", "<Random>k__BackingField", "<systems>P", "_nextId", "_stores"],
            typeof(World).GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["s_kinds"], Rules.GetTypes()
            .Where(type => type.Namespace?.StartsWith("Terra.", StringComparison.Ordinal) == true && !type.Name.Contains('<')) // The coverage tool adds a class.
            .SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(field => !field.IsInitOnly && !field.IsLiteral).Select(field => field.Name));
    }

    [Fact]
    public void The_header_and_the_picture_open_without_the_world()
    {
        using var stream = new MemoryStream(Written(Town().World));
        var (header, picture) = SaveFile.ReadHeader(stream);
        Assert.Equal(Header with { Format = SaveSteps.Newest }, header);
        Assert.Equal([1, 2, 3], picture);
    }

    // The name can come from the file of a friend, and it stands in many places.
    [Theory]
    [InlineData("  Imperium   Aurelium ", "Imperium Aurelium")]
    [InlineData("Año Nuevo\n\t2", "Año Nuevo 2")]
    [InlineData("[b]Livia's {0}", "b Livia's 0")]
    [InlineData("\u202e", "")]
    [InlineData("An imperium with a very long name that goes on", "An imperium with a very")]
    [InlineData("L\u2019Empire de No\u00e9", "L\u2019Empire de No\u00e9")]
    [InlineData("\u0930\u093e\u091c\u094d\u092f", "\u0930\u093e\u091c\u094d\u092f")]
    [InlineData(null, "")]
    public void The_name_of_an_imperium_is_short_and_has_normal_letters(string? written, string kept)
    {
        var (header, _) = SaveFile.ReadHeader(new MemoryStream(SaveFile.Pack(Header with { Format = 1, Imperium = written! }, [], [])));
        Assert.Equal(kept, header.Imperium);
        Assert.Equal(kept, CleanName.Of(written, SaveHeader.LongestName));
    }

    [Fact]
    public void A_header_with_a_field_that_is_gone_still_opens()
    {
        var file = SaveFile.Pack(Header with { Format = 1, City = 7 }, [], []);
        var length = BitConverter.ToInt32(file, 8);
        var old = Encoding.UTF8.GetBytes("{\"Hints\":\"1111-\"," + Encoding.UTF8.GetString(file, 12, length)[1..]);
        var (header, _) = SaveFile.ReadHeader(new MemoryStream([.. file[..8], .. BitConverter.GetBytes(old.Length), .. old, .. file[(12 + length)..]]));
        Assert.Equal(7, header.City);
    }

    // The computer clock and the numbers of a header come from outside. None of them may stop the start menu.
    [Theory]
    [InlineData(long.MaxValue, -5)]
    [InlineData(long.MinValue, int.MaxValue)]
    public void A_strange_header_still_gives_numbers_that_the_menu_can_show(long number, int small)
    {
        var strange = Header with { SavedAt = number, Played = number, Number = number, People = small, Speed = small, Version = null!, View = null! };
        var (header, _) = SaveFile.ReadHeader(new MemoryStream(SaveFile.Pack(strange with { Format = 1 }, [], [])));
        Assert.InRange(header.SavedAt, 0, SaveHeader.Latest);
        Assert.InRange(DateTimeOffset.FromUnixTimeSeconds(header.SavedAt).Year, 1970, 6000);
        Assert.InRange(header.Played, 0, SaveHeader.Latest);
        Assert.InRange(header.Number, 0, SaveHeader.Latest);
        Assert.InRange(header.People, 0, int.MaxValue);
        Assert.InRange(header.Speed, 0, 4);
        Assert.Equal(("", ""), (header.Version, header.View));
        Assert.Throws<SaveException>(() => SaveFile.ReadHeader(new MemoryStream(SaveFile.Pack(strange, [], []))));
        Assert.Throws<SaveException>(() => SaveFile.ReadHeader(new MemoryStream(SaveFile.Pack(null!, [], []))));
    }

    [Fact]
    public void Another_header_leaves_the_city_as_it_is()
    {
        var world = new SmallTown(8).World;
        var file = SaveFile.WithHeader(Written(world), header => header with { Number = 12 });
        Assert.Equal(12, SaveFile.ReadHeader(new MemoryStream(file)).Header.Number);
        Assert.Equal(world.StateHash(), SaveFile.Read(file, []).StateHash());
    }

    [Fact]
    public void A_changed_byte_or_a_missing_end_is_damage_and_nothing_else()
    {
        var file = Written(new SmallTown(8).World);
        for (var at = 0; at < file.Length; at += Math.Max(1, file.Length / 97))
        {
            var bad = (byte[])file.Clone();
            bad[at] ^= 0x55;
            Assert.Throws<SaveException>(() => SaveFile.Read(bad, []));
            Assert.Equal(SaveProblem.Damaged, Assert.Throws<SaveException>(() => SaveFile.Read(file[..at], [])).Problem);
        }
        Assert.Equal(SaveProblem.Damaged, Assert.Throws<SaveException>(() => SaveFile.ReadHeader(new MemoryStream([]))).Problem);
    }

    [Fact]
    public void A_file_of_a_newer_game_is_not_damage()
    {
        // The newer game can write a world that this one does not understand. Only the header must stay readable.
        var file = SaveFile.Pack(Header with { Format = SaveSteps.Newest + 1 }, [], [9, 9, 9]);
        Assert.Equal(SaveProblem.Newer, Assert.Throws<SaveException>(() => SaveFile.Read(file, [])).Problem);
    }

    [Fact]
    public void A_step_can_add_a_field_and_give_a_kind_or_a_field_another_name()
    {
        var world = new World(1, []);
        world.Set(world.Create(), new Position(3, 4));
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.RenameField("Terra.Sim.Core.Position", "X", "Old");
        saved.AddField("Terra.Sim.Core.Position", "X", thing => (long)thing["Old"]! * 2);
        Assert.Equal(new Position(6, 4), saved.Build([]).All<Position>().Single().Component);

        saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.RenameField("Terra.Sim.Core.Position", "X", "Amount");
        saved.RenameKind("Terra.Sim.Core.Position", "Terra.Sim.Core.WorkDone");
        Assert.Equal(new WorkDone(3), saved.Build([]).All<WorkDone>().Single().Component);

        saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.Drop("Terra.Sim.Core.Position");
        Assert.Empty(saved.Build([]).All<Position>());
    }

    [Fact]
    public void A_step_can_give_a_value_of_an_enum_another_name()
    {
        var world = new World(1, []);
        world.Set(world.Create(), new Building(BuildingType.Mill, 3, 4, 0));
        world.Set(world.Create(), new Stock(Amounts.Of((Good.Wood, 5), (Good.Stone, 2))));
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.RenameValue(typeof(BuildingType).FullName!, "Mill", "Bakery");
        saved.RenameValue(typeof(Good).FullName!, "Wood", "StoneAxe");
        var built = saved.Build([]);
        Assert.Equal(BuildingType.Bakery, built.All<Building>().Single().Component.Type);
        Assert.Equal(Amounts.Of((Good.StoneAxe, 5), (Good.Stone, 2)), built.All<Stock>().Single().Component.Held);
        Assert.Empty(saved.Unknown);

        // A name that the rules do not have is an error, and never a wrong building.
        saved.RenameValue(typeof(BuildingType).FullName!, "Bakery", "Brewery");
        Assert.Throws<UnknownNameException>(() => saved.Build([]));
    }

    [Fact]
    public void A_wrong_name_in_a_step_is_never_silent()
    {
        var world = new World(1, []);
        world.Set(world.Create(), new Building(BuildingType.Mill, 3, 4, 0));
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        Assert.Throws<InvalidDataException>(() => saved.RenameField(typeof(BuildingType).FullName!, "Mill", "Bakery"));
        Assert.Throws<InvalidDataException>(() => saved.RenameValue(typeof(Building).FullName!, "Type", "Kind"));
        Assert.Throws<InvalidDataException>(() => saved.RenameValue(typeof(BuildingType).FullName!, "Mil", "Bakery"));
        saved.RenameKind("Terra.Sim.Nothing", "Other");
        Assert.Equal(["Terra.Sim.Nothing"], saved.Unknown);
    }

    internal static void Put(World world, object component) =>
        typeof(World).GetMethod(nameof(World.Set))!.MakeGenericMethod(component.GetType()).Invoke(world, [world.Create(), component]);

    internal static string Here([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;
}

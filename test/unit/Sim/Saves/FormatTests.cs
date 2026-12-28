using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Saves;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// The files of each format in this folder. Two of them are saves: a small town, and one thing of each kind of record. They
// open for ever, and nobody writes them again. The third one is the list of the names. It grows with each new name while
// its format is the newest one.
public sealed class FormatTests
{
    // Before this one, each new name had its own format. So the save with one thing of each kind has all names.
    private const int FirstWithNames = 19;

    // The rows of tables, and what a system works with inside one tick. No city has them, so they can change with no step.
    // Add a new record here only when it never comes into a world. The old files have some of these names, so none goes away.
    private static readonly string[] NeverSaved =
    [
        "Terra.Sim.Buildings.BuildingKind", "Terra.Sim.Buildings.Recipe",
        "Terra.Sim.Combat.FightSystem+Body", "Terra.Sim.Combat.Weapon", "Terra.Sim.Core.Entity", "Terra.Sim.Diplomacy.Forecast",
        "Terra.Sim.Deals.DealRow", "Terra.Sim.Deals.Verdict", "Terra.Sim.Homes.HomeKind", "Terra.Sim.Money.CoinOutlook",
        "Terra.Sim.Buildings.HomeKind",
    ];

    private static bool IsLocal => Environment.GetEnvironmentVariable("CI") is null;

    private static NameList[] Rules => NameList.Of(SavedWorld.Of(SaveFile.Payload(OneOfEach())));

    private static NameList[] Listed(int format) => NameList.Read(File.ReadAllLines(
        Kept($"format-{format}-names.txt", format, path => File.WriteAllLines(path, NameList.Write(NameList.WithForms(Rules))))));

    // One thing of each kind, as the format wrote it.
    private static SavedWorld Kinds(int format)
    {
        using var stream = new MemoryStream(Save($"format-{format}-kinds", format, OneOfEach));
        SaveFile.ReadHeader(stream);
        return SavedWorld.Of(SaveFile.Part(stream, (int)stream.Length));
    }

    // A step sees all names of the format before it. So it finds there each name that it wants, or the name is wrong.
    [Fact]
    public void One_thing_of_each_kind_opens_from_each_format()
    {
        var rules = Rules;
        var numbers = NameList.WithForms(rules);
        for (var format = 1; format <= SaveSteps.Newest; format++)
        {
            // The last one has all names of the format.
            var listed = format < FirstWithNames ? [] : Listed(format);
            SavedWorld[] olds = format < FirstWithNames ? [Kinds(format)] : [Kinds(format), NameList.ToSave(listed)];
            var kinds = olds[^1].Kinds.ToArray();
            foreach (var saved in olds)
            {
                foreach (var step in SaveSteps.All.Skip(format - 1))
                {
                    step(saved);
                    Assert.True(saved != olds[^1] || step != SaveSteps.All[format - 1] || saved.Unknown.Count == 0,
                        $"The step to format {format + 1} wants a name that format {format} does not have: {string.Join(", ", saved.Unknown)}");
                }
                saved.Stores.RemoveAll(store => NeverSaved.Contains(store.Things[0].Kind.Name));
                saved.Kinds.RemoveAll(kind => NeverSaved.Contains(kind.Name));
                Assert.Equal([], NameList.Problems(NameList.Of(saved), rules));
                Assert.InRange(Opens(saved), 21, int.MaxValue);
            }
            Assert.Equal([], NameList.Problems(NameList.Numbers(listed, kinds), numbers));
        }
    }

    // The save with one thing of each kind is older than some names. The list is not, so its sample shows a wrong value of
    // a step, and a form that changed.
    [Fact]
    public void A_sample_of_the_list_opens_only_with_the_right_forms_and_values()
    {
        const string Kind = "Terra.Sim.Core.WorkDone";
        var all = NameList.WithForms(Rules);
        Assert.Equal(all.Count(kind => !kind.IsEnum && !DataShape.Find(kind.Kind).IsValueType), Opens(NameList.ToSave(all)));

        Assert.ThrowsAny<Exception>(() => Opens(NameList.ToSave([new(Kind, false, ["Amount Text"])])));
        var saved = NameList.ToSave([new(Kind, false, [])]);
        saved.AddField(Kind, "Amount", _ => 5L);
        Assert.Equal(1, Opens(saved));
        saved = NameList.ToSave([new(Kind, false, [])]);
        saved.AddField(Kind, "Amount", _ => "five");
        Assert.ThrowsAny<Exception>(() => Opens(saved));

        // A field that was away can come back with another form.
        saved = NameList.ToSave([new(Kind, false, ["Amount Text"])]);
        saved.DropField(Kind, "Amount");
        saved.AddField(Kind, "Amount", _ => 5L);
        Assert.Equal(1, Opens(saved));
    }

    // No step changes a number, so a value of these enums never moves. It can get another name.
    [Fact]
    public void A_value_that_moved_is_a_problem_also_after_a_step()
    {
        const string Kind = "Terra.Sim.Combat.Attack";
        var rules = NameList.WithForms(Rules);
        string[] After(params string[] names)
        {
            NameList[] listed = [new(Kind, true, names)];
            var saved = NameList.ToSave(listed);
            var kinds = saved.Kinds.ToArray();
            saved.RenameValue(Kind, "OldBow", "DrawBow");
            return NameList.Problems(NameList.Numbers(listed, kinds), rules);
        }
        Assert.Equal([], After("CutRight 0", "OldBow 8"));
        Assert.Equal([$"{Kind} has no CutRight 1.", $"{Kind} has no DrawBow 7."], After("CutRight 1", "OldBow 7"));
    }

    // A new record, building or good needs no step, but the list must have it. Else nobody finds a later change of it.
    [Fact]
    public void The_newest_list_has_the_names_of_the_rules()
    {
        var rules = NameList.WithForms(Rules);
        Assert.Equal([], rules.Select(kind => kind.Kind).Intersect(NeverSaved));
        var lines = NameList.Write(rules);
        var old = Listed(SaveSteps.Newest);
        var problems = NameList.Problems(old, rules);
        Assert.True(problems.Length == 0, $"""
            Some saves do not open any more. Add a step to SaveSteps, and run the tests again.
            When a name was only in your branch, it needs no step. Take the list of main, and run the tests again.
            When a record is only a row of a table, add it to {nameof(NeverSaved)}.
            {string.Join("\n", problems)}
            """);
        if (!NameList.Write(old).SequenceEqual(lines))
        {
            var file = Place($"format-{SaveSteps.Newest}-names.txt");
            Assert.True(IsLocal, $"{file} does not have all names. Run the tests on your computer, and commit the file.");
            File.WriteAllLines(file, lines);
        }
    }

    [Fact, Trait("Time", "Long")]
    public void A_town_of_each_format_still_opens_and_lives_on()
    {
        for (var format = 1; format <= SaveSteps.Newest; format++)
        {
            var world = SaveFile.Read(Save($"format-{format}-town", format, () =>
            {
                var town = SaveTests.Town();
                town.Run(300);
                return town.World;
            }), GameRules.Systems());
            Assert.Equal(9, world.All<Citizens.Citizen>().Count);
            for (var i = 0; i < 2_000; i++)
            {
                world.Tick();
            }
            Assert.Contains(world.All<Building>(), item => item.Component.Type == BuildingType.WoodCamp && !world.Has<Site>(item.Entity));
        }
    }

    // The list of an older game, and what the rules cannot open in it.
    [Theory]
    [InlineData("enum Good/  Bread/  Wood/record Stock/  Held Amounts Good/  Size Number")]
    [InlineData("enum Good/  Bread")] // A new good and a new record.
    [InlineData("record Stock/  Held Amounts Good/  Lost Text/  Size Number", "Stock has no field Lost Text.")]
    [InlineData("enum Good/  Bread/  Timber", "Good has no Timber.")]
    [InlineData("record Pile/  Size Number", "The rules have no Pile.")]
    [InlineData("record Good/  Bread", "The rules have no Good.")]
    [InlineData("record Stock/  Held Amounts Good", "Stock has the new field Size Number.")]
    [InlineData("record Stock/  Held Amounts Good/  Size Text", "Stock has the new field Size Number.", "Stock has no field Size Text.")]
    [InlineData("enum Attack/  Cut 0/  Shoot 1", "Attack has no Shoot 1.")] // A new attack in the middle moved its number.
    public void Only_a_new_kind_or_a_new_value_is_no_problem(string old, params string[] problems)
    {
        string[] rules = ["enum Attack", "  Cut 0", "  Kick 1", "  Shoot 2", "enum Good", "  Bread", "  Wood", "record Stock", "  Held Amounts Good", "  Size Number"];
        Assert.Equal(rules, NameList.Write(NameList.Read(rules)));
        Assert.Equal(problems, NameList.Problems(NameList.Read(old.Split('/')), NameList.Read(rules)));
    }

    // It gives the number of the kinds that the world has. A struct is always a part of a record.
    private static int Opens(SavedWorld saved)
    {
        saved.Stores.RemoveAll(store => DataShape.Find(store.Things[0].Kind.Name).IsValueType);
        return saved.Build([]).Stores.Count();
    }

    private static byte[] Save(string name, int format, Func<World> make) =>
        File.ReadAllBytes(Kept($"{name}.terra", format, path => File.WriteAllBytes(path, SaveTests.Written(make()))));

    private static string Kept(string name, int format, Action<string> make)
    {
        var file = Place(name);
        if (!File.Exists(file))
        {
            Assert.True(format == SaveSteps.Newest && IsLocal, $"{file} is missing.");
            make(file);
        }
        return file;
    }

    private static string Place(string name) => Path.Combine(SaveTests.Here(), name);

    private static World OneOfEach()
    {
        var (world, number) = (new World(1, []), 0);
        foreach (var type in SaveTests.Records.Where(type => type.IsClass && !NeverSaved.Contains(type.FullName)))
        {
            SaveTests.Put(world, Samples.Of(type, ref number));
        }
        return world;
    }
}

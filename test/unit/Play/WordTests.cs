using Terra.Sim.Civilizations;
using System.Text.Json;
using System.Text.RegularExpressions;
using Terra.Play.Build;
using Terra.Play.Selections;
using Terra.Play.Tutorial;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Sight;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed partial class WordTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly string[] Bars = ["Food", "Water", "Sleep", "Warmth"];
    private static readonly string[] Kin = ["Husband", "Wife", "Mother", "Father", "Son", "Daughter", "Brother", "Sister"];

    [GeneratedRegex(@"\{\d\}")]
    private static partial Regex Place();

    [Fact]
    public void Each_language_has_the_same_keys_with_the_same_places()
    {
        foreach (var other in Texts.Languages.Select(Texts.Load))
        {
            Assert.Equal(English.Keys.Order(), other.Keys.Order());
            foreach (var key in English.Keys)
            {
                Assert.NotEmpty(other[key].Trim());
                Assert.Equal(Place().Matches(English[key]).Select(match => match.Value).Order(), Place().Matches(other[key]).Select(match => match.Value).Order());
            }
        }
    }

    [Fact]
    public void Each_key_is_one_time_in_its_file()
    {
        // The last one of two would win, so the first place would say another thing.
        var words = typeof(Texts).Assembly;
        foreach (var name in words.GetManifestResourceNames().Where(name => name.EndsWith(".json", StringComparison.Ordinal)))
        {
            using var file = words.GetManifestResourceStream(name)!;
            Assert.NotNull(JsonDocument.Parse(file, new() { AllowDuplicateProperties = false }));
        }
    }

    [Fact]
    public void Each_reason_good_building_command_and_hint_has_words()
    {
        var keys = Enum.GetValues<Refusal>().Where(reason => reason != Refusal.None).Select(reason => $"refusal.{reason}")
            .Concat(GoodKinds.All.SelectMany(good => (string[])[$"good.{good}", $"units.{good}", $"units.{good}.one"]))
            .Concat(GoodKinds.Foods.Select(food => $"life.chart.{food}"))
            .Concat(Enum.GetValues<BuildingType>().SelectMany(type => (string[])[$"building.{type}", $"to.{type}", $"about.{type}", $"state.{type}", $"job.{type}", $"goes.Build.{type}", $"does.Build.{type}"]))
            .Concat(Enum.GetValues<Command>().SelectMany(command => (string[])[$"command.{command}", $"command.{command}.help"]))
            .Concat(ImportanceWords.All.SelectMany(importance => (string[])[$"importance.{importance}", $"importance.{importance}.help", $"said.importance.{importance}"]))
            .Concat(Enum.GetValues<Skill>().Where(skill => skill != Skill.None).Select(skill => $"skill.{skill}"))
            .Concat(Enum.GetValues<NoticeKind>().Select(kind => $"notice.{kind}"))
            .Concat(Enum.GetValues<MoodCause>().Select(cause => new MoodReason(cause, 0).Key))
            .Concat(Bars.SelectMany(need => Enum.GetValues<Level>().Select(level => $"need.{need}.{level}").Append($"need.{need}")))
            .Concat(Kin.Select(kin => $"kin.{kin}"))
            .Concat(Enum.GetNames<MenuType>().Select(type => $"menu.{type}"))
            .Concat(CityStage.Shared.SelectMany(stage => (string[])[$"stage.{stage.Name}", $"stage.{stage.Name}.help"]))
            .Append("mood.leaving")
            .Concat(Enum.GetValues<Piece>().Where(piece => piece != Piece.None).Select(piece => $"piece.{piece}"))
            .Concat(Enum.GetValues<Gain>().Where(gain => gain != Gain.None).Select(gain => $"gain.{gain}"))
            .Concat(Enum.GetValues<Way>().Select(way => $"knowledge.by.{way}"))
            .Concat(Enum.GetValues<Realm>().Select(realm => $"realm.{realm}"))
            .Concat(Enum.GetValues<Purpose>().Where(purpose => purpose is not (Purpose.Visit or Purpose.Look)).SelectMany(purpose => Journey.TonesOf(purpose).Select(tone =>
                new Journey(0, purpose, 0, Stage.Wait, 0, Load.None, Load.None, Tone: tone).Key)))
            .Concat(Enum.GetValues<Topic>().Where(topic => topic != Topic.None).Select(topic => $"message.{(topic >= Topic.Hungry ? "Propose" : "Visit")}.{topic}"))
            .Concat(Enum.GetValues<Teller>().Where(teller => teller != Teller.Eyes).Select(teller => $"told.{teller}"))
            .Concat(["message.Warn.Closed", "message.WarnOfTrees.Closed", "message.ComplainOfViolence.Closed", "message.ComplainOfDeal.Closed"])
            .Concat(Enum.GetValues<Pause>().Select(pause => $"trade.{pause}"))
            .Concat(Enum.GetValues<Trait>().Where(trait => trait != Trait.None).SelectMany(trait => new[] { Character.Key(trait, true), Character.Key(trait, false) }))
            .Concat(Enum.GetValues<Choice>().Where(choice => choice != Choice.None).Select(choice => $"choice.{choice}"))
            .Concat(Enum.GetValues<RelationPart>().Select(part => $"relation.{part}")).Append("relation.Grievances")
            .Concat(Enum.GetValues<RelationCause>().Select(cause => new RelationReason(RelationPart.Trust, cause, 0).Key))
            .Concat(Enum.GetValues<Stance>().Select(stance => $"stance.{stance}"))
            .Concat(Enum.GetValues<GrievanceCause>().Select(cause => $"grievance.{cause}"))
            .Concat(Enum.GetValues<Talks>().Select(talks => $"talks.{talks}"))
            .Concat(Enum.GetValues<Zone>().Select(zone => $"zone.{zone}"))
            .Concat(CityWords.Seasons.Select(season => $"season.{season}"))
            .Concat(LessonRows.All.SelectMany(row => (row.Forms.Count == 0 ? [""] : row.Forms.Select(form => $".{form}")).Prepend(".title").Select(end => $"tutorial.{row.Name}{end}")));
        Assert.Equal([], keys.Where(key => !English.Has(key)));
    }

    [Fact]
    public void No_two_pages_of_the_menu_have_the_same_name()
    {
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            var names = Enum.GetNames<MenuType>().Select(type => texts[$"menu.{type}"]).Concat(CityStage.Shared.Select(stage => texts[$"stage.{stage.Name}"])).ToList();
            Assert.Equal(names.Distinct(), names);
        }
    }

    [Theory]
    [InlineData("es_ES", "es")]
    [InlineData("es-MX.UTF-8", "es")]
    [InlineData("en_GB", "en")]
    [InlineData("ca_ES", "en")]
    [InlineData("", "en")]
    public void The_language_comes_from_the_computer(string locale, string language) => Assert.Equal(language, Texts.Choose(locale));

    [Fact]
    public void One_thing_is_not_a_plural()
    {
        Assert.Equal(("1 log", "2 logs"), (English["units.Wood", 1], English["units.Wood", 2]));
        Assert.Equal("no.such.key", English["no.such.key"]);
    }

    // A village with every kind of work runs for some days. No sentence may show a key, in no language.
    [Fact]
    public void Everybody_and_every_building_has_a_sentence_at_each_moment()
    {
        var town = new SmallTown(ground: (_, r) => r > 50 ? Ground.Stone : Ground.Grass);
        town.Building(BuildingType.Store, 28, 28, 0, (Good.Wood, 50), (Good.Straw, 12), (Good.Stone, 40), (Good.StoneAxe, 12), (Good.StonePick, 12), (Good.StoneFieldTools, 12), (Good.Flour, 3));
        town.Farm(12, 34, 16);
        town.Building(BuildingType.Quarry, 30, 54);
        town.Building(BuildingType.WoodCamp, 40, 34);
        town.Building(BuildingType.Hut, 20, 24);
        for (var i = 0; i < 30; i++)
        {
            town.Tree(47 + (i % 6), 36 + (i / 6));
        }
        for (var i = 0; i < 24; i++)
        {
            town.Person(26 + (i % 12), 40 + (i / 12), i < 2 ? 6 : 25);
        }
        foreach (var (type, c, r) in (ReadOnlySpan<(BuildingType, int, int)>)[(BuildingType.Mill, 10, 20), (BuildingType.Bakery, 20, 14), (BuildingType.DugWell, 30, 20), (BuildingType.Hut, 40, 20)])
        {
            town.Order(new PlaceBuilding(type, c, r, 0));
        }
        town.Order(new PlaceRoad(new([new(30, 44), new(31, 44)])));
        var languages = Texts.Languages.Select(Texts.Load).ToArray();
        var seen = new Dictionary<string, bool>();
        for (var i = 0; i < 600; i++)
        {
            town.Run(20);
            foreach (var texts in languages)
            {
                foreach (var sentence in Sentences(town.World, texts))
                {
                    Assert.DoesNotMatch(@"[a-z]\.[A-Z]|\{", sentence);
                    seen[sentence] = true;
                }
            }
        }
        Assert.Contains("Bakes bread", seen.Keys);
        Assert.Contains(seen.Keys, sentence => sentence.StartsWith("Brings ", StringComparison.Ordinal) && sentence.EndsWith(" to the store", StringComparison.Ordinal));
        Assert.Contains("Corta un árbol", seen.Keys);
        Assert.Contains("El grano crece", seen.Keys);
    }

    private static IEnumerable<string> Sentences(World world, Texts texts)
    {
        foreach (var (person, _) in world.All<Citizen>())
        {
            yield return PersonWords.Doing(world, texts, person.Id);
            yield return PersonWords.Job(world, texts, person.Id);
            yield return PersonWords.Hands(world, texts, person.Id);
        }
        foreach (var (building, _) in world.All<Building>())
        {
            yield return BuildingWords.State(world, texts, building.Id);
        }
        foreach (var notice in CityWords.Notices(world, texts))
        {
            yield return notice.Text;
        }
    }
}

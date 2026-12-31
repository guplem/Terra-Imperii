using Terra.Play.Cities;
using Terra.Play.History;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Notices;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;
using Notice = Terra.Play.Words.Notice;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Tests;

/// <summary>The right side of the screen: one list. Each row is about one thing.</summary>
public sealed class NoticeListTests
{
    private const int MostWords = 5;
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private IReadOnlyList<Notice> All => CityWords.AllNotices(World, English);

    public static TheoryData<NoticeKind> Kinds => [.. Enum.GetValues<NoticeKind>()];

    private void Tell(NoticeKind kind, Severity severity, int count = 1, bool isNews = false, int place = 0, int city = 0) =>
        World.Set(World.Create(), new RuleNotice(kind, severity, SmallTown.At(9, 9), place, count, World.Now, isNews ? World.Now + News.Lasts : 0, city, Pieces: new([Piece.DomeOven])));

    private static Notice Row(string id, Severity severity = Severity.Info, long since = 0, Length length = Length.Lasts, string key = "") =>
        new(id, 1, Severity: severity, Key: key) { Id = id, Since = since, Length = length };

    [Fact]
    public void Dangers_come_first_and_then_the_newest()
    {
        var order = NoticeList.Order([Row("old", Severity.Warning, 5), Row("new", since: 20), Row("danger", Severity.Danger, 1), Row("middle", since: 10)]);
        Assert.Equal(["danger", "new", "middle", "old"], order.Select(notice => notice.Id));
    }

    [Fact]
    public void Six_rows_are_on_the_screen_and_what_matters_shortly_goes_behind_first()
    {
        Notice[] all = [.. Enumerable.Range(0, 4).Select(i => Row($"moment{i}", length: Length.Moment)), .. Enumerable.Range(0, 3).Select(i => Row($"news{i}", length: Length.News)), Row("lasts0"), Row("lasts1")];
        Assert.Equal(["moment0", "news0", "news1", "news2", "lasts0", "lasts1"], NoticeList.Shown(all).Select(notice => notice.Id));
        Assert.Equal(all[..NoticeList.Most], NoticeList.Shown(all[..NoticeList.Most]));
    }

    [Fact]
    public void A_danger_a_messenger_and_a_favorite_are_never_behind_the_others()
    {
        Notice[] all =
        [
            .. Enumerable.Range(0, 5).Select(i => Row($"danger{i}", Severity.Danger)), Row("messenger", key: "notice.MessengerWaits"),
            Row("favorite", length: Length.Moment) with { IsFavorite = true }, Row("lasts"),
        ];
        Assert.Equal(all[..^1], NoticeList.Shown(all));
    }

    [Fact]
    public void A_warning_is_not_behind_harmless_rows_that_are_newer()
    {
        Notice[] all = [.. Enumerable.Range(0, 8).Select(i => Row($"site{i}", since: 10)), Row("no home", Severity.Warning)];
        Assert.Contains("no home", NoticeList.Shown(all).Select(notice => notice.Id));
    }

    [Fact]
    public void The_page_of_the_city_says_the_worst_first_and_each_sentence_once()
    {
        _town.Building(BuildingType.Mill, 10, 10, 0, (Good.Grain, 1));
        _town.Building(BuildingType.Mill, 10, 40, 0, (Good.Grain, 1));
        World.Set(World.Create(), new RuleNotice(NoticeKind.LittleFood, Severity.Warning, SmallTown.At(9, 9), 0, 0, World.Now - 200, 0));
        Tell(NoticeKind.FewTrees, Severity.Info);
        var rows = LifeWords.Problems(World, English, LifePage.Food);
        Assert.StartsWith("There is little food", rows[0].Text, StringComparison.Ordinal);
        Assert.Equal(3, rows.Select(row => row.Text).Distinct().Count());
    }

    [Fact]
    public void News_is_on_the_screen_for_five_minutes()
    {
        Tell(NoticeKind.FamilyLeft, Severity.Warning, 4, isNews: true);
        _town.WaitUntil(2_990);
        Assert.Single(All);
        _town.WaitUntil(3_010);
        Assert.Empty(All);
    }

    // The whole promise of the list: a click finds something true, or the row has no arrow.
    [Theory]
    [MemberData(nameof(Kinds))]
    public void Each_kind_has_a_thing_that_exists_or_no_arrow(NoticeKind kind)
    {
        // First with nothing at all, and then with a city around it.
        var gone = _town.Settler(20, 20);
        World.Destroy(gone);
        foreach (var hasCity in (bool[])[false, true])
        {
            if (hasCity)
            {
                _town.Building(BuildingType.Store, 30, 30);
                _town.Settler(22, 20);
            }
            var row = RuleNotices.Say(World, English, new(kind, Severity.Info, SmallTown.At(9, 9), gone.Id, 1, 0, 0, 0, gone.Id, new([Piece.DomeOven])), "row");
            Assert.True(row.Target == 0 || World.Has<Building>(new(row.Target)) || World.Has<Citizen>(new(row.Target)) || World.Has<Grave>(new(row.Target)));
            Assert.Equal(row.HasPlace, row.Target != 0 || kind is NoticeKind.NewStage or (>= NoticeKind.DiedOfAge and <= NoticeKind.DiedInCombat));
        }
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_kind_has_a_line_of_five_words(string language)
    {
        var texts = Texts.Load(language);
        var (town, city, _, _) = Neighbors.Two([], []);
        foreach (var kind in Enum.GetValues<NoticeKind>())
        {
            var stage = kind == NoticeKind.NewStage ? 1 : 7;
            var row = RuleNotices.Say(town.World, texts, new(kind, Severity.Info, SmallTown.At(9, 9), 0, stage, 0, 0, kind is NoticeKind.MessengerWaits || $"{kind}".Contains("Soldiers", StringComparison.Ordinal) ? city : 0, Pieces: new([Piece.DomeOven])), "row");
            Assert.False(row.Line.Length == 0 || row.Line.StartsWith("short.", StringComparison.Ordinal), $"{language}: {kind} has no short line");
            Assert.DoesNotContain('{', row.Line);

            // The name of a city or of a piece can have more words than one.
            Assert.True(row.Line.Replace(KnowledgeName(texts), "x", StringComparison.Ordinal).Split(' ').Length <= MostWords, $"{language}: \"{row.Line}\" is long");
        }

        static string KnowledgeName(Texts texts) => texts[$"piece.{Piece.DomeOven}"];
    }

    [Fact]
    public void Each_messenger_has_a_row_with_the_name_of_the_city()
    {
        _town.Building(BuildingType.Store, 30, 30);
        int[] guests = [Guest(1), Guest(2)];
        var rows = All.Where(notice => notice.Key == "notice.MessengerWaits").ToArray();
        Assert.Equal(guests.Order(), rows.Select(notice => notice.Target).Order());
        Assert.Equal(2, rows.Select(notice => notice.Line).Distinct().Count());
        Assert.Equal(2, rows.Select(notice => notice.Id).Distinct().Count());
        Assert.All(rows, row => Assert.Contains(World.CityName(row.Target), row.Text, StringComparison.Ordinal));

        int Guest(int number)
        {
            var person = _town.Settler(28 + number, 36).For(_town, _town.City(number * 20, 60, number == 1 ? "Veii" : "Caere"));
            World.Set(person, new Journey(0, Purpose.Greet, 0, Stage.Wait, 0, Load.None, Load.None));
            return person.Id;
        }
    }

    [Fact]
    public void All_places_with_nobody_to_work_are_one_row_that_finds_the_food_first()
    {
        _town.Building(BuildingType.Quarry, 10, 10);
        var mill = _town.Building(BuildingType.Mill, 30, 30, 0, (Good.Grain, 1));
        var row = Assert.Single(All, notice => notice.Key == "notice.no-workers");
        Assert.Equal((mill.Id, "2 places without workers"), (row.Target, row.Line));
        Assert.Contains("Mill: nobody works here", row.Text, StringComparison.Ordinal);
        Assert.Contains("Stone pit: nobody works here", row.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Everybody_with_no_home_has_the_button_for_a_home()
    {
        var (first, second) = (_town.Settler(20, 20), _town.Settler(22, 20));
        Tell(NoticeKind.NoHome, Severity.Warning, 2, place: first.Id);
        Assert.All((Entity[])[first, second], person =>
            Assert.Equal((StepKind.Build, "Build a hut", BuildingType.Hut), (Step(person)!.Kind, Step(person)!.Text, Step(person)!.Build)));
        World.Set(second, new Resident(_town.Building(BuildingType.Hut, 30, 30).Id));
        Assert.Null(Step(second));

        NextStep? Step(Entity person) => NextSteps.Of(World, English, All, person.Id);
    }

    [Theory]
    [InlineData(NoticeKind.DealRefused, StepKind.Neighbor)]
    [InlineData(NoticeKind.DoorsClosed, StepKind.Neighbor)]
    [InlineData(NoticeKind.Learned, StepKind.Knowledge)]
    [InlineData(NoticeKind.ChestFull, StepKind.Coins)]
    public void The_step_opens_the_page_that_the_notice_is_about(NoticeKind kind, StepKind step)
    {
        var store = _town.Building(BuildingType.Store, 30, 30);
        var city = step == StepKind.Neighbor ? _town.City(20, 60) : 0;
        var row = RuleNotices.Say(World, English, new(kind, Severity.Info, SmallTown.At(9, 9), store.Id, 1, 0, 0, city, Pieces: step == StepKind.Knowledge ? new([Piece.DomeOven]) : null), "row");
        Assert.Equal(step, NextSteps.Of(World, English, [row], store.Id)!.Kind);
    }

    [Fact]
    public void The_row_of_the_last_click_gives_the_step_when_two_rows_are_about_one_thing()
    {
        Notice[] rows = [Row("a") with { Build = BuildingType.Hut }, Row("b") with { Build = BuildingType.Well }];
        Assert.Equal(BuildingType.Hut, NextSteps.Of(World, English, rows, 1)!.Build);
        Assert.Equal(BuildingType.Well, NextSteps.Of(World, English, rows, 1, "b")!.Build);

        // The way out of another problem would be a false answer.
        Assert.Null(NextSteps.Of(World, English, [.. rows, Row("little food")], 1, "little food"));
    }

    [Fact]
    public void Soldiers_who_begin_to_march_are_a_new_danger_for_the_ear()
    {
        var gather = Row("danger:7", Severity.Danger, key: "notice.SoldiersGather");
        Assert.Equal(NoticeList.Dangers([gather]), NoticeList.Dangers([gather with { Text = "3 soldiers", Target = 5 }, Row("no home", Severity.Warning)]));
        Assert.NotEqual(NoticeList.Dangers([gather]), NoticeList.Dangers([gather with { Key = "notice.SoldiersCome" }]));
    }
}

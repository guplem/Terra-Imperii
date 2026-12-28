using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Notices;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Tests;

/// <summary>The right side of the screen: a line for what needs the player, and small signs for the news.</summary>
public sealed class NoticeBoardTests
{
    private const int MostWords = 5;
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private NoticeBoard Board => NoticeBoard.Of(CityWords.AllNotices(World, English));

    private void Tell(NoticeKind kind, Severity severity, int count = 1, long until = 0) =>
        World.Set(World.Create(), new RuleNotice(kind, severity, SmallTown.At(9, 9), 0, count, World.Now, until));

    [Fact]
    public void News_never_takes_the_place_of_what_needs_the_player()
    {
        Tell(NoticeKind.Birth, Severity.Info, 2, Settlers.Day);
        Tell(NoticeKind.Wedding, Severity.Info, 18, Settlers.Day);
        Tell(NoticeKind.HomesFull, Severity.Info);
        Tell(NoticeKind.NoHome, Severity.Warning, 15);
        Assert.Equal(["notice.NoHome", "notice.HomesFull"], Board.Needs.Select(notice => notice.Key));
        Assert.Equal([(NewsGroup.Birth, 2), (NewsGroup.Wedding, 18)], Board.News.Select(news => (news.Group, news.Count)));
    }

    [Fact]
    public void A_messenger_comes_before_a_warning_but_not_before_a_danger()
    {
        var order = CityWords.Order([Of("notice.NoHome", Severity.Warning), Of("notice.MessengerWaits", Severity.Info), Of("notice.Thirsty", Severity.Danger)]);
        Assert.Equal(["notice.Thirsty", "notice.MessengerWaits", "notice.NoHome"], order.Select(notice => notice.Key));

        static Terra.Play.Words.Notice Of(string key, Severity severity) => new(key, 0, Severity: severity, Key: key);
    }

    [Fact]
    public void A_loss_is_a_line_because_somebody_must_know_why()
    {
        Tell(NoticeKind.FamilyLeft, Severity.Warning, 4, Settlers.Day);
        Tell(NoticeKind.DiedOfHunger, Severity.Danger, 1, Settlers.Day);
        Tell(NoticeKind.DiedOfAge, Severity.Info, 1, Settlers.Day);
        Assert.Equal(["notice.DiedOfHunger", "notice.FamilyLeft"], Board.Needs.Select(notice => notice.Key));
        Assert.Equal([NewsGroup.Death], Board.News.Select(news => news.Group));
    }

    [Fact]
    public void The_number_of_a_sign_is_of_one_day()
    {
        void Wed() => News.Report(World, NoticeKind.Wedding, Severity.Info, SmallTown.At(9, 9), 1);
        Wed();
        _town.WaitUntil(Settlers.Day - 100);
        Wed();
        Assert.Equal(2, Board.News.Single().Count);
        _town.WaitUntil(Settlers.Day + 100);
        Wed();
        Assert.Equal(1, Board.News.Single().Count);
    }

    // The player can want to do something about them.
    [Theory]
    [InlineData(NoticeKind.TradeStopped)]
    [InlineData(NoticeKind.DealRefused)]
    public void The_end_of_a_trade_and_a_no_are_lines(NoticeKind kind)
    {
        Tell(kind, Severity.Info, 1, Settlers.Day);
        Assert.Single(Board.Needs);
        Assert.Empty(Board.News);
    }

    [Fact]
    public void The_sign_of_good_news_stays_one_day()
    {
        Tell(NoticeKind.Birth, Severity.Info, 1, Settlers.Day);
        _town.WaitUntil(Settlers.Day - 10);
        Assert.Single(Board.News);
        _town.WaitUntil(Settlers.Day + 10);
        Assert.Empty(Board.News);
    }

    // They only happen, so they are a sign and never a line.
    private static readonly NoticeKind[] GoodNews =
    [
        NoticeKind.Birth, NoticeKind.Wedding, NoticeKind.FamilyCame, NoticeKind.DiedOfAge, NoticeKind.GiftCame, NoticeKind.TradeWaits, NoticeKind.DoorsOpened,
        NoticeKind.MatterSolved, NoticeKind.Learned, NoticeKind.NewIdea, NoticeKind.DealAgreed, NoticeKind.DealDone, NoticeKind.DealLapsed,
        NoticeKind.PartLapsed, NoticeKind.ViewShared, NoticeKind.ViewEnded, NoticeKind.SoldiersLeft, NoticeKind.PayBegins, NoticeKind.SaleBegins, NoticeKind.NewStage,
    ];

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_problem_has_a_line_of_five_words(string language)
    {
        var texts = Texts.Load(language);
        foreach (var kind in Enum.GetValues<NoticeKind>().Except(GoodNews))
        {
            Tell(kind, Severity.Warning, 7);
        }
        foreach (var notice in CityWords.AllNotices(World, texts).Where(notice => notice.Key.Length > 0))
        {
            Assert.False(string.IsNullOrEmpty(notice.Line), $"{language}: {notice.Key} has no short line");
            Assert.DoesNotContain('{', notice.Line!);
            Assert.True(notice.Line!.Split(' ').Length <= MostWords, $"{language}: \"{notice.Line}\" is long");
        }
    }
}

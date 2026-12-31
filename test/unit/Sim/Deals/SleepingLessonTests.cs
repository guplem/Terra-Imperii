using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Deals;

/// <summary>A neighbor starts a deal with a lesson for a city whose stage is still closed.</summary>
public sealed class SleepingLessonTests
{
    private const int Us = Ownership.FirstCity;
    private const int Town = 1;

    // We are a hamlet that knows all but these pieces, and the neighbor likes us.
    private static DealTown Friends(params Piece[] missing)
    {
        var town = new DealTown();
        town.Town.Deposit(1, 100, Good.Clay);
        town.World.Set(Culture.Home(town.World, Us)!.Value, new StageReached(0, 0));
        KnowledgeRules.Teach(town.World, Culture.PeopleOf(town.World).Book.Select(row => row.Piece).Where(piece => !missing.Contains(piece)));
        town.Run(1);
        Relations.Remember(town.World, town.City, Us, RelationPart.Trust, RelationCause.Welcome, 20);
        return town;
    }

    private static Piece? Lesson(DealTown town, Journey? journey) =>
        journey is null ? null : town.World.Get<Deal>(new(journey.Subject)).Gives.Items.First(part => part.Kind == DealKind.Knowledge).Piece;

    [Fact]
    public void A_useful_lesson_comes_before_one_that_sleeps()
    {
        var town = Friends(Piece.Bricks, Piece.FrameSaw);
        Assert.Equal((true, false), (Sleepers.IsHidden(town.World, Us, Piece.Bricks), Sleepers.IsHidden(town.World, Us, Piece.FrameSaw)));
        Assert.Equal(Piece.FrameSaw, Lesson(town, Proposals.Choose(town.World, town.City, Us, town.Feels)));
    }

    // The judge of that city would only say that it is useless, and then no other deal comes for a year.
    [Fact]
    public void No_city_of_the_computer_hears_of_a_lesson_that_would_sleep()
    {
        var town = Friends(Piece.Bricks);
        town.World.Set(Culture.Home(town.World, town.City)!.Value, new StageReached(0, 0));
        KnowledgeRules.Teach(town.World, [Piece.Bricks]);
        StageRules.Open(town.World, 2);
        KnowledgeRules.Change(town.World, town.City, known => known with { Pieces = new(known.Pieces.Items.Where(item => item.Piece != Piece.Bricks)) });
        Relations.Remember(town.World, Us, town.City, RelationPart.Trust, RelationCause.Welcome, 20);
        var journey = Proposals.Choose(town.World, Us, town.City, Relations.Of(town.World, Us, town.City));
        Assert.Null(Lesson(town, journey));
    }

    [Fact]
    public void The_lesson_of_a_deal_that_they_began_opens_the_brick_house_on_the_day_of_the_town()
    {
        var town = Friends(Piece.Bricks);
        var journey = Proposals.Choose(town.World, town.City, Us, town.Feels);
        Assert.Equal(Piece.Bricks, Lesson(town, journey));
        Assert.True(Envoys.Send(town.World, town.City, journey!));
        town.Until(() => MessengerThatWaits(town) is not null, DealTown.Day);
        town.Town.Order(new AnswerMessenger(MessengerThatWaits(town)!.Value.Id, Choice.Accept));
        town.Until(() => KnowledgeRules.Knows(town.World, Piece.Bricks), 4 * DealTown.Day);
        Assert.Equal(Refusal.LaterStage, KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Us));

        // One of them taught it, and they still know it.
        var lesson = KnowledgeRules.Of(town.World, Us)!.Find(Piece.Bricks)!;
        Assert.Equal((Way.Lesson, town.City), (lesson.Way, Ownership.Of(town.World, new(lesson.Finder!.Person))));
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Bricks, town.City));

        for (var i = 0; i < CityStage.Shared[Town].People; i++)
        {
            town.Town.Settler(14 + i, 60);
        }
        town.Run(200);
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Us));

        // The sentence names who heard it first, so a click finds that person.
        var news = town.World.All<Notice>().Select(item => item.Component).Last(notice => notice is { Kind: NoticeKind.Learned, Piece: Piece.Bricks });
        Assert.Equal(KnowledgeRules.Of(town.World, Us)!.Find(Piece.Bricks)!.Finder!.Person, news.Place);
    }

    private static Entity? MessengerThatWaits(DealTown town) =>
        town.World.All<Journey>().Where(item => item.Component is { Purpose: Purpose.Propose, Host: Us, Stage: Stage.Wait }).Select(item => (Entity?)item.Entity).FirstOrDefault();
}

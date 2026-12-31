using Godot;
using Terra.Play.Asks;
using Terra.Play.Goods;
using Terra.Play.History;
using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Game.Play;

/// <summary>What the player does with the page about the life of the city.</summary>
internal sealed partial class PlayState
{
    /// <summary>The page about our own city is on the screen.</summary>
    public bool IsLifeOpen { get; private set; }

    /// <summary>A page takes the left side of the screen.</summary>
    public bool IsPageOpen => IsLifeOpen || IsRelationOpen || IsKnowledgeOpen || IsAchievementsOpen || IsChestOpen;

    /// <summary>The page of the achievements is on the screen.</summary>
    public bool IsAchievementsOpen { get; private set; }

    /// <summary>The words that point at the button of the achievements, or nothing. The notices make room for them.</summary>
    public Rect2 Pointing { get; set; }

    /// <summary>Opens or closes the page of the achievements. The time goes on.</summary>
    public void ToggleAchievements()
    {
        var opens = !IsAchievementsOpen;
        ClosePages();
        IsAchievementsOpen = opens;
    }

    public LifePage LifePage { get; private set; }

    /// <summary>How much of the past the player wants to see. It stays for the next time.</summary>
    public LifeTime LifeTime { get; set; }

    public void ToggleLife()
    {
        if (IsLifeOpen)
        {
            ClosePages();
            return;
        }
        OpenLife(LifePage);
    }

    public void OpenLife(LifePage page)
    {
        ClosePages();
        (IsLifeOpen, LifePage) = (true, page);
    }

    public void ClosePages()
    {
        IsRelationOpen = false;
        IsLifeOpen = false;
        IsKnowledgeOpen = false;
        IsAchievementsOpen = false;
        IsChestOpen = false;
    }

    /// <summary>How important this work is for the player, also when the order still waits.</summary>
    public Importance ImportanceOf(BuildingType type) => ImportanceWords.Of(world, clock.Waiting, type);

    public void Choose(BuildingType type, Importance importance)
    {
        if (importance == ImportanceOf(type))
        {
            return;
        }
        Give([new ChooseImportance(type, importance)]);
        Say(texts[$"said.importance.{importance}", texts[$"building.{type}"]]);
    }

    /// <summary>This store sells to families.</summary>
    public bool SellsAt(int store) => Terra.Play.Money.CoinWords.SellsAt(world, clock.Waiting, store);

    public void Sell(int store, bool sells)
    {
        if (sells != SellsAt(store))
        {
            Give([new SellHere(store, sells)]);
        }
    }

    /// <summary>Why this person is in the job.</summary>
    public JobHold HoldOf(int person) => JobWords.Of(world, clock.Waiting, person);

    /// <summary>Somebody of these people or of these places stays because of the player.</summary>
    public bool IsFixed(IReadOnlyList<int> selected) => Holds.IsOn(world, clock.Waiting, selected);

    /// <summary>Releases these people, or the people of these places. When nobody is fixed, it fixes them.</summary>
    public void TurnHold(IReadOnlyList<int> selected)
    {
        var isOn = IsFixed(selected);
        var orders = Holds.Turn(world, clock.Waiting, selected);
        Give(orders);
        if (orders.Count > 0 && selected.FirstOrDefault(id => world.Has<Position>(new(id))) is var first and not 0)
        {
            Tell(Terra.Play.Orders.Answer.Build, isOn ? "done.Release" : "done.Fix", PlaceOf(first));
        }
    }

    /// <summary>All people whom the player sent, wherever they work.</summary>
    public IReadOnlyList<int> AllFixed() => Holds.All(world, clock.Waiting);

    /// <summary>Selects all people whom the player sent, wherever they work.</summary>
    public void ShowFixed()
    {
        SetMode(Mode.Normal);
        Selection.Set(AllFixed());
    }

    /// <summary>The player chose the keeper of this home.</summary>
    public bool IsKeeperFixed(int home) => KeeperWords.IsChosen(world, clock.Waiting, home);

    /// <summary>Fixes the keeper of a home, or lets the family choose again.</summary>
    public void TurnKeeper(int home) => Give([new ChooseKeeper(home, IsKeeperFixed(home) ? 0 : KeeperWords.Of(world, home))]);

    /// <summary>The player chose the home of this family.</summary>
    public bool IsHomeFixed(int person) => FamilyWords.IsHomeChosen(world, clock.Waiting, person);

    /// <summary>Fixes the home of a family, or lets the family look for a better one again.</summary>
    public void TurnHome(int person) => Give([new MoveHome(person, IsHomeFixed(person) ? 0 : FamilyWords.HomeOf(world, person))]);

    /// <summary>What a store or a workplace holds, wants and takes, with the orders that still wait.</summary>
    public IReadOnlyList<ShelfRow> ShelvesOf(Entity place) => ShelfRows.Of(world, texts, clock.Waiting, place);

    /// <summary>How many places can share the numbers of this one.</summary>
    public int ShelvesAlike(Entity place, Good good) => ShelfRows.Alike(world, place, good);

    public void FixShelf(Entity place, ShelfRow row, bool isForAll = false)
    {
        Give([ShelfRows.Fix(place, row, isForAll)]);
        if (isForAll)
        {
            Say(texts["said.shelf.all", Interface.TopBar.Capital(row.Name)]);
        }
    }

    /// <summary>What the player asked a place for, with the orders that still wait.</summary>
    public IReadOnlyList<AskRow> AsksOf(Entity place) => AskRows.Of(world, texts, clock.Waiting, place);

    public void Ask(AskFor ask) => Give([ask]);

    public void StopAsking(Entity place, AskRow row) => Give([new StopAsking(place.Id, row.Good, row.IsBring)]);

    /// <summary>The city sets the numbers of this good again.</summary>
    public void FreeShelf(Entity place, Good good) => Give([new FreeShelf(place.Id, good)]);

    /// <summary>A click on a line of the page: it goes to the place, or selects the people.</summary>
    public void Follow(LifeRow row)
    {
        if (row.Notice is { } notice)
        {
            ClosePages();
            Help(notice);

            // The page also has advice that is not on the list, so the panel has another button, or none.
            if (notice.Build is { } type && (notice.Target == 0 || StepOf(notice.Target)?.Build != type))
            {
                Take(new(StepKind.Build, "", "", type));
            }
        }
        else if (row.Things.Count > 0)
        {
            Show(row.Things);
        }
    }

    /// <summary>Closes the page, selects these things and goes there.</summary>
    public void Show(IReadOnlyList<int> things)
    {
        ClosePages();
        Selection.Set(things);

        // The middle of people who live far from each other can be an empty meadow.
        GoTo([MiddleOne(things)]);
    }

    private int MiddleOne(IReadOnlyList<int> things)
    {
        var places = things.Where(id => world.Has<Position>(new(id))).Select(id => (Id: id, At: world.Get<Position>(new(id)))).ToArray();
        if (places.Length == 0)
        {
            return things[0];
        }
        var (x, z) = (places.Average(item => item.At.X), places.Average(item => item.At.Z));
        return places.MinBy(item => Math.Abs(item.At.X - x) + Math.Abs(item.At.Z - z)).Id;
    }
}

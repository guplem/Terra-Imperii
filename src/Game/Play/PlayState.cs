using Godot;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Net.Sharing;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Keys;
using Terra.Play.Knowledge;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>
/// What the player does now, for the keys, the mouse and the panels. Each button and each key call the same method
/// here, so both always do the same.
/// </summary>
internal sealed partial class PlayState(SimWorld world, GameClock clock, CityView city, StrategyCamera camera, Texts texts)
{
    private int _lastIdle;

    public SimWorld World => world;

    public GameClock Clock => clock;

    /// <summary>The players of a shared city, or null when the player is alone.</summary>
    public Party? Party => clock.Turns as Party;

    public CityView City => city;

    public StrategyCamera Camera => camera;

    public Texts Texts => texts;

    public Selection Selection { get; } = new();

    public Hints Hints { get; } = new();

    public SmartClick SmartClick { get; } = new(world);

    public Mode Mode { get; private set; }

    /// <summary>The building at the pointer in the mode <see cref="Mode.Placing"/>.</summary>
    public Design Held { get; private set; }

    public BuildingType Type => Held.Type;

    /// <summary>The open page of the menu of buildings.</summary>
    public int Page { get; private set; }

    /// <summary>A short answer at a place of the world.</summary>
    public event Action<Answer, string, Vector2>? Answered;

    /// <summary>A short text for the whole screen, such as "Group 1 saved".</summary>
    public event Action<string>? Said;

    /// <summary>The key of a button was pressed.</summary>
    public event Action<KeyAction>? KeyUsed;

    /// <summary>The building at the pointer should have this turn.</summary>
    public event Action<int>? Turned;

    /// <summary>The player wants to be this person.</summary>
    public event Action<int>? Led;

    /// <summary>The key of the text that the screen shows while the time stops.</summary>
    public string PausedWords { get; set; } = "paused";

    /// <summary>The menu of the play lies over the city, so the city says nothing about its pause.</summary>
    public bool IsMenuOpen { get; set; }

    /// <summary>The menu of buildings is open, so the letters choose a building and no command.</summary>
    public bool HasMenu => Mode is Mode.Menu or Mode.Placing or Mode.Replacing;

    /// <summary>Esc with nothing to go back from.</summary>
    public event Action? MenuAsked;

    public void AskMenu() => MenuAsked?.Invoke();

    /// <summary>The words of a serious problem, or null. They stay on the screen.</summary>
    public string? Problem { get; private set; }

    public void Break(string file) => Problem = texts["error.rules", file];

    /// <summary>The goods that stay in the top bar. A save keeps them.</summary>
    public PinnedGoods Pins { get; set; } = new();

    /// <summary>The player does not want the goals.</summary>
    public bool HasGoals { get; set; } = true;

    public void Say(string text) => Said?.Invoke(text);

    public void Use(KeyAction action) => KeyUsed?.Invoke(action);

    public void SetMode(Mode mode)
    {
        Mode = mode;
        Deeds.Close();

        // Only the menu takes the letters away from the camera.
        camera.HasLetters = mode is not (Mode.Menu or Mode.Replacing);
    }

    // During a pause, the rules do nothing yet. So the answer comes from here, and the same order never waits two times.
    private void Finish(Command command, IReadOnlyList<int> selected)
    {
        var waiting = clock.Waiting.ToHashSet();
        var words = CommandOrders.Done(world, command, selected);
        Order[] orders = [.. CommandOrders.Of(world, command, selected).Where(order => !waiting.Contains(order))];
        Give(orders);
        if (selected.FirstOrDefault(id => world.Has<Position>(new(id))) is var first and not 0)
        {
            Tell(Terra.Play.Orders.Answer.Build, orders.Length > 0 ? words : "done.already", PlaceOf(first));
        }
    }

    /// <summary>A building of the menu, for a new place or in the place of the selected ones.</summary>
    public void Choose(Design design)
    {
        if (OpenIfUnknown(design))
        {
            return;
        }
        if (Mode != Mode.Replacing)
        {
            Hold(design);
            return;
        }
        if (!Replacing.CanBecome(design.Type))
        {
            return;
        }
        var change = Change(design);
        Give(change.Response.Orders);
        foreach (var (building, reason) in change.Refused.DistinctBy(item => item.Reason))
        {
            Tell(Terra.Play.Orders.Answer.No, Response.KeyOf(reason), PlaceOf(building));
        }
        if (change.Fits.Count > 0)
        {
            Tell(change.Response.Answer, change.Response.Text, PlaceOf(change.Fits[0]));
        }
        SetMode(Mode.Normal);
    }

    /// <summary>Things that are gone leave the selection. A menu for them closes.</summary>
    public void AfterTick()
    {
        Selection.DropGone(world);
        if (Mode == Mode.Bringing && !HasOrders)
        {
            SetMode(Mode.Normal);
        }
        var needs = Mode switch { Mode.Replacing => Command.Replace, Mode.GivingWork => Command.GiveWork, Mode.Attacking => Command.Attack, _ => (Command?)null };
        if (needs is { } command && !Commands.Shared(world, Selection.Active(world)).Contains(command))
        {
            SetMode(Mode.Normal);
        }
    }

    /// <summary>The rules changed their mind after the click, such as for two buildings on one place.</summary>
    public void Refused(RefusedOrder refused)
    {
        if (refused.Order is Perform perform && (perform.Act.Deed == Deed.Stride || !world.Has<Position>(new(perform.Person))))
        {
            // A step of a body that the player just left.
            return;
        }
        var key = Response.KeyOf(refused.Reason);
        Vector2? place = refused.Order switch
        {
            PlaceBuilding order => new(order.Column * 2, order.Row * 2),
            PlaceFarm order => new(order.Column * 2, order.Row * 2),
            PlaceCanal { Cells.Count: > 0 } order => new(order.Cells[0].C * 2, order.Cells[0].R * 2),
            PlaceRoad { Cells.Count: > 0 } order => new(order.Cells[0].C * 2, order.Cells[0].R * 2),
            Replace order when world.Has<Position>(new(order.Building)) => PlaceOf(order.Building),
            _ => null,
        };
        if (place is { } at)
        {
            Tell(Terra.Play.Orders.Answer.No, key, at);
            return;
        }
        Say(texts[key]);
    }

    private Vector2 PlaceOf(int id) => world.Get<Position>(new(id)) is var at ? new(at.X / 1000f, at.Z / 1000f) : default;

    public void ToggleMenu()
    {
        Page = 0;
        SetMode(Mode is Mode.Menu or Mode.Replacing ? Mode.Normal : Mode.Menu);
    }

    /// <summary>Opens a page of the menu. The page after the last one is the first one.</summary>
    public void Turn(int page) => Page = BuildMenu.Next(world, page);

    public void Hold(Design design)
    {
        (Held, Suggested) = (design, null);
        Page = Math.Max(0, BuildMenu.Pages.ToList().FindIndex(page => page.Entries.Any(entry => entry.Design == design)));
        SetMode(Mode.Placing);
        if (Digs)
        {
            Ground.Look();
        }
    }

    /// <summary>A click on a notice: it goes to the place, and starts the building that would help.</summary>
    public async void Help(Notice notice)
    {
        if (KnowledgeSheet.Of(world, notice) is { } piece)
        {
            OpenKnowledge(piece);
            return;
        }
        if (notice.Key is "notice.ChestFalls" or "notice.ChestFull" or "notice.LessPay")
        {
            OpenChest();
            return;
        }
        if (RelationWords.IsOnThePage(notice))
        {
            OpenRelation(notice.Target);
            if (RelationWords.IsAboutDeals(notice))
            {
                OpenDeals();
            }
            return;
        }
        // The grave of a dead person is nothing to see before the family laid the stone.
        Selection.Set(world.Has<Position>(new(notice.Target)) && Kind.Of(world, notice.Target).Thing != Thing.None ? [notice.Target] : []);
        if (Selection.Items.Count > 0)
        {
            GoTo(Selection.Items);
        }
        else if (notice.At is { } at)
        {
            camera.GoTo(new(at.X / 1000f, at.Z / 1000f));
        }
        if (notice.Build is not { } type)
        {
            return;
        }
        if (OpenIfUnknown(type))
        {
            return;
        }
        Hold(type);
        if (Digs)
        {
            await Ground.Look();
            GoToStone();
        }
    }

    /// <summary>Gives orders to the rules. The answer on the ground comes at once, before the rules do it.</summary>
    // After an error the rules take no orders, so an answer would be false.
    private void Tell(Answer answer, string text, Vector2 place)
    {
        if (Problem is null)
        {
            Answered?.Invoke(answer, text, place);
        }
    }

    public void Give(IReadOnlyList<Order> orders)
    {
        foreach (var order in orders)
        {
            clock.Give(order);
            Hints.Gave(world, order);
        }
    }

    public void Answer(Response response, Vector2 place)
    {
        foreach (var order in response.Orders)
        {
            clock.Give(order);
        }
        Hints.Gave(world, response);
        Tell(response.Answer, response.Text, place);
    }

    /// <summary>Builds what the pointer holds.</summary>
    public void Build(Draft draft, Vector2 place)
    {
        if (!draft.Fits)
        {
            Tell(Terra.Play.Orders.Answer.No, Response.KeyOf(draft.Reason), place);
            return;
        }
        Give([draft.Order]);
        Sounds.PlayAt(Sound.BuildingPlaced, new(place.X, 0, place.Y));
        Tell(Terra.Play.Orders.Answer.Build, "order.placed", place);
    }

    /// <summary>Selects the next person with nothing to do, and goes there.</summary>
    public void NextIdle()
    {
        var idle = CityWords.Idle(world);
        if (idle.Count == 0)
        {
            Say(texts["idle.none"]);
            return;
        }
        _lastIdle = idle.FirstOrDefault(id => id > _lastIdle, idle[0]);
        Selection.Set([_lastIdle]);
        GoTo([_lastIdle]);
    }

    /// <summary>The first store is the heart of the city.</summary>
    public void GoHome()
    {
        if (Home is { } home)
        {
            GoTo([home.Id]);
        }
    }

    private Entity? Home => world.Ours<Building>().Where(item => item.Component.Role == Role.Store)
        .Select(item => (Entity?)item.Entity).FirstOrDefault();

    /// <summary>Does a button of the panel of the selection.</summary>
    public void Do(Command command)
    {
        var selected = Selection.Active(world);
        if (!Offered.Contains(command))
        {
            return;
        }
        switch (command)
        {
            case Command.GiveWork:
                SetMode(Mode.GivingWork);
                break;
            case Command.Attack:
                SetMode(Mode.Attacking);
                break;
            case Command.Replace:
                Page = 0;
                SetMode(Mode.Replacing);
                break;
            case Command.Center:
                Center(selected);
                break;
            case Command.ShowWorkers:
                // The menu can wait for another type of the building, and the workers are none.
                SetMode(Mode.Normal);
                Selection.Set([.. selected.SelectMany(id => HireSystem.Workers(world, new(id))).Select(worker => worker.Id)]);
                break;
            case Command.TakeControl:
                Led?.Invoke(selected[0]);
                break;
            case Command.ChangeEffort:
                var type = world.Get<Building>(new(selected[0])).Type;
                Choose(type, EffortWords.After(EffortOf(type)));
                break;
            case Command.BuildAnother:
                var model = world.Get<Building>(new(selected[0]));
                Hold(Culture.DesignOf(world, model));
                Turned?.Invoke(model.Degrees);
                break;
            default:
                Finish(command, selected);
                break;
        }
    }
}

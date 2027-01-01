using Godot;
using Terra.Play.Cities;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;

namespace Terra.Game.Play;

/// <summary>What the words at the pointer say.</summary>
/// <param name="Deed">What a right click does.</param>
/// <param name="More">The other actions, which a hold of the button shows.</param>
internal sealed record Foreseen(Foretold Deed, int More);

/// <summary>What a right click will do, before it happens, and the list of a long one.</summary>
internal sealed partial class PlayState
{
    // A hold is hard to discover, so the first times the words explain it.
    private const int Lessons = 3;

    // With Shift, the same place is another question.
    private const int Later = 100;

    private readonly Preview<Foreseen> _preview = new();
    private (int Version, bool Has) _people = (-1, false);
    private double _seconds;
    private int _lessons;
    private Foreseen? _taught;

    // Kept, because a new function for each picture is work for the memory cleaning.
    private Func<Foreseen?>? _tell;
    private Aim _aim;

    /// <summary>The words of this moment, or null.</summary>
    public Foreseen? Foreseen { get; private set; }

    /// <summary>The words explain the hold, and do not only show the number of the other actions.</summary>
    public bool TeachesHold => _lessons <= Lessons;

    /// <summary>The list of a long right click.</summary>
    public DeedMenu Deeds => field ??= new(texts, SmartClick);

    /// <summary>What people bring in the mode <see cref="Mode.Bringing"/>.</summary>
    public Portion? Portion { get; private set; }

    /// <summary>Somebody of the selection takes orders.</summary>
    public bool HasOrders
    {
        get
        {
            if (_people.Version != Selection.Version)
            {
                _people = (Selection.Version, Selection.Active(world).Any(id => Kind.Of(world, id) is { IsPerson: true, IsForeign: false }));
            }
            return _people.Has;
        }
    }

    /// <summary>Looks at the place below the pointer in each picture. The rules answer only now and then.</summary>
    /// <param name="aim">What is below the pointer, or null when it is not over the world.</param>
    /// <param name="delta">The time of the picture.</param>
    public void Foresee(Aim? aim, double delta)
    {
        _seconds += delta;
        Deeds.Follow(Selection.Version);
        var isAsked = aim is not null && !Deeds.IsOpen && HasOrders && Mode is Mode.Normal or Mode.Menu or Mode.GivingWork or Mode.Attacking or Mode.Bringing;
        Question? question = isAsked && aim is { } here ? new(here.Target, Terra.Sim.Terrain.Cell.Of(PlaceOf(here)), Selection.Version, (int)Mode + (IsAdding ? Later : 0)) : null;
        _aim = aim ?? default;
        Foreseen = _preview.Look(question, _seconds, _tell ??= () => Tell(_aim));
        if (Foreseen is { More: > 0 } now && _lessons <= Lessons && !ReferenceEquals(now, _taught) && now.Deed.Says(_taught?.Deed) != true)
        {
            (_taught, _lessons) = (now, _lessons + 1);
        }
    }

    /// <summary>The right button, or the click of the mode. The rules answer with the same function as before the click.</summary>
    public void Order(Aim aim)
    {
        var (before, mode) = (Foreseen, Mode);
        var response = Ask(aim);
        SetMode(mode is Mode.GivingWork or Mode.Attacking or Mode.Bringing ? Mode.Normal : mode);
        if (response is null)
        {
            return;
        }
        if (mode == Mode.Bringing && response.Answer == Terra.Play.Orders.Answer.No && Portion is not null)
        {
            // A wrong place takes nothing away. The player can try the next one.
            SetMode(Mode.Bringing);
        }
        _preview.Use();
        Foreseen = null;
        var words = SmartClick.Words(texts).Of(response, aim.Target, Selection.Active(world).Count);
        // The world changed since the words came. The click counts, so the answer says what happens now.
        var isNews = before is { Deed.IsQuiet: false } && !words.IsRefused && before.Deed.Title != words.Title;
        Obey(isNews ? response with { Text = words.Title } : response, new(aim.Ground.X, aim.Ground.Z));
    }

    /// <summary>A long right click. It is false when there is only one action.</summary>
    public bool OpenDeeds(Aim aim)
    {
        if (!HasOrders || !Deeds.Open(Selection.Active(world), aim.Target, PlaceOf(aim), Selection.Version))
        {
            return false;
        }
        _lessons = Lessons + 1;
        (_opened, Foreseen) = (aim, null);
        _preview.Use();
        return true;
    }

    private Aim _opened;

    /// <summary>The player chose a row of the list.</summary>
    public void ChooseDeed(int row)
    {
        Deeds.Follow(Selection.Version);
        if (Deeds.Choose(row) is not { } chosen)
        {
            return;
        }
        if (chosen.Portion is { } portion)
        {
            Portion = portion;
            SetMode(Mode.Bringing);
        }
        else if (chosen.Response is { } response)
        {
            Obey(response, new(_opened.Ground.X, _opened.Ground.Z));
        }
    }

    private Response? Ask(Aim aim)
    {
        var active = Selection.Active(world);
        return Mode switch
        {
            Mode.Attacking => SmartClick.Attack(active, aim.Target, PlaceOf(aim)),
            Mode.Bringing when Portion is { } portion => SmartClick.Bring(active, portion, aim.Target),
            _ => SmartClick.At(active, aim.Target, PlaceOf(aim)),
        };
    }

    private Foreseen? Tell(Aim aim)
    {
        var words = SmartClick.Words(texts);
        if (Selection.Active(world) is [var only] && only == aim.Target)
        {
            // Nobody goes to where they are.
            return null;
        }
        if (aim.Target <= 0 && Mode != Mode.Bringing && Sights.Of(world, Ownership.FirstCity, PlaceOf(aim)) == View.Unknown)
        {
            return new(words.IntoTheUnknown(), 0);
        }
        if (Mode == Mode.Bringing && Portion is { } portion)
        {
            return new(words.Of(portion, Ask(aim), aim.Target), 0);
        }
        var active = Selection.Active(world);
        if (Mode is Mode.Normal or Mode.Menu)
        {
            // The first one is the answer of a quick click, so the rules work only once.
            var all = SmartClick.All(active, aim.Target, PlaceOf(aim));
            return all is [{ Response: { } first }, ..] ? new(words.Of(first, aim.Target, active.Count), all.Count - 1) : null;
        }
        return Ask(aim) is { } response ? new(words.Of(response, aim.Target, active.Count), 0) : null;
    }

    private static Position PlaceOf(Aim aim) => new((int)(aim.Ground.X * 1000), (int)(aim.Ground.Z * 1000));
}

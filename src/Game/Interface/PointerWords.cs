using Godot;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Orders;
using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Game.Interface;

/// <summary>
/// The words near the pointer: the box of a selection, if a building fits and what it costs, and the short answers
/// that rise from the ground after an order.
/// </summary>
internal sealed partial class PointerWords : Control
{
    private const float AnswerSeconds = 1.5f;
    private const float MostWide = 290;
    private const float RefusalSeconds = 3.2f;

    private readonly PlayState _play;
    private readonly Controls _controls;
    private readonly Placer _placer;
    private readonly Func<Vector2, float> _height;
    private readonly MarblePlate _plate = Style.Quiet(new MarblePlate(12) { Name = "PointerWords", Visible = false });
    private readonly Label _title = Style.Text("", Style.Name, Style.TerracottaDark, true);
    private readonly Label _state = Style.Text("", Style.Body);
    private readonly DeedLines _deed = new();
    private readonly OwnerSign _owner = new() { Name = "Owner" };
    private readonly VBoxContainer _plan;
    private readonly GoodTable _price;
    private readonly Label _help = Style.Sentence("", MostWide, Style.Small, Style.SoftInk);
    private readonly List<(PanelContainer Plate, Vector2 Place, float Age, float Life)> _answers = [];

    private (Mode Mode, Portion? Portion, string Help, Foreseen Asks)? _asked;
    private Draft? _counted;
    private (int Source, long Now, Foreseen Words)? _wild;
    private int _trees;
    private (string Text, bool IsGood)? _ground;
    private GoodLine? _found;

    // The keys show only the first times that the player places something.
    private const int Lessons = 3;
    private bool? _teachesKeys;
    private bool? _teachesWild;

    public PointerWords(PlayState play, IconStudio studio, Controls controls, Placer placer, Func<Vector2, float> height)
    {
        (_play, _controls, _placer, _height) = (play, controls, placer, height);
        _price = new(studio, MostWide);
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _plan = Style.Column(3, _title, _state, _price, _help);
        _plate.AddChild(Style.Column(2, _owner, _plan, _deed));
        AddChild(_plate);
        play.Answered += Rise;
    }

    public PointerWords()
        : this(null!, null!, null!, null!, _ => 0)
    {
    }

    /// <summary>The page over the city, or null. A key can open it below a mouse that stands still.</summary>
    public MarblePlate? Cover { get; set; }

    /// <summary>The menu of buildings. The plate goes to the left of it, so the player can still choose another one.</summary>
    public MarblePlate? Menu { get; set; }

    private Texts Texts => _play.Texts;

    public override void _Process(double delta)
    {
        QueueRedraw();
        _plate.IsOpen = _controls.IsOverWorld && Cover?.GetGlobalRect().HasPoint(_controls.Mouse) != true && Fill();
        if (_plate.IsOpen)
        {
            _plate.ResetSize();
            var place = Style.Inside(_controls.Mouse + new Vector2(26, 24), _plate.Size, Size);
            if (Menu is { IsOpen: true } menu && new Rect2(place, _plate.Size).Intersects(menu.Whole.Grow(6)))
            {
                place = Style.Inside(new(Mathf.Min(place.X, menu.Whole.Position.X - _plate.Size.X - 8), place.Y), _plate.Size, Size);

                // Beside a mouse that is near the menu there is no room, so the plate stands above it.
                place.Y = new Rect2(place, _plate.Size).HasPoint(_controls.Mouse) ? Mathf.Max(8, _controls.Mouse.Y - _plate.Size.Y - 18) : place.Y;
            }
            _plate.Position = place;
        }
        Rising((float)delta);
    }

    public override void _Draw()
    {
        if (_controls.Box is { } box)
        {
            DrawRect(box, new Color(Marks.Selected, 0.14f));
            DrawRect(box.Grow(1), new Color(Style.Ink, 0.5f), false, 1);
            DrawRect(box, new Color("ffedb0"), false, 1.6f);
        }
    }

    private bool Fill()
    {
        var mode = Choosing();
        var seen = _play.Foreseen is { } now && (!now.Deed.IsQuiet || _play.Mode is Mode.Normal or Mode.Menu) ? now : mode?.Asks ?? Growing();
        var draft = seen is null && _play.Mode == Mode.Placing ? _placer.Draft : null;
        if (_play.Mode != Mode.Placing)
        {
            _teachesKeys = null;
        }
        var isTheirs = _play.Mode != Mode.Placing && ShowOwner();
        if (seen is null && draft is null && !isTheirs)
        {
            // The plate fades with its last words, and not as an empty box.
            return false;
        }
        (_owner.Visible, _deed.Visible, _plan.Visible) = (isTheirs, seen is not null, seen is null && draft is not null);
        if (seen is not null)
        {
            _deed.Show(Texts, seen, _play.TeachesHold, mode?.Help ?? (seen == _wild?.Words && TeachesWild() ? Texts["wild.select"] : ""));
            return true;
        }
        if (draft is null)
        {
            return true;
        }
        _teachesKeys ??= Lesson.Take("placing", Lessons);
        Describe(draft);
        _help.Visible = _teachesKeys == true;
        return true;
    }

    // Whose the thing below the pointer is, in the color of its mark and in words. For our own things it says nothing.
    private bool ShowOwner()
    {
        var thing = _controls.Aim.Target;
        if (NeighborNews.FlagOfThing(_play.World, thing) is not { } flag)
        {
            return false;
        }
        _owner.Show(flag, TopBar.Capital(NeighborNews.CityOf(_play.World, Texts, thing)));
        return true;
    }

    private bool TeachesWild() => _teachesWild ??= Lesson.Take("gathering", Lessons);

    // A bush looks like the other plants. So it says what it is, also when nobody is selected.
    private Foreseen? Growing()
    {
        var source = new Entity(_controls.Aim.Target);
        if (_play.Mode != Mode.Normal || _play.HasOrders || !_play.World.TryGet<Wild>(source, out var wild))
        {
            _wild = null;
            return null;
        }
        if (_wild is not { } known || (known.Source, known.Now) != (source.Id, _play.World.Now))
        {
            known = (source.Id, _play.World.Now, new(new(Answer.Carry, Texts[$"wild.{wild.Type}"], WildRules.Left(wild, _play.World.Now) > 0 ? "" : WildWords.State(_play.World, Texts, source.Id), Lasts.Once, []), 0));
            _wild = known;
        }
        return known.Words;
    }

    // What a mode asks for while the pointer is over nothing useful. The deeds have the same lines, so the plate keeps its form.
    private (Foreseen Asks, string Help)? Choosing()
    {
        if (_play.Mode is not (Mode.GivingWork or Mode.Attacking or Mode.Bringing))
        {
            return null;
        }
        var help = Texts[_play.Mode switch { Mode.GivingWork => "work.help", Mode.Attacking => "attack.help", _ => "deed.bring-to.help" }];
        if (_asked is not { } asked || (asked.Mode, asked.Portion, asked.Help) != (_play.Mode, _play.Portion, help))
        {
            var (sign, title, result) = _play.Mode switch
            {
                Mode.GivingWork => (Answer.Build, Texts["command.GiveWork"], Texts["work.pick"]),
                Mode.Attacking => (Answer.Fight, Texts["command.Attack"], Texts["attack.pick"]),
                _ => (Answer.Carry, _play.Portion is { } portion ? Texts["deed.bring-to", Texts[$"units.{portion.Good}", portion.Each]] : "", ""),
            };
            asked = (_play.Mode, _play.Portion, help, new(new(sign, title, result, Lasts.Once, []), 0));
            _asked = asked;
        }
        return (asked.Asks, help);
    }

    private void Describe(Draft draft)
    {
        var type = draft.Building.Type;
        if (draft != _counted)
        {
            (_counted, _trees) = (draft, draft.Trees(_play.World));
            _ground = !draft.Fits ? null
                : draft.Building.Role == Role.Farm ? WaterWords.Brief(_play.World, Texts, draft.Cells)
                : LandWord.Of(_play.World, Texts, draft.Building, _play.Wood, wild: _play.Wild) is { } land ? (draft.Building.Role == Role.Gather ? land.Text : land.Brief, land.IsGood) : null;
            _found = draft.Fits && draft.Building.Role == Role.Gather ? WildWords.Row(_play.World, Texts, _play.Wild.Of(_play.World, draft.Building)) : null;
        }
        var name = BuildingWords.Name(_play.World, Texts, draft.Building);
        _title.Text = draft.Fits && draft.Building.Kind.Deck is not null ? Texts["place.long", name, draft.Building.Length * Terra.Sim.Terrain.Land.CellSize / 1000] : name;

        var work = _play.Work.Of(_play.World, draft);
        long? coins = work is null ? null : Sim.Money.SitePrices.Of(_play.World, draft.Building.Kind, work, Math.Max(1, draft.Copies));

        // One line says if it is good here. The worst thing wins, because the player must know it before the click.
        var (words, level) = !draft.Fits ? (Texts[Response.KeyOf(draft.Reason)], Level.Bad)
            : _placer.HasNoWay ? (Texts["place.no-way"], Level.Low)
            : _placer.Host is { } city ? (Texts["place.foreign", RelationWords.Name(_play.World, city)], Level.Low)
            : draft.Bad.Count > 0 ? (Texts["place.partly", draft.Bad.Count], Level.Low)
            : _ground is { IsGood: false } bad ? (bad.Text, Level.Low)
            : Placer.HasDrag(type) && !_placer.IsDragging ? (Texts[$"shape.{type}"], Level.Good)
            : CoinWords.TooDear(_play.World, Texts, coins) is { } dear ? (dear, Level.Low)
            : _trees > 0 ? (Texts["place.trees", _trees], Level.Good)
            : (_ground?.Text ?? Texts["place.fits"], Level.Good);
        Style.Say(_state, words, MostWide);
        _state.AddThemeColorOverride("font_color", Style.Of(level));

        // The price of this plan, because a longer bridge needs more.
        var cost = draft.Building.Kind.Cost.Times(Math.Max(1, draft.Copies));
        var hasWork = draft.Copies != 0 && work is not null;
        var price = GoodLines.Costs(Texts, cost, BuildMenu.Missing(_play.World, cost), work: hasWork ? WorkWords.About(Texts, work) : "", time: hasWork ? draft.Copies > 1 || draft.Building.Kind.Open ? WorkWords.Whole(Texts, work!.Total) : $"{WorkWords.Whole(Texts, work!.Total)}, {WorkWords.Builders(Texts)}" : "");
        var priced = hasWork ? CoinWords.Priced(_play.World, Texts, price, coins ?? 0) : price;
        _price.Set(_found is null ? [priced] : [_found, priced with { Title = Texts["card.Build"] }]);
        Style.Say(_help, Texts[draft.Building.Role == Role.Farm ? "place.help-farm" : Placer.HasDrag(type) ? "place.help-drag" : _play.Digs ? "place.help-dig" : "place.help"], MostWide);
    }

    // A small plate that rises from the place of the order.
    private void Rise(Answer answer, string text, Vector2 place)
    {
        var isNo = answer == Answer.No;
        var plate = Style.Quiet(new PanelContainer());
        var box = Style.Box(isNo ? new Color("fbe9df") : new Color(Style.Marble, 0.94f), isNo ? Style.Bad : new Color(Style.BronzeDark, 0.55f));
        box.SetContentMarginAll(4);
        box.ContentMarginLeft = box.ContentMarginRight = 10;
        plate.AddThemeStyleboxOverride("panel", box);
        plate.AddChild(Style.Row(6, new Glyph(DeedLines.SignOf(answer), 17, isNo ? Style.Bad : Style.Good), Style.Text(Texts[text], Style.Body, isNo ? Style.Bad : Style.Ink)));
        AddChild(plate);

        // A new answer replaces an old one, because the player reads only the last one.
        foreach (var (old, _, _, _) in _answers)
        {
            old.QueueFree();
        }
        _answers.Clear();
        _answers.Add((plate, place, 0, isNo ? RefusalSeconds : AnswerSeconds));
    }

    private void Rising(float step)
    {
        var camera = GetViewport().GetCamera3D();
        for (var i = _answers.Count - 1; i >= 0; i--)
        {
            var (plate, place, age, life) = _answers[i];
            age += step;
            if (age > life)
            {
                plate.QueueFree();
                _answers.RemoveAt(i);
                continue;
            }
            _answers[i] = (plate, place, age, life);
            var at = new Vector3(place.X, _height(place) + 0.5f, place.Y);
            plate.Visible = !camera.IsPositionBehind(at);
            var pixel = camera.UnprojectPosition(at) - new Vector2(plate.Size.X / 2, 58 + (14 * Mathf.Min(1, age / 0.25f)));
            plate.Position = Style.Inside(pixel, plate.Size, Size, 60).Round();
            plate.Modulate = new Color(1, 1, 1, Mathf.Min(Mathf.Min(1, age / 0.12f), (life - age) / 0.4f));
        }
    }
}

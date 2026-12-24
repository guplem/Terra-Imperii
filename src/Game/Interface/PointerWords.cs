using Godot;
using Terra.Game.Play;
using Terra.Play.Build;
using Terra.Play.Diplomacy;
using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;

namespace Terra.Game.Interface;

/// <summary>
/// The words near the pointer: the box of a selection, if a building fits and what it costs, and the short answers
/// that rise from the ground after an order.
/// </summary>
internal sealed partial class PointerWords : Control
{
    private const float AnswerSeconds = 1.5f;
    private const float RefusalSeconds = 3.2f;

    private readonly PlayState _play;
    private readonly Controls _controls;
    private readonly Placer _placer;
    private readonly Func<Vector2, float> _height;
    private readonly MarblePlate _plate = Style.Quiet(new MarblePlate(12) { Visible = false });
    private readonly Label _title = Style.Text("", Style.Name, Style.TerracottaDark, true);
    private readonly Label _state = Style.Text("", Style.Body);
    private readonly Label _price = Style.Text("", Style.Small, Style.SoftInk);
    private readonly Label _help = Style.Text("", Style.Small, Style.SoftInk);
    private readonly List<(PanelContainer Plate, Vector2 Place, float Age, float Life)> _answers = [];

    private Draft? _counted;
    private int _trees;
    private string? _water;

    public PointerWords(PlayState play, Controls controls, Placer placer, Func<Vector2, float> height)
    {
        (_play, _controls, _placer, _height) = (play, controls, placer, height);
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _plate.AddChild(Style.Column(1, _title, _state, _price, _help));
        AddChild(_plate);
        play.Answered += Rise;
    }

    public PointerWords()
        : this(null!, null!, null!, _ => 0)
    {
    }

    private Texts Texts => _play.Texts;

    public override void _Process(double delta)
    {
        QueueRedraw();
        _plate.IsOpen = _controls.IsOverWorld && Fill();
        if (_plate.IsOpen)
        {
            _plate.ResetSize();
            _plate.Position = Style.Inside(_controls.Mouse + new Vector2(26, 24), _plate.Size, Size);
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
        switch (_play.Mode)
        {
            case Mode.GivingWork:
                (_title.Text, _state.Text, _price.Text, _help.Text) = (Texts["command.GiveWork"], Texts["work.pick"], "", Texts["work.help"]);
                _state.AddThemeColorOverride("font_color", Style.Ink);
                break;
            case Mode.Placing when _placer.Draft is { } draft:
                Describe(draft);
                break;
            default:
                return false;
        }
        _price.Visible = _price.Text.Length > 0;
        return true;
    }

    private void Describe(Draft draft)
    {
        var type = draft.Building.Type;
        if (draft != _counted)
        {
            (_counted, _trees) = (draft, draft.Trees(_play.World));
            _water = draft.Fits && type == BuildingType.Farm ? WaterWords.OfField(_play.World, Texts, draft.Cells) : null;
        }
        var name = BuildingWords.Name(_play.World, Texts, draft.Building);
        _title.Text = draft.Fits && draft.Building.Kind.Deck is not null ? Texts["place.long", name, draft.Building.Length * Terra.Sim.Terrain.Land.CellSize / 1000] : name;
        _state.Text = !draft.Fits ? Texts[Response.KeyOf(draft.Reason)]
            : _placer.Host is { } city ? Texts["place.foreign", RelationWords.Name(_play.World, city)]
            : draft.Bad.Count > 0 ? Texts["place.partly", draft.Bad.Count]
            : Placer.HasDrag(type) && !_placer.IsDragging ? Texts[$"shape.{type}"]
            : _trees > 0 ? Texts["place.trees", _trees]
            : Texts["place.fits"];
        _state.AddThemeColorOverride("font_color", !draft.Fits ? Style.Bad : _placer.Host is null ? Style.Good : Style.Care);
        var cost = draft.Building.Kind.Cost;
        var all = Terra.Sim.Goods.GoodKinds.All.Aggregate(Terra.Sim.Goods.Amounts.Empty, (sum, good) => sum.With(good, cost[good] * Math.Max(1, draft.Copies)));
        var missing = BuildMenu.Missing(_play.World, Culture.DesignOf(_play.World, draft.Building), Math.Max(1, draft.Copies));
        _price.Text = missing.Total > 0 ? Texts["missing", BuildingWords.Price(Texts, missing)] : BuildingWords.Costs(Texts, all);
        _price.AddThemeColorOverride("font_color", missing.Total > 0 ? Style.Terracotta : Style.SoftInk);
        _help.Text = (_water is null ? "" : $"{_water}\n") + Texts[Placer.HasDrag(type) ? "place.help-drag" : "place.help"];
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
        var sign = answer switch { Answer.No => Sign.Warning, Answer.Go => Sign.Center, Answer.Carry => Sign.PutDown, _ => Sign.Build };
        plate.AddChild(Style.Row(6, new Glyph(sign, 17, isNo ? Style.Bad : Style.Good), Style.Text(Texts[text], Style.Body, isNo ? Style.Bad : Style.Ink)));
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

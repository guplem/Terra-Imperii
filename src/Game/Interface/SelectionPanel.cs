using Godot;
using Terra.Game.Goods;
using Terra.Game.People;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Keys;
using Terra.Play.Pets;
using Terra.Play.Selections;
using Terra.Play.Stories;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Interface;

/// <summary>The panel at the bottom left. It says who or what is selected, in words.</summary>
internal sealed partial class SelectionPanel : MarblePlate
{
    private const float Wide = 292;
    private const int MostFaces = 21;
    private const int FirstPeople = 12;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly List<Action> _live = [];
    private (int, string, KeyChoice?) _shape;

    public SelectionPanel(PlayState play, IconStudio studio)
        : base(11)
    {
        (_play, _studio) = (play, studio);
        CustomMinimumSize = new(0, 0);
        Visible = false;
        if (play is not null)
        {
            play.KeyUsed += Flash;
        }
    }

    public SelectionPanel()
        : this(null!, null!)
    {
    }

    private Texts Texts => _play.Texts;

    private Sim.Core.World World => _play.World;

    /// <summary>
    /// Builds the panel of a group one time while the game loads, and removes it. So its photos and its letters are there
    /// before the player selects the first people, and the game does not stop then.
    /// </summary>
    public void Prepare()
    {
        // A selection of its own, so the one of the player stays empty.
        var first = new Selection();
        first.Box(World, World.Ours<Citizen>().Take(FirstPeople).Select(item => item.Entity.Id), false);
        var group = WithCommands(Many(first));
        AddChild(group);
        ResetSize();
        group.Free();
    }

    /// <summary>Builds the panel again only for another selection. Else it only changes the words.</summary>
    public void Refresh()
    {
        var items = _play.Selection.Items;

        // One of the people sees the city, not its panels. A page of the city takes the same place.
        // The way out of a camera that follows stays, also with nothing selected.
        IsOpen = (items.Count > 0 || _play.IsFollowOn) && _play.Mode != Mode.Leading && !_play.IsPageOpen;
        if (!IsOpen && items.Count == 0)
        {
            _shape = default;
            return;
        }
        var shape = (_play.Selection.Version, items.Count == 1 ? $"{Kind.Of(World, items[0])}{MessengerWords.IsWaiting(World, items[0])}{Looks.IsWarm(World, items[0])}" : string.Concat(items.Take(MostFaces).Select(id => Looks.IsWarm(World, id))), Texts.Chosen);
        if (shape != _shape)
        {
            _shape = shape;
            _live.Clear();
            _mind.Clear();
            Style.Clear(this);
            AddChild(WithCommands(items.Count switch { 0 => Followed(), 1 => One(items[0]), _ => Many(_play.Selection) }));
        }
        foreach (var update in _live)
        {
            update();
        }
        ShowCommands();
        ResetSize();
        Position = new(14, GetViewportRect().Size.Y - Size.Y - 14);
    }

    private Control One(int id) => Kind.Of(World, id) switch
    {
        { Thing: Thing.Pet } => Pet(id),
        { Thing: Thing.Grave } => GraveOf(id),
        { IsForeign: true } kind => Foreign(id, kind),
        { IsPerson: true } => Person(id),
        { IsBuilt: true } kind => Building(id, kind),
        { Thing: Thing.Pile } => Card(
            _studio.Of(World.Get<Pile>(new(id)).Good),
            () => World.TryGet<Pile>(new(id), out var pile) ? TopBar.Capital(Texts[$"units.{pile.Good}", pile.Amount]) : "",
            () => Texts["pile"]),
        { Thing: Thing.Cart } => Cart(id),
        { Thing: Thing.Tree } => TreeCard(id),
        { Thing: Thing.Wild } => WildCard(id),
        _ => Card(_studio.Of(Good.Stone), () => Texts["stone"], () => Texts["stone.gives"]),
    };

    private HBoxContainer TreeCard(int id)
    {
        var gives = new GoodTable(_studio, Wide, sign => new(TopBar.Capital(sign?.Name ?? "")));
        _live.Add(() => gives.Set(World.TryGet<Tree>(new(id), out var tree) && GoodLines.Of(Texts, "goods.gives", new(Good.Wood, Timber.Logs(tree))) is { } line ? [line] : []));
        return Card(_studio.Of(Good.Wood), () => Texts["tree"], () => "", gives);
    }

    private HBoxContainer WildCard(int id)
    {
        var (entity, good) = (new Entity(id), World.Get<Wild>(new(id)).Kind.Good);
        var gives = new GoodTable(_studio, Wide, sign => new(TopBar.Capital(sign?.Name ?? ""), WildWords.Worth(Texts, good)));
        _live.Add(() => gives.Set(World.TryGet<Wild>(entity, out var wild) && WildRules.Left(wild, World.Now) is > 0 and var left && GoodLines.Of(Texts, "goods.gives", new(good, left)) is { } line ? [line] : []));
        return Card(_studio.Of(good), () => World.TryGet<Wild>(entity, out var wild) ? Texts[$"wild.{wild.Type}"] : "", () => WildWords.State(World, Texts, id), gives);
    }

    private HBoxContainer Card(Texture2D picture, Func<string> title, Func<string> text, params Control[] more) =>
        Card(picture, title, text, Wide, more);

    private HBoxContainer Card(Texture2D picture, Func<string> title, Func<string> text, float width, params Control[] more)
    {
        // An Egyptian child has a long title, with the name of the father. It gets a second line, and not a wider panel.
        var state = Live(Style.Paragraph("", width, Style.Body), text);
        _live.Add(() => state.Visible = state.Text.Length > 0);
        var words = Style.Column(3, Live(Style.Paragraph("", width, Style.Part, Style.TerracottaDark, true), title), state);
        foreach (var part in more)
        {
            words.AddChild(part);
        }
        return Style.Row(12, Framed(picture, 92), words);
    }

    private VBoxContainer Many(Selection selection)
    {
        var items = selection.Items;
        var types = selection.Types(World);
        var row = Style.Row(6);
        foreach (var kind in types)
        {
            var count = items.Count(id => Kind.Of(World, id) == kind);
            var isActive = selection.Focus is not { } focus || focus == kind;
            row.AddChild(Style.Text(NameOf(kind, count), Style.Name, isActive ? Style.TerracottaDark : new Color(Style.SoftInk, 0.55f), true));
        }
        var faces = Style.Quiet(new GridContainer { Columns = 7 });
        faces.AddThemeConstantOverride("h_separation", 4);
        faces.AddThemeConstantOverride("v_separation", 4);
        foreach (var id in items.Take(MostFaces))
        {
            faces.AddChild(Face(id, 46));
        }
        if (items.Count > MostFaces)
        {
            row.AddChild(Style.Text($"+{items.Count - MostFaces}", Style.Body, Style.SoftInk));
        }
        return Style.Column(6, row, faces, Style.Text(Texts["many.help"], Style.Small, Style.SoftInk));
    }

    private string NameOf(Kind kind, int count) => kind.Thing switch
    {
        Thing.Adult or Thing.Child or Thing.Site or Thing.Demolition => Texts[$"many.{kind.Thing}", count],
        Thing.Pet => Texts["many.Pet", count],
        Thing.Building => $"{BuildingWords.Name(World, Texts, kind.Type, kind.Builders)} ×{count}",
        _ => Texts["many.things", count],
    };

    // A small picture that selects its thing.
    private Tile Face(int id, float size, string kin = "", Action? press = null)
    {
        if (PetList.Find(World, id) is { } pet)
        {
            return new Tile(_studio.Of(pet.Kind), () => _play.Selection.Click(id, Input.IsKeyPressed(Key.Shift)), size)
            {
                Name = "Pet",
                Tip = () => new(PetWords.Title(Texts, pet), PetWords.Family(World, Texts, pet)),
            };
        }
        var kind = Kind.Of(World, id);
        var picture = kind.IsPerson
            ? Portrait(id)
            : kind.IsBuilt ? _studio.Of(World.Get<Building>(new(id)))
            : World.TryGet<Grave>(new(id), out var grave) ? _studio.Of(grave) : _studio.Of(Good.Wood);
        return new Tile(picture, press ?? (() => _play.Selection.Click(id, Input.IsKeyPressed(Key.Shift))), size)
        {
            Tip = () => Kind.Of(World, id).IsPerson
                ? new(PersonWords.Name(World, Texts, id), $"{(kin.Length > 0 ? $"{kin}\n" : "")}{PersonWords.Doing(World, Texts, id)}\n{PersonWhy.Of(World, Texts, id)}".TrimEnd(), string.Join(" · ", new[] { PersonWords.Job(World, Texts, id), _play.HoldOf(id) is not JobHold.None and var hold ? Texts[$"work.{hold}"] : "" }.Where(part => part.Length > 0)))
                : World.TryGet<Grave>(new(id), out var stone) ? new(StoryWords.NameOn(World, Texts, id), StoryWords.Years(Texts, stone))
                : World.TryGet<Building>(new(id), out var building) ? new(BuildingWords.Name(World, Texts, building), BuildingWords.StateBesideGoods(World, Texts, id))
                {
                    Goods = new(HomeWords.IsHome(World, id) ? [] : GoodLines.Inside(World, Texts, new(id))),
                }
                : new(BuildingWords.Name(World, Texts, kind.Type, kind.Builders), ""),
        };
    }

    private Texture2D Portrait(int id)
    {
        var citizen = World.Get<Citizen>(new(id));
        return _studio.Of(id, Looks.Of(World, id, citizen.Sex == Sex.Male, Body.Age(citizen, World.Now), Looks.IsWarm(World, id)));
    }

    // The line goes away when it has nothing to say any more, such as at the end of the stone.
    private Label Until(Label label, Func<string?> text)
    {
        Live(label, () => text() ?? "");
        _live.Add(() => label.Visible = label.Text.Length > 0);
        return label;
    }

    private Label Live(Label label, Func<string> text)
    {
        _live.Add(() =>
        {
            var now = text();
            if (label.Text != now)
            {
                label.Text = now;
            }
        });
        return label;
    }

    private static PanelContainer Framed(Texture2D picture, float size)
    {
        var frame = Style.Quiet(new PanelContainer());
        var box = Style.Box(new Color(Style.Niche, 0.6f), Style.Line);
        box.SetContentMarginAll(4);
        frame.AddThemeStyleboxOverride("panel", box);
        frame.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        frame.AddChild(TopBar.Picture(picture, size));
        return frame;
    }
}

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
using Terra.Sim.Herding;
using Terra.Sim.Lives;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Interface;

/// <summary>The panel at the bottom left. It says who or what is selected, in words.</summary>
internal sealed partial class SelectionPanel : MarblePlate
{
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
            RefreshSteps();
            _shape = default;
            return;
        }
        var shape = (_play.Selection.Version, items.Count == 1 ? $"{Kind.Of(World, items[0])}{MessengerWords.IsWaiting(World, items[0])}{Looks.IsWarm(World, items[0])}" : string.Concat(items.Take(MostFaces).Select(id => Looks.IsWarm(World, id))), Texts.Chosen);
        if (shape != _shape)
        {
            _shape = shape;
            _live.Clear();
            Style.Clear(this);
            AddChild(WithCommands(items.Count switch { 0 => Followed(), 1 => One(items[0]), _ => Many(_play.Selection) }));
        }
        foreach (var update in _live)
        {
            update();
        }
        ShowCommands();
        ShowStep();
        ResetSize();
        Position = new(14, GetViewportRect().Size.Y - Size.Y - 14);
        RefreshSteps();
    }

    private VBoxContainer One(int id) => Kind.Of(World, id) switch
    {
        { Thing: Thing.Pet } => Pet(id),
        { Thing: Thing.Grave } => GraveOf(id),
        { IsForeign: true } kind => Foreign(id, kind),
        { IsPerson: true } => Person(id),
        { IsBuilt: true } kind => Building(id, kind),
        { Thing: Thing.Pile } => Card(
            id, _studio.Of(World.Get<Pile>(new(id)).Good),
            () => World.TryGet<Pile>(new(id), out var pile) ? TopBar.Capital(Texts[$"units.{pile.Good}", pile.Amount]) : "",
            Say(() => Texts["pile"])),
        { Thing: Thing.Cart } => Cart(id),
        { Thing: Thing.Tree } => TreeCard(id),
        { Thing: Thing.Wild } => WildCard(id),
        { Thing: Thing.Herd } => HerdCard(id),
        _ => Card(id, _studio.Of(Good.Stone), () => Texts["stone"], Say(() => Texts["stone.gives"])),
    };

    private VBoxContainer TreeCard(int id) => Card(id, _studio.Of(Good.Wood), () => Texts["tree"], Gives(
        () => World.TryGet<Tree>(new(id), out var tree) ? new(Good.Wood, Timber.Logs(tree)) : new(Good.None, 0), Good.Wood));

    private VBoxContainer WildCard(int id)
    {
        var (entity, good) = (new Entity(id), World.Get<Wild>(new(id)).Kind.Good);
        return Card(
            id, _studio.Of(good), () => World.TryGet<Wild>(entity, out var wild) ? Texts[$"wild.{wild.Type}"] : "",
            Gives(() => new(good, World.TryGet<Wild>(entity, out var wild) ? WildRules.Left(wild, World.Now) : 0), good),
            Say(() => WildWords.State(World, Texts, id)));
    }

    private VBoxContainer HerdCard(int id)
    {
        var herd = World.Get<WildHerd>(new(id));
        var gives = new GoodTable(_studio, Wide, sign => new(TopBar.Capital(sign?.Name ?? ""), WildWords.Worth(Texts, Good.Meat)));
        _live.Add(() => gives.Set(GoodLines.Of(Texts, "herd.gives", new(Good.Meat, herd.Life.Meat)) is { } line ? [line] : []));
        return Card(id, _studio.Of(Good.Meat), () => Texts[$"herd.{herd.Type}"], gives, Say(() => HuntWords.State(World, Texts, id)));
    }

    // What a click of somebody brings from it: the picture and the number.
    private GoodTable Gives(Func<Sim.Diplomacy.Load> load, Good good)
    {
        var gives = new GoodTable(_studio, Wide, sign => new(TopBar.Capital(sign?.Name ?? ""), good == Good.Wood ? "" : WildWords.Worth(Texts, good)));
        _live.Add(() => gives.Set(load() is { Amount: > 0 } now && GoodLines.Of(Texts, "goods.gives", now) is { } line ? [line with { Title = "" }] : []));
        return gives;
    }

    private VBoxContainer Many(Selection selection)
    {
        var items = selection.Items;
        var types = selection.Types(World);
        var row = Style.Row(Style.Near);
        foreach (var kind in types)
        {
            var count = items.Count(id => Kind.Of(World, id) == kind);
            var isActive = selection.Focus is not { } focus || focus == kind;
            row.AddChild(Style.Text(NameOf(kind, count), Style.Part, isActive ? Style.TerracottaDark : new Color(Style.SoftInk, 0.55f), true));
        }
        TipLayer.For(row, () => new(Texts["many.help"]));
        var faces = Style.Quiet(new HFlowContainer());
        faces.AddThemeConstantOverride("h_separation", 5);
        faces.AddThemeConstantOverride("v_separation", 5);
        foreach (var id in items.Take(MostFaces))
        {
            var face = Face(id, Tile.Side);
            faces.AddChild(face);
            _live.Add(() => face.HasPin = Kind.Of(World, id) is { Thing: Thing.Adult, IsForeign: false } && _play.HoldOf(id) is JobHold.Fixed or JobHold.Day);
        }
        if (items.Count > MostFaces)
        {
            row.AddChild(Style.Text($"+{items.Count - MostFaces}", Style.Body, Style.SoftInk));
        }
        return Style.Column(Style.Near, row, faces);
    }

    private string NameOf(Kind kind, int count) => kind.Thing switch
    {
        Thing.Adult or Thing.Child or Thing.Site or Thing.Demolition => Texts[$"many.{kind.Thing}", count],
        Thing.Pet => Texts["many.Pet", count],
        Thing.Building => $"{BuildingWords.Name(World, Texts, kind.Type, kind.Builders)} ×{count}",
        _ => Texts["many.things", count],
    };

    // A small picture that selects its thing. A right click on a person with work fixes or releases them, and the tip says it.
    private Tile Face(int id, float size, string kin = "", Action? press = null, Action? turn = null, bool isAtWork = true)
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
        var hasWork = isAtWork && kin.Length == 0 && kind is { Thing: Thing.Adult, IsForeign: false };
        return new Tile(picture, press ?? (() => _play.Selection.Click(id, Input.IsKeyPressed(Key.Shift))), size)
        {
            HasPin = hasWork && _play.HoldOf(id) is JobHold.Fixed or JobHold.Day,
            Turn = turn ?? (hasWork ? () =>
            {
                // A soldier with no job has no pin. One wrong click must not take the weapons away in a fight.
                if (_play.HoldOf(id) != JobHold.None)
                {
                    _play.TurnHold([id]);
                }
            }
            : null),
            Tip = () => Kind.Of(World, id).IsPerson
                ? new(PersonWords.Name(World, Texts, id), $"{(kin.Length > 0 ? $"{kin}\n" : "")}{PersonWords.Doing(World, Texts, id)}\n{PersonWhy.Of(World, Texts, id)}".TrimEnd(), string.Join(" · ", new[] { PersonWords.Job(World, Texts, id), hasWork && PlaceParts.ForNow(World, new(id)) == 0 ? JobWords.Say(World, Texts, _play.HoldOf(id), id) : "", hasWork ? JobWords.RightClick(Texts, _play.HoldOf(id)) : "" }.Where(part => part.Length > 0)))
                : World.TryGet<Grave>(new(id), out var stone) ? new(StoryWords.NameOn(World, Texts, id), StoryWords.Years(Texts, stone))
                : World.TryGet<Building>(new(id), out var building) ? new(BuildingWords.Name(World, Texts, building), BuildingWords.StateBesideGoods(World, Texts, id))
                {
                    Goods = new(HomeWords.IsHome(World, id) ? [] : GoodLines.Inside(World, Texts, new(id))),
                }
                : new(BuildingWords.Name(World, Texts, kind.Type, kind.Builders), ""),
        };
    }

    private Texture2D Portrait(int id) => _studio.OfPerson(World, id);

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
}

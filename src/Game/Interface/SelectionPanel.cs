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
using Terra.Sim.Work;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Interface;

/// <summary>The panel at the bottom left. It says who or what is selected, in words.</summary>
internal sealed partial class SelectionPanel : MarblePlate
{
    private const float Wide = 292;
    private const int MostFaces = 21;
    private const int FirstPeople = 12;
    private const float WorkerSize = 38;
    private const float BadgeSize = 19;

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
        var group = Many(first);
        AddChild(group);
        ResetSize();
        group.Free();
    }

    /// <summary>Builds the panel again only for another selection. Else it only changes the words.</summary>
    public void Refresh()
    {
        var items = _play.Selection.Items;

        // One of the people sees the city, not its panels. A page of the city takes the same place.
        IsOpen = items.Count > 0 && _play.Mode != Mode.Leading && !_play.IsPageOpen;
        if (items.Count == 0)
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
            AddChild(items.Count == 1 ? One(items[0]) : Many(_play.Selection));
        }
        foreach (var update in _live)
        {
            update();
        }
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
        _ => Card(_studio.Of(Good.Stone), () => Texts["stone"], () => Texts["stone.gives"]),
    };

    private HBoxContainer TreeCard(int id)
    {
        var gives = new GoodTable(_studio, Wide, sign => new(TopBar.Capital(sign?.Name ?? "")));
        _live.Add(() => gives.Set(World.TryGet<Tree>(new(id), out var tree) && GoodLines.Of(Texts, "goods.gives", new(Good.Wood, Timber.Logs(tree))) is { } line ? [line] : []));
        return Card(_studio.Of(Good.Wood), () => Texts["tree"], () => "", gives);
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

    private HBoxContainer Building(int id, Kind kind)
    {
        var entity = new Entity(id);
        List<Control> parts = [];
        var isHome = kind.Thing == Thing.Building && HomeWords.IsHome(World, id);
        if (!isHome && _play.ShelvesOf(entity).Count > 0)
        {
            parts.Add(Shelves(entity));
        }
        if (!isHome && Beside(entity).Count > 0)
        {
            parts.Add(Goods(entity));
        }
        if (kind.Thing != Thing.Building)
        {
            var bar = new SkillLine();
            var isSite = kind.Thing == Thing.Site;
            _live.Add(() => bar.Set(Texts["progress"], (isSite ? Construction.Progress(World, entity) : Demolishing.Progress(World, entity)) / 1000f));
            parts.Add(bar);
        }
        else
        {
            var place = World.Get<Building>(entity);
            if (DigWords.Ground(World, Texts, place) is not null)
            {
                parts.Add(Until(Style.Text("", Style.Body, Style.SoftInk), () => DigWords.Ground(World, Texts, place)));
                parts.Add(Until(Style.Paragraph("", Wide, Style.Body), () => DigWords.Left(World, Texts, place)));
            }
            if (World.Get<Building>(entity).Kind.Jobs is var jobs and > 0)
            {
                parts.Add(Workers(entity, jobs));
                parts.Add(Until(Style.Paragraph("", Wide, Style.Small), () => CarrierWords.Of(World, Texts, entity)));
                var effort = new EffortPicker(_play, kind.Type);
                _live.Add(effort.Refresh);
                parts.Add(Style.Row(8, Style.Text(Texts["effort.title"], Style.Small, Style.SoftInk), effort));
            }
        }
        if (isHome)
        {
            parts.Add(Home(entity));
        }
        if (World.Has<SiteWork>(entity))
        {
            parts.Add(Work(entity));
        }
        if (World.TryGet<Field>(entity, out var field))
        {
            var water = Style.Text("", Style.Body, Style.SoftInk);
            _live.Add(() => water.Text = WaterWords.OfField(World, Texts, field.Cells));
            parts.Add(water);
        }
        var building = World.Get<Building>(entity);
        return Card(
            _studio.Of(building),
            () => BuildingWords.Name(World, Texts, building),
            () => World.Has<Building>(entity) ? BuildingWords.StateBesideGoods(World, Texts, id) : "",
            [.. parts]);
    }

    // The work that is done and to go, and later the true cost.
    private GoodTable Work(Entity building)
    {
        var table = new GoodTable(_studio, Wide, workTip: parts => new(Texts["work"], parts));
        _live.Add(() => table.Set(GoodLines.Work(World, Texts, building, () => _play.Work.Left(World, building)) is { } line ? [line] : []));
        return table;
    }

    // One face for each worker, and an empty place for each open job.
    private HBoxContainer Workers(Entity building, int jobs)
    {
        var row = Style.Row(4);
        var before = "";
        _live.Add(() =>
        {
            var workers = HireSystem.Workers(World, building);
            var now = string.Join(',', workers.Select(worker => $"{worker.Id}{Looks.IsWarm(World, worker.Id)}{_play.HoldOf(worker.Id)}"));
            if (now == before && row.GetChildCount() > 0)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            foreach (var (worker, number) in workers.Select((worker, number) => (worker, number)))
            {
                var face = Badged(Face(worker.Id, WorkerSize), _play.HoldOf(worker.Id));
                face.Name = $"Worker{number}";
                row.AddChild(face);
            }
            for (var i = workers.Count; i < jobs; i++)
            {
                row.AddChild(new EmptyPlace());
            }
            row.AddChild(Style.Text(CarrierWords.Count(World, Texts, building, workers.Count, jobs), Style.Small, Style.SoftInk));
        });
        return row;
    }

    // A flag for the choice of the player, and a lock for a person who always stays. Who came alone has no sign.
    private static SlotButton Badged(SlotButton face, JobHold hold)
    {
        if (hold is JobHold.Yours or JobHold.Fixed)
        {
            var ground = Style.Quiet(new Panel { Size = Vector2.One * BadgeSize, Position = Vector2.One * (WorkerSize - BadgeSize + 2) });
            ground.AddThemeStyleboxOverride("panel", Style.Box(Style.StoneLight, Style.Line, BadgeSize / 2));
            ground.AddChild(new Glyph(hold == JobHold.Fixed ? Sign.Lock : Sign.Pennant, BadgeSize - 6, Style.TerracottaDark) { Size = Vector2.One * (BadgeSize - 6), Position = Vector2.One * 3 });
            face.AddChild(ground);
        }
        return face;
    }

    // What it needs, makes and keeps. The tip of a sign has its name, and the recipe of a workshop.
    private GoodTable Goods(Entity building)
    {
        var kind = World.Get<Building>(building).Kind;
        var isReady = Storage.IsReady(World, building);
        var table = new GoodTable(_studio, Wide, sign => new(sign is null ? Texts["goods.makes"] : TopBar.Capital(sign.Name), sign?.More ?? "")
        {
            Goods = new(isReady && GoodLines.Recipe(World, Texts, kind) is { } recipe ? [recipe] : []),
        });
        _live.Add(() => table.Set(Beside(building)));
        return table;
    }

    // The goods of a site and of an old building, and what is no good with a bar, such as a lesson.
    private IReadOnlyList<GoodLine> Beside(Entity building) => _play.ShelvesOf(building).Count > 0
        ? GoodLines.BesideShelves(World, Texts, building)
        : GoodLines.Inside(World, Texts, building);

    // What it needs, makes and keeps, as bars with a least and a most.
    private ShelfList Shelves(Entity building)
    {
        var list = new ShelfList(_play, _studio, building, Wide, row => new(TopBar.Capital(row.Name), row.CanChoose ? $"{row.Rule}\n{Texts["shelf.click"]}" : "")
        {
            Goods = new(World.TryGet<Building>(building, out var place) && GoodLines.Recipe(World, Texts, place.Kind) is { } recipe ? [recipe] : []),
        });
        _live.Add(list.Refresh);
        return list;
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
    private SlotButton Face(int id, float size, string kin = "", Action? press = null)
    {
        if (PetList.Find(World, id) is { } pet)
        {
            return new SlotButton(size, "", () => _play.Selection.Click(id, Input.IsKeyPressed(Key.Shift)), _studio.Of(pet.Kind))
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
        return new SlotButton(size, "", press ?? (() => _play.Selection.Click(id, Input.IsKeyPressed(Key.Shift))), picture)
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

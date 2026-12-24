using Godot;
using Terra.Game.Goods;
using Terra.Game.People;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Keys;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Interface;

/// <summary>The panel at the bottom left. It says who or what is selected, in words.</summary>
internal sealed partial class SelectionPanel : MarblePlate
{
    private const float Wide = 292;
    private const int MostFaces = 21;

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
            Style.Clear(this);
            AddChild(items.Count == 1 ? One(items[0]) : Many(items));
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
        { IsForeign: true } kind => Foreign(id, kind),
        { IsPerson: true } => Person(id),
        { IsBuilt: true } kind => Building(id, kind),
        { Thing: Thing.Pile } => Card(
            _studio.Of(World.Get<Pile>(new(id)).Good),
            () => World.TryGet<Pile>(new(id), out var pile) ? TopBar.Capital(Texts[$"units.{pile.Good}", pile.Amount]) : "",
            () => Texts["pile"]),
        { Thing: Thing.Tree } => Card(_studio.Of(Good.Wood), () => Texts["tree"], () => World.TryGet<Tree>(new(id), out var tree) ? Texts["tree.gives", Texts["units.Wood", Timber.Logs(tree)]] : ""),
        _ => Card(_studio.Of(Good.Stone), () => Texts["stone"], () => Texts["stone.gives"]),
    };

    private HBoxContainer Card(Texture2D picture, Func<string> title, Func<string> text, params Control[] more) =>
        Card(picture, title, text, Wide, more);

    private HBoxContainer Card(Texture2D picture, Func<string> title, Func<string> text, float width, params Control[] more)
    {
        // An Egyptian child has a long title, with the name of the father. It gets a second line, and not a wider panel.
        var words = Style.Column(3, Live(Style.Paragraph("", width, Style.Part, Style.TerracottaDark, true), title), Live(Style.Paragraph("", width, Style.Body), text));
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
        if (kind.Thing != Thing.Building)
        {
            var bar = new SkillLine();
            var isSite = kind.Thing == Thing.Site;
            _live.Add(() => bar.Set(Texts["progress"], (isSite ? Construction.Progress(World, entity) : Demolishing.Progress(World, entity)) / 1000f));
            parts.Add(bar);
        }
        else
        {
            if (BuildingWords.Recipe(World, Texts, World.Get<Building>(entity).Kind) is { } recipe)
            {
                parts.Add(Style.Text(recipe, Style.Body, Style.SoftInk));
            }
            if (World.Get<Building>(entity).Kind.Jobs is var jobs and > 0)
            {
                parts.Add(Workers(entity, jobs));
                var effort = new EffortPicker(_play, kind.Type);
                _live.Add(effort.Refresh);
                parts.Add(Style.Row(8, Style.Text(Texts["effort.title"], Style.Small, Style.SoftInk), effort));
            }
        }
        if (kind.Thing == Thing.Building && HomeWords.IsHome(World, id))
        {
            parts.Add(Home(entity));
        }
        else if (!BuildingKinds.IsOpen(kind.Type))
        {
            parts.Add(Stock(entity));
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
            () => World.Has<Building>(entity) ? BuildingWords.State(World, Texts, id) : "",
            [.. parts]);
    }

    // One face for each worker, and an empty place for each open job.
    private HBoxContainer Workers(Entity building, int jobs)
    {
        var row = Style.Row(4);
        var before = "";
        _live.Add(() =>
        {
            var workers = HireSystem.Workers(World, building);
            var now = string.Join(',', workers.Select(worker => $"{worker.Id}{Looks.IsWarm(World, worker.Id)}"));
            if (now == before && row.GetChildCount() > 0)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            foreach (var worker in workers)
            {
                row.AddChild(Face(worker.Id, 38));
            }
            for (var i = workers.Count; i < jobs; i++)
            {
                row.AddChild(new EmptyPlace());
            }
            row.AddChild(Style.Text(Texts["workers", workers.Count, jobs], Style.Small, Style.SoftInk));
        });
        return row;
    }

    private HBoxContainer Stock(Entity building)
    {
        var row = Style.Row(9);
        var before = "";
        _live.Add(() =>
        {
            var isSite = World.Has<Site>(building);
            var held = World.TryGet<Stock>(building, out var stock) ? stock.Held : Amounts.Empty;
            var now = $"{held}|{isSite}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            foreach (var good in GoodKinds.All)
            {
                var limit = World.Has<Building>(building) ? Storage.Limit(World, building, good) : 0;
                if (held[good] == 0 && (limit == 0 || !isSite))
                {
                    continue;
                }
                row.AddChild(Style.Row(2, TopBar.Picture(_studio.Of(good), 24), Style.Text(isSite ? $"{held[good]}/{limit}" : $"{held[good]}", Style.Body)));
            }
        });
        return row;
    }

    private VBoxContainer Many(IReadOnlyList<int> items)
    {
        var types = _play.Selection.Types(World);
        var row = Style.Row(6);
        foreach (var kind in types)
        {
            var count = items.Count(id => Kind.Of(World, id) == kind);
            var isActive = _play.Selection.Focus is not { } focus || focus == kind;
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
        Thing.Building => $"{BuildingWords.Name(World, Texts, kind.Type, kind.Builders)} ×{count}",
        _ => Texts["many.things", count],
    };

    // A small picture that selects its thing.
    private SlotButton Face(int id, float size, string kin = "")
    {
        var kind = Kind.Of(World, id);
        var picture = kind.IsPerson
            ? Portrait(id)
            : kind.IsBuilt ? _studio.Of(World.Get<Building>(new(id))) : _studio.Of(Good.Wood);
        return new SlotButton(size, "", () => _play.Selection.Click(id, Input.IsKeyPressed(Key.Shift)), picture)
        {
            Tip = () => Kind.Of(World, id).IsPerson
                ? new(PersonWords.Name(World, Texts, id), kin.Length > 0 ? kin : PersonWords.Doing(World, Texts, id), PersonWords.Job(World, Texts, id))
                : World.TryGet<Building>(new(id), out var building) ? new(BuildingWords.Name(World, Texts, building), BuildingWords.State(World, Texts, id))
                : new(BuildingWords.Name(World, Texts, kind.Type, kind.Builders), ""),
        };
    }

    private Texture2D Portrait(int id)
    {
        var citizen = World.Get<Citizen>(new(id));
        return _studio.Of(id, Looks.Of(World, id, citizen.Sex == Sex.Male, Body.Age(citizen, World.Now), Looks.IsWarm(World, id)));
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

using Godot;
using Terra.Game.People;
using Terra.Play.Asks;
using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Farming;
using Terra.Sim.Work;

namespace Terra.Game.Interface;

/// <summary>The part for a building, a site and a demolition: the goods, the ground, the workers and the work.</summary>
internal sealed partial class SelectionPanel
{
    private const float WorkerSize = 38;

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
        if (!isHome && AskRows.Choices(World, [], entity).Count > 0)
        {
            var asks = new AskTable(_play, _studio, entity, Wide);
            Control[] bars = [.. parts];
            _live.Add(() =>
            {
                // The panel stands on its lower edge, so the lines stay under the mouse when the bars above them go away.
                asks.Refresh();
                Array.ForEach(bars, bar => bar.Visible = !asks.IsWide);
            });
            parts.Add(asks);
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
            if (LandWord.HasOne(World, place))
            {
                parts.Add(Until(Style.Text("", Style.Body, Style.SoftInk), () => LandWord.OfBuilding(World, Texts, place, _play.Wood, entity)?.Text));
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
            var count = CarrierWords.Count(World, Texts, building, workers.Count, jobs);
            var now = count + string.Join(',', workers.Select(worker => $"{worker.Id}{Looks.IsWarm(World, worker.Id)}{_play.HoldOf(worker.Id)}"));
            if (now == before && row.GetChildCount() > 0)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            foreach (var (worker, number) in workers.Select((worker, number) => (worker, number)))
            {
                var face = Face(worker.Id, WorkerSize);
                (face.Name, face.Flag) = ($"Worker{number}", FlagOf(_play.HoldOf(worker.Id)));
                row.AddChild(face);
            }
            for (var i = workers.Count; i < jobs; i++)
            {
                row.AddChild(new Tile(EmptyTile.Person, WorkerSize));
            }
            row.AddChild(Style.Text(count, Style.Small, Style.SoftInk));
        });
        return row;
    }

    // A flag for the choice of the player, and a lock for a person who always stays. Who came alone has no sign.
    private static Sign FlagOf(JobHold hold) => hold switch { JobHold.Fixed => Sign.Lock, JobHold.Yours => Sign.Pennant, _ => Sign.None };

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
}

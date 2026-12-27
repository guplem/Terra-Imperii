using Godot;
using Terra.Play.Asks;
using Terra.Play.Goods;
using Terra.Play.Money;
using Terra.Play.Panels;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Game.Interface;

/// <summary>The part for a building, a site and a demolition: the meters, its people, and how much of this work.</summary>
internal sealed partial class SelectionPanel
{
    // The steps of the work stand at the right of the workers.
    private const float StepsWide = 226;

    private VBoxContainer Building(int id, Kind kind)
    {
        var entity = new Entity(id);
        var building = World.Get<Building>(entity);
        List<Control> parts = [];
        if (kind.Thing != Thing.Building)
        {
            parts.Add(Progress(entity, kind.Thing == Thing.Site));
            if (kind.Thing == Thing.Site)
            {
                parts.Add(SiteCoins(entity));
            }
            parts.Add(kind.Thing == Thing.Site ? Meters(() => GoodMeters.Site(World, Texts, entity)) : Left(entity));
            var ask = Asks(parts, entity, true);
            var builders = ask is null ? People(entity, PeoplePart.Work, Wide / 2) : People(entity, PeoplePart.Work, Wide / 2, ask);

            // Who builds has a place, and any number of people can carry.
            parts.Add(kind.Thing == Thing.Site ? Style.Row(0, builders, Push(), People(entity, PeoplePart.Carry, Wide / 2)) : builders);
        }
        else if (HomeWords.IsHome(World, id))
        {
            parts.AddRange(Home(entity));
        }
        else
        {
            // Behind the arrow, a store shows all of its goods. They take the place of the fullest ones.
            if (_play.ShelvesOf(entity).Count > 0 && !(ShowsMore(id) && Storage.IsStore(World, entity)))
            {
                parts.Add(Shelves(entity, false));
            }
            var plus = Asks(parts, entity, PlaceParts.HasWork(World, entity));
            parts.Add(Reasons(() => Problems(entity)));
            parts.Add(Coins(entity));
            if (building.Kind.Jobs > 0)
            {
                var effort = new EffortPicker(_play, kind.Type);
                _live.Add(effort.Refresh);
                var hammer = TipLayer.For(new Glyph(Sign.Build, 20, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, () => new(Texts["effort.title"]));
                parts.Add(plus is null ? People(entity, PeoplePart.Work, Wide - StepsWide, Push(), hammer, effort)
                    : People(entity, PeoplePart.Work, Wide - StepsWide - AskTable.PlusSide - Style.Near, plus, Push(), hammer, effort));
            }
            else if (PlaceParts.HasWork(World, entity))
            {
                // A market needs only its seller, and a bench the next free person. So there is no choice of more or less work.
                parts.Add(plus is null ? People(entity, PeoplePart.Work, Wide) : People(entity, PeoplePart.Work, Wide / 2, plus));
            }
            if (PlaceParts.UsePlaces(World, entity) > 0)
            {
                parts.Add(People(entity, PeoplePart.Use, Wide));
            }
        }
        return Card(
            id, _studio.Of(building), () => BuildingWords.Name(World, Texts, building),
            () => BuildingNow.Of(World, Texts, id) is var now ? new(now.Words, now.Level, World.Has<Building>(entity) ? BuildingWords.State(World, Texts, id) : "", now.Helper, now.Lacks) : new(""),
            null, () => More(entity), [.. parts]);
    }

    // What the site cost until now, and what is still to go.
    private CoinRow SiteCoins(Entity site)
    {
        var row = new CoinRow(() => World.Has<Building>(site) && CoinWords.Site(World, Texts, site, _play.Work.Left(World, site)) is { Number.Length: > 0 } coins ? new(coins.Number, "", coins.Words) : null, Texts["site.coins"]) { Name = "SiteCoins" };
        _live.Add(row.Refresh);
        return row;
    }

    // What the people of the place cost and what it sold. A store has the choice to sell beside it.
    private HBoxContainer Coins(Entity place)
    {
        var count = new CoinRow(() => World.Has<Building>(place) ? CoinWords.Place(World, Texts, place, IsFar(place)) : null, Texts["till.title"]) { Name = "Till" };
        var row = Style.Row(Style.Near, count);
        _live.Add(count.Refresh);
        if (Sim.Money.Shops.CanChoose(World, place))
        {
            var steps = new Steps();
            bool? shown = null;
            _live.Add(() =>
            {
                if (_play.SellsAt(place.Id) is var sells && sells != shown)
                {
                    shown = sells;
                    steps.Set([Of("No", false), Of("Yes", true)], sells ? 1 : 0);
                }
            });
            row.AddChild(Push());
            row.AddChild(steps);
        }
        _live.Add(() => row.Visible = count.Visible || row.GetChildCount() > 1);
        return row;

        Step Of(string word, bool sells) => new(Texts[$"shop.{word}"], () => _play.Sell(place.Id, sells), $"Sell{word}", () => new(Texts[$"shop.{word}"], Texts[$"shop.{word}.help"]));
    }

    // What the player asked this place for. The panel stands on its lower edge, so the lines stay under the mouse when the
    // meters above them go away. The way to a new order stands beside the workers, or alone when nobody works here.
    private Tile? Asks(List<Control> parts, Entity place, bool hasWorkers)
    {
        if (AskRows.Choices(World, [], place).Count == 0)
        {
            return null;
        }
        var asks = new AskTable(_play, _studio, place, Wide);
        Control[] meters = [.. parts];
        _live.Add(() =>
        {
            asks.Refresh();

            // A city with no coins has nothing to say about them.
            Array.ForEach(meters, meter => meter.Visible = !asks.IsWide && meter is not CoinRow { IsEmpty: true });
        });
        parts.Add(asks);
        if (!hasWorkers)
        {
            parts.Add(Style.Row(0, asks.Plus));
        }
        return asks.Plus;
    }

    // The bar with the hammer: how far the work is, and the time to go.
    private Meter Progress(Entity place, bool isSite)
    {
        var meter = TipLayer.For(new Meter(new Glyph(Sign.Build, 20, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, canWarn: isSite) { Name = "Work0" }, () => isSite && World.Has<Building>(place)
            ? new(Texts["card.Build"], GoodLines.Work(World, Texts, place, () => _play.Work.Left(World, place)) is { } line ? $"{TopBar.Capital(line.Work)}.\n{line.WorkMore}\n{line.CoinsMore}".TrimEnd() : "")
            : new(Texts["work"]));
        _live.Add(() =>
        {
            if (World.Has<Building>(place))
            {
                meter.Set(isSite ? GoodMeters.SiteWork(World, Texts, place, _play.Work.Left(World, place))
                    : new(Demolishing.Progress(World, place), 1000, Words: $"{Demolishing.Progress(World, place) / 10} %"));
            }
        });
        return meter;
    }

    // What still lies in a place that people take down.
    private GoodTable Left(Entity place)
    {
        var table = new GoodTable(_studio, Wide, sign => new(TopBar.Capital(sign?.Name ?? "")));
        _live.Add(() => table.Set([.. GoodLines.Inside(World, Texts, place).Select(line => line with { Title = "" })]));
        return table;
    }

    // The good trees near the camp are gone.
    private bool IsFar(Entity place) => World.TryGet<Building>(place, out var building) && LandWord.HasOne(World, building) && LandWord.OfBuilding(World, Texts, building, _play.Wood, place) is { IsGood: false };

    private List<(string, string, bool)> Problems(Entity place)
    {
        List<(string, string, bool)> problems = [];
        if (!World.TryGet<Building>(place, out var building))
        {
            return problems;
        }
        if (CoinWords.Closed(World, Texts, place) is { } closed)
        {
            problems.Add((closed.Words, closed.More, false));
        }
        if (DigWords.IsAlmostEmpty(World, building))
        {
            problems.Add((Texts["dig.left-short.brief"], DigWords.Left(World, Texts, building) ?? "", false));
        }
        if (LandWord.HasOne(World, building) && LandWord.OfBuilding(World, Texts, building, _play.Wood, place) is { IsGood: false } land)
        {
            problems.Add((land.Brief, land.Text, false));
        }
        if (World.TryGet<Field>(place, out var field) && WaterWords.Brief(World, Texts, field.Cells) is (var dry, false))
        {
            problems.Add((dry, WaterWords.OfField(World, Texts, field.Cells), false));
        }
        return problems;
    }

    // Behind the arrow: the whole sentence, all goods of a store, the recipe, the ground, the carriers and the true cost.
    private VBoxContainer More(Entity place)
    {
        var building = World.Get<Building>(place);
        var isReady = Storage.IsReady(World, place);
        var parts = Style.Column(6, Say(() => World.Has<Building>(place) ? BuildingNow.Rest(World, Texts, place.Id) : null));
        if (isReady && Storage.IsStore(World, place))
        {
            parts.AddChild(Shelves(place, true));
            parts.AddChild(Say(() => CarrierWords.Of(World, Texts, place)));
        }
        else if (isReady && building.Kind.Home is null)
        {
            // A place with no recipe already shows in its meters what it makes.
            var goods = new GoodTable(_studio, Wide, sign => new(sign is null ? Texts["goods.makes"] : TopBar.Capital(sign.Name)));
            _live.Add(() => goods.Set(World.Has<Building>(place) ? [.. new[] { building.Kind.Recipe is null ? null : GoodLines.Recipe(World, Texts, building.Kind) }.OfType<GoodLine>(), .. GoodLines.BesideShelves(World, Texts, place)] : []));
            parts.AddChild(goods);
            parts.AddChild(Say(() => LandWord.HasOne(World, building) ? LandWord.OfBuilding(World, Texts, building, _play.Wood, place)?.Text : null));
            parts.AddChild(Say(() => DigWords.Left(World, Texts, building)));
            parts.AddChild(Say(() => World.TryGet<Field>(place, out var field) ? WaterWords.OfField(World, Texts, field.Cells) : null));
        }
        if (World.Has<SiteWork>(place))
        {
            var work = new GoodTable(_studio, Wide, workTip: more => new(Texts["card.Build"], more));
            _live.Add(() => work.Set(GoodLines.Work(World, Texts, place, () => _play.Work.Left(World, place)) is { } line ? [line] : []));
            parts.AddChild(work);
        }
        return parts;
    }

    // A flag for the choice of the player, and an anchor for a person who always stays. Who came alone has no sign.
    private static Sign FlagOf(JobHold hold) => hold switch { JobHold.Fixed => Sign.Always, JobHold.Yours => Sign.Pennant, _ => Sign.None };

    // What it needs, makes and keeps, as meters with a least and a most.
    private ShelfList Shelves(Entity building, bool hasAll)
    {
        var list = new ShelfList(_play, _studio, building, hasAll, row => new(TopBar.Capital(row.Name), row.CanChoose
            ? string.Join('\n', new[] { row.Rule, row.Note, Price(row.Good), Texts["shelf.click"] }.Where(text => text.Length > 0)) : row.Note)
        {
            Goods = new(World.TryGet<Building>(building, out var place) && GoodLines.Recipe(World, Texts, place.Kind) is { } recipe ? [recipe] : []),
        });
        _live.Add(list.Refresh);
        return list;

        string Price(Good good) => Sim.Money.Shops.Sells(World, building) ? CoinWords.Price(World, Texts, good) : "";
    }
}

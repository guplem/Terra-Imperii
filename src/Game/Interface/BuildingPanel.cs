using Godot;
using Terra.Game.Knowledge;
using Terra.Game.Money;
using Terra.Play.Asks;
using Terra.Play.Diplomacy;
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

/// <summary>The part for a building, a site and a demolition: the meters, its people, and how important the work is.</summary>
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
            var isSite = kind.Thing == Thing.Site;
            parts.Add(Progress(entity));
            parts.Add(isSite ? Counts(() => OfSite(entity)) : Returns(entity));
            parts.Add(People(entity, PeoplePart.Work, Wide));
        }
        else if (HomeWords.IsHome(World, id))
        {
            parts.AddRange(Home(entity));
        }
        else
        {
            ShelfList? shelves = null;

            // Behind the arrow, a store shows all of its goods. They take the place of the fullest ones.
            if (_play.ShelvesOf(entity).Count > 0 && !(ShowsMore(id) && Storage.IsStore(World, entity)))
            {
                // An open order hides the column, and an open price the list in it.
                parts.Add(Style.Column(0, shelves = Shelves(entity, false)));
            }
            var order = Asks(parts, entity, PlaceParts.WorkPlaces(World, entity) > 0);
            parts.Add(Reasons(() => Problems(entity)));
            parts.Add(Pay(entity));
            parts.Add(Coins(entity));
            parts.Add(Prices(entity, shelves));
            if (building.Kind.Jobs > 0 && building.Role is not (Role.Tools or Role.Square))
            {
                var importance = new ImportancePicker(_play, kind.Type);
                _live.Add(importance.Refresh);
                var title = TipLayer.For(Style.Text(Texts["importance.title"], Style.Small, Style.TerracottaDark), () => new(Texts["importance.title"], $"{Texts["importance.help"]} {(CoinWords.HasCoins(World) ? $"{Texts["pay.order"]} " : "")}{Texts["importance.everywhere"]}"));
                parts.Add(People(entity, PeoplePart.Work, Wide - StepsWide, order, Push(), Style.Column(1, title, importance)));
            }
            else if (PlaceParts.WorkPlaces(World, entity) > 0)
            {
                // A market needs only its seller. A bench opens only for a missing tool, and a square for an order. So their importance is no choice.
                parts.Add(People(entity, PeoplePart.Work, Wide, order));
            }
            if (PlaceParts.UsePlaces(World, entity) > 0)
            {
                parts.Add(People(entity, PeoplePart.Use, Wide));
            }
            if (building.Role == Role.Square)
            {
                var square = new SquarePart(_play, _studio, Wide, () => GetViewportRect().Size.Y - GetCombinedMinimumSize().Y - OverPanel);
                _live.Add(square.Refresh);
                parts.Add(square);
            }
            if (building.Role == Role.School)
            {
                var school = new SchoolPart(_play, _studio, Wide, () => GetViewportRect().Size.Y - GetCombinedMinimumSize().Y - OverPanel);
                _live.Add(school.Refresh);
                parts.Add(school);
            }
        }
        return Card(
            id, _studio.Of(building), () => BuildingWords.Name(World, Texts, building),
            () => IsSquare(entity) && !ImportanceWords.LacksPeople(World, entity) && SquareRows.Now(_play.Whole, Texts) is var deals ? new(deals.Words, deals.Level)
                : BuildingNow.Of(World, Texts, id, World.Has<Site>(entity) && _play.Work.Left(World, entity) is null) is var now
                ? new(now.Words, now.Level, !World.Has<Building>(entity) ? "" : kind.Thing == Thing.Building ? BuildingWords.State(World, Texts, id) : BuildingNow.Rest(World, Texts, id), now.Helper) : new(""),
            null, () => More(entity), Unready(entity), [.. parts]);
    }

    private bool IsSquare(Entity place) => World.TryGet<Building>(place, out var building) && building.Role == Role.Square && Storage.IsReady(World, place);

    // It stands on the line of the letters of the name, and not in their middle.
    private Label? Unready(Entity place)
    {
        var words = BuildingWords.Unready(World, Texts, place);
        if (words.Length == 0)
        {
            return null;
        }
        var label = Style.Text(words, Style.Body, Style.SoftInk);
        var below = Style.Title.GetDescent(Style.Part) - ThemeDB.GetDefaultTheme().DefaultFont.GetDescent(Style.Body);
        label.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginBottom = Mathf.Max(0, below) });
        label.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        return label;
    }

    // The goods of a site, and in a city that pays also its coins.
    private IReadOnlyList<GoodCount> OfSite(Entity site) => !World.Has<Site>(site) ? []
        : [.. GoodCounts.Site(World, Texts, site), .. new[] { GoodCounts.Coins(World, Texts, site, _play.Work.Left(World, site)) }.OfType<GoodCount>()];

    private PayLine Pay(Entity place)
    {
        var line = new PayLine(_play, place, () => IsFar(place));
        _live.Add(line.Refresh);
        return line;
    }

    // What the people of the place cost and what it sold. A store has the choice to sell beside it.
    private HBoxContainer Coins(Entity place)
    {
        var count = new CoinRow(() => World.Has<Building>(place) ? CoinWords.Yesterday(World, Texts, place) is null ? CoinWords.Place(World, Texts, place) : null : null, Texts["till.title"]) { Name = "Till" };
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

    // What families pay here. A place that does not sell shows nothing.
    private PricePart Prices(Entity place, ShelfList? shelves)
    {
        var prices = new PricePart(_play, _studio, Wide, opensAbove: true);
        _live.Add(() =>
        {
            prices.Show(_play.PricesOf(place, prices.OpenGood));

            // On a small screen, both would fill the whole height.
            if (shelves is not null && shelves.Visible == prices.IsOpen)
            {
                shelves.Visible = !prices.IsOpen;
            }
        });
        return prices;
    }

    // What the player asked this place for. The panel stands on its lower edge, so the lines stay under the mouse when the
    // meters above them go away. The way to a new order stands beside the title of the workers, or alone when nobody works here.
    private WordButton? Asks(List<Control> parts, Entity place, bool hasWorkers)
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
            parts.Add(Style.Row(0, asks.New));
        }
        return asks.New;
    }

    // The only bar of a site: how far the work is. The time stands on the card of the menu, before the click.
    private Meter Progress(Entity place)
    {
        var meter = new Meter(new Glyph(Sign.Build, 20, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, canWarn: false) { Name = "Work0" };
        _live.Add(() =>
        {
            if (World.Has<Building>(place))
            {
                var state = GoodCounts.Work(World, place);
                meter.Set(state);
                meter.AccessibilityName = $"{Texts["work"]}: {state.Text}";
            }
        });
        return meter;
    }

    // What comes back at the end of a demolition.
    private VBoxContainer Returns(Entity place)
    {
        var counts = Counts(() => GoodCounts.Back(World, Texts, place));
        var all = Style.Column(3, Style.Text(Texts["demolition.back"], Style.Small, Style.TerracottaDark), counts);

        // A road gives nothing back.
        _live.Add(() => all.Visible = counts.Visible);
        return all;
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
        if (_play.PricesOf(place).FirstOrDefault(row => row.IsTooDear) is { } dear)
        {
            problems.Add((Texts["price.dear", dear.Name], Texts["price.dear.help"], false));
        }
        LowPayCause[] poor = [.. _play.LowPays.Where(item => World.TryGet<Job>(item.Person, out var job) && job.Workplace == place.Id).Select(item => item.Cause)];
        if (poor.Length > 0)
        {
            problems.Add((Texts["low-pay.people", poor.Length], LowPay.Causes(Texts, poor), false));
        }
        if (PayMood.Left(World, Texts, place) is { } left)
        {
            problems.Add((left.Words, left.More, false));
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
            parts.AddChild(Say(() => World.Has<Building>(place) ? StoreWords.Near(World, Texts, place) : null));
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
        if (Sim.Work.Crews.IsSite(World, place))
        {
            parts.AddChild(Pay(place));
        }
        if (World.Has<SiteWork>(place))
        {
            var work = new GoodTable(_studio, Wide, workTip: more => new(Texts["card.Build"], more));
            _live.Add(() => work.Set(GoodLines.Work(World, Texts, place, () => _play.Work.Left(World, place)) is { } line ? [isReady ? line : line with { Title = "" }] : []));
            parts.AddChild(work);
        }
        return parts;
    }

    // What it needs, makes and keeps, as meters with a least and a most.
    private ShelfList Shelves(Entity building, bool hasAll)
    {
        var list = new ShelfList(_play, _studio, building, hasAll, row => new(TopBar.Capital(row.Name), row.CanChoose
            ? string.Join('\n', new[] { row.Rule, row.Note, Price(row.Good), $"{Texts["shelf.click"]} {Texts[row.IsOwn ? "shelf.right.free" : "shelf.right.fix"]}" }.Where(text => text.Length > 0)) : row.Note)
        {
            Goods = new(World.TryGet<Building>(building, out var place) && GoodLines.Recipe(World, Texts, place.Kind) is { } recipe ? [recipe] : []),
        });
        _live.Add(list.Refresh);
        return list;

        string Price(Good good) => Sim.Money.Shops.Sells(World, building) ? CoinWords.Price(World, Texts, good, building) : "";
    }
}

using Godot;
using Terra.Game.People;
using Terra.Play.Pets;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Game.Interface;

/// <summary>The three parts below a person: what they carry, where they work, and their home with the family.</summary>
internal sealed partial class SelectionPanel
{
    private const float PinSize = 18;

    // From 0 to 1000. A little help once is no skill.
    private const int SomeSkill = 50;
    private const int MostRelatives = 4;

    private HBoxContainer Belongings(int id) => Style.Row(0, Carries(id), Push(), Work(id), Push(), Kin(id));

    // Two places, also when one is empty: the load and the tool.
    private VBoxContainer Carries(int id)
    {
        var entity = new Entity(id);
        var slots = Style.Row(5);
        var before = "";
        _live.Add(() =>
        {
            if (!World.TryGet<Hands>(entity, out var hands) || !World.Has<Citizen>(entity))
            {
                return;
            }
            var cart = Carriers.Led(World, entity) is { } led && World.TryGet<Carrier>(led, out var its) ? its : null;
            var (good, amount) = cart is null ? (hands.Load, hands.Amount) : (cart.Load, cart.Amount);
            var basket = Basket.Of(World, entity);
            var now = $"{hands}|{basket}|{cart}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(slots);

            // The basket for the home needs both arms: one tile for each good in it, and no tool.
            if (cart is null && basket.Total > 0)
            {
                foreach (var kind in GoodKinds.All.Where(kind => basket[kind] > 0))
                {
                    slots.AddChild(TipLayer.For(new Tile(_studio.Of(kind)) { Name = $"Basket{kind}", Number = basket[kind] > 1 ? $"{basket[kind]}" : "" }, () => new(TopBar.Capital(Texts[$"units.{kind}", basket[kind]]), Texts["hands.basket.help"])));
                }
                return;
            }

            // Who pulls a cart has the load there, and the cart takes the place of the tool.
            var load = good == Good.None ? Texts["hands.empty"] : Texts[$"units.{good}", amount];
            var tool = cart is not null ? Texts[$"cart.{cart.Type}"] : hands.Tool == Good.None ? Texts["hands.no-tool"] : PersonWords.Hands(World, Texts, id, isTool: true);
            slots.AddChild(TipLayer.For(new Tile(good == Good.None ? null : _studio.Of(good)) { Name = "Load", Number = amount > 1 ? $"{amount}" : "" }, () => new(TopBar.Capital(load), Texts[cart is null ? "hands.load.help" : "hands.cart.help"])));
            slots.AddChild(TipLayer.For(new Tile(cart is not null ? _studio.Of(cart.Type) : hands.Tool == Good.None ? null : _studio.Of(hands.Tool)) { Name = "Tool" }, () => new(TopBar.Capital(tool), Texts["hands.tool.help"])));
        });
        return Titled("hands.title", slots);
    }

    // The picture of the workplace leads there. A pin says that the player sent the person there.
    private VBoxContainer Work(int id)
    {
        var entity = new Entity(id);
        var place = Style.Row(0);
        var before = (-1, JobHold.None);
        _live.Add(() =>
        {
            // Who is led by the player to a site works there now. The own job waits, and the tip names it.
            var site = PlaceParts.ForNow(World, entity);
            var workplace = site != 0 ? site : World.TryGet<Job>(entity, out var job) && World.Has<Building>(new(job.Workplace)) ? job.Workplace : 0;
            var now = (workplace, site != 0 ? JobHold.None : _play.HoldOf(id));
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(place);
            string Job() => World.Has<Citizen>(entity) ? PersonWords.Job(World, Texts, id) : "";
            if (!World.TryGet<Building>(new(workplace), out var building))
            {
                place.AddChild(TipLayer.For(new Tile(EmptyTile.Thing), () => new(Job())));
                return;
            }
            place.AddChild(new Tile(_studio.Of(building), () => Visit(workplace))
            {
                Name = "Workplace",
                HasPin = now.Item2 is JobHold.Fixed or JobHold.Day,
                Turn = now.Item2 == JobHold.None ? null : () => _play.TurnHold([id]),

                // The small picture is the own job, which waits.
                Corner = site != 0 && World.TryGet<Job>(entity, out var own) && World.TryGet<Building>(new(own.Workplace), out var usual) ? _studio.Of(usual) : null,
                Tip = () => new(BuildingWords.Name(World, Texts, building), string.Join('\n', new[] { Job(), JobWords.Say(World, Texts, now.Item2, id), Terra.Play.Money.CoinWords.Job(World, Texts, new(workplace)), BuildingWords.StateBesideGoods(World, Texts, workplace) }.Where(text => text.Length > 0))),
            });
        });
        return Titled("work.title", place);
    }

    // One wide row for who has work: the pin, why the person is there, and the button that fixes or releases.
    private HBoxContainer Pinned(int id)
    {
        var sign = new Glyph(Sign.Pin, PinSize);
        var words = Style.Text("", Style.Body);
        var verb = Style.Text("", Style.Body, Style.TerracottaDark, true);
        var button = new WordButton(verb, () => _play.TurnHold([id])) { Name = "Pin", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        TipLayer.For(button, () => _play.HoldOf(id) is not (JobHold.Fixed or JobHold.Day) ? new(Texts["command.Fix"], Texts["command.Fix.help"], Key: KeyOf(Command.Fix)) : new(Texts["command.Release"], Texts["command.Release.help"], Key: KeyOf(Command.Fix)));
        var row = Style.Row(Style.Near, TipLayer.For(Style.Row(Style.Near, sign, words), () => _play.HoldOf(id) is not JobHold.None and var hold ? new(JobWords.Say(World, Texts, hold, id), JobWords.Help(World, Texts, hold, id)) : new("")), Push(), button);
        _live.Add(() =>
        {
            var hold = _play.HoldOf(id);
            var isFixed = hold is JobHold.Fixed or JobHold.Day;
            row.Visible = hold != JobHold.None;
            words.Text = JobWords.Say(World, Texts, hold, id);
            words.AddThemeColorOverride("font_color", isFixed ? Style.Ink : Style.SoftInk);
            verb.Text = Texts[isFixed ? "verb.Release" : "verb.Fix"];
            sign.Color = isFixed ? Style.TerracottaDark : new Color(Style.SoftInk, 0.45f);
        });
        return row;
    }

    // The home first, and then a face for each relative. The kin is in the tip, and a click goes there.
    private VBoxContainer Kin(int id)
    {
        var row = Style.Row(5);
        var before = "";
        _live.Add(() =>
        {
            var home = FamilyWords.HomeOf(World, id);
            var family = FamilyWords.Of(World, id);
            var pet = PetList.With(World, id) is [var first, ..] ? first : null;
            var isChosen = home != 0 && _play.IsHomeFixed(id);
            var now = $"{home}{isChosen}|{pet?.Id}|{string.Join(',', family.Select(relative => $"{relative.Id}{Looks.IsWarm(World, relative.Id)}{Kind.Of(World, relative.Id).Thing}"))}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            if (home != 0 && World.TryGet<Building>(new(home), out var building))
            {
                row.AddChild(new Tile(_studio.Of(building), () => Visit(home))
                {
                    Name = "Home",
                    HasPin = isChosen,
                    Turn = () => _play.TurnHome(id),
                    Tip = () => new(BuildingWords.Name(World, Texts, building), $"{TopBar.Capital(HomeWords.Food(World, Texts, home))}\n{Texts[isChosen ? "home.keeper.release" : "home.fix"]}"),
                });
            }
            else
            {
                row.AddChild(TipLayer.For(new Tile(EmptyTile.Person), () => new(Texts["home.none"])));
            }

            // A pet is one of the family, so it takes the last place. The number of the others needs a place too.
            var room = pet is null ? MostRelatives : MostRelatives - 1;
            if (family.Count > room)
            {
                room--;
            }
            foreach (var (relative, number) in family.Take(room).Select((relative, number) => (relative, number)))
            {
                var face = Face(relative.Id, Tile.Side, Texts[$"kin.{relative.Kin}"], () => Visit(relative.Id));
                face.Name = $"Relative{number}";
                row.AddChild(face);
            }
            if (pet is not null)
            {
                row.AddChild(Face(pet.Id, Tile.Side));
            }
            if (family.Count > room)
            {
                var rest = string.Join('\n', family.Skip(room).Select(relative => $"{PersonWords.Name(World, Texts, relative.Id)}: {Texts[$"kin.{relative.Kin}"]}"));
                row.AddChild(TipLayer.For(Style.Text($"+{family.Count - room}", Style.Body, Style.SoftInk), () => new(Texts["kin"], rest)));
            }
        });

        // A small family keeps the room of a large one, so the work never moves.
        row.CustomMinimumSize = new((5 * Tile.Side) + 20, 0);
        return Titled("kin.title", row);
    }

    private VBoxContainer Titled(string key, Control part) => Style.Column(3, Style.Text(Texts[key], Style.Small, Style.TerracottaDark), part);
}

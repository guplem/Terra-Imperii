using Godot;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Transport;

namespace Terra.Game.Interface;

/// <summary>
/// The part for things of another city. The player can only look at them. A messenger who waits says the words here,
/// and the answers stand below with their results. The time goes on meanwhile.
/// </summary>
internal sealed partial class SelectionPanel
{
    private const float AnswerWide = 236;
    private const float EffectWide = 126;
    private const float BandHigh = 5;
    private const float FlagSide = 34;

    private VBoxContainer Foreign(int id, Kind kind)
    {
        if (World.TryGet<Traveller>(new(id), out _))
        {
            return Passer(id);
        }
        var card = MessengerWords.IsWaiting(World, id) ? Messenger(id) : Theirs(id, kind);

        // The band says from the corner of the eye that this is not ours.
        var band = Style.Quiet(new ColorRect { Name = "OwnerBand", CustomMinimumSize = new(0, BandHigh) });
        _live.Add(() => band.Color = new(FlagOf(id).Cloth));
        card.AddChild(band);
        card.MoveChild(band, 0);
        return card;
    }

    private CityFlag FlagOf(int id) => NeighborNews.FlagOfThing(World, id) ?? CityFlag.Unknown;

    private VBoxContainer Theirs(int id, Kind kind)
    {
        // It is beside the name, as on the page of the city.
        var flag = new FlagSign(FlagOf(id), FlagSide);
        _live.Add(() => flag.Flag = FlagOf(id));
        VBoxContainer Card(int id, Texture2D picture, Func<string> title, Label words) => this.Card(id, picture, title, () => new(""), flag, null, parts: [words]);
        string City() => NeighborNews.CityOf(World, Texts, id);
        if (kind.IsPerson)
        {
            return Card(id, Portrait(id), () => Texts["of", PersonWords.Name(World, Texts, id), City()], Say(() => World.Has<Citizen>(new(id)) ? PersonWords.Doing(World, Texts, id) : ""));
        }
        if (kind.Thing == Thing.Cart)
        {
            return Card(id, _studio.OfCart(World, id), () => World.Has<Carrier>(new(id)) ? CartWords.Name(World, Texts, id) : "", Say(() => Texts["foreign.building", City()]));
        }
        return kind.IsBuilt
            ? ForeignBuilding(id, World.Get<Building>(new(id)), City(), flag)
            : Card(id, _studio.Of(World.Get<Pile>(new(id)).Good, Culture.OfThing(World, new(id))), () => Texts["pile"], Say(() => Texts["foreign.building", City()]));
    }

    private VBoxContainer Cart(int id)
    {
        string Words(Func<Sim.Core.World, Texts, int, string> words) => World.Has<Carrier>(new(id)) ? words(World, Texts, id) : "";
        var load = new GoodTable(_studio, Wide, sign => new(sign is null ? Texts["cart.empty"] : TopBar.Capital(sign.Name)));
        _live.Add(() => load.Set([GoodLines.Cart(World, Texts, new(id))]));
        return Card(id, _studio.OfCart(World, id), () => Words(CartWords.Name), load, Say(() => Words(CartWords.Doing)));
    }

    // Somebody who looks for a home.
    private VBoxContainer Passer(int id)
    {
        string Now(Func<string> words) => World.Has<Traveller>(new(id)) ? words() : "";
        return Card(
            id, Portrait(id), () => Now(() => Texts["traveller.title", PersonWords.Name(World, Texts, id)]),
            Say(() => Now(() => GrowthWords.Passer(World, Texts, id).Words)), Say(() => Now(() => GrowthWords.Passer(World, Texts, id).Help)));
    }

    // Their house has their picture and their word. A group and the messenger use the same name.
    private VBoxContainer ForeignBuilding(int id, Building building, string city, FlagSign flag) =>
        Card(id, _studio.Of(building), () => BuildingWords.Name(World, Texts, building), () => new(""), flag, null, parts: [Say(() => NeighborNews.Age(_play.Whole, Texts, building.Middle) is { } age
            ? $"{Texts["foreign.building", city]} {age}." : Texts["foreign.building", city])]);

    // Who it is, the question, and the answers. Each answer shows what it changes, and its tip says what comes of it.
    private VBoxContainer Messenger(int id)
    {
        var words = Style.Paragraph(MessengerWords.Quote(MessengerWords.Says(World, Texts, id)), Wide, Style.Lead);
        words.AddThemeFontOverride("font", Style.Title);
        var home = Style.Row(6, new FlagSign(NeighborNews.FlagOf(World, Ownership.Of(World, new(id))), 20), Style.Text(NeighborNews.CityOf(World, Texts, id), Style.Lead));
        var name = Style.Column(1, Style.Text(PersonWords.Name(World, Texts, id), Style.Part, Style.TerracottaDark, true), home);
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var picture = new Tile(Portrait(id), () => _play.GoTo([id]), PictureSide) { Name = "Picture", Tip = () => new(PersonWords.Name(World, Texts, id), MessengerWords.Patience(World, Texts, id)) };
        var list = Style.Column(Style.Near, Style.Row((int)AfterPicture, picture, name), words);
        if (MessengerWords.Goods(World, Texts, id) is { Count: > 0 } trade)
        {
            // Beside each other, because a messenger has much to show.
            list.AddChild(Style.Row(Style.Wide, [.. trade.Select(line => new GoodTable(_studio, (Wide - Style.Wide) / 2, sign => new(TopBar.Capital(sign?.Name ?? ""))).With(line))]));
        }
        list.AddChild(new PartLine());
        if (DealRows.Waiting(World, Ownership.Of(World, new(id))) == id)
        {
            // An offer has its own window, the same one for each deal.
            var city = Ownership.Of(World, new(id));
            list.AddChild(TipLayer.For(DealLook.Button("SeeOffer", Texts["deal.see.offer"], "", Wide, () => _play.OpenOffer(city), true), () => new(Texts["deal.see.offer"], Texts["deal.see.help"])));
            return list;
        }
        foreach (var answer in MessengerWords.Answers(World, Texts, id))
        {
            var isOff = answer.Obstacle is not null;
            var title = Style.Row(9, Style.Paragraph(answer.Price?.Title ?? answer.Title, answer.Price is null ? AnswerWide : 0, Style.Lead));
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            if (answer.Price is { } price)
            {
                title.GetChild<Label>(0).AutowrapMode = TextServer.AutowrapMode.Off;
                title.AddChild(new GoodTable(_studio, AnswerWide / 2).With(price with { Title = "" }));
            }
            var effects = Style.Column(0);
            effects.CustomMinimumSize = new(EffectWide, 0);
            effects.Alignment = BoxContainer.AlignmentMode.Center;
            foreach (var effect in answer.Effects)
            {
                var color = effect.IsGood switch { true => Style.Good, false => Style.Bad, _ => Style.SoftInk };
                effects.AddChild(Style.Row(5, new Glyph(effect.IsMore ? Sign.Up : Sign.Down, 11, color) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Style.Text(effect.Text, Style.Small, color)));
            }
            var button = new WordButton(Style.Row(12, title, effects), () => _play.Reply(id, answer.Choice), isOff) { Name = $"Answer{answer.Choice}", AccessibilityName = $"{answer.Title}. {answer.Result}" };
            list.AddChild(TipLayer.For(button, () => new(answer.Title, answer.Obstacle ?? answer.Result)));
        }
        return list;
    }
}

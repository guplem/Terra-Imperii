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
    private const float SpeechWide = 470;
    private const float AnswerWide = 300;
    private const float EffectWide = 130;

    private VBoxContainer Foreign(int id, Kind kind)
    {
        if (MessengerWords.IsWaiting(World, id))
        {
            return Messenger(id);
        }
        if (World.TryGet<Traveller>(new(id), out _))
        {
            return Passer(id);
        }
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
            ? ForeignBuilding(id, World.Get<Building>(new(id)), City())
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
    private VBoxContainer ForeignBuilding(int id, Building building, string city) =>
        Card(id, _studio.Of(building), () => BuildingWords.Name(World, Texts, building), Say(() => NeighborNews.Age(_play.Whole, Texts, building.Middle) is { } age
            ? $"{Texts["foreign.building", city]} {age}." : Texts["foreign.building", city]));

    private VBoxContainer Messenger(int id)
    {
        var words = Style.Paragraph(MessengerWords.Quote(MessengerWords.Says(World, Texts, id)), SpeechWide - 104, Style.Lead);
        words.AddThemeFontOverride("font", Style.Title);
        var head = Style.Row(
            12, new Tile(Portrait(id), () => _play.GoTo([id]), PictureSide),
            Style.Column(
                4, Style.Row(6, new FlagSign(NeighborNews.FlagOf(World, Ownership.Of(World, new(id))), 20), Style.Text(Texts["of", PersonWords.Name(World, Texts, id), NeighborNews.CityOf(World, Texts, id)], Style.Name, Style.TerracottaDark, true)), words));
        var list = Style.Column(7, head);
        if (MessengerWords.Goods(World, Texts, id) is { Count: > 0 } trade)
        {
            // Beside each other, because a messenger has much to show.
            list.AddChild(Style.Row(Style.Wide, [.. trade.Select(line => new GoodTable(_studio, SpeechWide / 2, sign => new(TopBar.Capital(sign?.Name ?? ""))).With(line))]));
        }
        foreach (var answer in MessengerWords.Answers(World, Texts, id))
        {
            Control title = Style.Text(answer.Price?.Title ?? answer.Title, Style.Name, Style.TerracottaDark, true);
            if (answer.Price is { } price)
            {
                title = Style.Row(9, title, new GoodTable(_studio, AnswerWide / 2).With(price with { Title = "" }));
            }
            var result = Style.Column(1, title, Style.Paragraph(answer.Obstacle ?? answer.Result, AnswerWide, Style.Small, answer.Obstacle is null ? Style.Ink : Style.Bad));
            var effects = Style.Column(1);
            effects.CustomMinimumSize = new(EffectWide, 0);
            effects.Alignment = BoxContainer.AlignmentMode.Center;
            foreach (var effect in answer.Effects)
            {
                var color = effect.IsGood switch { true => Style.Good, false => Style.Bad, _ => Style.SoftInk };
                effects.AddChild(Style.Row(5, new Glyph(effect.IsMore ? Sign.Up : Sign.Down, 11, color), Style.Text(effect.Text, Style.Body, color)));
            }
            var button = new WordButton(Style.Row(12, result, effects), () => _play.Reply(id, answer.Choice), answer.Obstacle is not null) { Name = $"Answer{answer.Choice}" };
            list.AddChild(answer.Price is null ? button : TipLayer.For(button, () => new(answer.Title)));
        }
        list.AddChild(Style.Text(Texts["messenger.patience"], Style.Small, Style.SoftInk));
        return list;
    }
}

using Godot;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;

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

    private Control Foreign(int id, Kind kind)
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
            return Card(Portrait(id), () => Texts["of", PersonWords.Name(World, Texts, id), City()], () => World.Has<Citizen>(new(id)) ? PersonWords.Doing(World, Texts, id) : "");
        }
        return kind.IsBuilt
            ? ForeignBuilding(World.Get<Building>(new(id)), City())
            : Card(_studio.Of(World.Get<Pile>(new(id)).Good, Culture.OfThing(World, new(id))), () => Texts["pile"], () => Texts["foreign.building", City()]);
    }

    // Somebody who looks for a home.
    private HBoxContainer Passer(int id)
    {
        string Now(Func<string> words) => World.Has<Traveller>(new(id)) ? words() : "";
        return Card(
            Portrait(id), () => Now(() => Texts["traveller.title", PersonWords.Name(World, Texts, id)]), () => Now(() => GrowthWords.Passer(World, Texts, id).Words),
            Live(Style.Paragraph("", Wide, Style.Body, Style.SoftInk), () => Now(() => GrowthWords.Passer(World, Texts, id).Help)));
    }

    // Their house has their picture and their word. A group and the messenger use the same name.
    private HBoxContainer ForeignBuilding(Building building, string city) =>
        Card(_studio.Of(building), () => BuildingWords.Name(World, Texts, building), () => NeighborNews.Age(_play.Whole, Texts, building.Middle) is { } age
            ? $"{Texts["foreign.building", city]} {age}." : Texts["foreign.building", city]);

    private VBoxContainer Messenger(int id)
    {
        var words = Style.Paragraph(MessengerWords.Quote(MessengerWords.Says(World, Texts, id)), SpeechWide - 104, Style.Lead);
        words.AddThemeFontOverride("font", Style.Title);
        var head = Style.Row(
            12, Framed(Portrait(id), 84),
            Style.Column(4, Style.Text(Texts["of", PersonWords.Name(World, Texts, id), World.CityName(id)], Style.Name, Style.TerracottaDark, true), words));
        var list = Style.Column(7, head);
        foreach (var answer in MessengerWords.Answers(World, Texts, id))
        {
            var result = Style.Column(1, Style.Text(answer.Title, Style.Name, Style.TerracottaDark, true), Style.Paragraph(answer.Obstacle ?? answer.Result, AnswerWide, Style.Small, answer.Obstacle is null ? Style.Ink : Style.Bad));
            var effects = Style.Column(1);
            effects.CustomMinimumSize = new(EffectWide, 0);
            effects.Alignment = BoxContainer.AlignmentMode.Center;
            foreach (var effect in answer.Effects)
            {
                var color = effect.IsGood switch { true => Style.Good, false => Style.Bad, _ => Style.SoftInk };
                effects.AddChild(Style.Row(5, new Glyph(effect.IsMore ? Sign.Up : Sign.Down, 11, color), Style.Text(effect.Text, Style.Body, color)));
            }
            list.AddChild(new WordButton(Style.Row(12, result, effects), () => _play.Reply(id, answer.Choice), answer.Obstacle is not null) { Name = $"Answer{answer.Choice}" });
        }
        list.AddChild(Style.Text(Texts["messenger.patience"], Style.Small, Style.SoftInk));
        return list;
    }
}

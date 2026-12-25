using Godot;
using Terra.Play.Selections;
using Terra.Play.Stories;
using Terra.Sim.Core;
using Terra.Sim.Lives;

namespace Terra.Game.Interface;

/// <summary>The story of a life, for a person and for a grave.</summary>
internal sealed partial class SelectionPanel
{
    private const float StoryWide = 340;

    // The tip has the whole life with the years.
    private HBoxContainer StoryTitle(int id, List<Action> updates)
    {
        var mark = new Glyph(Sign.Remember, 18, Style.TerracottaDark);
        updates.Add(() => mark.Visible = World.Has<Remembered>(new(id)));
        return TipLayer.For(
            Style.Row(6, Style.Text(Texts["story"], Style.Name, Style.TerracottaDark, true), mark),
            () => new(Texts["story"], string.Join('\n', StoryWords.WithYears(World, Texts, id))));
    }

    // A few lines.
    private VBoxContainer Story(int id, float wide, List<Action> updates)
    {
        var list = Style.Column(2);
        list.Name = "Story";
        list.CustomMinimumSize = new(wide, 0);
        var before = "";
        updates.Add(() =>
        {
            var lines = StoryWords.InBrief(World, Texts, id);
            var now = $"|{string.Join('|', lines)}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(list);
            foreach (var line in lines)
            {
                list.AddChild(Style.Paragraph(line, wide, Style.Small));
            }
            if (lines.Count == 0)
            {
                list.AddChild(Style.Text(Texts["story.none"], Style.Small, Style.SoftInk));
            }
        });
        return list;
    }

    private VBoxContainer GraveOf(int id)
    {
        var grave = World.Get<Grave>(new(id));
        return Style.Column(8, Card(_studio.Of(grave), () => StoryWords.NameOn(World, Texts, id), () => StoryWords.Years(Texts, grave)), StoryTitle(id, _live), Story(id, StoryWide, _live));
    }
}

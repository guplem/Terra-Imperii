using Godot;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// Both sides of an agreed deal, until all is done, also the side that is done already. The page of the neighbor and the panel of the
/// square show the same.
/// </summary>
internal static class DealSides
{
    private const float ArrowsWide = 24;
    private const float PartSize = 28;
    private const float CountWide = 62;
    private const int Gap = 6;

    public static Control Of(IconStudio studio, Texts texts, AgreedDeal deal, float wide)
    {
        if (deal.IsPresent)
        {
            // A present has only one side.
            return deal.Gives.Count > 0 ? Side(studio, texts, "deal.title.we-give", "We", deal.Gives, wide) : Side(studio, texts, "deal.title.they-give", "They", deal.Gets, wide);
        }
        var arrows = DealLook.Arrows();
        arrows.CustomMinimumSize = new(ArrowsWide, ArrowsWide);
        var half = (wide - ArrowsWide - (2 * Gap)) / 2;
        return Style.Row(Gap, Side(studio, texts, "deal.title.we-give", "We", deal.Gives, half), arrows, Side(studio, texts, "deal.title.they-give", "They", deal.Gets, half));
    }

    private static VBoxContainer Side(IconStudio studio, Texts texts, string title, string who, IReadOnlyList<DealProgress> parts, float width)
    {
        var list = Style.Column(5, [Style.Text(texts[title], Style.Small, Style.TerracottaDark), .. parts.Count == 0 ? (Control[])[Style.Text(TopBar.Capital(texts["deal.part.nothing"]), Style.Small, Style.SoftInk)] : [.. parts.Select(part => Part(studio, part, who, width))]]);
        list.CustomMinimumSize = new(width, 0);
        return list;
    }

    private static HBoxContainer Part(IconStudio studio, DealProgress part, string who, float width)
    {
        var name = Style.Paragraph(part.Card.Name, width - PartSize - Gap - (part.Count.Length > 0 ? CountWide : 0), Style.Small);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var first = Style.Row(4, name);
        if (part.Count.Length > 0)
        {
            var count = Style.Text(part.Count, Style.Small);
            count.AddThemeFontOverride("font", Style.Strong);
            first.AddChild(count);
        }
        var color = part.Level switch { Level.Good => Style.Good, Level.Bad => Style.Bad, _ => Style.SoftInk };
        var words = Style.Column(-1, first);
        words.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (part.Card.Line.Length > 0)
        {
            words.AddChild(Style.Paragraph(part.Card.Line, width - PartSize - Gap, Style.Mark, Style.SoftInk));
        }
        words.AddChild(Style.Paragraph(part.State, width - PartSize - Gap, Style.Mark, color));
        var picture = DealLook.Picture(studio, part.Card.Part, PartSize);
        picture.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        var row = Style.Row(Gap, picture, words);
        row.Name = $"{who}{part.Card.Id}"; // A robot looks for both sides.
        return TipLayer.For(row, () => new($"{part.Card.Name}: {part.State}", part.More.Length > 0 ? part.More : part.Card.Text));
    }
}

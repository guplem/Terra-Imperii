using Godot;
using Terra.Game.Interface;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>What a player wants to know about a land before the start. <see cref="LandFact"/> measures it.</summary>
internal sealed partial class LandFacts : MarginContainer
{
    private const float Line = 26;
    private readonly Texts _texts = null!;
    private readonly float _width;
    private readonly GridContainer _grid = Style.Quiet(new GridContainer { Columns = 2 });
    private readonly Label _unknown = null!;
    private IReadOnlyList<LandFact> _shown = [];

    public LandFacts()
    {
    }

    public LandFacts(Texts texts, float width)
    {
        (_texts, _width) = (texts, width);
        Style.Quiet(this);

        // The room is there before the land is ready, so nothing moves.
        CustomMinimumSize = new(width, 2 * Line);
        _grid.AddThemeConstantOverride("h_separation", 8);
        _grid.AddThemeConstantOverride("v_separation", 0);
        AddChild(_grid);
        AddChild(_unknown = Style.Sentence(texts["land.unknown"], width, Style.Body, Style.SoftInk));
        _unknown.Visible = false;
    }

    /// <summary>Shows the facts, or nothing while the land is not ready.</summary>
    /// <param name="facts">What the game measured.</param>
    /// <param name="isKnown">On a map to explore, the facts would tell what the paper hides.</param>
    public void Show(IReadOnlyList<LandFact> facts, bool isKnown)
    {
        (_grid.Visible, _unknown.Visible) = (isKnown, !isKnown);
        if (facts.SequenceEqual(_shown))
        {
            return;
        }
        _shown = facts;
        Style.Clear(_grid);
        foreach (var fact in facts)
        {
            var words = Style.Row(9, new Glyph(SignOf(fact.Topic), 20, Style.Accent), Style.Text(_texts[fact.Words], Style.Body));
            words.CustomMinimumSize = new((_width - 8) / 2, Line);
            _grid.AddChild(words);
        }
    }

    private static Sign SignOf(LandTopic topic) => topic switch
    {
        LandTopic.Fields => Sign.Fields,
        LandTopic.Woods => Sign.Woods,
        LandTopic.River => Sign.Water,
        _ => Sign.Rock,
    };
}

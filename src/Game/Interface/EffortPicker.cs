using Godot;
using Terra.Game.Play;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Work;

namespace Terra.Game.Interface;

/// <summary>Three small buttons for a kind of work: less, normal or more. The one of now has the color of a chosen button.</summary>
internal sealed partial class EffortPicker : HBoxContainer
{
    private readonly PlayState _play;
    private readonly BuildingType _type;
    private Effort? _shown;

    public EffortPicker(PlayState play, BuildingType type)
    {
        (_play, _type) = (play, type);
        Style.Quiet(this);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddThemeConstantOverride("separation", 0);
        Refresh();
    }

    public EffortPicker()
        : this(null!, default)
    {
    }

    // One soft ground for the three.
    public override void _Draw() => DrawStyleBox(Style.Box(new Color(Style.StoneLight, 0.45f), Style.Line), new Rect2(Vector2.Zero, Size));

    public void Refresh()
    {
        if (_play is null || _play.EffortOf(_type) is var now && now == _shown)
        {
            return;
        }
        _shown = _play.EffortOf(_type);
        Style.Clear(this);
        foreach (var effort in EffortWords.All)
        {
            var tab = new PageTab(_play.Texts[$"effort.{effort}"], effort == _shown, () => _play.Choose(_type, effort), Style.Small) { Name = $"Effort{_type}{effort}" };
            AddChild(TipLayer.For(tab, () => new(
                $"{_play.Texts[$"building.{_type}"]}: {_play.Texts[$"effort.{effort}"]}",
                $"{EffortWords.Help(_play.Texts, _type, effort)} {_play.Texts["effort.everywhere"]}",
                Key: "")));
        }
    }
}

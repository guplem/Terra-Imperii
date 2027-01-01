using Godot;
using Terra.Play.Direct;
using Terra.Play.Panels;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>Who the player is: the name, the work, the four needs of the body and the hands. Nothing blinks.</summary>
internal sealed partial class BodyPlate : MarblePlate
{
    private const float Wide = 220;

    private readonly Label _name = Style.Text("", Style.Name, Style.Ink, true);
    private readonly Label _work = Line(Style.Body);
    private readonly Label _hands = Line(Style.Small);
    private readonly Dictionary<string, Meter> _meters = ((string[])["Food", "Water", "Sleep", "Warmth"]).ToDictionary(name => name, name => Meter.Of(Enum.Parse<Sign>(name)));

    public BodyPlate()
        : base(9)
    {
        (Name, Visible) = ("Body", false);
        var needs = new GridContainer { Columns = 2 };
        needs.AddThemeConstantOverride("h_separation", 14);
        foreach (var meter in _meters.Values)
        {
            needs.AddChild(meter);
        }
        AddChild(Style.Column(3, _name, _work, Style.Quiet(needs), _hands));
    }

    public void Show(Texts texts, BodySheet sheet)
    {
        (_name.Text, _work.Text, _hands.Text) = (sheet.Name, sheet.Work, sheet.Hands);
        foreach (var need in sheet.Needs)
        {
            _meters[need.Name].Set(MeterState.Of(need.Share, need.Level));
            _meters[need.Name].AccessibilityName = texts[need.Level == Level.Good ? need.Title : $"hand.need.{need.Name}"];
        }
        ResetSize();
    }

    private static Label Line(int size)
    {
        var label = Style.Text("", size, Style.SoftInk);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new(Wide, 0);
        return label;
    }
}

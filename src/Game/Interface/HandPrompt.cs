using Godot;
using Terra.Game.Play;
using Terra.Play.Direct;
using Terra.Play.Fights;
using Terra.Play.Keys;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Actions;

namespace Terra.Game.Interface;

/// <summary>
/// The words for a body that the player leads: what the key of the work does now, why it does nothing, and how far the work is.
/// </summary>
internal sealed partial class HandPrompt : Control
{
    private const float Edge = 14;

    private readonly PlayState _play;
    private readonly DirectControl _direct;
    private readonly MarblePlate _plate = new(13) { Visible = false };
    private readonly Label _key = Style.Text("", Style.Name, Style.Marble, true);
    private readonly PanelContainer _keyBox = new();
    private readonly Label _main = Style.Text("", Style.Name, Style.Ink, true);
    private readonly Label _why = Style.Text("", Style.Body, Style.SoftInk);
    private readonly Label _tip = Style.Text("", Style.Body, Style.TerracottaDark);
    private readonly Label _more = Style.Text("", Style.Small, Style.SoftInk);
    private readonly WordStrip _help = new(14);
    private readonly SeasonBar _done = new() { Visible = false };
    private readonly HBoxContainer _needs = Style.Row(12);
    private readonly Meter _health = Meter.Of(Sign.Trust);
    private readonly Meter _breath = Meter.Of(Sign.Breath);
    private readonly HBoxContainer _fight;
    private readonly Dictionary<string, Meter> _meters = ((string[])["Food", "Water", "Sleep", "Warmth"]).ToDictionary(name => name, name => Meter.Of(Enum.Parse<Sign>(name)));
    private float _sinceStart;

    public HandPrompt(PlayState play, DirectControl direct)
    {
        (_play, _direct) = (play, direct);
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var box = Style.Box(Style.Terracotta, Style.BronzeDark, 4, 1);
        (box.ContentMarginLeft, box.ContentMarginRight) = (9, 9);
        _keyBox.AddThemeStyleboxOverride("panel", box);
        _keyBox.AddChild(_key);
        _keyBox.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foreach (var label in (Label[])[_why, _tip, _more])
        {
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        var row = Style.Row(9, Style.Quiet(_keyBox), _main);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        _fight = Style.Row(18, _health, _breath);
        (_health.AccessibilityName, _breath.AccessibilityName) = (play?.Texts["hand.health"] ?? "", play?.Texts["hand.breath"] ?? "");
        _fight.Alignment = BoxContainer.AlignmentMode.Center;
        _plate.AddChild(Style.Column(2, row, _done, _why, _tip, _more, Style.Quiet(_fight), Style.Quiet(_needs)));
        _needs.Alignment = BoxContainer.AlignmentMode.Center;
        foreach (var meter in _meters.Values)
        {
            _needs.AddChild(meter);
        }
        AddChild(Style.Quiet(_plate));
        AddChild(_help);
    }

    /// <summary>The two plates that a message must not touch.</summary>
    public IEnumerable<Control> Plates => [_plate, _help];

    public HandPrompt()
        : this(null!, null!)
    {
    }

    public override void _Process(double delta)
    {
        var isLeading = _play.Mode == Mode.Leading;
        _sinceStart = isLeading ? _sinceStart + (float)delta : 0;
        _plate.IsOpen = isLeading && _sinceStart > 0.5f;
        QueueRedraw();
        if (!_plate.IsOpen)
        {
            _help.Text = "";
            return;
        }
        var texts = _play.Texts;
        var hand = _direct.Hand;
        var fight = _direct.IsInFight && _direct.Progress is null ? _direct.FightHand : null;
        _fight.Visible = fight is not null;
        if (fight is not null)
        {
            ShowFight(texts, fight);
            return;
        }
        var pick = _direct.Pick;
        var isBusy = _direct.Progress is not null;
        (_done.Visible, _done.Share) = (isBusy, _direct.Progress ?? 0);
        _key.Text = texts.KeyOf(KeyActions.Work);
        _keyBox.Visible = !isBusy && pick >= 0;
        Say(_main, isBusy ? Busy(texts) : pick >= 0 ? hand.Choices[pick].Text : hand.Why.Length > 0 ? hand.Why : texts["hand.nothing"]);
        Say(_why, isBusy || pick < 0 ? "" : hand.Why);
        Say(_tip, isBusy ? "" : hand.Tip);
        var others = isBusy ? [] : hand.Choices.Where((_, i) => i != pick).Select(choice => choice.Text).Take(3).ToArray();
        Say(_more, others.Length > 0 ? texts["hand.more", string.Join(" · ", others)] : "");
        ShowNeeds();
        _help.Text = texts["control.help"];
        Place();
    }

    // In a fight, only the blow, the health and the breath matter.
    private void ShowFight(Texts texts, FightHand fight)
    {
        (_done.Visible, _key.Text, _keyBox.Visible) = (false, texts["hand.mouse"], true);
        Say(_main, texts[fight.HasSling ? "hand.throw" : "hand.fight"]);
        foreach (var label in (Label[])[_why, _tip, _more])
        {
            Say(label, "");
        }
        var health = FightWords.Health(_play.World, _direct.Person) / 1000f;
        _health.Set(MeterState.Of(health, health < 0.5f ? Level.Bad : health < 0.8f ? Level.Low : Level.Good));
        _breath.Set(MeterState.Of(fight.Breath, fight.Breath < 0.25f ? Level.Bad : fight.Breath < 0.5f ? Level.Low : Level.Good));
        ShowNeeds();
        _help.Text = texts[fight.HasSling ? "control.sling" : "control.fight"];
        Place();
    }

    private void Place()
    {
        _plate.ResetSize();

        // The hands and the work fill the middle, so the words have the corners, as in the city.
        _plate.Position = new(Size.X - _plate.Size.X - Edge, Size.Y - _plate.Size.Y - Edge);

        // A long line of work and large letters leave less room, and then the keys take two rows.
        _help.FitIn(_plate.Position.X - (2 * Edge));
        _help.GoTo(new(Edge, Size.Y - _help.Size.Y - Edge));
    }

    public override void _Draw()
    {
        if (_plate.IsOpen && _direct.IsFirstPerson)
        {
            DrawCircle(Size / 2, 3.4f, new Color(Style.Ink, 0.5f), true, -1, true);
            DrawCircle(Size / 2, 2.1f, new Color(Style.Marble, 0.95f), true, -1, true);
        }
    }

    // To sleep is no work, so it has its own words.
    private string Busy(Texts texts)
    {
        if (_direct.PetName is { } pet)
        {
            return texts["hand.busy.pet", pet];
        }
        var key = _play.World.TryGet<Doing>(new(_direct.Person), out var doing) ? $"hand.busy.{doing.Act.Deed}" : "";
        return texts[texts.Has(key) ? key : "hand.busy"];
    }

    // The body only asks. The player decides, so nothing blinks and nothing sounds.
    private void ShowNeeds()
    {
        var needs = NeedWords.Urgent(_play.World, _direct.Person);
        foreach (var (name, meter) in _meters)
        {
            var need = needs.FirstOrDefault(need => need.Name == name);
            meter.Visible = need is not null;
            if (need is not null)
            {
                meter.Set(MeterState.Of(need.Share, need.Share <= 0 ? Level.Bad : Level.Low));
                meter.AccessibilityName = _play.Texts[$"hand.need.{name}"];
            }
        }
        _needs.Visible = needs.Count > 0;
    }

    private static void Say(Label label, string text)
    {
        label.Text = text;
        label.Visible = text.Length > 0;
    }
}

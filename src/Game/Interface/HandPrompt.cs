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
/// The panels of a body that the player leads: the body at the lower left, and the deeds of the thing in front or the
/// work of now in the lower middle.
/// </summary>
internal sealed partial class HandPrompt : Control
{
    private const float Edge = 14;
    private const float RightOfMiddle = 210;
    private const double SecondsBetweenBodies = 0.2;

    private readonly PlayState _play;
    private readonly DirectControl _direct;
    private readonly MarblePlate _plate = new(13) { Visible = false };
    private readonly Label _key = Style.Text("", Style.Name, Style.Marble, true);
    private readonly PanelContainer _keyBox = new();
    private readonly Label _main = Style.Text("", Style.Name, Style.Ink, true);
    private readonly DeedRows _deeds = new();
    private readonly BodyPlate _body = new();
    private readonly WordStrip _help = new(14);
    private readonly SeasonBar _done = new() { Visible = false };
    private readonly Meter _health = Meter.Of(Sign.Trust);
    private readonly Meter _breath = Meter.Of(Sign.Breath);
    private readonly HBoxContainer _fight;
    private double _sinceBody;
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
        var row = Style.Row(9, Style.Quiet(_keyBox), _main);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        _fight = Style.Row(18, _health, _breath);
        (_health.AccessibilityName, _breath.AccessibilityName) = (play?.Texts["hand.health"] ?? "", play?.Texts["hand.breath"] ?? "");
        _fight.Alignment = BoxContainer.AlignmentMode.Center;
        _plate.AddChild(Style.Column(2, row, _done, _deeds, Style.Quiet(_fight)));
        AddChild(Style.Quiet(_plate));
        AddChild(Style.Quiet(_body));
        AddChild(_help);
    }

    /// <summary>The plates that a message must not touch.</summary>
    public IEnumerable<Control> Plates => [_plate, _body, _help];

    public HandPrompt()
        : this(null!, null!)
    {
    }

    public override void _Process(double delta)
    {
        var isLeading = _play.Mode == Mode.Leading;
        _sinceStart = isLeading ? _sinceStart + (float)delta : 0;
        _plate.IsOpen = _body.IsOpen = isLeading && _sinceStart > 0.5f;
        QueueRedraw();
        if (!_plate.IsOpen)
        {
            (_help.Text, _sinceBody) = ("", 1);
            return;
        }
        var texts = _play.Texts;
        _sinceBody += delta;
        if (_sinceBody >= SecondsBetweenBodies)
        {
            _sinceBody = 0;
            _body.Show(texts, BodySheet.Of(_play.World, texts, _direct.Person));
        }
        var fight = _direct.IsInFight && _direct.Progress is null ? _direct.FightHand : null;
        _fight.Visible = fight is not null;
        if (fight is not null)
        {
            ShowFight(texts, fight);
            return;
        }
        // While the body works, only the words and the bar of the work stay.
        var isBusy = _direct.Progress is not null;
        (_done.Visible, _done.Share) = (isBusy, _direct.Progress ?? 0);
        _keyBox.Visible = false;
        Say(_main, isBusy ? Busy(texts) : "");
        _deeds.Visible = !isBusy;
        if (!isBusy)
        {
            _deeds.Show(texts, _direct.Hand, _direct.Pick, texts.KeyOf(KeyActions.Work));
        }
        _help.Text = texts["control.help"];
        Place();
    }

    // In a fight, only the blow, the health and the breath matter.
    private void ShowFight(Texts texts, FightHand fight)
    {
        (_done.Visible, _deeds.Visible, _key.Text, _keyBox.Visible) = (false, false, texts["hand.mouse"], true);
        Say(_main, texts[fight.HasSling ? "hand.throw" : "hand.fight"]);
        var health = FightWords.Health(_play.World, _direct.Person) / 1000f;
        _health.Set(MeterState.Of(health, health < 0.5f ? Level.Bad : health < 0.8f ? Level.Low : Level.Good));
        _breath.Set(MeterState.Of(fight.Breath, fight.Breath < 0.25f ? Level.Bad : fight.Breath < 0.5f ? Level.Low : Level.Good));
        _help.Text = texts[fight.HasSling ? "control.sling" : "control.fight"];
        Place();
    }

    private void Place()
    {
        _plate.ResetSize();

        // The hands and the work fill the middle, so the deeds stand a little to the right of it, and the body at the left.
        _plate.Position = new(Mathf.Min((Size.X / 2) + RightOfMiddle, Size.X - _plate.Size.X - Edge), Size.Y - _plate.Size.Y - Edge);

        // A long line and large letters leave less room, and then the keys take two rows.
        _help.FitIn(_plate.Position.X - (2 * Edge));
        _help.GoTo(new(Edge, Size.Y - _help.Size.Y - Edge));
        _body.Position = new(Edge, _help.Position.Y - _body.Size.Y - 8);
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

    private static void Say(Label label, string text)
    {
        label.Text = text;
        label.Visible = text.Length > 0;
    }
}

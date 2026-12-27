using Godot;
using Terra.Game.Curtains;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Game.Saves;
using Terra.Net.Messages;
using Terra.Net.Sharing;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Saves;

namespace Terra.Game.Net;

/// <summary>What a player sees of the others: who comes and goes, and for whom the city waits.</summary>
internal sealed partial class TogetherView(PlayState play, Party party, SaveKeeper keeper) : CanvasLayer
{
    // Below the plate of a new achievement, because both can come at the same time.
    private const float UnderBar = 196;
    private const float LeastTop = 256;

    private readonly MarblePlate _plate = Style.Quiet(new MarblePlate(12));
    private readonly Label _words = Style.Text("", Style.Part, Style.TerracottaDark, true);
    private bool _isLeaving;

    public TogetherView()
        : this(null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        Visible = Shell.Arguments.HasPanels;
        _plate.AddChild(_words);
        _plate.Visible = false;
        AddChild(_plate);
        if (party.IsHost)
        {
            play.Say(play.Texts[Together.Address.Length > 0 ? "together.open" : "together.no-network"]);
        }
    }

    public override void _Process(double delta)
    {
        if (Passage.IsBusy || _isLeaving)
        {
            return;
        }
        if (play.Clock.Failure is not null)
        {
            // This world stopped for ever. The others must not wait for it.
            _isLeaving = true;
            Together.KeepOnly(null);
            return;
        }
        while (party.TakeNews() is { } news)
        {
            play.Say(play.Texts[$"together.{news.Kind}", news.Name]);
        }
        if (party.Ended is not null)
        {
            _isLeaving = true;
            Together.End(party);
            _ = Passage.Go(GetTree(), () => null);
            return;
        }
        if (party is Guest guest && guest.TakeCity() is { } city)
        {
            _isLeaving = true;
            if (guest.TakeDifference() is { } difference)
            {
                Together.Write(difference);
            }
            var seen = keeper.Header();
            _ = Passage.Go(GetTree(), () =>
            {
                try
                {
                    return Together.Open(guest, city, seen);
                }
                catch (SaveException error)
                {
                    GD.PushWarning($"The city of the host did not open: {error}");
                    Together.End(party, Reason.Damaged);
                    return null;
                }
            });
            return;
        }
        Show(party is Guest { IsRepairing: true } ? play.Texts["together.repair", party.Players[0].Name]
            : party.WaitingFor is { Count: > 0 } late ? play.Texts["together.waiting", string.Join(", ", late)]
            : "");
    }

    private void Show(string words)
    {
        _plate.IsOpen = words.Length > 0;
        if (words.Length == 0 || _words.Text == words)
        {
            return;
        }
        _words.Text = words;
        _plate.ResetSize();
        _plate.Position = new((_plate.GetViewportRect().Size.X - _plate.Size.X) / 2, Mathf.Max(LeastTop, TopBar.End + UnderBar));
    }
}

/// <summary>The names of the players in the top bar. The one for whom the city waits has another sign and color.</summary>
internal sealed partial class PlayerSigns : HBoxContainer
{
    private const float LongestName = 120;
    private const float ShortestName = 26;
    private readonly Party _party;
    private readonly Texts _texts;
    private IReadOnlyList<Player> _shown = [];
    private string[] _late = [];
    private readonly List<(Label Label, float Width)> _names = [];
    private float _longest = LongestName;

    public PlayerSigns()
        : this(null!, null!)
    {
    }

    public PlayerSigns(Party party, Texts texts)
    {
        (_party, _texts) = (party, texts);
        AddThemeConstantOverride("separation", 9);
        TipLayer.For(this, About);
    }

    public override void _Process(double delta)
    {
        string[] late = [.. _party.WaitingFor];
        if (_shown == _party.Players && late.SequenceEqual(_late))
        {
            return;
        }
        (_shown, _late) = (_party.Players, late);
        Style.Clear(this);
        _names.Clear();
        foreach (var player in _shown)
        {
            var color = late.Contains(player.Name) ? Style.Care : player.Id == _party.Me ? Style.TerracottaDark : Style.Ink;
            var name = Style.Text(player.Name, Style.Body, color);
            var width = name.GetThemeFont("font").GetStringSize(player.Name, fontSize: Style.Body).X;
            (name.ClipText, name.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
            _names.Add((name, Mathf.Min(LongestName, Mathf.Ceil(width) + 2)));
            name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            AddChild(Style.Row(2, new Glyph(late.Contains(player.Name) ? Sign.Warning : Sign.Person, 18, color), name));
        }
        Cut(_longest);
    }

    /// <summary>Gives each name its full length.</summary>
    public void Lengthen() => Cut(LongestName);

    /// <summary>The bar is too long by so much. The long names lose their end.</summary>
    public void Shorten(float excess) =>
        Cut(NameRoom.Longest(_names.Select(name => name.Width), _names.Sum(name => name.Width) - excess, ShortestName));

    private void Cut(float longest)
    {
        _longest = longest;
        foreach (var (label, width) in _names)
        {
            label.CustomMinimumSize = new(Mathf.Min(longest, width), 0);
        }
    }

    private Tip About()
    {
        var invite = _party.IsHost && Together.Address is { Length: > 0 } address ? $"\n{_texts["together.invite", address]}" : "";
        return new(_texts["together.players"], $"{string.Join(", ", _party.Players.Select(player => player.Name))}\n{_texts["together.players.help"]}{invite}");
    }
}

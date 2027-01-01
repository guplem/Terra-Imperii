using Godot;
using Terra.Game.Play;
using Terra.Play.Diplomacy;
using Terra.Play.Keys;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Combat;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Wilds;

namespace Terra.Game.Interface;

/// <summary>The last row of the panel: what the player can do with the selection.</summary>
internal sealed partial class SelectionPanel
{
    // A person has up to eight commands, and a building has at most six.
    private const float PersonWide = 56;
    private const float ThingWide = 66;

    private const float StepPicture = 30;
    private const float StepFlag = 22;

    private readonly Dictionary<Command, CommandButton> _commands = [];
    private CommandRow? _row;
    private string _line = "";
    private MarginContainer? _stepPlace;
    private NextStep? _step;

    // The picture of a step to some plants.
    private Good _stepGood;

    // The same width for each selection, so nothing moves when another one comes.
    private VBoxContainer WithCommands(Control what)
    {
        _row = new CommandRow { CustomMinimumSize = new(CommandRow.Room, 0) };
        _line = "";
        ShowCommands();
        (_step, _stepPlace) = (null, new MarginContainer { Visible = false });
        ShowStep();
        return Style.Column(5, what, _stepPlace, new PartLine(), _row);
    }

    // The way out of a notice. It is here and not on the row, so a click on the list always does the same.
    private void ShowStep()
    {
        if (_stepPlace is null || !IsInstanceValid(_stepPlace))
        {
            return;
        }
        var step = _play.Selection.Items is [var only] ? _play.StepOf(only) : null;
        var good = step is { Build: null } && World.TryGet<Wild>(new(step.Thing), out var plants) ? plants.Kind.Good : Good.None;
        var isOther = (step?.Kind, step?.Text, step?.City, step?.Piece, step?.Build, good) != (_step?.Kind, _step?.Text, _step?.City, _step?.Piece, _step?.Build, _stepGood);
        (_step, _stepGood) = (step, good);
        if (!isOther)
        {
            return;
        }
        Style.Clear(_stepPlace);
        _stepPlace.Visible = step is not null;
        if (step is null)
        {
            return;
        }
        Control picture = step.Build is { } type ? TopBar.Picture(_studio.Of(new Design(type, Culture.Of(World))), StepPicture)
            : step.Kind == StepKind.Neighbor ? new FlagSign(NeighborNews.FlagOf(World, step.City), StepFlag)
            : good != Good.None ? TopBar.Picture(_studio.Of(good), StepPicture)
            : new Glyph(step.Kind switch { StepKind.Coins => Sign.Coin, StepKind.Square or StepKind.Ask => Sign.Trade, _ => Sign.Knowledge }, StepFlag, Style.TerracottaDark) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var words = Style.Text(step.Text, Style.Body);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _stepPlace.AddChild(TipLayer.For(
            new WordButton(Style.Quiet(Style.Row(Style.Near, picture, words)), () =>
            {
                if (_step is { } now)
                {
                    _play.Take(now);
                }
            })
            { Name = "NextStep", SizeFlagsHorizontal = SizeFlags.ShrinkBegin },
            () => new(step.Text, _step?.Tip ?? "")));
    }

    private void ShowCommands()
    {
        if (_row is null || !IsInstanceValid(_row))
        {
            return;
        }
        var selected = _play.Selection.Active(World);
        var line = CommandLine.Of(World, _play.Offered, selected);
        var walks = _play.Following.Words(World, Texts, selected).Title == Texts["command.Follow"];
        var isFixed = _play.IsFixed(selected);
        var shape = $"{string.Join(',', line.Commands)}|{line.Last}|{walks}|{isFixed}";
        if (shape != _line)
        {
            _line = shape;
            _commands.Clear();
            var wide = selected.Any(id => Kind.Of(World, id).IsPerson) ? PersonWide : ThingWide;
            CommandButton Make(Command command)
            {
                // The same key leads to a place, or stays with somebody who walks.
                var name = command == Command.Center && walks ? "Follow" : command is Command.Fix or Command.FixWorkers ? isFixed ? "Release" : "Pin"
                    : command == Command.KeepHome ? $"{Command.KeepBuilding}" : $"{command}";
                return _commands[command] = new(Enum.Parse<Sign>(name), Texts[name == "Pin" ? "verb.Fix" : $"verb.{name}"], "", () => _play.Do(command), wide, CommandLine.IsLoss(command))
                {
                    Name = $"Command{command}",
                    Tip = () => TipOf(command),
                };
            }
            _row.Set([.. line.Commands.Select(Make)], line.Last is { } last ? Make(last) : null);
        }
        foreach (var (command, button) in _commands)
        {
            button.KeyName = KeyOf(command);
            button.IsOff = !line.CanUse(command);
            button.IsActive = command switch
            {
                Command.GiveWork => _play.Mode == Mode.GivingWork,
                Command.Attack => _play.Mode == Mode.Attacking,
                Command.Replace => _play.Mode == Mode.Replacing,
                Command.Center => _play.IsFollowOn,
                _ => CommandOrders.IsOn(World, command, selected),
            };
        }
    }

    // The menu of buildings has the letters while it is open.
    private string KeyOf(Command command) => _play.HasMenu ? "" : Texts.KeyOf(KeyActions.Of(command));

    private Tip TipOf(Command command)
    {
        if (command == Command.ShowWorkers && !_play.Offered.Contains(command))
        {
            return new(Texts["command.ShowWorkers"], Texts["command.ShowWorkers.none"], Key: KeyOf(command));
        }
        if (command is Command.Fix or Command.FixWorkers && _play.IsFixed(_play.Selection.Active(World)))
        {
            var release = command == Command.Fix ? "command.Release" : "command.ReleaseWorkers";
            return new(Texts[release], Texts[_play.Selection.Active(World).Any(id => World.Has<Duty>(new(id))) ? "command.Release.soldier" : $"{release}.help"], Key: KeyOf(command));
        }
        var (title, body) = command == Command.Center
            ? _play.Following.Words(World, Texts, _play.Selection.Active(World))
            : (Texts[$"command.{command}"], Texts[$"command.{command}.help"]);
        return new(title, body, Key: KeyOf(command));
    }

    // Nothing is selected, but the camera still goes with somebody.
    private Label Followed() => Live(Style.Paragraph("", CommandRow.Room, Style.Part, Style.TerracottaDark, true), () => _play.Following.Name(World, Texts));

    // The key of a command was pressed, so its button moves too.
    private void Flash(KeyAction action)
    {
        foreach (var (command, button) in _commands)
        {
            if (KeyActions.Of(command) == action && IsInstanceValid(button))
            {
                button.Flash();
            }
        }
    }
}

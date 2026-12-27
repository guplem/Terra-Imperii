using Terra.Play.Pets;
using Terra.Play.Words;
using Terra.Sim.Core;

namespace Terra.Play.Selections;

/// <summary>Whom the camera follows. It is not the selection: the player can look at a building on the way.</summary>
public sealed class Following
{
    private readonly List<int> _things = [];

    public IReadOnlyList<int> Things => _things;

    public bool IsOn => _things.Count > 0;

    /// <summary>It is false when nothing of these can walk. Then nobody is followed.</summary>
    public bool Begin(World world, IReadOnlyList<int> things)
    {
        Stop();
        if (CanWalk(world, things))
        {
            _things.AddRange(things);
        }
        return IsOn;
    }

    public void Stop() => _things.Clear();

    /// <summary>The camera follows exactly these.</summary>
    public bool Is(IReadOnlyList<int> things) => IsOn && _things.Count == things.Count && things.All(_things.Contains);

    /// <summary>It is true when somebody died or went away. With no person left, it ends.</summary>
    public bool DropGone(World world)
    {
        if (_things.RemoveAll(id => Kind.Of(world, id).Thing == Thing.None) == 0)
        {
            return false;
        }
        if (!CanWalk(world, _things))
        {
            Stop();
        }
        return true;
    }

    /// <summary>The buttons for this selection. The way out stays there with nothing selected.</summary>
    public IReadOnlyList<Command> Commands(World world, IReadOnlyList<int> selected) =>
        selected.Count == 0 && IsOn ? [Command.Center] : Selections.Commands.Shared(world, selected);

    /// <summary>What the button of <see cref="Command.Center"/> says.</summary>
    public (string Title, string Body) Words(World world, Texts texts, IReadOnlyList<int> selected)
    {
        if (IsOn && (selected.Count == 0 || Is(selected)))
        {
            return (texts["command.Follow"], texts["command.Follow.on", Name(world, texts)]);
        }
        var command = CanWalk(world, selected) ? "command.Follow" : "command.Center";
        var now = IsOn ? $"\n{texts["command.Follow.now", Name(world, texts)]}" : "";
        return (texts[command], texts[$"{command}.help"] + now);
    }

    /// <summary>The people only. A house beside them in the selection does not walk.</summary>
    public string Name(World world, Texts texts) => _things is [< 0 and var pet] ? PetList.Find(world, pet)?.Name ?? ""
        : _things.Where(id => Kind.Of(world, id).IsPerson).ToArray() is [var only]
            ? PersonWords.Name(world, texts, only)
            : texts["many.Adult", _things.Count(id => Kind.Of(world, id).IsPerson)];

    private static bool CanWalk(World world, IReadOnlyList<int> things) => things.Any(id => Walks(Kind.Of(world, id)));

    private static bool Walks(Kind kind) => kind.IsPerson || kind.Thing == Thing.Pet;
}

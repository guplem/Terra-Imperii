using Godot;
using Terra.Game.Pets;
using Terra.Play.Selections;
using Terra.Sim.Citizens;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>The camera goes with the people whom the player chose, until the player moves it.</summary>
internal sealed partial class PlayState
{
    public Following Following { get; } = new();

    /// <summary>The dogs and the cats of the picture. The rules do not know them.</summary>
    public required PetsView Pets { get; init; }

    /// <summary>The buttons of this moment. Each has its key.</summary>
    public IReadOnlyList<Command> Offered => Following.Commands(world, Selection.Active(world));

    /// <summary>The button says that the camera follows, so the next press ends it.</summary>
    public bool IsFollowOn => Following.IsOn && Selection.Active(world) is var selected && (selected.Count == 0 || Following.Is(selected));

    public void GoTo(IReadOnlyList<int> things)
    {
        if (things is [< 0 and var pet] && Pets.Find(pet) is { } living)
        {
            camera.GoTo(new(living.Place.X, living.Place.Z));
            return;
        }
        var places = things.Where(id => world.Has<Position>(new(id))).Select(id => world.Get<Position>(new(id))).ToArray();
        if (places.Length > 0)
        {
            camera.GoTo(new((float)places.Average(at => at.X) / 1000, (float)places.Average(at => at.Z) / 1000));
        }
    }

    // The same press starts and ends it. A thing that cannot walk only gets a look.
    private void Center(IReadOnlyList<int> selected)
    {
        if (IsFollowOn)
        {
            StopFollowing();
            return;
        }
        GoTo(selected);
        if (Following.Begin(world, selected))
        {
            camera.StartFollowing();
            Say(texts["command.Follow.now", Following.Name(world, texts)]);
        }
    }

    private void StopFollowing()
    {
        Following.Stop();
        camera.StopFollowing();
    }

    /// <summary>
    /// Moves the camera with the people. Call it after the people have their place in this picture, because the rules move them
    /// only ten times in a second.
    /// </summary>
    public void Follow(PeopleView people, PetsView pets, float seconds)
    {
        if (!Following.IsOn)
        {
            return;
        }
        var isOther = Following.DropGone(world);
        if (!camera.IsFollowing || !Following.IsOn)
        {
            StopFollowing();
            return;
        }
        var (sum, count) = (Vector3.Zero, 0);
        foreach (var figure in people.Figures)
        {
            if (Following.Things.Contains(figure.Id))
            {
                (sum, count) = (sum + figure.Place, count + 1);
            }
        }
        foreach (var id in Following.Things)
        {
            if (pets.Find(id) is { } pet)
            {
                (sum, count) = (sum + pet.Place, count + 1);
                continue;
            }
            if (!world.Has<Citizen>(new(id)) && world.TryGet<Position>(new(id), out var at))
            {
                (sum, count) = (sum + new Vector3(at.X / 1000f, 0, at.Z / 1000f), count + 1);
            }
        }
        if (count > 0)
        {
            camera.Follow(sum / count, isOther, seconds);
        }
    }
}

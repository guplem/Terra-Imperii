using System.Runtime.InteropServices;
using Terra.Play.Gaze;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>
/// People look at each other. Only near people do it, because from farther away nobody sees a face. It is a picture and
/// not a rule: the city never knows about it.
/// </summary>
public sealed partial class Crowd
{
    private const float LooksFrom = 60; // pixels of the person
    private const float SameFloor = 1.6f; // metres
    private readonly List<Person> _around = [];
    private readonly List<Somebody> _near = [];
    private ClipLooks? _looks;

    /// <summary>The number of the person that the player leads, or 0. People beside this body look at it.</summary>
    public int Led { get; set; }

    // The time of the screen: at a high speed of the game, a head would whip around.
    private void TurnHeads(float seconds)
    {
        _looks ??= new(_models.Rig);
        seconds = Speed > 0 ? seconds : 0;
        _around.Clear();
        // A turned head must not betray a stranger that the player does not see.
        _around.AddRange(_people.Where(person => person.Level.Now >= 0 && person.View.Shown > 0.5f));
        foreach (var person in _people)
        {
            // The player chooses where the own body looks.
            var id = person.View.Id;
            if (person.Pixels < LooksFrom || !person.IsHeadFree || id == AtEyes || id == Led)
            {
                person.Attention.Stop();
                person.Look(null, _looks, seconds);
                continue;
            }
            FindNear(person);
            person.Attention.Follow(CollectionsMarshal.AsSpan(_near), seconds, person.View.IsAtWork);
            person.Look(_byId.TryGetValue(person.Attention.Target, out var other) ? other.Eyes : null, _looks, seconds);
        }
    }

    private void FindNear(Person person)
    {
        _near.Clear();
        foreach (var other in _around)
        {
            var way = other.Place - person.Place;
            var metres = new System.Numerics.Vector2(way.X, way.Z).Length();
            if (other == person || metres > Attention.Reach * 1.3f || metres < 0.01f || MathF.Abs(way.Y) > SameFloor || other.View.Move is Move.Sleep or Move.Die)
            {
                continue;
            }
            var side = MathF.IEEERemainder(MathF.Atan2(way.X, way.Z) - person.Turn, MathF.Tau);
            _near.Add(new(other.View.Id, InterestOf(person, other), metres, side, other.Attention.Target == person.View.Id));
        }
    }

    private Interest InterestOf(Person person, Person other)
    {
        if (other.View.Id == Led)
        {
            return Interest.Player;
        }
        var (own, theirs) = (person.View.Move, other.View.Move);
        var isTalk = own is not (Move.Walk or Move.Pull or Move.Lead) && theirs is not (Move.Walk or Move.Pull or Move.Lead) && (own == Move.Talk || theirs == Move.Talk);
        return isTalk ? Interest.Talker : Interest.Passer;
    }
}

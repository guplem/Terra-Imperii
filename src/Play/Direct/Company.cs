using System.Numerics;
using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Pastimes;

namespace Terra.Play.Direct;

/// <summary>What a led body does for pleasure: it visits the places of the city and talks with the people there.</summary>
public sealed class Company(World world, Texts texts, Entity me)
{
    /// <summary>One press of the key is so long. Walking ends it sooner.</summary>
    public const int Ticks = 120;

    // Metres. Nobody talks with a back or across the road.
    private const float Arm = 2.2f;

    /// <summary>The visit of this building, or null when there is nothing to see in it.</summary>
    public static Act? In(World world, Entity me, Entity building) =>
        Visits.Open(world, me, building) is { Places: > 0 } pastime ? Act.Visit(pastime.Deed, building, Ticks) : null;

    /// <summary>A talk with the nearest person in front.</summary>
    public Choice? Near(Position at, Vector2 front)
    {
        (float Apart, Entity Person, Position Place)? best = null;
        foreach (var (person, _) in world.Ours<Citizen>())
        {
            var place = world.Get<Position>(person);
            var way = new Vector2(place.X - at.X, place.Z - at.Z) / 1000;
            var apart = way.Length();
            if (person != me && apart > 0.01f && apart < (best?.Apart ?? Arm) && Vector2.Dot(way / apart, front) > 0.5f
                && !(world.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep))
            {
                best = (apart, person, place);
            }
        }
        return best is { } friend
            ? new(Act.Meet(Deed.Talk, new((at.X + friend.Place.X) / 2, (at.Z + friend.Place.Z) / 2), Ticks),
                texts["hand.Talk", PersonWords.Name(world, texts, friend.Person.Id)])
            : null;
    }
}

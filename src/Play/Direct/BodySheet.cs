using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;

namespace Terra.Play.Direct;

/// <summary>Who the player is now: the name, the work, the needs of the body and what the hands hold.</summary>
public sealed record BodySheet(string Name, string Work, IReadOnlyList<NeedBar> Needs, string Hands)
{
    public static BodySheet Of(World world, Texts texts, int person)
    {
        var entity = new Entity(person);
        var hands = world.Get<Hands>(entity);
        var words = PersonWords.Hands(world, texts, person);
        if (words == texts["hands.empty"])
        {
            words = texts["hand.empty"];
        }
        else if (hands.Weight > 0)
        {
            words = texts["hand.weight", words, hands.Weight, Body.MostWeight(world.Get<Citizen>(entity), world.Now)];
        }
        return new(PersonWords.Name(world, texts, person), PersonWords.Job(world, texts, person), NeedWords.Bars(world, person),
            words);
    }
}

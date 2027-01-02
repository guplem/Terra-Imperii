using Terra.Play.Build;
using Terra.Play.Fights;
using Terra.Play.Money;
using Terra.Play.Stories;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Swimming;

namespace Terra.Play.Panels;

/// <summary>What is wrong with a person, in few words.</summary>
/// <param name="Words">At most five words.</param>
/// <param name="More">The whole sentence.</param>
/// <param name="IsDanger">It is worse than a bad reason of the mood: a wound, an illness, or the wish to leave.</param>
public sealed record PersonTrouble(string Words, string More, bool IsDanger = false);

/// <summary>The panel shows only what is wrong. All that is good waits behind the arrow.</summary>
public static class PersonTroubles
{
    private const int Most = 2;

    /// <summary>At most two, the worst first.</summary>
    public static IReadOnlyList<PersonTrouble> Of(World world, Texts texts, int person, WoodAnswers? wood = null)
    {
        var entity = new Entity(person);
        if (!world.Has<Citizen>(entity))
        {
            return [];
        }
        List<PersonTrouble> troubles = [];
        var health = NeedWords.Health(world, texts, person);
        if (MoodWords.ThinksOfLeaving(world, person))
        {
            // With nearly no pay, somebody can be happy with all else and still go. The reasons of the mood would not say it.
            var help = FeltPay.IsUnpaid(world, entity) ? $"{texts["mood.leaving.pay"]} {PayMood.Felt(world, texts, entity)}" : texts["mood.leaving.help"];
            troubles.Add(new(texts["mood.leaving.brief"], $"{texts["mood.leaving"]}. {help}", true));
        }
        if (FightWords.Wound(world, texts, person) is { } wound)
        {
            troubles.Add(new(wound.Split('.')[0], wound, true));
        }
        else if (health.Length > 0)
        {
            troubles.Add(new(texts["brief.ill", world.Get<Needs>(entity).Health / 10], health, true));
        }
        if (world.TryGet<Wet>(entity, out var wet) && wet.IsWhole && Clock.IsWinter(world.Now))
        {
            troubles.Add(new(texts["need.wet"], NeedWords.Wetness(world, texts, person)));
        }
        var hasHome = FamilyWords.HomeOf(world, person) != 0;
        if (!hasHome)
        {
            troubles.Add(new(texts["home.none"], texts["home.none"]));
        }
        var low = wood is null ? null : LowPay.Of(world, entity, wood);
        if (low is { } cause)
        {
            troubles.Add(new(LowPay.Brief(texts), LowPay.Say(texts, PersonWords.Name(world, texts, person), cause)));
        }
        troubles.AddRange(MoodWords.Reasons(world, person)
            .Where(reason => reason.Value < 0 && reason.Cause != MoodCause.Homeless && (reason.Cause != MoodCause.Ill || health.Length == 0)
                // "Earns little" says the same already.
                && !(IsPay(reason) && low is (LowPayCause.Number or LowPayCause.Chest)))
            .Select(reason => new PersonTrouble(texts[reason.Key], IsPay(reason) && PayMood.Felt(world, texts, entity) is { Length: > 0 } felt ? felt : texts[reason.Key])));
        return [.. troubles.Take(Most)];

        static bool IsPay(MoodReason reason) => reason.Cause is MoodCause.LowPay or MoodCause.LessPay;
    }
}

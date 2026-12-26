using Terra.Play.Diplomacy;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Xunit;

namespace Terra.Play.Tests;

public sealed class RelationBriefTests
{
    private static RelationMeter Part(string name, int value, int least = 0, int change = 0, Level level = Level.Low, params Reason[] reasons) => new(name, value, least, "", level, change, [value], reasons);

    [Fact]
    public void The_page_shows_the_two_worst_reasons_and_no_good_one()
    {
        RelationMeter[] meters =
        [
            Part("Trust", -8, -100, reasons: [new("", 12), new("", -9, Brief: "A broken promise"), new("", -2, Brief: "Peace refused")]),
            Part("Fear", 50, reasons: [new("", 50)]),
            Part("Grievances", 20, reasons: [new("", 20, Brief: "Hut on their land"), new("", 5, Brief: "Hut on their land")]),
        ];
        Assert.Equal(["Hut on their land", "A broken promise"], RelationBrief.Bad(meters).Select(reason => reason.Brief));
        Assert.Empty(RelationBrief.Bad([Part("Trust", 8, -100)]));
    }

    [Fact]
    public void Trust_has_its_zero_in_the_middle_of_the_bar()
    {
        var bar = RelationBrief.Bar(Part("Trust", -20, -100));
        Assert.Equal((0.4f, 0.5f, "−20"), (bar.Share, bar.PartOf(bar.Zero), bar.Text));
        Assert.Equal((0.2f, 0), (RelationBrief.Bar(Part("Trade", 20)).Share, RelationBrief.Bar(Part("Trade", 20)).Zero));
        Assert.True(RelationBrief.Bar(Part("Grievances", 12)).IsShort);
        Assert.False(RelationBrief.Bar(Part("Fear", 80)).IsShort);
    }

    [Theory]
    [InlineData("Trust", 3, true)]
    [InlineData("Grievances", 3, false)]
    [InlineData("Grievances", -3, true)]
    [InlineData("Fear", 3, null)]
    [InlineData("Trust", 0, null)]
    public void More_anger_is_bad_and_more_fear_is_only_a_fact(string name, int change, bool? isBetter) => Assert.Equal(isBetter, RelationBrief.IsBetter(Part(name, 1, change: change)));

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_bad_reason_and_each_answer_has_few_words(string language)
    {
        var texts = Texts.Load(language);
        RelationCause[] bad =
        [
            RelationCause.SentAway, RelationCause.RefusedHelp, RelationCause.EmptyApology, RelationCause.Insult, RelationCause.BrokenPromise, RelationCause.RefusedToTalk, RelationCause.IgnoredMessenger,
            RelationCause.BrokenAgreement, RelationCause.RefusedPeace, RelationCause.EndedAgreement, RelationCause.Attacked, RelationCause.Killed, RelationCause.BrokenDeal, RelationCause.HeardOfBrokenDeal,
        ];
        Assert.All(bad.Select(cause => $"brief.reason.{cause}").Concat(Enum.GetValues<Objection>().Select(why => $"brief.deal.{why}")), key => Assert.True(texts.Has(key), key));
        Assert.All(((string[])["Deals", "Talk", "GiveIn", "Send", "Back", "Teach"]).Select(verb => texts[$"verb.{verb}"]), verb => Assert.InRange(verb.Length, 1, 9));
    }
}

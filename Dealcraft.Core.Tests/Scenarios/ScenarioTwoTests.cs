using System;
using System.Collections.Generic;
using Xunit;

namespace Dealcraft.Core.Tests.Scenarios;

/// <summary>
/// Scenario 2, driven: the floor holds, and the jar goes as a jar.
/// </summary>
/// <remarks>
/// The negotiation and the pocket are two passes hours apart, and the scenario
/// tells them that way: <see cref="CounterofferPlan.Search"/> prices the quantity
/// on the table and never raises it, and the jar only comes up at the handover.
/// </remarks>
[Drives(2, "A whole jar out of the door, with my price floor holding")]
public class ScenarioTwoTests
{
    private const int Scenario = 2;

    private const float ListedPrice = 52f;

    /// <summary>Chloe wants three, for $120 — forty dollars a unit.</summary>
    private const int Order = 3;

    private const float Offered = 120f;

    /// <summary>The per-unit price the scenario wants out of the negotiation.</summary>
    private const float FiftyFive = 55f;

    private const float NinetyPerCent = 0.9f;

    private static readonly string ChloesContract =
        ContractKey.ForOffer("chloe_bowers", elapsedDays: 12, timeOfDay: 1130);

    /// <summary>
    /// Chloe: certain at what she offered, and $55 a unit is the most she takes
    /// at ninety percent.
    /// </summary>
    private static Func<int, float, float> Chloe() =>
        AnEveningOfPlay.ACustomerWhoFallsAway(
            certainUpTo: Offered,
            anchorTotal: FiftyFive * Order,
            anchorChance: NinetyPerCent,
            zeroAt: 175f);

    /// <summary>A jar of five, and nothing smaller.</summary>
    private static IReadOnlyList<CarriedLot> AJarOfFive() =>
        new[] { new CarriedLot(QualityTier.Standard, unitsPerPackage: 5, packages: 1) };

    /// <summary>The same pocket, had the jar been a brick.</summary>
    private static IReadOnlyList<CarriedLot> ABrick() =>
        new[] { new CarriedLot(QualityTier.Standard, unitsPerPackage: 20, packages: 1) };

    /// <summary>Step 1 and 2: forty dollars a unit is under the floor, so it is not answered.</summary>
    [Fact]
    public void Forty_dollars_a_unit_is_below_the_floor_and_is_not_answered_at()
    {
        TheScenarioFile.Says(Scenario, "she wants **3 OG Kush for $120**. That is $40 each —\n   below my floor.");
        TheScenarioFile.Says(Scenario, "Dealcraft will not answer at $40 a unit.");

        Negotiation found = NegotiationSearch.For(
            AnEveningOfPlay.TheCounterofferScreen, Order, ListedPrice, NinetyPerCent, Chloe());

        Assert.True(found.Planned.HasOffer);
        Assert.True(
            found.Planned.PricePerUnit >= ListedPrice,
            $"the counter is {found.Planned.PricePerUnit} a unit, under the listed {ListedPrice}");
    }

    /// <summary>
    /// Step 3: it counters for the three she asked for at $165, which clears the
    /// floor at $55 a unit and which Chloe takes at ninety percent, once.
    /// </summary>
    [Fact]
    public void It_counters_at_fifty_five_a_unit_and_sends_it_once()
    {
        TheScenarioFile.Says(Scenario, "It negotiates for the three she asked for, at **$165**, $55 each, which clears my floor and which Chloe takes with a 90% chance. It sends that once.");

        var claims = new ContractClaimRegistry();

        Negotiation found = NegotiationSearch.For(
            AnEveningOfPlay.TheCounterofferScreen, Order, ListedPrice, NinetyPerCent, Chloe());

        Assert.Equal(Order, found.Planned.Quantity);
        Assert.Equal(165f, found.Planned.TotalPrice);
        Assert.Equal(FiftyFive, found.Planned.PricePerUnit, 2);
        Assert.Equal(NinetyPerCent, found.Chance, 3);

        CounterofferDecision send = CounterofferGate.Send(
            claims.Claim(ChloesContract), found.Planned, found.Chance, Offered, NinetyPerCent);

        Assert.Equal(CounterofferOutcome.Send, send.Outcome);

        CounterofferDecision again = CounterofferGate.Send(
            claims.Claim(ChloesContract), found.Planned, found.Chance, Offered, NinetyPerCent);

        Assert.Equal(CounterofferOutcome.Skip, again.Outcome);
    }

    /// <summary>
    /// "There is no quantity goal at all": the search is handed the single
    /// quantity the customer asked for, so no jar can raise it.
    /// </summary>
    [Fact]
    public void The_quantity_is_never_raised_from_three_to_five()
    {
        TheScenarioFile.Says(Scenario, "There is no quantity goal at all. Dealcraft prices the quantity the customer asked for and never raises it.");

        QuantityRange searched = CounterofferPlan.Search(
            AnEveningOfPlay.TheCounterofferScreen, quantityOnScreen: Order);

        Assert.True(searched.IsSingle);
        Assert.Equal(Order, searched.Lowest);
        Assert.Equal(Order, searched.Highest);
    }

    /// <summary>
    /// Steps 4 and 5: the jar goes as a jar. Three units cannot leave a pocket
    /// holding nothing smaller than five, and that is not a refusal — losing the
    /// deal to save two units is much the larger loss.
    /// </summary>
    [Fact]
    public void The_jar_goes_as_a_jar()
    {
        TheScenarioFile.Says(Scenario, "I am carrying a **jar of five**, nothing smaller, so three units cannot leave my pockets on their own.");
        TheScenarioFile.Says(Scenario, "the jar goes as a jar, five units for a contract of three");

        GradeFill fill = PackagePlan.Choose(
            AJarOfFive(), QualityTier.Standard, Order, GradeReach.Exactly, mayCut: false);

        Assert.True(fill.Covers);
        Assert.Equal(5, fill.Units);
        Assert.Equal(1, fill.Packages);

        TheScenarioFile.Says(
            Scenario, $"The log says `{AnEveningOfPlay.TheLogOnAnOvershoot(fill.Units, Order)}`");
    }

    /// <summary>
    /// And the record carries the five that went, beside the contract they went
    /// for.
    /// </summary>
    [Fact]
    public void The_record_says_the_jar_went_whole()
    {
        var lines = new List<string>();
        var recorder = new DebugRecorder(line =>
        {
            lines.Add(line);
            return true;
        });

        GradeFill fill = PackagePlan.Choose(
            AJarOfFive(), QualityTier.Standard, Order, GradeReach.Exactly, mayCut: false);

        recorder.Record(DebugRow.Handover(
            HandoverAction.HandOver.ToString(), acted: true,
            $"handed over {fill.Units} units of ogkush as Standard in {fill.Packages} package(s), when I talk to them",
            "Chloe Bowers", ChloesContract, "ogkush",
            fill.Quality, fill.Packages, fill.Units, contractPayment: 165f));

        string row = Assert.Single(lines);

        Assert.Contains("\"reason\":\"handed over 5 units of ogkush", row, StringComparison.Ordinal);
        Assert.Contains("\"units\":5", row, StringComparison.Ordinal);
        Assert.Contains("\"contract_payment\":165", row, StringComparison.Ordinal);
    }

    /// <summary>
    /// "If the jar were a brick", with cutting off: it goes anyway. Overshoot is
    /// never a reason to refuse, and nothing here limits the waste.
    /// </summary>
    [Fact]
    public void With_cutting_off_a_brick_of_twenty_goes_for_an_order_of_three()
    {
        TheScenarioFile.Says(Scenario, "*Cut portions* off: the brick goes anyway, twenty for three.");

        GradeFill fill = PackagePlan.Choose(
            ABrick(), QualityTier.Standard, Order, GradeReach.Exactly, mayCut: false);

        Assert.True(fill.Covers);
        Assert.Equal(20, fill.Units);
        Assert.False(fill.Fill.Cuts);
    }

    /// <summary>
    /// The same brick with cutting on: one is opened and exactly three go.
    /// </summary>
    [Fact]
    public void With_cutting_on_the_brick_is_opened_and_exactly_three_go()
    {
        TheScenarioFile.Says(Scenario, "*Cut portions* on: one brick is opened and exactly three go.");

        GradeFill fill = PackagePlan.Choose(
            ABrick(), QualityTier.Standard, Order, GradeReach.Exactly, mayCut: true);

        Assert.True(fill.Covers);
        Assert.Equal(Order, fill.Units);
        Assert.True(fill.Fill.Cuts);
        Assert.Equal(1, fill.Packages);
        Assert.Equal(Order, fill.Fill.Portion);
    }

    /// <summary>
    /// With no room for the rest the plan delivers nothing before anything is
    /// claimed, so the deal stands — and on this answer only the player opening
    /// the dialogue again tries it again, never the sweep.
    /// </summary>
    [Fact]
    public void With_no_room_for_the_rest_the_deal_waits_until_I_talk_to_her_again()
    {
        TheScenarioFile.Says(Scenario, "With no room for that stack nothing is handed over, and the deal waits until I talk to her again.");

        Assert.Contains(
            "be cut out of a package and cannot be yet: {whyNot}",
            AdapterSource.Read("AutomaticHandover.cs"),
            StringComparison.Ordinal);

        HandoverSituation theSweep = new(
            CustomerName: "Chloe Bowers",
            ContractKey: ChloesContract,
            CanReachTheServer: true,
            AutomationEnabled: true,
            IsReadyForHandover: true,
            IsHandoverChoiceValid: true,
            HandoverChoiceInvalidReason: string.Empty,
            Place: HandoverPlace.WhenITalkToThem,
            TheyOpenedTheDialogue: false);

        Assert.Equal(HandoverAction.Wait, HandoverGate.Decide(theSweep).Action);
        Assert.Equal(
            HandoverAction.HandOver,
            HandoverGate.Decide(theSweep with { TheyOpenedTheDialogue = true }).Action);
    }

    /// <summary>
    /// Cutting is a switch under the handover, called what the scenario calls
    /// it, and off until the player turns it on.
    /// </summary>
    [Fact]
    public void Cutting_is_a_switch_on_the_page_and_off_by_default()
    {
        AutomationForm page = AFullyConfiguredPage.Of(
            new AdvisorSettings { AutoCounterOffer = true, AutoHandover = true },
            AnEveningOfPlay.Allowing(DealWindow.Afternoon));

        AutomationBlock handover = Assert.Single(page.Blocks, block => block.Title == "HANDOVER");
        FormRow cutting = Assert.Single(handover.Rows, row => row.Kind == FormRowKind.Toggle);

        TheScenarioFile.Says(Scenario, $"*{cutting.Text}* off (the default)");
        Assert.False(cutting.Chosen);
    }
}

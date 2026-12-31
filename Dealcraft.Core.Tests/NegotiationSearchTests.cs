using System;
using static Dealcraft.Core.Tests.Floors;
using Dealcraft.Core;
using Dealcraft.Core.Tests.Scenarios;
using Xunit;

namespace Dealcraft.Core.Tests;

/// <summary>
/// Ticket 53: four customers who had offered a contract themselves came back
/// with a chance of zero at every price, and each refusal read "no price at any
/// quantity reached the confidence the search asked for" — which reads as a
/// threshold set too high. It was not. A chance of zero and a chance that never
/// reaches the lowest rung are different failures, and the player has to be
/// able to tell them apart from the reason alone.
/// </summary>
public class NegotiationSearchTests
{
    /// <summary>What Mrs. Ming offered for the contract the record is about.</summary>
    private const float Offered = 200f;

    /// <summary>No listed price: the curve is then unbounded below.</summary>
    private const float NoListedPrice = 0f;

    /// <summary>A chance floor a player would actually set.</summary>
    private const float NinetyPerCent = 0.9f;

    private static readonly string MingsContract =
        ContractKey.ForOffer("mrs_ming", elapsedDays: 3, timeOfDay: 1400);

    /// <summary>
    /// The shape of the recorded case — one unit, and a chance of 0 at every
    /// price asked — played over the scenarios' screen of $1 to $10000. The
    /// reason says what was measured, and the gate carries it to the record
    /// unchanged.
    /// </summary>
    [Fact]
    public void A_customer_who_answers_zero_everywhere_is_not_told_the_confidence_was_too_high()
    {
        Negotiation found = NegotiationSearch.For(
            AnEveningOfPlay.TheCounterofferScreen, 1, NoListedPrice, NoChanceFloor, (quantity, total) => 0f);

        Assert.False(found.Planned.HasOffer);
        Assert.Equal(
            "this customer answered 0 for 1 at every price tried, from $10000 down to $1; "
            + "the chance floor played no part",
            found.Planned.Reason);
        Assert.DoesNotContain("confidence the search asked for", found.Planned.Reason, StringComparison.Ordinal);

        CounterofferDecision send = CounterofferGate.Send(
            new ContractClaimRegistry().Claim(MingsContract),
            found.Planned, found.Chance, Offered, NoChanceFloor);

        Assert.Equal(CounterofferOutcome.Skip, send.Outcome);
        Assert.Equal(found.Planned.Reason, send.Reason);
    }

    /// <summary>
    /// The same zero with a chance floor actually set: the floor never saw an
    /// offer to refuse, so the reason still says it played no part.
    /// </summary>
    [Fact]
    public void A_floor_set_high_does_not_take_the_blame_for_a_zero()
    {
        Negotiation found = NegotiationSearch.For(
            AnEveningOfPlay.TheCounterofferScreen, 1, NoListedPrice, NinetyPerCent, (quantity, total) => 0f);

        Assert.False(found.Planned.HasOffer);
        Assert.Equal(
            "this customer answered 0 for 1 at every price tried, from $10000 down to $1; "
            + "the chance floor played no part",
            found.Planned.Reason);
    }

    /// <summary>
    /// A chance that is there but never reaches the lowest rung keeps the
    /// sentence it always had: that one was never wrong. 0.44 is the ticket's
    /// own example of a curve that rises and never clears a rung.
    /// </summary>
    [Fact]
    public void A_chance_under_the_lowest_rung_keeps_the_confidence_sentence()
    {
        Negotiation found = NegotiationSearch.For(
            AnEveningOfPlay.TheCounterofferScreen, 1, NoListedPrice, NoChanceFloor, (quantity, total) => 0.44f);

        Assert.False(found.Planned.HasOffer);
        Assert.StartsWith(
            "no price at any quantity reached the confidence the search asked for",
            found.Planned.Reason,
            StringComparison.Ordinal);
    }
}

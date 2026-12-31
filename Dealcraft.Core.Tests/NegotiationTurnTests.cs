using Dealcraft.Core;
using Xunit;

namespace Dealcraft.Core.Tests;

/// <summary>
/// An offer is negotiated before it is taken, whichever of the two sweeps comes
/// by first.
/// </summary>
public class NegotiationTurnTests
{
    private const string Offer = "austin_steiner#5:730";

    [Fact]
    public void An_offer_the_negotiation_has_not_judged_is_left_to_it()
    {
        var turn = new NegotiationTurn { Negotiating = true };

        Assert.True(turn.ComesFirst(Offer, now: 100f));

        turn.Judged(Offer);

        Assert.False(turn.ComesFirst(Offer, now: 101f));
    }

    [Fact]
    public void With_the_negotiation_off_nothing_waits_for_it()
    {
        Assert.False(new NegotiationTurn { Negotiating = false }.ComesFirst(Offer, now: 100f));
    }

    [Fact]
    public void A_negotiation_that_never_answers_does_not_let_the_offer_expire()
    {
        var turn = new NegotiationTurn { Negotiating = true };

        Assert.True(turn.ComesFirst(Offer, now: 100f));
        Assert.True(turn.ComesFirst(Offer, now: 100f + OfferReadiness.PatienceSeconds - 1f));
        Assert.False(turn.ComesFirst(Offer, now: 100f + OfferReadiness.PatienceSeconds));
    }

    [Fact]
    public void Only_offers_still_standing_are_remembered()
    {
        var turn = new NegotiationTurn { Negotiating = true };
        turn.Judged(Offer);
        turn.Judged("meg_cooley#5:745");

        turn.Retain(new[] { "meg_cooley#5:745" });

        Assert.True(turn.ComesFirst(Offer, now: 100f));
        Assert.False(turn.ComesFirst("meg_cooley#5:745", now: 100f));
    }
}

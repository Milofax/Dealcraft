using System;

namespace Dealcraft.Core;

/// <summary>
/// Turns a success chance into the accept/refuse verdict the search probes with.
///
/// The game has a method that looks like exactly this verdict —
/// <c>Customer.EvaluateCounteroffer</c> — and it must not be used for it.
/// It folds a <c>UnityEngine.Random.Range</c> roll into the bool it returns, so
/// it answers the same question differently from one call to the next. A
/// bisection over a predicate like that converges on noise rather than on a
/// boundary.
///
/// <see cref="CounterofferOdds.Of"/> gives the chance of that roll itself.
/// Comparing it here against a confidence gives a verdict that is deterministic
/// and is monotone wherever the chance is.
///
/// <para>
/// <b>The comparison is unclamped, and three callers depend on that.</b> The
/// curve's probe is one. The other two hold a chance against the player's
/// <see cref="ChanceFloor"/>: <see cref="ConfidenceSearch.Best"/> to skip rungs,
/// and <see cref="CounterofferGate.Send"/> to check the winner once more. The
/// game's own figure can exceed 1, so a chance of 1.01 has to clear a threshold
/// of 1.0 — which is exactly what routing either side through
/// <see cref="Figures.Fraction"/> would prevent.
/// </para>
/// </summary>
public static class OfferAcceptance
{
    /// <summary>
    /// Whether a chance is good enough for the host. "At least this likely", so
    /// a chance sitting exactly on the threshold clears it.
    /// </summary>
    public static bool ClearsThreshold(float successChance, float threshold) =>
        successChance >= threshold;

    /// <summary>
    /// Build the search's probe from a success chance.
    /// </summary>
    /// <param name="successChance">
    /// The chance of a deal of that many units at that total price — in the
    /// mod, <see cref="CounterofferOdds.Of"/>.
    /// </param>
    /// <param name="threshold">
    /// The confidence to draw the whole curve at — a rung of
    /// <see cref="ConfidenceSearch.Rungs"/>, not the player's floor.
    /// </param>
    public static OfferProbe Probe(Func<int, float, float> successChance, float threshold)
    {
        if (successChance is null)
        {
            throw new ArgumentNullException(nameof(successChance));
        }

        return (quantity, totalPrice) =>
            ClearsThreshold(successChance(quantity, totalPrice), threshold);
    }
}

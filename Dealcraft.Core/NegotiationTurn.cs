using System;
using System.Collections.Generic;
using System.Linq;

namespace Dealcraft.Core;

/// <summary>
/// Whose turn an offer is: the negotiation judges it first, then the schedule
/// takes it. Pure: no game types, no clock.
/// </summary>
/// <remarks>
/// Both sweep every five seconds and neither starts with the other, so the order
/// they are ticked in settles nothing: a schedule switched off and on again sweeps
/// at once and would take a new offer at the customer's own price. The wait has a
/// limit, because a negotiation that never answers must not let the offer expire.
/// </remarks>
public sealed class NegotiationTurn
{
    /// <summary>
    /// Whether the negotiation is switched on. It says so itself, so the schedule
    /// asks whose turn it is and reads no setting that is not its own.
    /// </summary>
    public bool Negotiating { get; set; }

    /// <summary>Offers the negotiation has judged, whatever it decided.</summary>
    private readonly HashSet<string> judged = new(StringComparer.Ordinal);

    /// <summary>When the schedule first found each offer not judged yet.</summary>
    private readonly Dictionary<string, float> waits = new(StringComparer.Ordinal);

    /// <summary>The negotiation is done with this offer: countered, or left as it is.</summary>
    public void Judged(string contractKey)
    {
        if (!string.IsNullOrWhiteSpace(contractKey))
        {
            judged.Add(contractKey);
            waits.Remove(contractKey);
        }
    }

    /// <summary>Whether the schedule has to leave this offer to the negotiation for now.</summary>
    /// <param name="contractKey">The offer.</param>
    /// <param name="now">The time, in game seconds.</param>
    public bool ComesFirst(string contractKey, float now)
    {
        if (!Negotiating || string.IsNullOrWhiteSpace(contractKey) || judged.Contains(contractKey))
        {
            return false;
        }

        waits.TryAdd(contractKey, now);

        return now - waits[contractKey] < OfferReadiness.PatienceSeconds;
    }

    /// <summary>Forget every offer but those still standing.</summary>
    public void Retain(IEnumerable<string> liveContractKeys)
    {
        var live = new HashSet<string>(liveContractKeys, StringComparer.Ordinal);
        judged.IntersectWith(live);

        foreach (string key in waits.Keys.Where(key => !live.Contains(key)).ToArray())
        {
            waits.Remove(key);
        }
    }

    /// <summary>A new scene, so nothing is known about its offers.</summary>
    public void Clear()
    {
        judged.Clear();
        waits.Clear();
    }
}

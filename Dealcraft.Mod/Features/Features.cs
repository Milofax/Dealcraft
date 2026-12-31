using System.Collections.Generic;

namespace Dealcraft;

/// <summary>
/// Everything Dealcraft does, in the order it is ticked.
/// </summary>
/// <remarks>
/// <para>
/// This list is the registration seam. A new feature is a new file plus a line
/// here; it does not touch the mod entry point, and it does not touch the
/// settings class. Two features added at the same time collide on one line of a
/// list, which git resolves by keeping both, rather than on a constructor, an
/// update method and a field list, which it cannot.
/// </para>
/// <para>
/// Order is the order of this array and nothing else. It matters in three
/// places.
/// The lifecycle feature comes first because it owns the save guard every other
/// feature asks about, and reading first in the list is the clearest way to say
/// so — though it builds its watch in its constructor, so nothing actually
/// breaks if it moves. The debug record comes next because every pass below it
/// writes to it, and a pass that decided something before the record was opened
/// would decide it unrecorded; <c>Start</c> is what opens it, and every feature
/// is started in this order.
/// </para>
/// <para>
/// <b>Third, countering comes before accepting.</b> Scheduling accepts the
/// standing offer into an allowed window, and <see cref="CounterofferLoop"/>
/// needs <c>HasOfferedContract</c>: with scheduling first there would be no
/// offer left on the table when the negotiation looked, and every deal would go
/// through at the price the customer asked for, without a word in the record.
/// </para>
/// <para>
/// That is also the order a person would do it in: ask for a better price
/// first, take the deal second. The two keep
/// their separate claim registries — countering an offer and accepting it into
/// a window are two acts on one contract, and one registry would let the first
/// stand in for the second. The order here is not enough to make them take turns,
/// because each sweeps on a clock of its own: <c>NegotiationTurn</c> does that.
/// </para>
/// </remarks>
internal static class Features
{
    public static IReadOnlyList<Feature> All() => new Feature[]
    {
        new LifecycleFeature(),
        new DebugRecordFeature(),
        new PhoneAppFeature(),
        new AutomaticHandoverFeature(),
        new CounterofferAutomationFeature(),
        new DealSchedulingFeature(),
        new PriceMaintenanceFeature(),
        new HandoverLedgerFeature(),
    };
}

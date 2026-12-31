namespace Dealcraft.Core;

/// <summary>
/// When the automation may complete a handover.
/// </summary>
/// <remarks>
/// <para>
/// <b><see cref="WhenITalkToThem"/> is the default, and the trigger is the
/// player opening the dialogue with that customer.</b> Pressing <c>E</c> is the
/// player saying <i>this one, now</i>; the mod has no better signal and does not
/// need one. <c>DialogueController.Interacted()</c> is the
/// method that opens it: it calls <c>GetActiveChoices()</c>, and reaches
/// <c>DialogueHandler.StartDialogue</c> only when that list is non-empty. So the
/// moment this value names is the same moment the game decides whether
/// <i>Complete Deal</i> is on the prompt.
/// </para>
/// <para>
/// <b>It is not a distance.</b> The game's own proximity threshold,
/// <c>InteractionManager.CheckHover</c> against the object's
/// <c>MaxInteractionRange</c>, would only be a proxy for intent.
/// </para>
/// <para>
/// <b><see cref="FromAnywhere"/> is there for the player who does not want to
/// walk.</b> With it on, the deal completes on the next sweep after its time
/// arrives and the goods leave the inventory across the map.
/// </para>
/// <para>
/// <b>In multiplayer the difference is not a preference.</b> The contract list
/// is shared, and a handover takes from the local player's own inventory
/// (<c>HandoverGoods</c>) and is paid to the local player
/// (<c>Contract.SubmitPayment</c>). A host on
/// <see cref="FromAnywhere"/> therefore completes every contract on that shared
/// list out of his own pockets, from across the map, <b>whatever the other
/// players chose</b> — a guest on <see cref="WhenITalkToThem"/> or on manual
/// finds the deal already gone. With <see cref="WhenITalkToThem"/> that cannot
/// happen, because talking to the customer is what decides who serves them. The
/// page says so under the option, so the player chooses it knowing the cost.
/// </para>
/// </remarks>
public enum HandoverPlace
{
    /// <summary>
    /// The player has opened the dialogue with this customer. The zero value on
    /// purpose: a value nobody set must be the careful one.
    /// </summary>
    WhenITalkToThem,

    /// <summary>Wherever the player happens to be, on the next sweep.</summary>
    FromAnywhere,
}

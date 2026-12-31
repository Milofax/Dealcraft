namespace Dealcraft.Core;

/// <summary>
/// The title a bonus carries in the handover ledger.
/// </summary>
/// <remarks>
/// The game only tells the kinds of bonus apart and words them in the player's
/// language. The ledger keeps one fixed title for each, because old and new rows
/// are grouped by it.
/// </remarks>
public static class BonusTitle
{
    /// <param name="typeName">
    /// The kind of bonus as the game names it. A kind this build does not know
    /// is written under that name rather than dropped.
    /// </param>
    public static string Of(string typeName) => typeName switch
    {
        "Curfew" => "Curfew Bonus",
        "Generosity" => "Generosity Bonus",
        "ExceededQuality" => "Exceeded Quality Bonus",
        "QuickDelivery" => "Quick Delivery Bonus",
        "Rainy" => "Rainy Bonus",
        _ => typeName,
    };
}

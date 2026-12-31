using System.Collections.Generic;

namespace Dealcraft.Core;

/// <summary>
/// Deal scheduling's own settings: the switch that says whether it runs at all,
/// and the four window switches, each carrying the hours the game reports for
/// its window.
/// </summary>
/// <remarks>
/// <para>
/// These sit alongside <see cref="AutomationCatalog"/>'s settings rather than
/// inside them, because the scheduling feature declares them itself. Both are
/// <see cref="AutomationSetting"/> and both are keyed on their MelonPreferences
/// entry name, so the file and the app are demonstrably the same setting.
/// </para>
/// <para>
/// <b>Whether, then when.</b> The switch answers whether offers are accepted at
/// all and the windows answer into which times. Turning the switch to manual
/// writes the switch alone, so the windows the player chose are still there
/// when it goes back to automated.
/// </para>
/// <para>
/// Nothing here knows what hours a window has. The adapter reads
/// <c>DealWindowInfo</c> at runtime and passes the readings in, so a player who
/// sees "Afternoon 12:00 to 18:00" is reading the game and not this file.
/// </para>
/// </remarks>
public static class DealWindowCatalog
{
    /// <summary>The MelonPreferences entry that says whether scheduling runs at all.</summary>
    public const string SwitchKey = "AutoScheduleDeals";

    /// <summary>
    /// What the switch starts as where the preferences file does not hold it
    /// yet: automated exactly when a window is already ticked.
    /// </summary>
    /// <remarks>
    /// An install from before the switch existed scheduled whenever a window was
    /// ticked, so it keeps doing that after the update; a fresh install has no
    /// window ticked and starts manual. A file that already holds the key keeps
    /// its own value, and this is never asked.
    /// </remarks>
    public static bool SwitchDefault(DealWindowSet ticked) => !ticked.AllowsNothing;

    /// <summary>The MelonPreferences entry name for one window's switch.</summary>
    public static string KeyOf(DealWindow window) => window switch
    {
        DealWindow.Morning => "AllowMorningWindow",
        DealWindow.Afternoon => "AllowAfternoonWindow",
        DealWindow.Night => "AllowNightWindow",
        DealWindow.LateNight => "AllowLateNightWindow",
        _ => $"Allow{window}Window",
    };

    /// <summary>
    /// The schedule's settings in the order the block draws them: the switch,
    /// then the four windows.
    /// </summary>
    /// <param name="automated">Whether scheduling runs at all: the switch.</param>
    /// <param name="allowed">Which windows the host currently permits.</param>
    /// <param name="hours">
    /// What the game reports for each window. May be short or empty when no
    /// save is loaded, in which case the row says the hours could not be read
    /// rather than inventing them.
    /// </param>
    public static IReadOnlyList<AutomationSetting> Describe(
        bool automated,
        DealWindowSet allowed,
        IReadOnlyList<DealWindowHours> hours)
    {
        var rows = new List<AutomationSetting>(DealWindowSet.All.Count + 1)
        {
            new(
                SwitchKey,
                "Automated accepting into the times I allow",
                AutomationSetting.OnOff(automated),

                // No line under it. The windows nested under this answer say
                // which times, and the drawing carries no footnote here.
                summary: string.Empty,
                hostOnly: true,
                change: AutomationChoice.Switch(automated)),
        };

        foreach (DealWindow window in DealWindowSet.All)
        {
            rows.Add(new AutomationSetting(
                KeyOf(window),
                DealWindowName.Of(window),
                AutomationSetting.OnOff(allowed.Allows(window)),
                summary: Hours(window, hours),
                hostOnly: true,
                change: AutomationChoice.Switch(allowed.Allows(window))));
        }

        return rows;
    }

    /// <summary>
    /// The window's clock times, as the game reports them. Never written down
    /// here: a patch that moves a window must move this line with it.
    /// </summary>
    private static string Hours(DealWindow window, IReadOnlyList<DealWindowHours> hours)
    {
        if (DealWindowHours.Find(hours, window) is DealWindowHours found && found.Available)
        {
            return found.Range;
        }

        return "hours the game has not reported yet";
    }
}

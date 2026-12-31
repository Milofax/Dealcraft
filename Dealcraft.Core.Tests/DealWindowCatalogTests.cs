using System;
using System.Collections.Generic;
using System.Linq;
using Dealcraft.Core;
using Xunit;

namespace Dealcraft.Core.Tests;

public class DealWindowCatalogTests
{
    /// <summary>
    /// The hours the game reported in 0.4.6f13. They are written out here
    /// because a test needs a reading to work from, not because the mod knows
    /// them: the adapter reads DealWindowInfo at runtime and a patch that moves
    /// a window moves what the app shows.
    /// </summary>
    private static IReadOnlyList<DealWindowHours> AsTheGameReportedThem() => new[]
    {
        new DealWindowHours(DealWindow.Morning, 600, 1200),
        new DealWindowHours(DealWindow.Afternoon, 1200, 1800),
        new DealWindowHours(DealWindow.Night, 1800, 2400),
        new DealWindowHours(DealWindow.LateNight, 0, 600),
    };

    /// <summary>
    /// The row identities are MelonPreferences entry names, so a value edited
    /// in the file and a row read in the app are demonstrably the same setting.
    /// These literals are the config file's contract.
    /// </summary>
    [Fact]
    public void Every_window_row_is_named_after_its_preferences_entry()
    {
        var windows = new DealWindowSet();

        Assert.Equal(
            new[]
            {
                "AllowMorningWindow",
                "AllowAfternoonWindow",
                "AllowNightWindow",
                "AllowLateNightWindow",
            },
            WindowRows(DealWindowCatalog.Describe(automated: true, windows, AsTheGameReportedThem()))
                .Select(row => row.Key));
    }

    /// <summary>
    /// A player reading "Afternoon" must be able to see which hours that is.
    /// </summary>
    [Fact]
    public void Each_row_shows_the_windows_real_clock_times()
    {
        var windows = new DealWindowSet();

        AutomationSetting afternoon = DealWindowCatalog
            .Describe(automated: true, windows, AsTheGameReportedThem())
            .Single(row => row.Key == "AllowAfternoonWindow");

        Assert.Equal("Afternoon", afternoon.Title);
        Assert.Contains("12:00", afternoon.Summary);
        Assert.Contains("18:00", afternoon.Summary);
    }

    [Fact]
    public void Each_row_reports_whether_its_window_is_allowed()
    {
        var windows = new DealWindowSet();
        windows.Allow(DealWindow.Morning, true);
        windows.Allow(DealWindow.LateNight, true);

        Assert.Equal(
            new[] { "On", "Off", "Off", "On" },
            WindowRows(DealWindowCatalog.Describe(automated: true, windows, AsTheGameReportedThem()))
                .Select(row => row.Value));
    }

    /// <summary>
    /// Scheduling is the host's to do, like every other automation row, and the
    /// app must not invite a non-host to turn it.
    /// </summary>
    [Fact]
    public void Every_window_row_is_the_hosts()
    {
        var windows = new DealWindowSet();

        Assert.All(
            DealWindowCatalog.Describe(automated: true, windows, AsTheGameReportedThem()),
            row => Assert.True(row.HostOnly));
    }

    /// <summary>
    /// The clock times are the whole of what a window row has to say, and they
    /// are the game's reading rather than anything written down here.
    /// </summary>
    [Fact]
    public void Every_window_row_says_its_hours_and_nothing_more()
    {
        var windows = new DealWindowSet();

        Assert.All(
            WindowRows(DealWindowCatalog.Describe(automated: true, windows, AsTheGameReportedThem())),
            row => Assert.Matches(@"^\d?\d:\d\d to \d?\d:\d\d$", row.Summary));
    }

    /// <summary>
    /// The adapter reads the hours off the game, and the game may not be there
    /// — no save loaded, or a read that threw. The rows must still list the
    /// four windows and their switches; only the hours go missing.
    /// </summary>
    [Fact]
    public void Without_hours_from_the_game_the_rows_still_list_the_four_windows()
    {
        var windows = new DealWindowSet();

        IReadOnlyList<AutomationSetting> rows = WindowRows(
            DealWindowCatalog.Describe(automated: true, windows, Array.Empty<DealWindowHours>()));

        Assert.Equal(4, rows.Count);
        Assert.All(rows, row => Assert.Contains(
            "not reported", row.Summary, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// What all four off means is said by the switch, not by a sentence under
    /// the windows: the block's head is <c>Manual</c> or <c>Automated</c>, like
    /// every other block's.
    /// </summary>
    /// <remarks>
    /// There used to be a <c>NothingAllowed</c> constant here, and a test that
    /// asserted it contained a substring of itself. No production code ever read
    /// it, and both are deleted. The gap it pretended to close was ticket 45,
    /// which gave the block its two answers.
    /// </remarks>
    [Fact]
    public void Nothing_in_the_catalogue_claims_to_say_what_all_four_off_means()
    {
        IReadOnlyList<AutomationSetting> rows = DealWindowCatalog.Describe(
            automated: false, new DealWindowSet(), Array.Empty<DealWindowHours>());

        Assert.Equal(5, rows.Count);
        Assert.DoesNotContain(rows, row => row.Summary.Contains(
            "nothing will be scheduled", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The switch an older file does not hold yet starts as what that install
    /// was already doing: on exactly when a window is ticked. A fresh install
    /// ticks none, so it starts off.
    /// </summary>
    [Fact]
    public void A_missing_switch_comes_up_automated_only_where_a_window_is_ticked()
    {
        Assert.False(DealWindowCatalog.SwitchDefault(new DealWindowSet()));

        foreach (DealWindow window in DealWindowSet.All)
        {
            var one = new DealWindowSet();
            one.Allow(window, true);

            Assert.True(DealWindowCatalog.SwitchDefault(one), window.ToString());
        }

        var owners = new DealWindowSet();
        foreach (DealWindow window in DealWindowSet.All)
        {
            owners.Allow(window, true);
        }

        Assert.True(DealWindowCatalog.SwitchDefault(owners));
    }

    /// <summary>
    /// The switch comes first, because it is the block's head, under the key
    /// the preferences file has always called it, and it is the host's like
    /// every window.
    /// </summary>
    [Fact]
    public void The_switch_is_described_first_host_only_under_its_own_key()
    {
        IReadOnlyList<AutomationSetting> rows = DealWindowCatalog.Describe(
            automated: true, new DealWindowSet(), AsTheGameReportedThem());

        AutomationSetting head = rows[0];

        Assert.Equal("AutoScheduleDeals", DealWindowCatalog.SwitchKey);
        Assert.Equal(DealWindowCatalog.SwitchKey, head.Key);
        Assert.Equal("Automated accepting into the times I allow", head.Title);
        Assert.Equal("On", head.Value);
        Assert.Equal(string.Empty, head.Summary);
        Assert.True(head.HostOnly);
        Assert.Equal(
            "Off",
            DealWindowCatalog.Describe(automated: false, new DealWindowSet(), AsTheGameReportedThem())[0].Value);
    }

    /// <summary>The four window switches, without the switch at the head.</summary>
    private static IReadOnlyList<AutomationSetting> WindowRows(
        IReadOnlyList<AutomationSetting> rows) =>
        rows.Where(row => row.Key != DealWindowCatalog.SwitchKey).ToList();
}

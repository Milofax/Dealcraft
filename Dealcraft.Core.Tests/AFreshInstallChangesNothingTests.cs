using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dealcraft.Core;
using Xunit;

namespace Dealcraft.Core.Tests;

/// <summary>
/// Installing the mod changes nothing until the owner changes something. That is
/// the first promise <c>app.md</c> makes.
/// </summary>
/// <remarks>
/// <para>
/// <c>DealSchedulingFeature</c> defaulted each window to
/// <c>window == DealWindow.LateNight</c> — Late Night shipped ticked, because
/// that is the window the original mod applied to every deal. The defaults are
/// the fix, and this is the test that fails if a later worker restores the one
/// that looked reasonable.
/// </para>
/// <para>
/// Since ticket 45 the schedule block has its own switch again, at its head:
/// <c>AutoScheduleDeals</c> says whether, the four windows say when. A fresh
/// install is manual <em>and</em> has no window ticked, so neither half alone
/// can make it act.
/// </para>
/// </remarks>
public class AFreshInstallChangesNothingTests
{
    /// <summary>
    /// Read out of the adapter, because the defaults live where the
    /// MelonPreferences entries are created and no test here may follow them
    /// into the game.
    /// </summary>
    [Fact]
    public void All_four_windows_are_declared_off()
    {
        string source = AdapterSource.Read(System.IO.Path.Combine("Features", "DealSchedulingFeature.cs"));

        Match declaration = Regex.Match(
            source,
            @"CreateEntry\(\s*DealWindowCatalog\.KeyOf\(window\)\s*,\s*(?<default>[A-Za-z0-9_.= ]+?)\s*,");

        Assert.True(declaration.Success, "the four window entries are not declared from one loop any more");
        Assert.Equal("false", declaration.Groups["default"].Value);
    }

    /// <summary>
    /// The switch is declared by the scheduling feature, after the four
    /// windows, with its default read off them: a file without the key comes
    /// up automated exactly when a window is already ticked. On a fresh install
    /// none is, so it comes up manual.
    /// </summary>
    [Fact]
    public void The_switch_is_declared_after_the_windows_and_defaults_from_them()
    {
        string source = AdapterSource.Read(System.IO.Path.Combine("Features", "DealSchedulingFeature.cs"));

        Match windows = Regex.Match(source, @"CreateEntry\(\s*DealWindowCatalog\.KeyOf\(window\)");
        Match declaration = Regex.Match(
            source,
            @"CreateEntry\(\s*DealWindowCatalog\.SwitchKey\s*,"
            + @"\s*DealWindowCatalog\.SwitchDefault\(\s*AllowedWindows\(\)\s*\)\s*,");

        Assert.True(windows.Success, "the four window entries are not declared from one loop any more");
        Assert.True(declaration.Success, "the switch is not declared with its default read off the windows");
        Assert.True(declaration.Index > windows.Index, "the switch is declared before the windows it reads");

        Assert.Single(PreferencesFile.EntryNames(), key => key == DealWindowCatalog.SwitchKey);
        Assert.False(DealWindowCatalog.SwitchDefault(new DealWindowSet()));

        Assert.DoesNotContain(
            typeof(AdvisorSettings).GetProperties(),
            property => property.Name == "AutoScheduleDeals");
    }

    /// <summary>
    /// What a fresh install therefore draws: the schedule's two answers with
    /// manual ticked, and no window under them.
    /// </summary>
    [Fact]
    public void The_page_of_a_fresh_install_shows_the_schedule_as_manual_and_no_window()
    {
        AutomationBlock schedule = AutomationForm
            .Build(AutomationCatalog.Describe(new AdvisorSettings())
                .Concat(DealWindowCatalog.Describe(
                    DealWindowCatalog.SwitchDefault(new DealWindowSet()),
                    new DealWindowSet(),
                    Array.Empty<DealWindowHours>()))
                .Concat(PriceMaintenanceCatalog.Describe(maintaining: false))
                .ToArray(), ServerAuthority.Held)
            .Blocks.Single(block => block.Title == "ACCEPTED SCHEDULE");

        Assert.Equal(
            new[] { TwoAnswers.No(DealWindowCatalog.SwitchKey), TwoAnswers.Yes(DealWindowCatalog.SwitchKey) },
            schedule.Rows.Select(row => row.Id));
        Assert.True(schedule.Rows[0].Chosen);
        Assert.False(schedule.Rows[1].Chosen);
        Assert.DoesNotContain(schedule.Rows, row => row.Kind == FormRowKind.Toggle);
    }

    /// <summary>
    /// Manual schedules nothing, whatever the windows say: the sweep is
    /// enabled by the switch alone, and with it off the gate stands down.
    /// </summary>
    [Fact]
    public void With_scheduling_manual_nothing_is_scheduled_whatever_the_windows_say()
    {
        // The windows never reach the switch: the sweep is enabled by the switch
        // alone, whatever the four windows say.
        Assert.Matches(
            @"new SchedulingConfiguration\(\s*_automated\.Value\s*,\s*allowed\s*\)",
            AdapterSource.Read(System.IO.Path.Combine("Features", "DealSchedulingFeature.cs")));

        ScheduleDecision decision = DealScheduler.Consider(
            new PendingOffer("npc-jessi#4:2330", "Jessi Waters", hasOfferedContract: true, alreadyOnADeal: false),
            ServerAuthority.Held,
            automationOn: false);

        Assert.Equal(ScheduleOutcome.Skip, decision.Outcome);
        Assert.Equal("deal scheduling is switched off", decision.Reason);
    }

    /// <summary>
    /// Automated with no window ticked schedules nothing either, and claims
    /// nothing: the sweep looks for an allowed window before it claims, so an
    /// offer is never locked out for a schedule that had nowhere to put it.
    /// </summary>
    [Fact]
    public void With_scheduling_automated_and_no_window_nothing_is_claimed_or_scheduled()
    {
        var none = new DealWindowSet();
        Assert.True(none.AllowsNothing);

        ScheduleDecision considered = DealScheduler.Consider(
            new PendingOffer("npc-jessi#4:2330", "Jessi Waters", hasOfferedContract: true, alreadyOnADeal: false),
            ServerAuthority.Held,
            automationOn: true);

        Assert.Equal(ScheduleOutcome.Claim, considered.Outcome);

        ScheduleDecision looked = new DealWindowRotation().Peek(none, DealWindowSet.All, DealWindow.Morning);

        Assert.Equal(ScheduleOutcome.Skip, looked.Outcome);
        Assert.Equal(
            "no deal window is allowed, so nothing is auto-scheduled; "
            + "tick at least one window to schedule into it",
            looked.Reason);
    }

    /// <summary>
    /// The loop looks for an allowed window before it claims the offer, and
    /// returns when there is none. Without that guard, automated with no window
    /// would spend the claim and lock the offer out for good. The order inside
    /// the sweep cannot run in a test, so it is held to the source.
    /// </summary>
    [Fact]
    public void The_sweep_looks_for_a_window_before_it_claims()
    {
        // Line and block comments are stripped first, so a guard commented out
        // is a guard gone.
        string source = Regex.Replace(
            AdapterSource.Read("DealSchedulingLoop.cs"),
            @"//[^\n]*|/\*.*?\*/",
            string.Empty,
            RegexOptions.Singleline);

        Match peek = Regex.Match(
            source,
            @"ScheduleDecision\s+available\s*=\s*_rotation\.Peek\(\s*configuration\.Windows\b.*?\);\s*"
            + @"if\s*\(\s*available\.Outcome\s*!=\s*ScheduleOutcome\.Schedule\s*\)\s*\{.*?\breturn;\s*\}",
            RegexOptions.Singleline);
        int claim = source.IndexOf("_claims.Claim(", StringComparison.Ordinal);

        Assert.True(peek.Success, "the sweep no longer returns when Peek finds no window");
        Assert.True(claim >= 0, "the sweep no longer claims through _claims.Claim(");
        Assert.True(claim > peek.Index + peek.Length, "the sweep claims before it looks for a window");
    }

    /// <summary>
    /// The keys the page stopped drawing left the file with it. A setting the
    /// interface cannot account for is a defect, not a power-user feature, and a
    /// preferences file that still carries any of these loads without being read,
    /// rewritten or warned about.
    /// </summary>
    [Fact]
    public void Every_setting_the_page_stopped_drawing_left_the_preferences_file()
    {
        string[] gone =
        {
            "MaximumPricePerUnit", "MinimumCounterGain",
            "MaxProbesPerNegotiation", "CrowdedWindowTolerance", "ExcludedCustomerNames",
        };

        string adapter = AdapterSource.ReadAll();

        Assert.DoesNotContain(gone, key => adapter.Contains(key, StringComparison.Ordinal));
    }
}

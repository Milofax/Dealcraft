using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Dealcraft.Core.Tests.Scenarios;

/// <summary>
/// Scenario 5: a request at 11:40pm, from a player who does not deal at night.
/// </summary>
/// <remarks>
/// What the game has on offer is an input, and it follows the scenario's own
/// rule: a window is offered while its end is more than two hours away.
/// </remarks>
[Drives(5, "A request at night, when I do not deal at night")]
public class ScenarioFiveTests
{
    private const int Scenario = 5;

    private static readonly string TheirContract =
        ContractKey.ForOffer("jessi_waters", elapsedDays: 12, timeOfDay: 2340);

    private static PendingOffer SomeoneTexts() => new(
        TheirContract, "Jessi Waters", hasOfferedContract: true, alreadyOnADeal: false);

    /// <summary>Morning and Afternoon ticked; the two night windows are not.</summary>
    private static DealWindowSet MorningAndAfternoon() =>
        AnEveningOfPlay.Allowing(DealWindow.Morning, DealWindow.Afternoon);

    /// <summary>
    /// 11:40pm, which is the Night window (6:00 PM to 12:00 AM), and where the
    /// walk over the windows starts.
    /// </summary>
    private const DealWindow ElevenForty = DealWindow.Night;

    /// <summary>
    /// On offer at 11:40pm: Night ends in twenty minutes and is gone; the other
    /// three end tomorrow.
    /// </summary>
    private static readonly DealWindow[] OnOfferAtElevenForty =
        { DealWindow.LateNight, DealWindow.Morning, DealWindow.Afternoon };

    /// <summary>
    /// Steps 2 and 3: not into the night, but into tomorrow morning, which is the
    /// next window the player allows. The log names the window and the record
    /// the reason.
    /// </summary>
    [Fact]
    public void It_goes_into_tomorrow_morning_and_not_into_the_night()
    {
        TheScenarioFile.Says(Scenario, "Dealcraft does **not** schedule it into the night.");
        TheScenarioFile.Says(Scenario, "It schedules it into **tomorrow morning**.");
        TheScenarioFile.Says(
            Scenario, "*Automated accepting into the times I allow* — Morning ✅ Afternoon ✅ Night ☐ Late Night ☐");

        ScheduleDecision eligible = DealScheduler.Consider(
            SomeoneTexts(), ServerAuthority.Held, automationOn: true);
        Assert.Equal(ScheduleOutcome.Claim, eligible.Outcome);

        ScheduleDecision decision = DealScheduler.ChooseWindow(
            new ContractClaimRegistry().Claim(TheirContract),
            MorningAndAfternoon(),
            OnOfferAtElevenForty,
            ElevenForty,
            new DealWindowRotation());

        Assert.Equal(ScheduleOutcome.Schedule, decision.Outcome);
        Assert.Equal(DealWindow.Morning, decision.Window);

        TheScenarioFile.Says(Scenario, $"the reason in the decision record is `{decision.Reason}`");

        string row = TheRecordOf(decision, acted: true);
        Assert.Contains("\"window\":\"Morning\"", row, StringComparison.Ordinal);
        Assert.Contains("\"reason\":\"Morning is the next window you allow, and it is ", row, StringComparison.Ordinal);

        string logged = ScheduledDealReport.Describe(
            "Jessi Waters",
            new DealWindowHours(decision.Window, 600, 1200),
            ContractTimings.Unavailable).First();

        Assert.EndsWith(
            TheScenarioFile.Says(Scenario, "`scheduled into Morning.`").Trim('`'),
            logged,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// "Only Night allowed": with twenty minutes of Night left the game has
    /// withdrawn it, so there is nothing to take yet, and the log says that.
    /// </summary>
    [Fact]
    public void With_only_Night_allowed_it_waits_and_says_so()
    {
        TheScenarioFile.Says(Scenario, "At 11:40pm the game no longer offers Night, whose end is twenty minutes away.");

        Assert.Equal(20, CurrentWindowNotice.MinutesLeft(2340, new DealWindowHours(DealWindow.Night, 1800, 2400)));

        ScheduleDecision waiting = new DealWindowRotation().Peek(
            AnEveningOfPlay.Allowing(DealWindow.Night), OnOfferAtElevenForty, ElevenForty);

        Assert.Equal(ScheduleOutcome.Skip, waiting.Outcome);
        TheScenarioFile.Says(Scenario, $"the log says `{waiting.Reason}`");
        TheLogSaysWhyNothingWasScheduled();

        string row = TheRecordOf(waiting, acted: false);
        Assert.Contains("\"outcome\":\"Skip\"", row, StringComparison.Ordinal);
        Assert.Contains("\"window\":null", row, StringComparison.Ordinal);
        Assert.Contains($"\"reason\":\"{waiting.Reason}\"", row, StringComparison.Ordinal);
    }

    /// <summary>
    /// And after midnight the next Night is on offer, so the same deal goes into
    /// it. Nothing was claimed while it waited, which is what lets it.
    /// </summary>
    [Fact]
    public void After_midnight_it_takes_the_next_Night()
    {
        TheScenarioFile.Says(Scenario, "After midnight the game offers the next Night, and the deal goes into that one.");

        ScheduleDecision chosen = DealScheduler.ChooseWindow(
            new ContractClaimRegistry().Claim(TheirContract),
            AnEveningOfPlay.Allowing(DealWindow.Night),
            DealWindowSet.All,
            DealWindow.LateNight,
            new DealWindowRotation());

        Assert.Equal(ScheduleOutcome.Schedule, chosen.Outcome);
        Assert.Equal(DealWindow.Night, chosen.Window);
    }

    /// <summary>
    /// On <i>Manual</i> the sweep stands down before it looks at an offer, and
    /// quietly: the line at the start of the game is the one that says so.
    /// </summary>
    [Fact]
    public void On_manual_nothing_is_scheduled_and_the_log_says_so_when_the_game_starts()
    {
        TheScenarioFile.Says(Scenario, $"**On *{TwoAnswers.TheGamesOwnBehaviour}***");
        TheScenarioFile.Says(
            Scenario,
            "The log says so once, when the game starts: `Deal scheduling: manual`, with the windows I last allowed");

        LifecycleVerdict verdict = LifecycleGate.Consider(new LifecycleConditions
        {
            Pass = LifecyclePass.Scheduling,
            Enabled = false,
            Authority = ServerAuthority.Held,
            Shared = true,
            SaveLoaded = true,
            AcceptPathGap = string.Empty,
        });

        Assert.Equal(LifecycleOutcome.StandDown, verdict.Outcome);
        Assert.False(verdict.WorthReporting);

        Assert.Contains(
            "$\"Deal scheduling: {(_automated.Value ? \"automated\" : \"manual\")}; windows allowed: {AllowedWindows()}.\"",
            AdapterSource.Read(Path.Combine("Features", "DealSchedulingFeature.cs")),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Automated with no window ticked: the offer passes the switch, the sweep
    /// finds no allowed window before it claims anything, and it says so.
    /// </summary>
    [Fact]
    public void Automated_with_no_window_ticked_schedules_nothing_and_says_so()
    {
        TheScenarioFile.Says(Scenario, "with no window ticked**");
        TheScenarioFile.Says(Scenario, "Nothing is scheduled either. Not silence — a sentence.");

        var none = new DealWindowSet();
        Assert.True(none.AllowsNothing);

        ScheduleDecision considered = DealScheduler.Consider(
            SomeoneTexts(), ServerAuthority.Held, automationOn: true);
        Assert.Equal(ScheduleOutcome.Claim, considered.Outcome);

        ScheduleDecision looked = new DealWindowRotation().Peek(none, OnOfferAtElevenForty, ElevenForty);

        Assert.Equal(ScheduleOutcome.Skip, looked.Outcome);
        TheScenarioFile.Says(Scenario, $"The log says `{looked.Reason}`");
        TheLogSaysWhyNothingWasScheduled();

        Assert.Contains(
            $"\"reason\":\"{looked.Reason}\"", TheRecordOf(looked, acted: false), StringComparison.Ordinal);
    }

    /// <summary>
    /// The sweep writes the reason of a look that found no window into the log,
    /// after the customer's name. Read as text: it is the far side of the seam.
    /// </summary>
    private static void TheLogSaysWhyNothingWasScheduled() =>
        Assert.Contains(
            "$\"{offer.CustomerName}: {available.Reason}\"",
            AdapterSource.Read("DealSchedulingLoop.cs"),
            StringComparison.Ordinal);

    /// <summary>The one row a decision about this offer leaves in the record.</summary>
    private static string TheRecordOf(ScheduleDecision decision, bool acted)
    {
        var lines = new List<string>();
        var recorder = new DebugRecorder(line =>
        {
            lines.Add(line);
            return true;
        });

        recorder.Record(DebugRow.Scheduling(
            decision.Outcome.ToString(), acted, decision.Reason, "Jessi Waters", TheirContract,
            decision.Outcome == ScheduleOutcome.Schedule ? DealWindowName.Of(decision.Window) : null));

        return Assert.Single(lines);
    }
}

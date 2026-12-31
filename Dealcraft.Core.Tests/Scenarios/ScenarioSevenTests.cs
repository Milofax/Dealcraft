using System;
using System.Collections.Generic;
using Xunit;

namespace Dealcraft.Core.Tests.Scenarios;

/// <summary>
/// Scenario 7: a fresh install with nothing switched on. The app is the only
/// thing that changed about the game.
/// </summary>
[Drives(7, "Everything off")]
public class ScenarioSevenTests
{
    private const int Scenario = 7;

    /// <summary>What a fresh install holds, from the type the file fills.</summary>
    private static AdvisorSettings AFreshInstall() => new();

    /// <summary>
    /// It sends nothing: the negotiation gate refuses before it looks at
    /// anything else, so a host who never turned it on gets one quiet line
    /// rather than a commentary.
    /// </summary>
    [Fact]
    public void It_sends_nothing()
    {
        TheScenarioFile.Says(Scenario, "Dealcraft sends nothing");

        AdvisorSettings settings = AFreshInstall();
        Assert.False(settings.AutoCounterOffer);

        var offer = new PendingOffer(
            ContractKey.ForOffer("beth_penn", 1, 1015), "Beth Penn",
            hasOfferedContract: true, alreadyOnADeal: false);

        CounterofferDecision decision = CounterofferGate.Consider(
            offer, ServerAuthority.Held, settings.AutoCounterOffer);

        Assert.Equal(CounterofferOutcome.Skip, decision.Outcome);
        Assert.Equal("automatic counter-offers are switched off", decision.Reason);
    }

    /// <summary>
    /// It schedules nothing: the schedule ships manual, and no window ships
    /// ticked either, so neither half alone can make it act.
    /// </summary>
    [Fact]
    public void It_schedules_nothing()
    {
        TheScenarioFile.Says(Scenario, "schedules\nnothing");

        var windows = new DealWindowSet();
        Assert.True(windows.AllowsNothing);
        Assert.False(DealWindowCatalog.SwitchDefault(windows));

        var offer = new PendingOffer(
            ContractKey.ForOffer("beth_penn", 1, 1015), "Beth Penn",
            hasOfferedContract: true, alreadyOnADeal: false);

        ScheduleDecision decision = DealScheduler.Consider(
            offer, ServerAuthority.Held, automationOn: DealWindowCatalog.SwitchDefault(windows));

        Assert.Equal(ScheduleOutcome.Skip, decision.Outcome);
        Assert.Equal("deal scheduling is switched off", decision.Reason);
    }

    /// <summary>It hands over nothing.</summary>
    [Fact]
    public void It_hands_over_nothing()
    {
        TheScenarioFile.Says(Scenario, "hands over nothing");

        AdvisorSettings settings = AFreshInstall();
        Assert.False(settings.AutoHandover);

        HandoverDecision decision = HandoverGate.Decide(new HandoverSituation(
            CustomerName: "Beth Penn",
            ContractKey: ContractKey.ForOffer("beth_penn", 1, 1015),
            CanReachTheServer: true,
            AutomationEnabled: settings.AutoHandover,
            IsReadyForHandover: true,
            IsHandoverChoiceValid: true,
            HandoverChoiceInvalidReason: string.Empty,
            Place: settings.Place,
            TheyOpenedTheDialogue: true));

        Assert.Equal(HandoverAction.Abstain, decision.Action);
        Assert.Equal("automatic handover is switched off", decision.Reason);
    }

    /// <summary>And it writes no price anywhere.</summary>
    [Fact]
    public void It_writes_no_price_anywhere()
    {
        TheScenarioFile.Says(Scenario, "writes no price anywhere");

        var roster = new[] { new ProductCandidate("Beth Penn", 10, 520f, 0f) };

        ListedPriceDecision decision = ListedPriceDecision.For(
            maintaining: false, "OG Kush", listedPrice: 52f,
            PricingRecommendation.Best(roster));

        Assert.Equal(ListedPriceOutcome.LeaveAlone, decision.Outcome);
        Assert.Equal(0f, decision.Price);
        Assert.Equal("you set your own prices", decision.Reason);
    }

    /// <summary>
    /// And every switch on the fresh page is at the game's own behaviour, which
    /// is what "the app is the only thing that changed" has to mean.
    /// </summary>
    [Fact]
    public void Every_question_on_a_fresh_page_is_answered_with_the_games_own_behaviour()
    {
        TheScenarioFile.Says(Scenario, "The app is the only thing that changed about my game.");

        AutomationForm page = AFullyConfiguredPage.Of(AFreshInstall(), new DealWindowSet());

        Assert.Equal(AutomationForm.HostMode, page.Mode);

        foreach (AutomationBlock block in page.Blocks)
        {
            foreach (FormRow row in block.Rows)
            {
                if (row.Kind == FormRowKind.Toggle)
                {
                    Assert.False(row.Chosen);
                    continue;
                }

                if (row.Kind == FormRowKind.Choice && row.Chosen)
                {
                    Assert.Equal(TwoAnswers.TheGamesOwnBehaviour, row.Text);
                }
            }
        }
    }

    /// <summary>
    /// "The app is four blocks … each answered Manual (game's default), and no
    /// window is drawn."
    /// </summary>
    /// <remarks>
    /// The count is asserted so that a page growing a row is a change somebody
    /// has to look at. What the page draws with everything off is exactly: two
    /// answers for the listed price, two for the negotiation, two for the
    /// schedule, and the handover's three answers with the line under the
    /// third. The chance floor, the four windows and the grade question are not
    /// drawn, because the page does not draw a setting that does not currently
    /// apply.
    /// </remarks>
    [Fact]
    public void The_app_is_four_blocks_each_answered_manual_with_no_window_drawn()
    {
        AutomationForm page = AFullyConfiguredPage.Of(AFreshInstall(), new DealWindowSet());

        Assert.Equal(
            new[] { "LISTED PRICE", "PRICE NEGOTIATION", "ACCEPTED SCHEDULE", "HANDOVER" },
            Titles(page));

        // The scenario writes the headings as a sentence does; the page draws
        // them in capitals.
        string named = TheScenarioFile.Says(
            Scenario, "Listed price, Price negotiation, Accepted schedule, Handover");
        Assert.Equal(named, string.Join(", ", Titles(page)), ignoreCase: true);

        TheScenarioFile.Says(
            Scenario, $"each answered *{TwoAnswers.TheGamesOwnBehaviour}*, and no window is drawn.");

        var rows = 0;
        foreach (AutomationBlock block in page.Blocks)
        {
            rows += block.Rows.Count;

            FormRow answer = Assert.Single(block.Rows, row => row.Chosen);
            Assert.Equal(TwoAnswers.TheGamesOwnBehaviour, answer.Text);
            Assert.DoesNotContain(block.Rows, row => row.Kind == FormRowKind.Toggle);
        }

        Assert.Equal(10, rows);
    }

    /// <summary>
    /// A fresh install writes no record rows either, because none of the four
    /// verdicts above is news worth a line — the gates say so themselves by
    /// refusing first and quietly.
    /// </summary>
    [Fact]
    public void Nothing_is_recorded_twice_for_a_switch_that_stays_off()
    {
        var lines = new List<string>();
        var recorder = new DebugRecorder(line =>
        {
            lines.Add(line);
            return true;
        });

        string key = ContractKey.ForOffer("beth_penn", 1, 1015);

        CounterofferDecision off = CounterofferGate.Consider(
            new PendingOffer(key, "Beth Penn", hasOfferedContract: true, alreadyOnADeal: false),
            ServerAuthority.Held,
            automationOn: false);

        // Two sweeps, five seconds apart, saying the same thing.
        for (var sweep = 0; sweep < 2; sweep++)
        {
            recorder.Record(DebugRow.Negotiation(
                off.Outcome.ToString(), acted: false, off.Reason, "Beth Penn", key));
        }

        string row = Assert.Single(lines);
        Assert.Contains("automatic counter-offers are switched off", row, StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> Titles(AutomationForm page)
    {
        var titles = new List<string>(page.Blocks.Count);
        foreach (AutomationBlock block in page.Blocks)
        {
            titles.Add(block.Title);
        }

        return titles;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Dealcraft.Core.Tests.Scenarios;

/// <summary>
/// Scenario 1, driven from the text message to the money.
/// </summary>
/// <remarks>
/// <para>
/// Beth's offer goes through the gate, the claim, the price curve at every
/// confidence, the chance floor, the window, the packing, the handover gate and
/// the ledger — the shipped code at every step, called and never copied.
/// </para>
/// <para>
/// What the app does not show, the log says: the sentence the scenario quotes is
/// written on the far side of the seam, so it is read there.
/// </para>
/// </remarks>
[Drives(1, "The best price, from the text message to the money")]
public class ScenarioOneTests
{
    private const int Scenario = 1;

    /// <summary>OG Kush is listed at $52, and the listed price is the floor.</summary>
    private const float ListedPrice = 52f;

    /// <summary>What Beth is offering: 8 units for $640.</summary>
    private const int Order = 8;

    private const float Offered = 640f;

    /// <summary>What the scenario says she would still take, and how likely.</summary>
    private const float Counter = 760f;

    private const float NinetyPerCent = 0.9f;

    /// <summary>10:15 on day twelve, which is where the key comes from.</summary>
    private static readonly string BethsContract =
        ContractKey.ForOffer("beth_penn", elapsedDays: 12, timeOfDay: 1015);

    private static PendingOffer BethTexts() => new(
        BethsContract, "Beth Penn", hasOfferedContract: true, alreadyOnADeal: false);

    /// <summary>
    /// A customer for whom the scenario's sentence is true: $760 is the most she
    /// would take at ninety percent, and above it she stops quickly.
    /// </summary>
    private static Func<int, float, float> BethWithACliff() =>
        AnEveningOfPlay.ACustomerWhoFallsAway(
            certainUpTo: Offered, anchorTotal: Counter, anchorChance: NinetyPerCent, zeroAt: 800f);

    /// <summary>
    /// The same sentence is true of this one too, and she is not a cliff: her
    /// chance falls away gently, so there is more money above $760 than there is
    /// at it, at a chance the player's floor does not allow.
    /// </summary>
    private static Func<int, float, float> BethWithASlope() =>
        AnEveningOfPlay.ACustomerWhoFallsAway(
            certainUpTo: Offered, anchorTotal: Counter, anchorChance: NinetyPerCent, zeroAt: 1840f);

    /// <summary>
    /// Steps 1 to 3: the text arrives, the curve is drawn, the counter goes out
    /// once and Beth accepts.
    /// </summary>
    [Fact]
    public void The_counter_is_worked_out_without_contacting_her_and_sent_once()
    {
        TheScenarioFile.Says(Scenario, "she wants **8 OG Kush for $640**");
        TheScenarioFile.Says(Scenario, "she would still say yes to\n   **$760** with a 90% chance. It sends that, once.");
        TheScenarioFile.Says(Scenario, "Dealcraft works out, without contacting her");

        var claims = new ContractClaimRegistry();

        CounterofferDecision eligible = CounterofferGate.Consider(
            BethTexts(), ServerAuthority.Held, automationOn: true);
        Assert.Equal(CounterofferOutcome.Claim, eligible.Outcome);

        // "without contacting her": every probe is a local read of the chance,
        // and the one thing spent is the counter-offer itself.
        Negotiation found = NegotiationSearch.For(
            AnEveningOfPlay.TheCounterofferScreen, Order, ListedPrice, NinetyPerCent, BethWithACliff());

        Assert.Equal(Order, found.Planned.Quantity);
        Assert.Equal(Counter, found.Planned.TotalPrice);
        Assert.Equal(NinetyPerCent, found.Chance, 3);

        CounterofferDecision send = CounterofferGate.Send(
            claims.Claim(BethsContract),
            found.Planned,
            found.Chance,
            Offered,
            floor: NinetyPerCent);

        Assert.Equal(CounterofferOutcome.Send, send.Outcome);
        Assert.Equal(Counter, send.TotalPrice);

        // Once. The claim is what makes it once, and the next sweep meets it.
        CounterofferDecision again = CounterofferGate.Send(
            claims.Claim(BethsContract), found.Planned, found.Chance, Offered, NinetyPerCent);

        Assert.Equal(CounterofferOutcome.Skip, again.Outcome);
        Assert.Contains("already claimed", again.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    /// <b>And it happens for both Beths.</b> The scenario names a single point on
    /// her curve — $760 at ninety percent — and for a customer who falls away
    /// gently there is more money above it at less confidence. The player's floor
    /// goes into the search, so those rungs are skipped before the best is chosen
    /// and what is left is the $760 the scenario names.
    /// </summary>
    [Fact]
    public void Both_Beths_are_sent_eight_at_seven_hundred_and_sixty()
    {
        TheScenarioFile.Says(Scenario, "*Never offer below this chance*: 90%, the default");

        Assert.Equal(NinetyPerCent, new AdvisorSettings().AcceptanceProbabilityThreshold);

        foreach (Func<int, float, float> beth in new[] { BethWithACliff(), BethWithASlope() })
        {
            // The scenario's premise holds for each of them, to the penny.
            Assert.Equal(NinetyPerCent, beth(Order, Counter), 3);

            Negotiation found = NegotiationSearch.For(
                AnEveningOfPlay.TheCounterofferScreen, Order, ListedPrice, NinetyPerCent, beth);

            CounterofferDecision send = CounterofferGate.Send(
                new ContractClaimRegistry().Claim(BethsContract),
                found.Planned,
                found.Chance,
                Offered,
                floor: NinetyPerCent);

            Assert.Equal(CounterofferOutcome.Send, send.Outcome);
            Assert.Equal(Order, send.Quantity);
            Assert.Equal(Counter, send.TotalPrice);
        }
    }

    /// <summary>
    /// Step 4: the deal is set for the afternoon, because that is the next
    /// window the player allows that the game is offering. Not a turn.
    /// </summary>
    [Fact]
    public void The_deal_is_set_for_the_next_allowed_window_the_game_is_offering()
    {
        TheScenarioFile.Says(
            Scenario,
            "*Automated accepting into the times I allow* — Morning ✅ Afternoon ✅ Night ☐ Late Night ☐");
        TheScenarioFile.Says(
            Scenario,
            "The deal is set for the **afternoon** — the next window I allow that the game\n   is offering. Not \"the one whose turn it was\": there is no turn.");

        DealWindowSet allowed = AnEveningOfPlay.Allowing(DealWindow.Morning, DealWindow.Afternoon);

        // 10:15 in the morning: under two hours of the morning window are left,
        // so the game has greyed it out and is offering the three that have not
        // started.
        var onOffer = new[] { DealWindow.Afternoon, DealWindow.Night, DealWindow.LateNight };

        // ...and the clock is inside Morning, which is where the walk begins.
        const DealWindow now = DealWindow.Morning;

        ScheduleDecision eligible = DealScheduler.Consider(
            BethTexts(), ServerAuthority.Held, automationOn: !allowed.AllowsNothing);
        Assert.Equal(ScheduleOutcome.Claim, eligible.Outcome);

        var rotation = new DealWindowRotation();
        ScheduleDecision chosen = DealScheduler.ChooseWindow(
            new ContractClaimRegistry().Claim(BethsContract), allowed, onOffer, now, rotation);

        Assert.Equal(ScheduleOutcome.Schedule, chosen.Outcome);
        Assert.Equal(DealWindow.Afternoon, chosen.Window);
        Assert.Equal("Afternoon is the next window you allow today", chosen.Reason);

        // "There is no turn": asking again gives the same window, not the next
        // one round. DealWindowRotation holds no state at all.
        Assert.Equal(DealWindow.Afternoon, rotation.Choose(allowed, onOffer, now).Window);
        Assert.Equal(DealWindow.Afternoon, rotation.Choose(allowed, onOffer, now).Window);
    }

    /// <summary>
    /// Steps 5 and 6: at 4:30pm, with eight packaged OG Kush in their pockets, the
    /// player presses E on her and the right eight leave them.
    /// </summary>
    /// <remarks>
    /// That it happens before her dialogue opens is the patch being a prefix on
    /// the method that opens it, which only the adapter's source can show here.
    /// </remarks>
    [Fact]
    public void Eight_packaged_units_leave_the_pockets_and_the_handover_is_valid()
    {
        TheScenarioFile.Says(Scenario, "I walk to her with 8 packaged OG Kush in my pockets");
        TheScenarioFile.Says(Scenario, "I press E on her. The deal completes before her dialogue opens");
        TheScenarioFile.Says(Scenario, "the right 8 leave my pockets");

        var request = new DeliveryRequest(
            "ogkush",
            RequestedQuality: QualityTier.Standard,
            RequestedQuantity: Order,
            ContractPayment: Counter,
            CustomerStandard: QualityTier.Standard);

        // Eight baggies of the grade the contract asked for. Four packages is
        // all a handover holds, so they are two jars and two baggies rather
        // than eight of anything.
        var pockets = new List<CarriedLot>
        {
            new(QualityTier.Standard, unitsPerPackage: 3, packages: 2),
            new(QualityTier.Standard, unitsPerPackage: 1, packages: 2),
        };

        GradePlan plan = GradeChoice.Plan(
            request, pockets, GradeReach.Exactly, out PackageFill fill);

        Assert.True(plan.CanDeliver);
        Assert.Equal(QualityTier.Standard, plan.ChosenQuality);
        Assert.Equal(Order, plan.ChosenUnits);

        // "the right 8": exactly the order, nothing given away.
        Assert.Equal(Order, fill.Units);
        Assert.Equal(4, fill.Packages);

        HandoverDecision decision = HandoverGate.Decide(new HandoverSituation(
            CustomerName: "Beth Penn",
            ContractKey: BethsContract,
            CanReachTheServer: true,
            AutomationEnabled: true,
            IsReadyForHandover: true,
            IsHandoverChoiceValid: true,
            HandoverChoiceInvalidReason: string.Empty,

            // Step 6 is the player talking to Beth Penn, which is what the
            // default answer asks for.
            Place: HandoverPlace.WhenITalkToThem,
            TheyOpenedTheDialogue: true));

        Assert.Equal(HandoverAction.HandOver, decision.Action);

        Assert.Contains(
            "prefix: new HarmonyMethod(",
            AdapterSource.Read("HandoverDialoguePatches.cs"),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Step 7: $760 lands. The delivery is exactly what was ordered, at the
    /// grade that was ordered, so the mod's own arithmetic predicts no bonus and
    /// the money is the contract's payment.
    /// </summary>
    [Fact]
    public void Seven_hundred_and_sixty_lands()
    {
        TheScenarioFile.Says(Scenario, "**$760 lands.**");

        HandoverPrediction predicted = HandoverPrediction.Of(
            payment: Counter,
            requestedUnits: Order,
            deliveredUnits: Order,
            satisfaction: 1f,
            qualityTiers: 0f,
            curfewActive: false,
            withinQuickWindow: false,
            rainy: 0f);

        Assert.True(predicted.IsComplete);
        Assert.Equal(0f, predicted.Total);

        var row = new HandoverLedgerRow
        {
            CustomerName = "Beth Penn",
            ContractKey = BethsContract,
            HandoverByPlayer = false,
            ContractPayment = Counter,
            TotalPayment = Counter,
            DeliveredUnits = Order,
            QualityTiers = 0f,
            Prediction = predicted,
        };

        Assert.Equal(Counter, row.TotalPayment);
        Assert.Equal(0f, row.MeasuredBonusTotal);
        Assert.Contains("\"total_payment\":760", row.ToJson(), StringComparison.Ordinal);
    }

    /// <summary>
    /// "If Beth says no": nothing else is sent, and Dealcraft does not try a
    /// second price.
    /// </summary>
    [Fact]
    public void If_she_says_no_nothing_else_is_sent()
    {
        TheScenarioFile.Says(Scenario, "Nothing else is sent. She is left alone for that offer");
        TheScenarioFile.Says(Scenario, "I\nam not asked again and Dealcraft does not try a second price.");

        // A refused counter leaves the game's own flag set, which survives a
        // reload where the claim registry does not.
        var afterARefusal = new PendingOffer(
            BethsContract, "Beth Penn",
            hasOfferedContract: true, alreadyOnADeal: false, alreadyCountered: true);

        CounterofferDecision decision = CounterofferGate.Consider(
            afterARefusal, ServerAuthority.Held, automationOn: true);

        Assert.Equal(CounterofferOutcome.Skip, decision.Outcome);
        Assert.Equal("Beth Penn's offer has already been countered once", decision.Reason);
    }

    /// <summary>
    /// The record the scenario would have written. A played scenario is checked
    /// against these lines, so their shape is part of the interface.
    /// </summary>
    [Fact]
    public void The_record_carries_the_counter_and_the_window_and_the_handover()
    {
        var lines = new List<string>();
        var recorder = new DebugRecorder(line =>
        {
            lines.Add(line);
            return true;
        });

        Negotiation found = NegotiationSearch.For(
            AnEveningOfPlay.TheCounterofferScreen, Order, ListedPrice, NinetyPerCent, BethWithACliff());

        CounterofferDecision send = CounterofferGate.Send(
            new ContractClaimRegistry().Claim(BethsContract),
            found.Planned, found.Chance, Offered, NinetyPerCent);

        recorder.Record(DebugRow.Negotiation(
            send.Outcome.ToString(), acted: true, send.Reason, "Beth Penn", BethsContract,
            "ogkush", found.Planned.Quantity, found.Planned.TotalPrice, found.Chance, Offered));

        recorder.Record(DebugRow.Scheduling(
            ScheduleOutcome.Schedule.ToString(), acted: true,
            "Afternoon is the next window you allow today", "Beth Penn", BethsContract,
            DealWindowName.Of(DealWindow.Afternoon)));

        recorder.Record(DebugRow.Handover(
            HandoverAction.HandOver.ToString(), acted: true,
            "Beth Penn is at the deal location, inside the window, and the game calls the handover valid",
            "Beth Penn", BethsContract, "ogkush",
            QualityTier.Standard, packages: 4, units: Order, contractPayment: Counter));

        Assert.Equal(3, lines.Count);

        Assert.Contains("\"decision\":\"negotiation\"", lines[0], StringComparison.Ordinal);
        Assert.Contains("\"price\":760", lines[0], StringComparison.Ordinal);
        Assert.Contains("\"offered_payment\":640", lines[0], StringComparison.Ordinal);
        Assert.Contains("\"quantity\":8", lines[0], StringComparison.Ordinal);

        Assert.Contains("\"decision\":\"scheduling\"", lines[1], StringComparison.Ordinal);
        Assert.Contains("\"window\":\"Afternoon\"", lines[1], StringComparison.Ordinal);

        Assert.Contains("\"decision\":\"handover\"", lines[2], StringComparison.Ordinal);
        Assert.Contains("\"units\":8", lines[2], StringComparison.Ordinal);
        Assert.Contains("\"contract_payment\":760", lines[2], StringComparison.Ordinal);
    }

    /// <summary>
    /// "What I must be able to see" is one line of the log, and it carries the
    /// figures the scenario names. Read as text because the line is written on
    /// the far side of the seam.
    /// </summary>
    [Fact]
    public void The_log_says_what_she_was_countered_with()
    {
        TheScenarioFile.Says(
            Scenario,
            "The log says `Beth Penn: countered with 8 …`, with the price it sent, the $640 she offered "
            + "and my listed price.");

        string loop = AdapterSource.Read("CounterofferLoop.cs");

        Assert.Contains(
            "_log($\"{who}: countered with {decision.Quantity} of ", loop, StringComparison.Ordinal);
        Assert.Contains("(offered {GameMoney.Rounded(offered.Payment)}", loop, StringComparison.Ordinal);
        Assert.Contains("your listed price is {GameMoney.Rounded(", loop, StringComparison.Ordinal);
    }

    /// <summary>
    /// The switches the scenario names are the page's own answers, by the words
    /// the page draws them in.
    /// </summary>
    [Fact]
    public void The_settings_are_named_the_way_the_page_names_them()
    {
        AutomationForm page = AFullyConfiguredPage.Of(
            new AdvisorSettings { AutoCounterOffer = true, AutoHandover = true },
            AnEveningOfPlay.Allowing(DealWindow.Morning, DealWindow.Afternoon));

        foreach (string answer in new[]
        {
            "Automated accepting into the times I allow",
            "Automated handling of customer requests",
            "Automated handover when I talk to them",
        })
        {
            TheScenarioFile.Says(Scenario, $"*{answer}*");
            Assert.Contains(page.Blocks, block => block.Rows.Any(row => row.Text == answer && row.Chosen));
        }

        FormRow floor = Assert.Single(
            page.Blocks.SelectMany(block => block.Rows), row => row.Kind == FormRowKind.Stepper);

        TheScenarioFile.Says(Scenario, $"*{floor.Text}*: {floor.Value}, the default");
    }
}

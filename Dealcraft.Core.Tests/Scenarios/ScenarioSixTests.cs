using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Dealcraft.Core.Tests.Scenarios;

/// <summary>
/// Scenario 6: the price that costs customers without ever producing a refusal.
/// </summary>
/// <remarks>
/// The price goes into the game's own price app and the argument for it into the
/// log. What it cost before is nowhere in the game: who was priced out is worked
/// out here and shown by nothing.
/// </remarks>
[Drives(6, "A price that has quietly cost me customers")]
public class ScenarioSixTests
{
    private const int Scenario = 6;

    private const float Listed = 52f;

    private const float Suggested = 41f;

    private const float Clears = 41f;

    /// <summary>
    /// Fourteen customers who could order OG Kush, each with the ceiling the
    /// curve found for them and the size the game says they would order.
    /// </summary>
    /// <remarks>
    /// The ceilings are the scenario's own data rather than a guess: three of
    /// them sit under $52 and all fourteen sit at or above $41, which is all the
    /// scenario says about them.
    /// </remarks>
    private static IReadOnlyList<ProductCandidate> Fourteen()
    {
        float[] ceilings = { 41, 44, 48, 52, 55, 60, 65, 70, 75, 80, 85, 90, 95, 100 };

        return ceilings
            .Select((ceiling, index) => new ProductCandidate(
                customerName: $"customer {index + 1}",
                orderQuantity: 10,
                highestAcceptableTotal: ceiling * 10f,
                appeal: 0f))
            .ToArray();
    }

    /// <summary>
    /// Step 3: three of the fourteen cannot afford a unit at $52, so they never
    /// text at all.
    /// </summary>
    [Fact]
    public void Three_of_fourteen_are_priced_out_at_fifty_two()
    {
        TheScenarioFile.Says(Scenario, "Three of my fourteen customers go quiet at $52");

        IReadOnlyList<ProductCandidate> roster = Fourteen();

        ListedPricePoint atFiftyTwo = PricingRecommendation.At(Listed, roster);

        Assert.Equal(14, roster.Count);
        Assert.Equal(11, atFiftyTwo.CustomersReached);
        Assert.Equal(3, roster.Count - atFiftyTwo.CustomersReached);
    }

    /// <summary>
    /// Step 4: drop the price to $41 and nobody is priced out.
    /// </summary>
    [Fact]
    public void At_forty_one_nobody_is_priced_out()
    {
        TheScenarioFile.Says(Scenario, "At $41 nobody is priced out.");

        IReadOnlyList<ProductCandidate> roster = Fourteen();

        ListedPricePoint atFortyOne = PricingRecommendation.At(Clears, roster);

        Assert.Equal(roster.Count, atFortyOne.CustomersReached);
        Assert.Equal(0, roster.Count - atFortyOne.CustomersReached);
    }

    /// <summary>
    /// What the mod settles on is the price that clears everybody.
    /// </summary>
    [Fact]
    public void The_suggested_price_is_the_highest_at_which_nobody_goes_quiet()
    {
        TheScenarioFile.Says(Scenario, "The suggestion is the highest price at which nobody goes quiet.");

        PricingRecommendation best = PricingRecommendation.Best(Fourteen());

        Assert.True(best.Available);
        Assert.Equal(Suggested, best.PricePerUnit);

        // "clears": the cheapest rung of the ladder, which is the lowest ceiling
        // anybody has and therefore the price nobody is priced out of.
        ListedPricePoint cheapest = best.Points[0];
        Assert.Equal(Clears, cheapest.PricePerUnit);
        Assert.Equal(14, cheapest.CustomersReached);

        // The price cancels out of what a customer pays, so a dearer rung takes
        // no more money and the rung that keeps the whole roster wins.
        Assert.Equal(14, best.CustomersReached);
        Assert.Equal(cheapest.PricePerUnit, best.PricePerUnit);
    }

    /// <summary>
    /// Step 2: it writes $41, and the log says so in the sentence the decision
    /// argues it in.
    /// </summary>
    [Fact]
    public void It_writes_forty_one_and_the_log_says_what_became_of_the_price()
    {
        TheScenarioFile.Says(Scenario, "Dealcraft writes **$41** into the game's own price app");

        ListedPriceDecision maintained = ListedPriceDecision.For(
            maintaining: true, "OG Kush", Listed, PricingRecommendation.Best(Fourteen()));

        Assert.Equal(ListedPriceOutcome.Write, maintained.Outcome);
        Assert.Equal(Suggested, maintained.Price);

        // The weekly figure is this roster's, so the scenario leaves it open.
        TheScenarioFile.Says(
            Scenario, $"the log says `{maintained.Reason.Replace("$5740", "…", StringComparison.Ordinal)} …`");

        string pass = AdapterSource.Read("ListedPricePass.cs");
        Assert.Contains("valuation.Explaining(decision.Reason)", pass, StringComparison.Ordinal);
        Assert.Contains("_log(reason);", pass, StringComparison.Ordinal);
    }

    /// <summary>The switch the scenario names is the block's automated answer.</summary>
    [Fact]
    public void The_setting_is_named_the_way_the_page_names_it()
    {
        AutomationForm page = AFullyConfiguredPage.Of(
            new AdvisorSettings(), new DealWindowSet(), maintainingPrices: true);

        AutomationBlock listed = Assert.Single(page.Blocks, block => block.Title == "LISTED PRICE");
        FormRow chosen = Assert.Single(listed.Rows, row => row.Chosen);

        TheScenarioFile.Says(Scenario, $"Listed price: *{chosen.Text}*");
    }

    /// <summary>
    /// On <i>Manual</i> the price is the player's and Dealcraft writes nothing, so
    /// nothing in the game names who was priced out — the app included.
    /// </summary>
    [Fact]
    public void On_manual_nothing_names_the_customers_it_priced_out()
    {
        TheScenarioFile.Says(Scenario, $"On *{TwoAnswers.TheGamesOwnBehaviour}* the price app shows the price I set");
        TheScenarioFile.Says(Scenario, "nothing in the game names the customers it priced out");

        ListedPriceDecision manual = ListedPriceDecision.For(
            maintaining: false, "OG Kush", Listed, PricingRecommendation.Best(Fourteen()));

        Assert.Equal(ListedPriceOutcome.LeaveAlone, manual.Outcome);

        AutomationForm page = AFullyConfiguredPage.Of(new AdvisorSettings(), new DealWindowSet());

        Assert.DoesNotContain(page.Blocks.SelectMany(block => block.Rows), row =>
            row.Text.Contains("priced out", StringComparison.OrdinalIgnoreCase)
            || row.Value.Contains("priced out", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("LIST IT AT\"", AdapterSource.ReadAll(), StringComparison.Ordinal);
    }

    /// <summary>
    /// And the record row carries both prices and the sentence that argued the
    /// move.
    /// </summary>
    [Fact]
    public void The_record_carries_both_prices_and_the_reason()
    {
        var lines = new List<string>();
        var recorder = new DebugRecorder(line =>
        {
            lines.Add(line);
            return true;
        });

        ListedPriceDecision decision = ListedPriceDecision.For(
            maintaining: true, "OG Kush", Listed, PricingRecommendation.Best(Fourteen()));

        recorder.Record(DebugRow.ListedPrice(
            decision.Outcome.ToString(), acted: true, decision.Reason,
            "ogkush", oldPrice: Listed, newPrice: decision.Price));

        string row = Assert.Single(lines);

        Assert.Contains("\"decision\":\"listed_price\"", row, StringComparison.Ordinal);
        Assert.Contains("\"old_price\":52", row, StringComparison.Ordinal);
        Assert.Contains("\"new_price\":41", row, StringComparison.Ordinal);
        Assert.Contains("14 of your customers still clear", row, StringComparison.Ordinal);
    }
}

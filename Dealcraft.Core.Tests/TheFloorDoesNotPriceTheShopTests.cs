using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Dealcraft.Core.Tests;

/// <summary>
/// The chance floor is the counteroffer's and nothing else's: moving it does
/// not move a listed price.
/// </summary>
/// <remarks>
/// <para>
/// <c>Never offer below this chance</c> holds back a counter the player thinks
/// too risky. The listed price is where a customer stops ordering, and the game
/// decides that from their enjoyment and the market value without asking how
/// likely an offer is to be taken. A listed-price path that read the floor
/// would let a player who raised it to be careful lower their shop prices, and
/// at 100% switch listed-price maintenance off altogether.
/// </para>
/// <para>
/// The adapter is an Il2Cpp file no test can run, so the path is guarded as
/// text: the floor has no way in.
/// </para>
/// </remarks>
public class TheFloorDoesNotPriceTheShopTests
{
    /// <summary>
    /// The counteroffer loop reads it and the preferences declare it. A third
    /// reader is a decision, not a convenience.
    /// </summary>
    [Fact]
    public void Only_the_counteroffer_and_the_preferences_read_the_chance_floor()
    {
        string[] readers = AdapterSource.Files()
            .Where(path => File.ReadAllText(path).Contains(ChanceFloor.Key, StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(AdapterSource.Directory, path))
            .ToArray();

        Assert.Equal(new[] { "CounterofferLoop.cs", "ModSettings.cs" }, readers);
    }

    /// <summary>
    /// The listed-price pass, the reading it prices from and the feature that
    /// feeds it carry no settings at all, so no value of the floor can reach a
    /// recommendation.
    /// </summary>
    [Theory]
    [InlineData("ListedPricePass.cs")]
    [InlineData("ProductValuationReader.cs")]
    [InlineData("Features/PriceMaintenanceFeature.cs")]
    public void Moving_the_floor_cannot_reach_a_listed_price(string file)
    {
        string source = AdapterSource.Read(file);

        Assert.DoesNotContain("AcceptanceProbabilityThreshold", source);
        Assert.DoesNotContain("AdvisorSettings", source);
        Assert.DoesNotContain("Settings()", source);
        Assert.DoesNotContain("OfferAcceptance", source);
    }

    /// <summary>
    /// The case that used to switch the feature off: at a floor of 100% every
    /// probed ceiling came back as zero and nothing could be priced. The
    /// ceilings are appeal cliffs now, which no floor touches, and the price is
    /// still written.
    /// </summary>
    [Fact]
    public void At_a_floor_of_100_percent_a_listed_price_is_still_recommended()
    {
        var roster = new[]
        {
            new ProductCandidate("Beth Penn", 60f, 0.8f),
            new ProductCandidate("Chloe Bowers", 45f, 0.6f),
        };

        var zeroed = roster
            .Select(candidate => new ProductCandidate(candidate.CustomerName, 0f, candidate.Appeal))
            .ToArray();

        ListedPriceDecision priced = ListedPriceDecision.For(
            maintaining: true, "Green Crack", 30f, PricingRecommendation.Best(roster, 40f));

        ListedPriceDecision probed = ListedPriceDecision.For(
            maintaining: true, "Green Crack", 30f, PricingRecommendation.Best(zeroed, 40f));

        Assert.Equal(ListedPriceOutcome.Write, priced.Outcome);
        Assert.Equal(45f, priced.Price);
        Assert.Equal(ListedPriceOutcome.CannotCompute, probed.Outcome);
    }
}

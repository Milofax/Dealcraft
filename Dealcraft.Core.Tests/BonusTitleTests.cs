using Xunit;

namespace Dealcraft.Core.Tests;

/// <summary>
/// The titles of the handover ledger. Rows already on disk carry them, and the
/// ledger is read by grouping rows of one title.
/// </summary>
public class BonusTitleTests
{
    [Theory]
    [InlineData("Curfew", "Curfew Bonus")]
    [InlineData("Generosity", "Generosity Bonus")]
    [InlineData("ExceededQuality", "Exceeded Quality Bonus")]
    [InlineData("QuickDelivery", "Quick Delivery Bonus")]
    [InlineData("Rainy", "Rainy Bonus")]
    public void Each_kind_of_bonus_keeps_the_title_older_rows_carry(string typeName, string title)
    {
        Assert.Equal(title, BonusTitle.Of(typeName));
    }

    [Fact]
    public void A_kind_this_build_does_not_know_keeps_its_own_name()
    {
        Assert.Equal("Loyalty", BonusTitle.Of("Loyalty"));
    }
}

using System;
using Dealcraft.Core;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Economy;
using Il2CppScheduleOne.Product;

namespace Dealcraft;

/// <summary>
/// Reads what a product is worth to the player's customers. Every figure
/// comes from the game: what each unlocked customer makes of it from
/// <c>Customer.GetProductEnjoyment</c>, and the price above which they stop
/// ordering it, from the game's own appeal scoring (<c>CliffFor</c>).
/// Nothing is written back.
/// </summary>
/// <remarks>
/// No acceptance chance and no setting enters a reading. The chance floor
/// belongs to the counteroffer; whether a customer orders at a listed price
/// is decided by the game without asking how likely an offer is to be taken.
/// </remarks>
internal static class ProductValuationReader
{
    /// <summary>
    /// Ask the game what this product is worth, customers and all. A product
    /// read while the world is still coming up yields an unavailable reading,
    /// never a half-invented one.
    /// </summary>
    /// <remarks>
    /// There used to be a second entry point, <c>Summarise</c>, which read the
    /// properties and asked no customer — the cheap reading a master-list row
    /// was built from. The master list was deleted with the Products tab and
    /// nothing called it again, so it is gone and the customers are no longer
    /// optional.
    /// </remarks>
    public static ProductValuation Read(ProductDefinition product)
    {
        // Taken before anything else and kept outside the try, so that a reading
        // the game breaks off still says which product it was about. It used to
        // not, and four of the owner's sessions recorded the same anonymous
        // failure as a result.
        string productId = string.Empty;
        string productName = string.Empty;

        try
        {
            if (product == null)
            {
                return ProductValuation.Unavailable("the product is gone");
            }

            productId = product.ID ?? string.Empty;
            productName = product.Name ?? productId;

            var valuation = new ProductValuation
            {
                Available = true,
                ProductId = productId,
                ProductName = productName,
                BasePrice = product.BasePrice,
                MarketValue = product.MarketValue,
                AskingPrice = AskingPrice(product),
            };

            ReadCustomers(product, valuation);

            return valuation;
        }
        catch (Exception error)
        {
            // Reading a destroyed Il2Cpp object throws rather than returning
            // null, so the whole reading is abandoned instead of half-filled.
            return ProductValuation.Unavailable(
                $"the game broke off the reading ({error.Message})", productId, productName);
        }
    }

    /// <summary>
    /// What the player lists the product at. <c>GetPrice</c> is an instance
    /// method, so before a save is loaded there is no price to read and the
    /// definition's own market value stands in.
    /// </summary>
    /// <remarks>
    /// Shared with <see cref="CounterofferSearch"/>, which never counters below
    /// the listed price. One reader, so the price the listed-price pass compares
    /// against and the floor a counter holds to cannot be different numbers.
    /// </remarks>
    public static float AskingPrice(ProductDefinition product)
    {
        if (!NetworkSingleton<ProductManager>.InstanceExists)
        {
            return product.MarketValue;
        }

        ProductManager manager = NetworkSingleton<ProductManager>.Instance;
        return manager != null ? manager.GetPrice(product) : product.MarketValue;
    }

    /// <summary>
    /// Everyone the player knows: what they make of the product, and the price
    /// above which they stop ordering it. Nobody is left out, because a customer
    /// the price was not worked out for can go quiet at it without a word.
    /// </summary>
    private static void ReadCustomers(ProductDefinition product, ProductValuation valuation)
    {
        Il2CppSystem.Collections.Generic.List<Customer> customers = Customer.UnlockedCustomers;
        if (customers is null)
        {
            return;
        }

        for (int i = 0; i < customers.Count; i++)
        {
            Customer customer = customers[i];
            if (customer == null)
            {
                continue;
            }

            float appeal = customer.GetProductEnjoyment(product);
            valuation.OverallAppeals.Add(appeal);

            valuation.Candidates.Add(new ProductCandidate(
                CustomerName(customer),
                CliffFor(appeal, product.MarketValue),
                appeal));
        }
    }

    /// <summary>
    /// The highest price at which this customer would still order this product
    /// at all.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>Customer.GetWeightedRandomProduct</c> scores every
    /// product a customer could order with
    /// <c>appeal = enjoyment + 1 - clamp(listedPrice / MarketValue, 0, 2)</c>,
    /// and <c>Customer.TryGenerateContract</c> abandons the
    /// contract when the winner's appeal is under
    /// <c>Customer.MIN_ORDER_APPEAL</c>. Rearranged, the customer goes quiet
    /// above <c>(enjoyment + 1 - MIN_ORDER_APPEAL) x MarketValue</c>.
    /// </para>
    /// <para>
    /// <b>No order size appears in it, and that is the finding.</b> This used to
    /// bisect the game's acceptance chance over a price range built from
    /// <c>GetOrderableProductsWithQuantities</c>, which answers
    /// <c>int.MaxValue</c> for a customer with no dealer — honestly, meaning "no
    /// dealer limits this order". The listed price never needed that figure:
    /// what a customer pays is <c>scalar x price x quantity</c> while the
    /// quantity is <c>scalar x budget / price</c>, so the price cancels out of
    /// the money altogether and decides only whether they order.
    /// </para>
    /// <para>
    /// The clamp at 2 in the game's own expression is why this cannot answer
    /// above <c>2 x MarketValue</c>: past that the appeal stops falling, so a
    /// customer who is still silent there is silent for want of enjoyment
    /// rather than for the price, and no price brings them back.
    /// </para>
    /// </remarks>
    private static float CliffFor(float enjoyment, float marketValue)
    {
        if (marketValue <= 0f)
        {
            return 0f;
        }

        float ratio = enjoyment + 1f - Customer.MIN_ORDER_APPEAL;

        // The game clamps the ratio it subtracts, so nothing above twice the
        // market value is reachable and nothing below zero is meaningful.
        if (ratio > 2f)
        {
            ratio = 2f;
        }

        return ratio <= 0f ? 0f : ratio * marketValue;
    }

    private static string CustomerName(Customer customer)
    {
        Il2CppScheduleOne.NPCs.NPC npc = customer.NPC;
        return npc != null ? npc.LongDisplayName ?? string.Empty : string.Empty;
    }
}

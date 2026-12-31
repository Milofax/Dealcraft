using System;
using System.Linq;
using Xunit;

namespace Dealcraft.Core.Tests;

/// <summary>
/// Faults of the Il2Cpp adapter that nothing reports while the game runs: a
/// control that shows what was pressed instead of what is stored, an offer the
/// automation takes although the player has it open, half a ledger row, an icon
/// made again in every scene.
/// </summary>
/// <remarks>
/// The adapter is read as text for the reason <see cref="AdapterSource"/> gives:
/// this is about code on the far side of the seam, which no test here may call.
/// </remarks>
public class QuietFaultsTests
{
    /// <summary>
    /// A refused write and one that throws both reach the redraw: between the
    /// writes and the redraw there is no way out of the method.
    /// </summary>
    [Fact]
    public void The_page_is_redrawn_after_a_write_that_was_refused_or_threw()
    {
        string wrote = Body("Phone/AppPageView.cs", "private bool Wrote(");
        int write = wrote.IndexOf("_write(change)", StringComparison.Ordinal);
        int caught = wrote.IndexOf("catch (Exception", StringComparison.Ordinal);
        int redraw = wrote.IndexOf("RepaintAutomation();", StringComparison.Ordinal);

        Assert.True(write >= 0 && caught > write && redraw > caught);
        Assert.Contains("try", wrote[..write], StringComparison.Ordinal);

        string onTheWay = wrote[write..redraw];
        Assert.DoesNotContain("return", onTheWay, StringComparison.Ordinal);
        Assert.DoesNotContain("throw", onTheWay, StringComparison.Ordinal);
        Assert.Contains("return written.Count > 0;", wrote[redraw..], StringComparison.Ordinal);
    }

    /// <summary>A tick, a stepper and a typed field all take that one path.</summary>
    [Theory]
    [InlineData("private bool PressSetting(")]
    [InlineData("private bool StepSetting(")]
    [InlineData("private bool TypeSetting(")]
    public void Every_control_writes_through_the_path_that_redraws(string control)
    {
        string source = Code("Phone/AppPageView.cs");
        int start = source.IndexOf(control, StringComparison.Ordinal);

        Assert.True(start >= 0);
        Assert.Contains("Wrote(", source[start..source.IndexOf(';', start)], StringComparison.Ordinal);
    }

    /// <summary>
    /// A finished handover tells this customer to stop asking for the goods, so
    /// the dialogue that is about to open does not offer the deal again.
    /// </summary>
    [Fact]
    public void A_finished_handover_ends_the_waiting_for_the_goods()
    {
        string source = Code("AutomaticHandover.cs");
        int handedOver = source.IndexOf("customer.ProcessHandover(", StringComparison.Ordinal);

        Assert.True(handedOver >= 0);
        Assert.Contains(
            "customer.SetIsAwaitingDelivery(false);", source[handedOver..], StringComparison.Ordinal);
    }

    /// <summary>
    /// An open counteroffer screen names its customer whatever is filled in.
    /// Asking for the product or the price would leave an offer to the automation
    /// that the player has already taken over.
    /// </summary>
    [Fact]
    public void An_open_counteroffer_screen_is_read_for_its_customer_only()
    {
        string look = Body("CounterofferScreen.cs", "public static Customer Look()");

        Assert.Contains("FindCustomerBehind(", look, StringComparison.Ordinal);
        Assert.DoesNotContain("product", look, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("price", look, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("quantity", look, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Negotiating and accepting are two passes with a claim registry each, so
    /// each has to lock the customer for itself. The only ways out before the lock
    /// are that no customer was named and that the offer has no key.
    /// </summary>
    [Theory]
    [InlineData("CounterofferLoop.cs")]
    [InlineData("DealSchedulingLoop.cs")]
    public void Both_passes_lock_whatever_customer_the_open_screen_names(string file)
    {
        string body = Body(file, "private void LockOutWhateverAPlayerHasOpen()");
        int look = body.IndexOf("Customer customer = CounterofferScreen.Look();", StringComparison.Ordinal);
        int locked = body.IndexOf("_claims.NoteHumanInteraction(key);", StringComparison.Ordinal);

        Assert.True(look >= 0 && locked > look);

        string between = body[look..locked];
        Assert.Contains("if (customer == null)", between, StringComparison.Ordinal);
        Assert.Contains("OfferedContractKey.Of(customer)", between, StringComparison.Ordinal);
        Assert.Contains("if (string.IsNullOrWhiteSpace(key))", between, StringComparison.Ordinal);
        Assert.Equal(2, between.Split("return;").Length - 1);
    }

    /// <summary>
    /// The first patch records through <c>_ledger</c>, so with only that one on it
    /// has to find nothing there.
    /// </summary>
    [Fact]
    public void The_ledger_listens_only_once_both_patches_are_on()
    {
        string install = Body("HandoverLedgerPatches.cs", "public static string Install(");

        Assert.Equal(2, install.Split("harmony.Patch(").Length - 1);
        Assert.Equal(1, install.Split("_ledger = ").Length - 1);
        Assert.True(
            install.IndexOf("_ledger = ", StringComparison.Ordinal)
                > install.LastIndexOf("harmony.Patch(", StringComparison.Ordinal));
    }

    /// <summary>
    /// Every scene with a phone gets a new copy of the app, and all of them share
    /// one icon: the texture outlives its scene, so a second one is only a leak.
    /// </summary>
    [Fact]
    public void The_app_icon_is_made_only_where_there_is_none()
    {
        string source = Code("Phone/PhoneApp.cs");
        int made = source.IndexOf("AppIconArt.CreateMonogram(", StringComparison.Ordinal);

        Assert.Equal(1, source.Split("AppIconArt.CreateMonogram(").Length - 1);
        Assert.EndsWith(
            "if (_ourIcon == null) { _ourIcon =",
            string.Join(' ', source[..made].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)),
            StringComparison.Ordinal);
        Assert.DoesNotContain("_ourIcon = null", source, StringComparison.Ordinal);
    }

    /// <summary>One source file without its comment lines.</summary>
    private static string Code(string file) => string.Join(
        '\n',
        AdapterSource.Read(file).Split('\n')
            .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));

    /// <summary>What stands between the braces of one method, without comments.</summary>
    private static string Body(string file, string signature)
    {
        string source = Code(file);
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"{file} has no '{signature}'");

        int open = source.IndexOf('{', start);
        int depth = 0;
        for (int i = open; i < source.Length; i++)
        {
            depth += source[i] == '{' ? 1 : source[i] == '}' ? -1 : 0;
            if (depth == 0)
            {
                return source[(open + 1)..i];
            }
        }

        throw new InvalidOperationException($"'{signature}' in {file} does not end");
    }
}

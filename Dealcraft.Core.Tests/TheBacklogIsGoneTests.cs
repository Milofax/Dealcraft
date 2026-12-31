using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Dealcraft.Core.Tests;

/// <summary>
/// There is no backlog pass. Not the switch — the whole feature.
/// </summary>
/// <remarks>
/// <para>
/// A switch called <c>Also accept the offers that were waiting</c> says nothing
/// to a player, and it would be the feature's only one: without it the pass is
/// code that nothing can ever reach.
/// </para>
/// <para>
/// A key the interface cannot account for is a defect, and a whole feature the
/// interface cannot account for is that defect in large. So the feature is gone
/// and not only its switch. If the behaviour is ever wanted without the choice,
/// it comes back running unconditionally under scheduling — but it comes back
/// on a decision, which is why this is a test.
/// </para>
/// </remarks>
public class TheBacklogIsGoneTests
{
    /// <summary>The model the pass was built out of, by type.</summary>
    [Fact]
    public void Nothing_in_the_core_is_a_backlog()
    {
        string[] gone =
        {
            "OfferBacklog", "BacklogOffer", "BacklogOrder", "BacklogReport",
            "BacklogBudget", "BacklogCatalog", "BacklogPhase",
        };

        Assert.DoesNotContain(
            gone, name => typeof(AutomationForm).Assembly.GetType($"Dealcraft.Core.{name}") is not null);
    }

    /// <summary>
    /// And the pass, its feature and its configuration, by file — because
    /// somebody reading a stack trace restores a class and somebody who thinks
    /// the page looks thin restores a file.
    /// </summary>
    [Fact]
    public void No_file_of_the_backlog_pass_is_in_the_adapter()
    {
        string[] gone = { "OfferBacklogPass", "OfferBacklogFeature", "BacklogConfiguration" };

        IEnumerable<string> files = AdapterSource.Files()
            .Select(path => Path.GetFileNameWithoutExtension(path) ?? string.Empty);

        Assert.Empty(files.Intersect(gone, StringComparer.Ordinal));
    }

    /// <summary>
    /// The seams scheduling kept for it go too. <c>StandBy</c> held the sweep
    /// while the pass worked the offers oldest-first, and <c>Work</c> was the
    /// door it handed them through; with no caller, both are a way back in.
    /// </summary>
    [Fact]
    public void Scheduling_has_no_door_left_for_a_backlog_to_hand_offers_through()
    {
        string scheduling = AdapterSource.Read("DealSchedulingLoop.cs");

        Assert.DoesNotContain("StandBy", scheduling, StringComparison.Ordinal);
        Assert.DoesNotContain("public bool Work(", scheduling, StringComparison.Ordinal);
    }

    /// <summary>
    /// And the preferences file holds neither of its two entries. A file from
    /// an older install may hold both lines; they are not read, not rewritten
    /// and not warned about.
    /// </summary>
    [Fact]
    public void Neither_of_its_two_entries_is_in_the_preferences_file()
    {
        string adapter = AdapterSource.ReadAll();

        Assert.DoesNotContain("AutoWorkOfferBacklog", adapter, StringComparison.Ordinal);
        Assert.DoesNotContain("BacklogOffersPerTick", adapter, StringComparison.Ordinal);
    }
}

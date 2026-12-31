using System;
using System.Collections.Generic;
using Xunit;

namespace Dealcraft.Core.Tests.Scenarios;

/// <summary>
/// Scenario 4: what leaves the pockets when only the bigger packaging is in
/// them.
/// </summary>
/// <remarks>
/// The same two pockets under both answers to cutting: a bag that is exact with
/// whole packages is never cut, and only the jar alone tells the two apart.
/// </remarks>
[Drives(4, "Handing over when I only have the bigger packaging")]
public class ScenarioFourTests
{
    private const int Scenario = 4;

    /// <summary>"Chloe's contract asks for **4**."</summary>
    private const int Order = 4;

    /// <summary>Four baggies and one jar of five.</summary>
    private static IReadOnlyList<CarriedLot> FourBaggiesAndAJar() => new[]
    {
        new CarriedLot(QualityTier.Standard, unitsPerPackage: 1, packages: 4),
        new CarriedLot(QualityTier.Standard, unitsPerPackage: 5, packages: 1),
    };

    private static IReadOnlyList<CarriedLot> OnlyTheJar() =>
        new[] { new CarriedLot(QualityTier.Standard, unitsPerPackage: 5, packages: 1) };

    /// <summary>
    /// Case A: exactly four leave the pockets, as the four baggies.
    /// </summary>
    [Fact]
    public void The_four_baggies_go_and_exactly_four_leave_my_pockets()
    {
        TheScenarioFile.Says(Scenario, "Dealcraft hands over the **four baggies**. Exactly four leave my pockets.");

        GradeFill fill = PackagePlan.Choose(
            FourBaggiesAndAJar(), QualityTier.Standard, Order, GradeReach.Exactly, mayCut: false);

        Assert.True(fill.Covers);
        Assert.Equal(Order, fill.Units);

        // Four baggies out of the first lot, and the jar untouched.
        Assert.Equal(4, fill.Fill.From(0));
        Assert.Equal(0, fill.Fill.From(1));
    }

    /// <summary>
    /// Case B: with cutting on, still the four baggies. Nothing is opened where
    /// whole packages already come to exactly four.
    /// </summary>
    [Fact]
    public void With_cutting_on_the_four_baggies_still_go_and_nothing_is_cut()
    {
        TheScenarioFile.Says(Scenario, "Dealcraft still hands over the **four baggies**. Nothing is cut while whole packages are exact.");

        GradeFill fill = PackagePlan.Choose(
            FourBaggiesAndAJar(), QualityTier.Standard, Order, GradeReach.Exactly, mayCut: true);

        Assert.True(fill.Covers);
        Assert.Equal(Order, fill.Units);
        Assert.Equal(4, fill.Fill.From(0));
        Assert.Equal(0, fill.Fill.From(1));
        Assert.False(fill.Fill.Cuts);
    }

    /// <summary>
    /// Case C with cutting off: the jar goes, and the log says what that cost.
    /// </summary>
    [Fact]
    public void With_only_the_jar_and_cutting_off_the_jar_goes_and_the_log_says_so()
    {
        TheScenarioFile.Says(Scenario, "*Cut portions* off: the jar goes");

        GradeFill fill = PackagePlan.Choose(
            OnlyTheJar(), QualityTier.Standard, Order, GradeReach.Exactly, mayCut: false);

        Assert.True(fill.Covers);
        Assert.Equal(5, fill.Units);
        Assert.Equal(1, fill.Packages);

        TheScenarioFile.Says(
            Scenario, $"the log says `{AnEveningOfPlay.TheLogOnAnOvershoot(fill.Units, Order)}`");
    }

    /// <summary>
    /// Case C with cutting on: the jar is opened, four go and one comes back.
    /// </summary>
    [Fact]
    public void With_only_the_jar_and_cutting_on_four_go_and_one_comes_back()
    {
        TheScenarioFile.Says(Scenario, "*Cut portions* on: the jar is opened, four go and one comes back.");

        GradeFill fill = PackagePlan.Choose(
            OnlyTheJar(), QualityTier.Standard, Order, GradeReach.Exactly, mayCut: true);

        Assert.True(fill.Covers);
        Assert.True(fill.Fill.Cuts);
        Assert.Equal(Order, fill.Units);
        Assert.Equal(1, OnlyTheJar()[fill.Fill.Opened].UnitsPerPackage - fill.Fill.Portion);
    }

    /// <summary>
    /// And the record carries what the packaging forced, which is where a
    /// session's own account of it lives.
    /// </summary>
    [Fact]
    public void The_record_says_five_units_went_for_a_contract_of_four()
    {
        var lines = new List<string>();
        var recorder = new DebugRecorder(line =>
        {
            lines.Add(line);
            return true;
        });

        GradeFill fill = PackagePlan.Choose(OnlyTheJar(), QualityTier.Standard, Order, GradeReach.Exactly);

        recorder.Record(DebugRow.Handover(
            HandoverAction.HandOver.ToString(), acted: true,
            "Chloe Bowers is at the deal location, inside the window, and the game calls the handover valid",
            "Chloe Bowers", ContractKey.ForOffer("chloe_bowers", 12, 1130), "ogkush",
            grade: QualityTier.Standard,
            packages: fill.Packages,
            units: fill.Units,
            contractPayment: 220f));

        string row = Assert.Single(lines);

        Assert.Contains("\"units\":5", row, StringComparison.Ordinal);
        Assert.Contains("\"packages\":1", row, StringComparison.Ordinal);
        Assert.Contains("\"grade_name\":\"Standard\"", row, StringComparison.Ordinal);
    }
}

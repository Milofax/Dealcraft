using System;
using System.Collections.Generic;
using System.Linq;
using Dealcraft.Core;
using Xunit;

namespace Dealcraft.Core.Tests;

public class DealWindowRotationTests
{
    private static DealWindowSet Allowing(params DealWindow[] windows)
    {
        var set = new DealWindowSet();
        foreach (DealWindow window in windows)
        {
            set.Allow(window, true);
        }

        return set;
    }

    /// <summary>All four are offerable unless a test says otherwise.</summary>
    private static readonly IReadOnlyCollection<DealWindow> AnyWindow = DealWindowSet.All;

    /// <summary>
    /// The clock most of these tests stand at. Morning is the window the old
    /// walk always landed in, so starting there is where the old and the new
    /// answers agree and a test about something else is not also a test about
    /// the clock.
    /// </summary>
    private const DealWindow AtMorning = DealWindow.Morning;

    [Fact]
    public void One_allowed_window_is_the_one_that_is_picked()
    {
        var rotation = new DealWindowRotation();

        ScheduleDecision decision = rotation.Choose(
            Allowing(DealWindow.Night), AnyWindow, AtMorning);

        Assert.Equal(ScheduleOutcome.Schedule, decision.Outcome);
        Assert.Equal(DealWindow.Night, decision.Window);
    }

    /// <summary>
    /// Exactly one window allowed is the original's behaviour, and a valid
    /// choice: every deal goes into it, however many there are.
    /// </summary>
    [Fact]
    public void With_one_window_allowed_every_deal_goes_into_it()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(DealWindow.LateNight);

        DealWindow[] chosen = Enumerable.Range(0, 5)
            .Select(_ => rotation.Choose(allowed, AnyWindow, AtMorning).Window)
            .ToArray();

        Assert.Equal(Enumerable.Repeat(DealWindow.LateNight, 5), chosen);
    }

    /// <summary>
    /// With several windows allowed, every deal goes into the soonest one from
    /// now that the game is offering. Deals are not spread: the game does not
    /// say which region a deal is in, so travel cannot be planned and
    /// scattering deals buys nothing.
    /// </summary>
    [Fact]
    public void With_several_allowed_every_deal_takes_the_soonest_of_them()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(DealWindow.Morning, DealWindow.Night);

        DealWindow[] chosen = Enumerable.Range(0, 4)
            .Select(_ => rotation.Choose(allowed, AnyWindow, AtMorning).Window)
            .ToArray();

        // Morning four times: the clock is in it and the game is still offering
        // it, so it is the soonest one there is.
        Assert.Equal(
            new[] { DealWindow.Morning, DealWindow.Morning, DealWindow.Morning, DealWindow.Morning },
            chosen);
    }

    /// <summary>
    /// The choice holds no state, so the same inputs give the same window every
    /// time and a reload changes nothing.
    /// </summary>
    [Fact]
    public void Four_allowed_windows_still_give_the_same_one_every_time()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(
            DealWindow.Morning, DealWindow.Afternoon, DealWindow.Night, DealWindow.LateNight);

        DealWindow[] chosen = Enumerable.Range(0, 5)
            .Select(_ => rotation.Choose(allowed, AnyWindow, DealWindow.Afternoon).Window)
            .ToArray();

        Assert.All(chosen, window => Assert.Equal(DealWindow.Afternoon, window));
    }

    /// <summary>
    /// None allowed is a real answer, not a silent one: the scheduler stands
    /// down and the reason goes in the log.
    /// </summary>
    [Fact]
    public void With_nothing_allowed_nothing_is_scheduled_and_the_reason_says_why()
    {
        var rotation = new DealWindowRotation();

        ScheduleDecision decision = rotation.Choose(new DealWindowSet(), AnyWindow, AtMorning);

        Assert.Equal(ScheduleOutcome.Skip, decision.Outcome);
        Assert.Contains("no deal window is allowed", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The game greys a window out once too little of it is left to travel to.
    /// The automation is told which windows the game is still offering and
    /// never picks one it is not, so a human and the automation cannot disagree
    /// about what was on offer.
    /// </summary>
    [Fact]
    public void A_window_the_game_is_not_offering_is_passed_over()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(DealWindow.Morning, DealWindow.Night);

        ScheduleDecision decision = rotation.Choose(
            allowed, new[] { DealWindow.Night }, AtMorning);

        Assert.Equal(ScheduleOutcome.Schedule, decision.Outcome);
        Assert.Equal(DealWindow.Night, decision.Window);
    }

    [Fact]
    public void When_no_allowed_window_is_on_offer_nothing_is_scheduled()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(DealWindow.Morning);

        ScheduleDecision decision = rotation.Choose(
            allowed, new[] { DealWindow.Night }, AtMorning);

        Assert.Equal(ScheduleOutcome.Skip, decision.Outcome);
        Assert.Contains("Morning", decision.Reason);
    }

    /// <summary>
    /// A window skipped because the game was not offering it must not cost the
    /// rotation its turn, or one late-afternoon deal would push every later
    /// deal into the same window.
    /// </summary>
    [Fact]
    public void A_window_that_is_not_on_offer_falls_through_to_the_next_allowed_one()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(DealWindow.Morning, DealWindow.Night);

        // Morning is not on offer, so Night takes this deal.
        Assert.Equal(
            DealWindow.Night,
            rotation.Choose(allowed, new[] { DealWindow.Night }, AtMorning).Window);

        // Morning is on offer again and is the answer again, because the clock is
        // in it. Falling through once moves nothing permanently either: there is
        // nothing to move.
        Assert.Equal(DealWindow.Morning, rotation.Choose(allowed, AnyWindow, AtMorning).Window);
        Assert.Equal(DealWindow.Morning, rotation.Choose(allowed, AnyWindow, AtMorning).Window);
    }

    /// <summary>
    /// Turning a window off between two deals takes effect at once, and the
    /// deals move to the next window still allowed.
    /// </summary>
    [Fact]
    public void Turning_a_window_off_mid_session_moves_deals_to_the_next_allowed_one()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(DealWindow.Morning, DealWindow.Afternoon, DealWindow.Night);

        // The clock is in Morning and Morning is allowed, so it takes the deal.
        // Turning Morning off has to move the answer on at once.
        Assert.Equal(DealWindow.Morning, rotation.Choose(allowed, AnyWindow, AtMorning).Window);

        allowed.Allow(DealWindow.Morning, false);

        Assert.Equal(DealWindow.Afternoon, rotation.Choose(allowed, AnyWindow, AtMorning).Window);

        allowed.Allow(DealWindow.Afternoon, false);

        Assert.Equal(DealWindow.Night, rotation.Choose(allowed, AnyWindow, AtMorning).Window);
    }

    /// <summary>
    /// Claiming a contract is an act, not a question, so the caller must be
    /// able to find out whether a window exists before it claims one. A claim
    /// spent on a deal that then had nowhere to go would lock that offer out
    /// for the rest of its life.
    /// </summary>
    [Fact]
    public void Looking_ahead_gives_the_same_answer_as_choosing()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(DealWindow.Morning, DealWindow.Night);

        ScheduleDecision looked = rotation.Peek(allowed, AnyWindow, DealWindow.Afternoon);
        ScheduleDecision chosen = rotation.Choose(allowed, AnyWindow, DealWindow.Afternoon);

        Assert.Equal(looked.Outcome, chosen.Outcome);
        Assert.Equal(looked.Window, chosen.Window);
        Assert.Equal(looked.Reason, chosen.Reason);
    }

    [Fact]
    public void Looking_ahead_twice_does_not_move_the_rotation_on()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(DealWindow.Morning, DealWindow.Night);

        rotation.Peek(allowed, AnyWindow, AtMorning);
        rotation.Peek(allowed, AnyWindow, AtMorning);
        rotation.Peek(allowed, AnyWindow, AtMorning);

        Assert.Equal(DealWindow.Morning, rotation.Choose(allowed, AnyWindow, AtMorning).Window);
    }

    [Fact]
    public void Looking_ahead_at_an_empty_set_reports_the_same_reason_as_choosing()
    {
        var rotation = new DealWindowRotation();

        Assert.Equal(
            rotation.Choose(new DealWindowSet(), AnyWindow, AtMorning).Reason,
            rotation.Peek(new DealWindowSet(), AnyWindow, AtMorning).Reason);
    }

    [Fact]
    public void A_scheduled_decision_names_the_window_it_chose()
    {
        var rotation = new DealWindowRotation();

        ScheduleDecision decision = rotation.Choose(
            Allowing(DealWindow.LateNight), AnyWindow, AtMorning);

        Assert.Contains("Late Night", decision.Reason);
    }

    // ---------------------------------------------------------------- the walk's start

    /// <summary>
    /// With all four windows allowed, an offer made at 18:50 must not go into
    /// the next morning. A walk that begins at index 0 lets Morning win
    /// whatever the clock says.
    /// </summary>
    [Fact]
    public void An_evening_offer_with_all_four_allowed_goes_into_Night_not_next_morning()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(
            DealWindow.Morning, DealWindow.Afternoon, DealWindow.Night, DealWindow.LateNight);

        ScheduleDecision decision = rotation.Choose(allowed, AnyWindow, DealWindow.Night);

        // Night, the window the clock is in, because the game is still offering
        // it, with six hours of Night ahead.
        Assert.Equal(ScheduleOutcome.Schedule, decision.Outcome);
        Assert.Equal(DealWindow.Night, decision.Window);
        Assert.Equal(
            "Night is the window the clock is in and the game is still offering it",
            decision.Reason);
    }

    /// <summary>
    /// Only Morning ticked and the clock in the evening: Morning is still the
    /// answer, it is still correct, and the reason has to say which Morning it
    /// means.
    /// </summary>
    [Fact]
    public void An_evening_offer_with_only_Morning_allowed_says_the_Morning_is_tomorrows()
    {
        var rotation = new DealWindowRotation();

        ScheduleDecision decision = rotation.Choose(
            Allowing(DealWindow.Morning), AnyWindow, DealWindow.Night);

        Assert.Equal(DealWindow.Morning, decision.Window);
        Assert.Equal("Morning is the next window you allow, and it is tomorrow's", decision.Reason);
    }

    /// <summary>
    /// With all four ticked, the window the clock is in is the one — from every
    /// one of the four, and nothing is ever put off to tomorrow.
    /// </summary>
    /// <remarks>
    /// <para>
    /// "On offer while the clock is inside it" means today and not tomorrow's
    /// occurrence: a deal accepted into Night at 18:19 gets a contract for
    /// 18:00 to 24:00 that same night.
    /// </para>
    /// <para>
    /// Skipping the current window would put every evening offer into Late
    /// Night, where it expires while the player sleeps. The mod clicks what the
    /// player could click, and the game decides what is on offer.
    /// </para>
    /// </remarks>
    [Theory]
    [InlineData(DealWindow.Morning)]
    [InlineData(DealWindow.Afternoon)]
    [InlineData(DealWindow.Night)]
    [InlineData(DealWindow.LateNight)]
    public void With_all_four_allowed_the_window_the_game_is_in_is_the_one(DealWindow now)
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(
            DealWindow.Morning, DealWindow.Afternoon, DealWindow.Night, DealWindow.LateNight);

        ScheduleDecision decision = rotation.Choose(allowed, AnyWindow, now);

        Assert.Equal(ScheduleOutcome.Schedule, decision.Outcome);
        Assert.Equal(now, decision.Window);
        Assert.DoesNotContain("tomorrow", decision.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    /// A host who allows only the window the clock is in gets his deals in it,
    /// while the game is still offering it.
    /// </summary>
    /// <remarks>
    /// This asserted a wait, on the reasoning that the accept hands the game an
    /// <c>EDealWindow</c> and no date, so while the clock is inside the window
    /// the game means the one running out. That reasoning is still true and it is
    /// no longer a reason to wait: the one running out is the one with hours left
    /// at 18:00, and the game withholds it when there is not enough of it.
    /// </remarks>
    [Theory]
    [InlineData(DealWindow.Morning)]
    [InlineData(DealWindow.Afternoon)]
    [InlineData(DealWindow.Night)]
    [InlineData(DealWindow.LateNight)]
    public void The_only_allowed_window_being_the_current_one_is_taken(DealWindow now)
    {
        var rotation = new DealWindowRotation();

        ScheduleDecision decision = rotation.Choose(Allowing(now), AnyWindow, now);

        Assert.Equal(ScheduleOutcome.Schedule, decision.Outcome);
        Assert.Equal(now, decision.Window);
        Assert.Contains("still offering it", decision.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    /// And once the game stops offering it — which is what it does when too
    /// little of a window is left — the answer moves on to the next occurrence,
    /// tomorrow's.
    /// </summary>
    [Fact]
    public void A_current_window_the_game_has_withdrawn_waits_for_tomorrows()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet onlyMorning = Allowing(DealWindow.Morning);

        // 11:50, say: Morning is the clock's window and the game will not take a
        // deal into it any more.
        ScheduleDecision late = rotation.Choose(
            onlyMorning,
            DealWindowSet.All.Where(window => window != DealWindow.Morning).ToArray(),
            DealWindow.Morning);

        Assert.Equal(ScheduleOutcome.Skip, late.Outcome);
        Assert.Contains("offering none of the allowed windows", late.Reason, StringComparison.Ordinal);

        // And from the afternoon it is tomorrow's Morning, as it always was.
        ScheduleDecision atMidday = rotation.Choose(onlyMorning, AnyWindow, DealWindow.Afternoon);

        Assert.Equal(ScheduleOutcome.Schedule, atMidday.Outcome);
        Assert.Equal(DealWindow.Morning, atMidday.Window);
        Assert.Equal(
            "Morning is the next window you allow, and it is tomorrow's", atMidday.Reason);
    }

    /// <summary>
    /// The walk from each of the four starting windows, over the whole wrap:
    /// the current window is not on offer, so the answer is the one after it,
    /// and after Late Night that is Morning again.
    /// </summary>
    [Theory]
    [InlineData(DealWindow.Morning, DealWindow.Afternoon)]
    [InlineData(DealWindow.Afternoon, DealWindow.Night)]
    [InlineData(DealWindow.Night, DealWindow.LateNight)]
    [InlineData(DealWindow.LateNight, DealWindow.Morning)]
    public void The_walk_wraps_past_the_end_of_the_day(DealWindow now, DealWindow expected)
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(
            DealWindow.Morning, DealWindow.Afternoon, DealWindow.Night, DealWindow.LateNight);

        // Everything the game is offering except the window it is in, which is
        // what a selector says in the last two hours of a window.
        DealWindow[] onOffer = DealWindowSet.All.Where(window => window != now).ToArray();

        Assert.Equal(expected, rotation.Choose(allowed, onOffer, now).Window);
    }

    /// <summary>
    /// The whole wrap from one starting window: with exactly one window ticked
    /// at a time, an offer at Night finds each of the four, and it is always
    /// the soonest occurrence of it.
    /// </summary>
    [Theory]
    [InlineData(DealWindow.LateNight, "Late Night is the next window you allow, and it is tomorrow's")]
    [InlineData(DealWindow.Morning, "Morning is the next window you allow, and it is tomorrow's")]
    [InlineData(DealWindow.Afternoon, "Afternoon is the next window you allow, and it is tomorrow's")]
    public void From_Night_every_single_allowed_window_is_found_and_dated(
        DealWindow only, string reason)
    {
        var rotation = new DealWindowRotation();

        ScheduleDecision decision = rotation.Choose(Allowing(only), AnyWindow, DealWindow.Night);

        Assert.Equal(only, decision.Window);
        Assert.Equal(reason, decision.Reason);
    }

    /// <summary>
    /// The mirror of the case above, and the one the index wrap would get
    /// wrong: the day rolls over at midnight, not at Late Night's end. An offer
    /// at 2 a.m. that goes into Morning goes into <b>today's</b> Morning, four
    /// hours later, and the reason must not call it tomorrow's.
    /// <c>TimeManager.RpcLogic___PassMinute_Client</c> is what
    /// settles it: only a clock of 2359 increments ElapsedDays.
    /// </summary>
    [Theory]
    [InlineData(DealWindow.Morning, "Morning is the next window you allow today")]
    [InlineData(DealWindow.Afternoon, "Afternoon is the next window you allow today")]
    [InlineData(DealWindow.Night, "Night is the next window you allow today")]
    public void From_Late_Night_nothing_is_tomorrows_because_midnight_has_already_passed(
        DealWindow only, string reason)
    {
        var rotation = new DealWindowRotation();

        ScheduleDecision decision = rotation.Choose(
            Allowing(only), AnyWindow, DealWindow.LateNight);

        Assert.Equal(only, decision.Window);
        Assert.Equal(reason, decision.Reason);
    }

    /// <summary>
    /// From Morning and from Afternoon, the date changes exactly at Late Night.
    /// </summary>
    [Theory]
    [InlineData(DealWindow.Morning, DealWindow.Afternoon, "Afternoon is the next window you allow today")]
    [InlineData(DealWindow.Morning, DealWindow.Night, "Night is the next window you allow today")]
    [InlineData(DealWindow.Morning, DealWindow.LateNight, "Late Night is the next window you allow, and it is tomorrow's")]
    [InlineData(DealWindow.Afternoon, DealWindow.Night, "Night is the next window you allow today")]
    [InlineData(DealWindow.Afternoon, DealWindow.LateNight, "Late Night is the next window you allow, and it is tomorrow's")]
    [InlineData(DealWindow.Afternoon, DealWindow.Morning, "Morning is the next window you allow, and it is tomorrow's")]
    public void The_date_in_the_reason_turns_over_at_Late_Night(
        DealWindow now, DealWindow only, string reason)
    {
        var rotation = new DealWindowRotation();

        ScheduleDecision decision = rotation.Choose(Allowing(only), AnyWindow, now);

        Assert.Equal(only, decision.Window);
        Assert.Equal(reason, decision.Reason);
    }

    /// <summary>
    /// Three offers at real times of day. At 10:20 Morning has 100 minutes left
    /// — under the game's 120-minute cutoff, so Morning is not on offer and
    /// Afternoon is right. The other two are at 17:30 and at 18:50.
    /// <para>
    /// The third row expects Night for the 18:50 offer, because the current
    /// window is taken while the game still offers it. The current window of the
    /// other two was not on offer.
    /// </para>
    /// </summary>
    [Theory]
    [InlineData(DealWindow.Morning, false, DealWindow.Afternoon)]   // 10:20, Morning nearly over
    [InlineData(DealWindow.Afternoon, false, DealWindow.Night)]     // 17:30, Afternoon nearly over
    [InlineData(DealWindow.Night, true, DealWindow.Night)]          // 18:50, Night wide open and taken
    public void The_owners_session_replayed_from_its_contract_keys(
        DealWindow now, bool currentWindowStillOnOffer, DealWindow expected)
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(
            DealWindow.Morning, DealWindow.Afternoon, DealWindow.Night, DealWindow.LateNight);

        DealWindow[] onOffer = currentWindowStillOnOffer
            ? DealWindowSet.All.ToArray()
            : DealWindowSet.All.Where(window => window != now).ToArray();

        Assert.Equal(expected, rotation.Choose(allowed, onOffer, now).Window);
    }

    /// <summary>
    /// A clock the game could not be asked about is a real answer. The walk
    /// falls back to the top of the day, and the reason stops claiming to know
    /// what "next" is, because it does not.
    /// </summary>
    [Fact]
    public void Without_a_clock_the_walk_starts_at_the_top_of_the_day_and_says_so()
    {
        var rotation = new DealWindowRotation();
        DealWindowSet allowed = Allowing(
            DealWindow.Morning, DealWindow.Afternoon, DealWindow.Night, DealWindow.LateNight);

        ScheduleDecision decision = rotation.Choose(allowed, AnyWindow, now: null);

        Assert.Equal(DealWindow.Morning, decision.Window);
        Assert.Equal(
            "Morning is the first window you allow, and the game's clock could not be read "
                + "to count from now",
            decision.Reason);
    }

    /// <summary>
    /// The reason is true of the window that was picked, in every branch.
    /// </summary>
    /// <remarks>
    /// The reason is the one thing a player can check against the clock, so it
    /// has to name the window that was actually chosen — whichever of the three
    /// cases it was, and from every starting window and every allowed set.
    /// </remarks>
    [Fact]
    public void Every_reason_names_the_window_that_was_actually_chosen()
    {
        var rotation = new DealWindowRotation();

        foreach (DealWindow now in DealWindowSet.All)
        {
            foreach (DealWindow only in DealWindowSet.All)
            {
                ScheduleDecision decision = rotation.Choose(Allowing(only), AnyWindow, now);

                Assert.Equal(ScheduleOutcome.Schedule, decision.Outcome);
                Assert.Equal(only, decision.Window);
                Assert.StartsWith(
                    DealWindowName.Of(decision.Window), decision.Reason, StringComparison.Ordinal);
            }
        }
    }
}

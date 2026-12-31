using System;
using System.Collections.Generic;
using Dealcraft.Core;
using Il2CppScheduleOne.Economy;
using MelonLoader;

namespace Dealcraft;

/// <summary>
/// Accepts standing offers into the deal windows the host allows. Host only,
/// and inert on a fresh install, which is manual with no window allowed.
/// </summary>
/// <remarks>
/// The settings that are only this feature's — whether it runs at all, and
/// which windows it may use — are declared and described here rather than in
/// <see cref="ModSettings"/>. They still live in the mod's one MelonPreferences
/// category, which <see cref="ModSettings"/> owns; this only says what they
/// are.
/// </remarks>
internal sealed class DealSchedulingFeature : Feature
{
    /// <summary>
    /// One entry per deal window, keyed by the same name the app's row is keyed
    /// by, so a value edited in the file and a row read in the app are
    /// demonstrably the same setting. The file is the only store.
    /// </summary>
    private readonly Dictionary<DealWindow, MelonPreferences_Entry<bool>> _allowedWindows = new();

    /// <summary>
    /// Whether scheduling runs at all: the head of the schedule block, the
    /// <c>Manual</c> or <c>Automated</c> answer above the four windows.
    /// </summary>
    private MelonPreferences_Entry<bool> _automated;

    private FeatureContext _context;
    private DealSchedulingLoop _scheduling;

    public override string Name => "schedule";

    public override void Declare(MelonPreferences_Category category)
    {
        // Which windows scheduling may use. Each is on or off on its own, and
        // they only matter while the switch below is on.
        //
        // All four default to false, so a fresh install has neither half on
        // and nothing can schedule until the player turns on both. Late Night
        // used to ship ticked, because that is the window the original mod
        // applied to every deal; with it ticked, one press of the switch would
        // start scheduling into the night.
        foreach (DealWindow window in DealWindowSet.All)
        {
            _allowedWindows[window] = category.CreateEntry(
                DealWindowCatalog.KeyOf(window),
                false,
                description: $"Host only: allow deals to be scheduled into the {DealWindowName.Of(window)} "
                    + "window. Its real clock times are shown in the Dealcraft app and in the log. "
                    + "Only used while AutoScheduleDeals is on. All four are off on a fresh install.");
        }

        // Whether scheduling runs at all, declared after the windows because
        // its default is read off them. A file that already holds the key keeps
        // its value, even a 0.2.0-era off beside ticked windows; one that does
        // not comes up on exactly when a window is already ticked, so it goes on
        // doing what it did, and a fresh install starts off. The flush after
        // every feature has declared writes it, so this default is used once.
        _automated = category.CreateEntry(DealWindowCatalog.SwitchKey,
            DealWindowCatalog.SwitchDefault(AllowedWindows()),
            description: "Host only: accept standing offers into the deal windows the four "
                + "Allow...Window entries allow. "
                + "Off on a fresh install. Where this file did not hold it yet, it comes up on exactly "
                + "when a window was already ticked; a file from 0.2.0 that still holds it keeps that "
                + "value, usually off, and turning it on resumes. Off keeps the windows as they are, "
                + "so turning it back on uses the ones you last chose.");
    }

    public override IReadOnlyList<AutomationSetting> Describe() => DealWindowCatalog.Describe(
        _automated.Value,
        AllowedWindows(),
        _scheduling?.WindowHours() ?? Array.Empty<DealWindowHours>());

    public override bool Change(SettingChange change)
    {
        if (Preference.Set(change, _automated))
        {
            return true;
        }

        foreach (MelonPreferences_Entry<bool> window in _allowedWindows.Values)
        {
            if (Preference.Set(change, window))
            {
                return true;
            }
        }

        return false;
    }

    public override void Start(FeatureContext context)
    {
        _context = context;

        // Its own claim registry, not one shared with the handover. Both key a
        // contract, but not with the same string: this names an offer by the
        // NPC and the moment it arrived, because the contract does not exist
        // yet, while the handover names a live contract by its GUID. A shared
        // registry would be reconciled against one key space at a time, and so
        // would keep forgetting the other feature's claims.
        _scheduling = new DealSchedulingLoop(
            new ContractClaimRegistry(),
            context.Lifecycle(),
            Configuration,
            context.Other<CounterofferAutomationFeature>()?.Turn ?? new NegotiationTurn(),
            context.Log(Name),
            context.Warn(Name));
    }

    /// <summary>The scheduler caches scene objects, and drops them here.</summary>
    public override void SceneChanged() => _scheduling?.SceneChanged();

    public override void Tick() => _scheduling?.Tick();

    /// <summary>
    /// The switch and the windows are both this feature's, so both are said
    /// here, in the order the block draws them.
    /// </summary>
    public override string Summary() =>
        $"Deal scheduling: {(_automated.Value ? "automated" : "manual")}; windows allowed: {AllowedWindows()}.";

    /// <summary>
    /// Which windows the host allows, read afresh so a hand-edited preferences
    /// file is picked up without a restart. The file stays the only store.
    /// </summary>
    private DealWindowSet AllowedWindows()
    {
        var windows = new DealWindowSet();
        foreach (KeyValuePair<DealWindow, MelonPreferences_Entry<bool>> entry in _allowedWindows)
        {
            windows.Allow(entry.Key, entry.Value.Value);
        }

        return windows;
    }

    /// <summary>
    /// Everything a scheduling sweep needs, read fresh each sweep so that a
    /// hand-edited preferences file takes effect without a restart.
    /// </summary>
    private SchedulingConfiguration Configuration()
    {
        DealWindowSet allowed = AllowedWindows();

        // "Enabled" is the switch alone. Automated with no window ticked still
        // schedules nothing: the sweep looks for an allowed window before it
        // claims anything, and finds none.
        return new SchedulingConfiguration(_automated.Value, allowed);
    }
}

using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using EnCounter.Core;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace EnCounter;

public sealed partial class Plugin
{
    private const float Reichweite = 15f;

    private static readonly ConditionFlag[] Sperrzustaende =
    [
        ConditionFlag.InCombat, ConditionFlag.Unconscious,
        ConditionFlag.OccupiedInCutSceneEvent, ConditionFlag.WatchingCutscene, ConditionFlag.WatchingCutscene78,
        ConditionFlag.BetweenAreas, ConditionFlag.BetweenAreas51,
        ConditionFlag.Occupied, ConditionFlag.Occupied30, ConditionFlag.Occupied33, ConditionFlag.Occupied38,
        ConditionFlag.Occupied39, ConditionFlag.OccupiedInEvent, ConditionFlag.OccupiedInQuestEvent,
        ConditionFlag.OccupiedSummoningBell, ConditionFlag.TradeOpen, ConditionFlag.MeldingMateria,
        ConditionFlag.UsingHousingFunctions, ConditionFlag.PlayingMiniGame, ConditionFlag.LoggingOut,
        ConditionFlag.Mounted, ConditionFlag.RidingPillion, ConditionFlag.Mounting, ConditionFlag.Mounting71,
        ConditionFlag.MountOrOrnamentTransition, ConditionFlag.Jumping, ConditionFlag.Jumping61, ConditionFlag.BeingMoved,
        ConditionFlag.Crafting, ConditionFlag.ExecutingCraftingAction, ConditionFlag.PreparingToCraft,
        ConditionFlag.Gathering, ConditionFlag.ExecutingGatheringAction, ConditionFlag.Fishing,
        ConditionFlag.Casting, ConditionFlag.Casting87, ConditionFlag.Performing,
    ];

    private readonly ReactionScheduler reaktionen = new();
    private readonly EchoGuard echo = new();
    private Vector3? letzterStandort;
    private bool inBewegung;

    // Nur vom Hook-Weg aus aufrufen: Der Chat liefert dieselben Emotes ein zweites Mal.
    private void PlaneReaktion(IncomingEvent e, uint urheber)
    {
        var eigenerName = Vorname(PlayerState.CharacterName);
        // Ohne Heimatwelt ist der Urheber kein Spieler.
        if (config.Paused || e.SenderWorldId == 0 || string.IsNullOrEmpty(eigenerName))
            return;

        var passende = config.Rules.Where(r => RuleMatcher.Matches(r, e, eigenerName)).ToList();
        if (ReactionScheduler.Pick(passende) is null)
            return;

        var geplant = reaktionen.Plan(passende, e, urheber, DateTime.UtcNow, Random.Shared);

        if (geplant is not null)
            letzterStandort = null;

        if (diagnose)
            Melde(geplant is null
                ? new("  no reaction: paused, one already waiting or no emote chosen", "  keine Reaktion: Pause läuft, eine wartet schon oder kein Emote gewählt")
                : new($"  reaction planned: {EmoteCatalog.NameOf(Data, geplant.EmoteId)}", $"  Reaktion geplant: {EmoteCatalog.NameOf(Data, geplant.EmoteId)}"));
    }

    private void TickeReaktion()
    {
        if (!reaktionen.IsWaiting)
            return;

        // Die Wartezeit dient zugleich dazu, Bewegung an zwei Standorten zu erkennen.
        var standort = Objects.LocalPlayer?.Position;
        inBewegung = standort is null || letzterStandort is null || Vector3.DistanceSquared(standort.Value, letzterStandort.Value) > 0.000001f;
        letzterStandort = standort;

        if (reaktionen.TakeDue(DateTime.UtcNow) is { } reaktion)
            Reagiere(reaktion);
    }

    private void Reagiere(PendingReaction reaktion)
    {
        IGameObject? person = null;

        if (Hindernis(reaktion, ref person) is { } grund)
        {
            reaktionen.Dropped(reaktion, DateTime.UtcNow);

            if (diagnose)
                Melde(new($"  reaction dropped: {grund.En}", $"  Reaktion verfallen: {grund.De}"));

            return;
        }

        var vorher = Targets.Target;
        var weichesZiel = Targets.SoftTarget;
        var wechseln = vorher?.Address != person?.Address;

        try
        {
            if (wechseln)
                Targets.Target = person;

            // Ohne festes Ziel nimmt das Spiel das weiche.
            if (person is null && weichesZiel is not null)
                Targets.SoftTarget = null;

            // Lehnt das Spiel das Ziel ab, ginge das Emote an das bisherige.
            if (Targets.Target?.Address != person?.Address)
            {
                reaktionen.Dropped(reaktion, DateTime.UtcNow);

                if (diagnose)
                    Melde(new("  reaction dropped: target not accepted", "  Reaktion verfallen: Ziel nicht angenommen"));

                return;
            }

            echo.Expect(EmoteVariants.Normalise(Data, reaktion.EmoteId), DateTime.UtcNow);
            FuehreEmoteAus(reaktion.EmoteId);
        }
        finally
        {
            if (wechseln)
                Targets.Target = vorher;
            if (person is null && weichesZiel is not null)
                Targets.SoftTarget = weichesZiel;
        }

        if (diagnose)
            Melde(new("  reaction performed", "  Reaktion ausgeführt"));
    }

    private LocText? Hindernis(PendingReaction reaktion, ref IGameObject? person)
    {
        if (!PlayerState.IsLoaded || Objects.LocalPlayer is not { } ich)
            return new("character not loaded", "Charakter nicht geladen");

        var regel = config.Rules.FirstOrDefault(r => r.Id == reaktion.RuleId);
        if (regel is not { Enabled: true, ReactionEnabled: true })
            return new("the rule or its reaction is off", "die Regel oder ihre Reaktion ist aus");

        if (config.Paused)
            return new("counting is paused", "Pause ist an");

        foreach (var zustand in Sperrzustaende)
            if (Condition[zustand])
                return new($"not possible right now ({zustand})", $"gerade nicht möglich ({zustand})");

        if (inBewegung)
            return new("the character is moving", "der Charakter bewegt sich");

        if (!DarfEmote(reaktion.EmoteId))
            return new("emote is locked or not usable", "Emote ist nicht freigeschaltet oder nicht nutzbar");

        if (Objects.SearchByEntityId(reaktion.EntityId) is not IPlayerCharacter andere ||
            andere.Name.TextValue != reaktion.Name || andere.HomeWorld.RowId != reaktion.WorldId)
            return new("the person is gone", "die Person ist nicht mehr da");

        if (Vector3.Distance(ich.Position, andere.Position) > Reichweite)
            return new("the person is too far away", "die Person ist zu weit weg");

        if (reaktion.Target == ReactionTarget.Person)
            person = andere;

        return null;
    }

    private static unsafe bool DarfEmote(uint emoteId)
    {
        var state = UIState.Instance();
        var agent = AgentEmote.Instance();

        return state is not null && agent is not null &&
               state->IsEmoteUnlocked((ushort)emoteId) && agent->CanUseEmote((ushort)emoteId);
    }

    // Ohne eigenes PlayEmoteOption: Ein Fehler in dessen virtueller Tabelle bringt das Spiel zum Absturz.
    private static unsafe void FuehreEmoteAus(uint emoteId)
    {
        var agent = AgentEmote.Instance();

        if (agent is not null)
            agent->ExecuteEmote((ushort)emoteId, null, false, false);
    }
}

// Code written by Gabriel Mailhot, 23/06/2026.

#region

using System;
using System.Collections.Generic;
using NpcMemoryService.Core.Services;

#endregion

namespace NpcMemoryService.Core.Models
{
   /// <summary>
   ///   An NPC's identity and accumulated memory of the player.
   ///   Persisted per save game via INpcMemoryStore.
   /// </summary>
   public sealed class NpcProfile
   {
      // Every collection below is backed by a field whose init accessor coalesces null away, rather than the
      // shorter "{ get; init; } = new()". The initializer alone is not enough: a property initializer only
      // runs before deserialization, and an explicit null in the stored JSON then OVERWRITES it through the
      // init setter. The profile handed back would carry a null list that no caller expects, and the mod
      // dereferences these in dozens of places (a courier respawn walking SentLetters, a quest pass walking
      // ActiveQuests). Absorbing it here kills the whole class of NullReferenceException at the one place it
      // can be prevented; guarding each call site instead is whack-a-mole against a save file.
      private readonly List<InformalQuest> _activeQuests = new();

      /// <summary>
      ///   Tasks this NPC has asked the player to accomplish. Holds quests in every
      ///   lifecycle state — outstanding, satisfied-awaiting-reward, and recently
      ///   terminated — so the giver can reference both pending work and how the
      ///   player has discharged past obligations. Each quest carries its own evidence,
      ///   so nothing accumulates into a shared log. Persisted across sessions.
      /// </summary>
      public List<InformalQuest> ActiveQuests
      {
         get => _activeQuests;
         init => _activeQuests = value ?? new List<InformalQuest>();
      }

      /// <summary>
      ///   Optional player-authored backstory: roleplay flavor only (color, not behavior — conduct
      ///   stays driven by traits). Synced from the host's character-overrides file before each
      ///   prompt, so it is never authoritative state and never goes stale in the save.
      /// </summary>
      public string? AuthoredBackstory { get; set; }

      /// <summary>
      ///   Optional player-authored CONVICTION: what this character holds to be true, and therefore what they
      ///   pursue. Distinct from <see cref="AuthoredBackstory" />, which the prompt deliberately confines to
      ///   voice and temperament ("HOW you speak and WHO you are, NOT what you decide"): a conviction is a
      ///   MOTIVE, and it may be false. It grants no powers, imports no lore, and never reaches past the bridge
      ///   (it may make an NPC want to plot; it can never make a plot exist). Synced from the host's
      ///   character-overrides file before each prompt, so it is never authoritative state in the save.
      /// </summary>
      public string? AuthoredConviction { get; set; }

      /// <summary>
      ///   Background narrative context produced when older events are compressed away.
      ///   Preserves the gist of dropped events as a short prose paragraph.
      /// </summary>
      public string? BackgroundContext { get; set; }

      /// <summary>
      ///   The hero's clan (house) name. Settable, not init-only, so it can be refreshed to live game state each
      ///   conversation: a hero can change house or realm at runtime (e.g. a civil-war split from another mod), and
      ///   the identity line must not keep introducing them by their old allegiance.
      /// </summary>
      public required string Clan { get; set; }

      /// <summary>
      ///   The clan's collective standing with the player, mirrored from the host
      ///   game's clan-level relation just before each prompt build. Null when the
      ///   consumer does not supply it (e.g. the console runner) — in that case the
      ///   prompt falls back to showing only the personal opinion.
      ///   Transient: not a durable part of this NPC's identity.
      /// </summary>
      public int? ClanRelationWithPlayer { get; set; }

      /// <summary>
      ///   This NPC's OWN relation with the player in the host game, when it differs from the clan's standing: only under
      ///   a mod that gives each noble a relation of their own (tashmetu's Personal Relations, 04/10/2026). Null in the
      ///   base game, where a clan shares its leader's relation. Transient, mirrored like <see cref="ClanRelationWithPlayer" />;
      ///   distinct from <see cref="ReputationWithPlayer" />, which moves only through what passes in person.
      /// </summary>
      public int? OwnGameRelationWithPlayer { get; set; }

      private readonly Dictionary<string, int> _courtActionCooldowns = new();

      /// <summary>
      ///   Court-action cooldown clocks (romance audit M-B6): marker -> the in-game day that action last fired.
      ///   A STRUCTURED store the LLM memory compaction cannot rewrite, unlike the old approach of scanning the
      ///   free-text event summaries for a marker (which vanished on compaction, silently resetting the cooldown
      ///   so the action could be spammed). Additive and save-safe: an older save loads this empty, and
      ///   <c>CourtActionResolver</c> falls back to the legacy event scan until a fresh action stamps it here.
      /// </summary>
      public Dictionary<string, int> CourtActionCooldowns
      {
         get => _courtActionCooldowns;
         init => _courtActionCooldowns = value ?? new Dictionary<string, int>();
      }

      /// <summary>
      ///   What matters most to this character (<see cref="Models.MattersMost" />), chosen and kept up to date by the host;
      ///   None until chosen. Additive, None in older saves.
      /// </summary>
      public MattersMost MattersMost { get; set; }

      /// <summary>
      ///   The player has learned what matters most to this character: they said it in their own words (a [DISCOVERY]
      ///   with the reserved key <c>matters_most</c>). Additive, false in older saves.
      /// </summary>
      public bool MattersMostKnown { get; set; }

      /// <summary>
      ///   The value of <see cref="MattersMost" /> was chosen on purpose (a player through another mod, such as Muh Prompts)
      ///   and the host keeps it even when the world no longer grounds it (Bhelogan, 21/11/2026: a huntress who left her
      ///   family behind still holds her kin dearest). Set it whenever you write MattersMost for the story. Additive, false in
      ///   older saves.
      /// </summary>
      public bool MattersMostPinned { get; set; }

      /// <summary>The fear and superstition below were rolled (both may be None). Additive, false in older saves.</summary>
      public bool NatureRolled { get; set; }

      /// <summary>What this character fears, often nothing (<see cref="Models.Fear" />). Additive.</summary>
      public Fear Fear { get; set; }

      /// <summary>The player has learned this character's fear (the reserved [DISCOVERY] key <c>fear</c>). Additive.</summary>
      public bool FearKnown { get; set; }

      /// <summary>A superstition this character keeps, often none (<see cref="Models.Superstition" />). Additive.</summary>
      public Superstition Superstition { get; set; }

      /// <summary>The player has learned this character's superstition (the reserved key <c>superstition</c>). Additive.</summary>
      public bool SuperstitionKnown { get; set; }

      /// <summary>
      ///   The kinds of gift this character loves (<see cref="GiftKind" />). Null until rolled by the host; additive.
      /// </summary>
      public List<GiftKind>? LovedGifts { get; set; }

      /// <summary>The kinds of gift that leave this character cold, often none. Null until rolled; additive.</summary>
      public List<GiftKind>? ColdGifts { get; set; }

      /// <summary>The kinds of gift whose welcome the player has learned by giving one. Null or empty when none; additive.</summary>
      public List<GiftKind>? KnownGifts { get; set; }

      private readonly List<DiscoveredTrait> _discoveredTraits = new();

      /// <summary>
      ///   Personal traits and preferences this NPC has revealed to the player
      ///   through conversation. Empty until the player has had meaningful exchanges.
      ///   Grows over time as the NPC opens up; each entry is deduplicated by
      ///   <see cref="DiscoveredTrait.Key" /> so the same fact is never recorded twice.
      ///   Displayed in the encyclopedia discovery section.
      /// </summary>
      public List<DiscoveredTrait> DiscoveredTraits
      {
         get => _discoveredTraits;
         init => _discoveredTraits = value ?? new List<DiscoveredTrait>();
      }

      private List<NotableEvent> _events = new();

      /// <summary>
      ///   Significant past events with natural-language summaries.
      ///   This is the primary long-term memory surfaced to the LLM.
      /// </summary>
      /// <summary>
      ///   Where an anchor now lives, by identity when it has one and by value when it does not.
      ///
      ///   Every caller that came back to enrich a memory used FindLastIndex on an equal VALUE, and the
      ///   conversation anchor's value is "Spoke with {player}." on today's date — so with two sittings on one
      ///   day, the LAST match is the SECOND conversation's event and the first conversation's summary was
      ///   written onto it (audit, 15/09/2026). An identity settles it; the value fallback keeps anchors from
      ///   older saves working exactly as they do today.
      /// </summary>
      /// <summary>
      ///   Swaps the whole history for a new one in a SINGLE reference store.
      ///
      ///   Compression runs off the main thread (Task.Run) and used to write its result back as
      ///   Events.Clear() followed by AddRange, while the main thread was reading the same list to build a
      ///   prompt — AppendHistory enumerates it, and so does the compressor's own prompt builder. Between
      ///   those two calls the character's entire past is GONE, and a reader landing there either enumerates
      ///   an empty history or throws "Collection was modified" into a background task whose failure a player
      ///   sees only as a memory that never arrived (audit, 15/09/2026).
      ///
      ///   A reference store has no such window: a reader either sees the old list, whole, or the new one,
      ///   whole. This does NOT make the profile thread-safe in general, and does not pretend to — it closes
      ///   the one window in which a reader could see a half-emptied history.
      /// </summary>
      public void ReplaceEvents(IReadOnlyList<NotableEvent>? replacement)
         => _events = replacement == null
            ? new List<NotableEvent>()
            : new List<NotableEvent>(replacement);

      public int IndexOfAnchor(string? anchorId, NotableEvent byValue)
      {
         if (Events == null) return -1;

         if (!string.IsNullOrEmpty(anchorId))
         {
            for (var i = 0; i < Events.Count; i++)
               if (string.Equals(Events[i]?.Id, anchorId, System.StringComparison.Ordinal))
                  return i;

            // An identified anchor that is gone is GONE — it was compressed away, or already enriched into
            // something that no longer matches. Falling back to a value match here would find a DIFFERENT
            // conversation's event, which is the very defect this exists to end.
            return -1;
         }

         return byValue == null ? -1 : Events.FindLastIndex(e => e != null && e.Equals(byValue));
      }

      /// <summary>
      ///   The anchor a summary may still enrich: as <see cref="IndexOfAnchor" />, but -1 when the player has written or
      ///   rewritten that memory (Gabriel, 12/12/2026: the memories are the player's road into a character's read, so their
      ///   words are kept). A rewrite keeps the memory's id, so without this a summary job still pending (the chat's
      ///   closing summary, a letter's, a captive scene's) would put its own words back over the player's.
      /// </summary>
      public int IndexOfEnrichableAnchor(string? anchorId, NotableEvent byValue)
      {
         int index = IndexOfAnchor(anchorId, byValue);

         return index >= 0 && Events[index]?.IsPlayerWritten == true ? -1 : index;
      }

      public List<NotableEvent> Events
      {
         get => _events;
         init => _events = value ?? new List<NotableEvent>();
      }

      /// <summary>
      ///   The hero's current top-level faction (kingdom) name. Settable, not init-only, so it can be refreshed to
      ///   live game state each conversation: a hero who defects into a kingdom created at runtime (e.g. a
      ///   civil-war split spawned by another mod) is then introduced by their real, current realm.
      /// </summary>
      public required string Faction { get; set; }

      /// <summary>
      ///   Companion HAPPINESS — their satisfaction IN the player's service (0..100), distinct from the
      ///   stance axes (their regard FOR the player). Only meaningful for the player's own companions.
      ///   Defaults to 60 (the neutral baseline), so a freshly-met or older-save profile reads as content.
      /// </summary>
      public int Happiness { get; set; } = 60;

      /// <summary>
      ///   Companion WAR-WEARINESS — the accumulated toll of war (0..100), a SEPARATE axis from happiness: it
      ///   climbs with wounds and captures rather than drifting like a mood, and a spent veteran wants an
      ///   honorable retirement. Only meaningful for the player's own companions. Defaults to 0 (untouched by war),
      ///   so a freshly-met or older-save profile reads as fresh.
      /// </summary>
      public int WarWeariness { get; set; } = 0;

      /// <summary>
      ///   True once a war-weary LANDED companion (a governor / party leader) has asked to step back from the
      ///   FIELD to tend their fief and the player granted it: they stay in the clan but should not be marched to
      ///   war. The host reasserts this if the player re-adds them to a party. Defaults false.
      /// </summary>
      public bool SteppedBackFromWar { get; set; } = false;

      /// <summary>
      ///   Adaptive correspondence damper (&lt;= 0). Lowered when the player signals disinterest in THIS sender's
      ///   letters (an Acknowledge, or an explicit "write me less" in a reply), raised back toward 0 by a real
      ///   reply. Fed into the letter mailbox scheduler's weighting. 0 = neutral. Additive/save-safe (JSON default).
      /// </summary>
      public int CorrespondenceInterest { get; set; }

      /// <summary>
      ///   The player marked this correspondence as awaited (the ribbon bookmark in the letter book; Gabriel, 28/10/2026:
      ///   "si je suis en train d'ecrire des lettres d'amour a une NPC, peut-etre que j'aimerais avoir de ses nouvelles
      ///   rapidement meme si c'est la guerre"). Their letters come before others' in the mailbox and press with the
      ///   world's initiative; nothing else changes. Additive/save-safe (JSON default false).
      /// </summary>
      public bool LettersAwaited { get; set; }

      /// <summary>
      ///   The subjects the player no longer wants letters about from this character (the letter box: a thrown letter means
      ///   "le joueur ne veut plus entendre parler de ce sujet de la part de cet expediteur", Gabriel 30/10/2026). Each entry
      ///   is a subject key from the mod's LetterSubjectPolicy, never a raw reason. It silences the letters, not the person:
      ///   what the character does in the world is unchanged. Additive/save-safe (JSON default null).
      /// </summary>
      public List<string>? SilencedLetterSubjects { get; set; }

      /// <summary>
      ///   True once the player has paid for an ARMED ESCORT on this correspondent's whole thread: every courier
      ///   between the player and this NPC (that outgoing letter, this NPC's replies, and every later leg both
      ///   directions) then rides under guard and is immune to bandit interception. Paid once per thread; replies
      ///   and later legs inherit it for free, which is why a single per-correspondent flag drives everything
      ///   rather than a per-letter one. Additive and save-safe: an older save loads this false (unescorted, the
      ///   existing vulnerable-courier behaviour), so no migration is needed. Player report 2026-08-05: letters to
      ///   a far correspondent were lost almost every time, and this is the premium opt-out that guarantees the road.
      /// </summary>
      public bool EscortedChannel { get; set; }

      public required string Id { get; init; }

      /// <summary>
      ///   Dynastic succession: when the player died and an heir took over, the name of the deceased
      ///   predecessor whose history this profile now records. Null in normal play. When set, the
      ///   prompt frames the recorded events as INHERITED — the NPC deals with the heir, not the dead.
      /// </summary>
      public string? InheritedFromName { get; set; }

      /// <summary>The kinship word for <see cref="InheritedFromName" /> as seen from the heir (e.g. "father").</summary>
      public string? InheritedKinship { get; set; }

      /// <summary>
      ///   True when <see cref="InheritedFromName" /> RETIRED rather than died: the predecessor is alive, and the prompt
      ///   must not call them dead (a checkable falsehood). False on every profile reframed before 26/09/2026, when a
      ///   succession was always read as a death.
      /// </summary>
      public bool InheritedPredecessorRetired { get; set; }

      /// <summary>
      ///   Negotiation Phase 3: set once a cynical man has had the female player in a leveraged
      ///   transaction (intimacy traded for a favour). He remembers it and may press the advantage in
      ///   later talks. Adult-gated and only ever set for the exploiter archetype; false for everyone else.
      /// </summary>
      public bool IntimacyLeverageHeld { get; set; }

      /// <summary>
      ///   A brigand captor has LEARNED the player's name because the prisoner gave it up in a scene (a
      ///   brigand has no lords' register, so this is the only way he could know it). Persisted, so a
      ///   recurring nemesis keeps knowing it across captures. Additive and save-safe: old saves load false.
      ///   Ratified with Gabriel 2026-07-19. Meaningless for a lord captor (who knows names anyway) and never
      ///   persisted for an ephemeral synthesized bandit; it earns its keep on a nemesis profile.
      /// </summary>
      public bool CaptorLearnedPlayerName { get; set; }

      /// <summary>
      ///   This NPC's sex, mirrored from the live hero. Stated plainly in the prompt's identity
      ///   line so the LLM never has to guess pronouns (a female NPC was once narrated as "his").
      ///   Refreshed each session, so profiles created before this field are corrected on load.
      /// </summary>
      public bool IsFemale { get; set; }

      /// <summary>
      ///   The hero's age in years, refreshed each conversation. 0 when unknown, e.g. a profile
      ///   from a save written before this field existed.
      /// </summary>
      public int Age { get; set; }

      /// <summary>
      ///   Campaign-time hour (<c>CampaignTime.Now.ToHours</c>) of the last
      ///   POSITIVE relation gain granted through a relation-changing action.
      ///   Used by the consumer to throttle relationship growth (at most one
      ///   routine gain per cooldown window). Null = no gain recorded yet.
      ///   Game-agnostic: the SDK only stores it; the consumer defines the policy.
      /// </summary>
      public double? LastRelationGainHour { get; set; }

      /// <summary>
      ///   The game day the current window of gifts to the player opened, or null when none is on record. With
      ///   <see cref="GiftedInWindow" />, keeps a player from asking again for the same share of what is left of a purse
      ///   (Gabriel, 01/11/2026). The SDK only stores it; the consumer defines the policy. Additive: old saves read null.
      /// </summary>
      public int? GiftWindowStartDay { get; set; }

      /// <summary>What this character gave the player freely since <see cref="GiftWindowStartDay" />. Additive: old saves read 0.</summary>
      public int GiftedInWindow { get; set; }

      /// <summary>
      ///   Regard audit C1: the in-game hour of the last GRANTED intimacy relation bonus (the +3, cooldown-
      ///   bypassing gain). Its own dedicated cooldown, separate from <see cref="LastRelationGainHour" />, is what
      ///   stops a model that tags every reply "intimacy" from farming +3 per turn. Null = none granted yet.
      ///   Additive; absent on old saves (reads as null = no cooldown pending).
      /// </summary>
      public double? LastIntimacyGainHour { get; set; }

      /// <summary>
      ///   The campaign day a LETTER last earned regard with this character (Lordfadooboo, 28/09/2026): letters have
      ///   their own, slower pace, separate from <see cref="LastRelationGainHour" />, so a letter never spends a
      ///   meeting's warmth nor a meeting a letter's. Null = none yet. Additive; absent on old saves.
      /// </summary>
      public int? LastLetterRegardGainDay { get; set; }

      /// <summary>
      ///   The campaign day this character's clan standing gave its one-time warm start to their regard (tashmetu,
      ///   30/09/2026). Set once, never again, so the clan's standing can never wash away a quarrel later. Null = not
      ///   given yet. Additive; absent on old saves.
      /// </summary>
      public int? ClanStandingSeedDay { get; set; }

      /// <summary>
      ///   SELF-ESTEEM (30/09/2026, Lordfadooboo): how far what has befallen this character lately moves how he regards
      ///   himself from his baseline (rank, a personal draw, valour). Mends with time from
      ///   <see cref="SelfEsteemShiftDay" />; the mod's SelfEsteemPolicy owns the rules. Additive; 0 on old saves.
      /// </summary>
      public int SelfEsteemShift { get; set; }

      /// <summary>The day <see cref="SelfEsteemShift" /> was last set. Null = never. Additive.</summary>
      public int? SelfEsteemShiftDay { get; set; }

      /// <summary>The days this character was taken captive lately: each makes the next land harder (Maifailun). Additive.</summary>
      public List<int> SelfEsteemCapturedOnDays { get; set; } = new();

      /// <summary>
      ///   The day this character joined the player's company as a hired companion (fearente, 26/10/2026: a companion hired a
      ///   week before spoke of a childhood shared with the player). Null when never hired, or hired before it was kept. Additive.
      /// </summary>
      public int? JoinedPlayerCompanyDay { get; set; }

      /// <summary>The day of this character's last personal blow (a fief lost, a death in the house), for the mood of the day. Additive.</summary>
      public int? LastPersonalBlowDay { get; set; }

      /// <summary>The day of this character's last personal gladness (a fief gained, a tournament won), for the mood of the day. Additive.</summary>
      public int? LastPersonalGladnessDay { get; set; }

      /// <summary>What that blow was (the host's event name, e.g. "FiefLost"), so the day can name its cause. Additive.</summary>
      public string? LastPersonalBlowKind { get; set; }

      /// <summary>Whom or what it concerned ("Pravend", "your brother Olek"); null when none. Additive.</summary>
      public string? LastPersonalBlowSubject { get; set; }

      /// <summary>What that gladness was (the host's event name, e.g. "TournamentWon"). Additive.</summary>
      public string? LastPersonalGladnessKind { get; set; }

      /// <summary>Whom or what it concerned ("Lageta"); null when none. Additive.</summary>
      public string? LastPersonalGladnessSubject { get; set; }

      /// <summary>
      ///   Progressive-regard model: how many routine warm moments this NPC now demands for the NEXT +1 of personal
      ///   regard, minus one (tier 0 = 1 moment, tier 1 = 2 moments, tier 2 = 3, ...). Rises by one each time a +1
      ///   is granted (deep bonds get harder to deepen) and decays back down over time (see
      ///   <see cref="RegardResistanceStampHour" />), so trust cannot be farmed by leaving and returning. Additive;
      ///   absent on old saves (reads as 0 = warmth starts easy). Game-agnostic: the SDK only stores it; the
      ///   consumer (<c>CalradiaRemembers.Logic.RelationGate</c>) defines the curve and the decay period.
      /// </summary>
      public int RegardResistanceTier { get; set; }

      /// <summary>
      ///   Progressive-regard model: warm moments accrued so far toward the NEXT +1 of personal regard. Reaches
      ///   <see cref="RegardResistanceTier" /> + 1 to grant a +1 (then resets and the tier rises). Reset to 0 when a
      ///   tier decays, so partial progress does not persist across a long absence. Additive; 0 on old saves.
      /// </summary>
      public int RegardWarmthAccrued { get; set; }

      /// <summary>
      ///   Progressive-regard model: the in-game hour (<c>CampaignTime.Now.ToHours</c>) the resistance tier was last
      ///   raised or last decayed, the anchor the consumer measures decay from (one tier down per configured decay
      ///   period). Null = no resistance has ever built up. Additive; null on old saves.
      /// </summary>
      public double? RegardResistanceStampHour { get; set; }

      /// <summary>
      ///   Duels: the game day on which the player and this NPC last crossed blades. The consumer's cooldown
      ///   policy reads it to refuse a fresh challenge too soon after the last one, so a duel stays a grave
      ///   matter instead of a daily treadmill. Null = these two have never dueled, which is never on cooldown.
      ///   Additive; absent on old saves (reads as null = never dueled).
      ///   Game-agnostic: the SDK only stores it; the consumer defines the cooldown window.
      /// </summary>
      public int? LastDuelDay { get; set; }

      /// <summary>
      ///   teach_skill: campaign-time hour (<c>CampaignTime.Now.ToHours</c>) of the last skill lesson this NPC
      ///   actually gave the player, mirroring <see cref="LastRelationGainHour" />'s cooldown-stamp shape so one
      ///   NPC cannot be re-asked for a fresh lesson every turn. Null = never taught before, which is never on
      ///   cooldown. Additive and save-safe: an older save loads this null. Game-agnostic: the SDK only stores
      ///   it; the consumer (<c>CalradiaRemembers.Logic.TeachSkillPolicy</c>) defines the cooldown window.
      /// </summary>
      public double? LastTaughtHour { get; set; }

      /// <summary>
      ///   Compact per-conversation summaries. Useful for diagnostics.
      ///   Not currently injected into the prompt — see <see cref="Events" />.
      ///   Null means the NPC has never met the player.
      /// </summary>
      public string? MemoryDigest { get; set; }

      /// <summary>
      ///   What this character carries away from its meetings with the player beside the events (lasting changes, the
      ///   bond, unsettled matters, secrets), updated at a chat's close when the host's "Lasting memory of meetings" is on
      ///   (Stage 2 of the group-scene plan, 28/11/2026). Additive: null on every older save, and then the prompt is
      ///   unchanged. Lives apart from <see cref="Events" />, so memory compression never folds it away.
      /// </summary>
      public MeetingMemory? MeetingMemory { get; set; }

      /// <summary>
      ///   Who this character is beneath the game sheet (voice, mask, fear, limit, a private secret), generated ONCE by the
      ///   host when its "Deeper characters" switch is on (Stage 4 of the group-scene plan, 28/11/2026) and never regenerated,
      ///   so the character keeps one nature across meetings. Additive: null on every older save, and then the prompt is
      ///   unchanged. Lives apart from <see cref="Events" />, so memory compression never folds it away.
      /// </summary>
      public GeneratedDepth? GeneratedDepth { get; set; }

      /// <summary>
      ///   Settable since 16/09/2026, for the same reason Faction and Clan are refreshed at every conversation
      ///   open: a frozen creation-time value keeps introducing somebody as who they USED to be. A hero can be
      ///   renamed at runtime — by the player for a companion, or by another mod — and the old name then led
      ///   every prompt and expanded into {{char}} for the rest of the campaign (audit, 15/09/2026).
      /// </summary>
      public required string Name { get; set; }

      public string? Personality { get; set; }

      private readonly List<PlayerLetter> _receivedPlayerLetters = new();

      /// <summary>
      ///   Letters the player has sent to this NPC. In transit until
      ///   <see cref="PlayerLetter.DeliveryDay" />; injected into the NPC's system
      ///   prompt while delivered but unread, then marked read after the first
      ///   dialogue response that follows delivery.
      ///   Persisted across sessions via the store's JSON serializer.
      /// </summary>
      public List<PlayerLetter> ReceivedPlayerLetters
      {
         get => _receivedPlayerLetters;
         init => _receivedPlayerLetters = value ?? new List<PlayerLetter>();
      }

      /// <summary>
      ///   Formatted description of the NPC's key in-game relationships:
      ///   liege, friends, enemies, family. Built from live game state and
      ///   refreshed on every session launch — not a stable identity field.
      ///   Null until the first session launch after profile creation.
      /// </summary>
      public string? Relationships { get; set; }

      /// <summary>
      ///   The NPC's close family alone (spouse, parents, children, siblings), the same words as the family part of
      ///   <see cref="Relationships" />, refreshed with it. The Compact prompt drops RELATIONSHIPS whole and keeps
      ///   this: fearente (Nexus, 29/10/2026) met a brother who spoke of a son "Lorgand" when he has a daughter,
      ///   and a character who is never told who their children are fills the gap. Null until refreshed.
      /// </summary>
      public string? Family { get; set; }

      /// <summary>
      ///   This NPC's OWN personal opinion of the player — independent of the
      ///   clan's collective standing. Per-NPC, persisted, moved only through the
      ///   gated relation action. Clamped to [-100, 100]. Negative = hostile.
      ///   May diverge from <see cref="ClanRelationWithPlayer" /> (e.g. a secret
      ///   fondness despite the clan's enmity).
      /// </summary>
      public int ReputationWithPlayer { get; set; }

      /// <summary>
      ///   Optional romantic profile. Null if the consumer disabled romantic
      ///   features at profile creation, or if this NPC was created before
      ///   the feature existed. Persisted across sessions once created.
      /// </summary>
      public RomanticProfile? Romantic { get; set; }

      private readonly List<PendingLetter> _sentLetters = new();

      /// <summary>
      ///   Letters this NPC has sent (or is about to send) to the player. Holds every
      ///   letter in all states — in transit, delivered, and replied — so the full
      ///   correspondence history is available for prompt injection and anti-spam checks.
      ///   Persisted across sessions via the store's JSON serializer.
      /// </summary>
      public List<PendingLetter> SentLetters
      {
         get => _sentLetters;
         init => _sentLetters = value ?? new List<PendingLetter>();
      }

      private readonly List<string> _relayedWorldEventIds = new();

      /// <summary>
      ///   Realm-tidings dedup ledger: the ids of world events this NPC has already RELAYED to the player in an
      ///   unbidden "news of the realm" letter, so one friend never relays the same event twice. The realm-tidings
      ///   selection reads this as the already-sent set; the mod appends to it (capped, drop-oldest) when it queues
      ///   such a letter. Additive and save-safe: a save written before this feature loads this empty, which reads
      ///   correctly as "this NPC has relayed nothing yet" rather than needing a migration.
      /// </summary>
      public List<string> RelayedWorldEventIds
      {
         get => _relayedWorldEventIds;
         init => _relayedWorldEventIds = value ?? new List<string>();
      }

      private readonly List<ScheduledLetter> _scheduledLetters = new();

      /// <summary>
      ///   Courier audit 2.5: letters this NPC has COMMITTED to send later but has not yet written (currently
      ///   only the child-support demand, due some days after a birth). The intention is persisted here, and the
      ///   content is generated at the scheduled day with bounded retry, so an LLM outage at the moment of the
      ///   birth no longer loses the pension (and its quest) forever, and the old "stamp SentOnDay in the future"
      ///   hack is gone. Empty on saves made before this existed (graceful, additive).
      /// </summary>
      public List<ScheduledLetter> ScheduledLetters
      {
         get => _scheduledLetters;
         init => _scheduledLetters = value ?? new List<ScheduledLetter>();
      }

      private readonly List<LetterCandidateIntent> _letterCandidates = new();

      /// <summary>
      ///   B2 (mailbox scheduler wiring): unprompted letters this NPC WANTS to write but has not yet been
      ///   allowed to. An event handler (battle won, tournament taken, birth announced) enqueues one of these
      ///   instead of writing immediately; the mod's daily mailbox scheduler weighs it against every other
      ///   candidate and every other correspondent's own backlog, and only releases the winner. Empty on saves
      ///   made before this existed (graceful, additive).
      /// </summary>
      public List<LetterCandidateIntent> LetterCandidates
      {
         get => _letterCandidates;
         init => _letterCandidates = value ?? new List<LetterCandidateIntent>();
      }

      private readonly List<TroopLoan> _troopLoans = new();

      /// <summary>
      ///   Soldiers this NPC has lent the player for a task, and which return when that task ends (see
      ///   <see cref="TroopLoan" />). Additive and save-safe: an older save loads this empty, which reads
      ///   correctly as "this lord has nothing out on loan" rather than needing a migration.
      /// </summary>
      public List<TroopLoan> TroopLoans
      {
         get => _troopLoans;
         init => _troopLoans = value ?? new List<TroopLoan>();
      }

      /// <summary>
      ///   Name of this NPC's current spouse, or null if the NPC is single or widowed.
      ///   Refreshed from live game state on every session launch so it stays accurate
      ///   as Bannerlord events (death, remarriage) alter marital status.
      ///   Drives the intimacy-consent rules injected by <see cref="PromptBuilder" />.
      /// </summary>
      public string? SpouseName { get; set; }

      /// <summary>Stance axis — intimidation by the player (0..+100); fades over time.</summary>
      public int StanceFear { get; set; }

      /// <summary>
      ///   Campaign-time hour of the last accepted spoken stance-round, so spoken influence on the
      ///   stance axes can be rate-limited. Null = none yet. Game-agnostic: the SDK only stores it.
      /// </summary>
      public double? StanceLastWordHour { get; set; }

      /// <summary>
      ///   Game-day this NPC last acted on their stance toward the player unbidden (a hostile or favourable
      ///   letter), so "stance with teeth" rate-limits how often one lord reaches out. 0 = never. Game-agnostic.
      /// </summary>
      public int StanceLastConsequenceDay { get; set; }

      /// <summary>
      ///   Game-day this NPC armed an attempt on the player's life (a town ambush), or 0 when none is laid.
      ///   Set when the stance hardens to murderous intent; cleared once the ambush springs or is called off.
      ///   Game-agnostic: the SDK only stores it.
      /// </summary>
      public int StanceAmbushArmedDay { get; set; }

      /// <summary>Stance axis — esteem for the player's worth and prowess (−100..+100).</summary>
      public int StanceRespect { get; set; }

      /// <summary>
      ///   Stance axis — the NPC's faith in the player's word and deals (−100..+100). Part of the
      ///   multi-axis posture toward the player; Affection is mirrored from
      ///   <see cref="ReputationWithPlayer" />. Moved weakly by words and strongly by proven deeds
      ///   (the consumer's StanceGate). Defaults to 0 (neutral) on profiles from older saves.
      /// </summary>
      public int StanceTrust { get; set; }

      /// <summary>
      ///   Short personality archetype derived from the NPC's traits.
      ///   E.g., "Pitiless", "Decent And Kind", "The Charming Manipulator".
      /// </summary>
      public string? Trait { get; set; }

      /// <summary>
      ///   Applies memory, reputation, and event (if any) from a parsed response
      ///   in a single call. The current game day is required to timestamp events.
      /// </summary>
      /// <remarks>
      ///   Obsolete: this overlapped with <see cref="ProfileMutator.Apply" /> (which also
      ///   clamps reputation, guards duplicate FirstMeeting events, and advances the romantic
      ///   arc) via a second, divergent path. Delegates to it now so both paths behave
      ///   identically; still persists the memory digest, which <see cref="ProfileMutator" />
      ///   deliberately does not (the memory section is descriptive-only there).
      /// </remarks>
      [Obsolete("Use ProfileMutator.Apply(profile, response, gameDay) directly instead.")]
      public void ApplyConversationResult(ParsedResponse response, int gameDay)
      {
         if (response.Memory != null) ApplyMemoryUpdate(response.Memory);
         ProfileMutator.Apply(this, response, gameDay);
      }

      // ── Tell Don't Ask ────────────────────────────────────────────────────

      public void ApplyMemoryUpdate(ConversationMemory memory)
      {
         string entry = $"[{memory.Topic}] sentiment:{memory.Sentiment}" +
                        (memory.Decision != null
                           ? $" decision:{memory.Decision}"
                           : string.Empty);
         MemoryDigest = string.IsNullOrEmpty(MemoryDigest)
            ? entry
            : MemoryDigest + "\n" + entry;
      }

      /// <summary>Stamps a parsed event with the current game day and records it.</summary>
      [Obsolete("Use ProfileMutator.ApplyNotableEvent(profile, type, summary, gameDay) instead " +
                "(adds the duplicate-FirstMeeting guard).")]
      public void ApplyNotableEvent(ParsedEventData data, int gameDay)
         => ProfileMutator.ApplyNotableEvent(this, data.Type, data.Summary, gameDay);

      [Obsolete("Use ProfileMutator.ApplyReputationDelta(profile, delta) instead (adds the [-100, 100] clamp).")]
      public void ApplyReputationDelta(ReputationDelta delta)
      {
         if (!delta.ClanDelta.HasValue) return;
         ProfileMutator.ApplyReputationDelta(this, delta.ClanDelta.Value);
      }
   }
}
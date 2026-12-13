// Code written by Gabriel Mailhot, 23/06/2026.

#region

using System.Collections.Generic;
using NpcMemoryService.Core.Prompts;

#endregion

namespace NpcMemoryService.Core.Models
{
   /// <summary>
   ///   Stolen Love pillar: how a THIRD-PARTY-married NPC stands toward the player's advances. The default keeps
   ///   the ordinary infidelity rule so nothing changes unless the host opts the pillar in.
   /// </summary>
   public enum MarriedSeductionStance
   {
      /// <summary>Pillar off, or not a third-party marriage: the ordinary "infidelity at deep trust" rule applies unchanged.</summary>
      NotApplicable,

      /// <summary>The player has genuinely won them past their marriage and nature: the affair may open as infidelity.</summary>
      Seducible,

      /// <summary>Their honour or a happy marriage refuses: they hold firm to their vows however high the player's standing.</summary>
      Resistant
   }

   /// <summary>
   ///   Captures the volatile, per-encounter state that the LLM needs to react
   ///   appropriately: where the conversation takes place, the diplomatic
   ///   situation, the player's standing with respect to the NPC, and how much
   ///   time has passed since they last met.
   ///   This is INJECTED into the volatile section of the system prompt so the
   ///   LLM can adapt its tone without us having to bake it into the persistent
   ///   <see cref="NpcProfile" />.
   /// </summary>
   public sealed class EncounterContext
   {
      /// <summary>
      ///   How aggressively to trim the system prompt for a small / short-context model (the "Compact prompt"
      ///   option). <see cref="LeanPromptLevel.Full" /> (default) sends everything; <see cref="LeanPromptLevel.Lean" />
      ///   drops the heavy flavour/context sections so the prompt fits a ~4k–8k context and the model still replies.
      /// </summary>
      public LeanPromptLevel LeanLevel
      {
         get => _leanLevel;
         init => _leanLevel = value;
      }

      private LeanPromptLevel _leanLevel;

      /// <summary>
      ///   This same encounter at another prompt level: the compact prompt CR turns to when the full one does not fit a
      ///   local model's declared context window (ContextFitPolicy). A shallow copy; nothing else changes.
      /// </summary>
      public EncounterContext WithLeanLevel(LeanPromptLevel level)
      {
         var copy = (EncounterContext) MemberwiseClone();
         copy._leanLevel = level;

         return copy;
      }

      /// <summary>An empty context (all fields Unknown). Use when no game state is available.</summary>
      public static EncounterContext Empty { get; } = new();

      /// <summary>
      ///   ONE generic, host-composed, prompt-ready block of extra action teachings — the extension
      ///   surface every future conversation-action verb rides on, instead of a dedicated
      ///   <c>EncounterContext</c> field and a hardcoded <c>PromptBuilder</c> section per verb. The
      ///   consumer (the game mod) gathers its own eligibility facts, decides which verbs currently
      ///   apply, and composes their full teaching text (including the <c>[ACTION]</c> format each
      ///   one expects) into this single string. Rendered verbatim, right after the core GAME ACTIONS
      ///   section, when non-blank. Null/empty means no extra verb is currently taught.
      ///   Per-conversation stable (does not change turn to turn for the same NPC), so it sits in the
      ///   prefix-cacheable region of the prompt. SKIPPED in <see cref="LeanPromptLevel.Lean" />: a
      ///   small model gets only the minimal action contract, not the extended verb set.
      /// </summary>
      public string? ExtraActionTeachings { get; init; }

      /// <summary>
      ///   The deeds that CANNOT be done in this conversation, host-composed and prompt-ready, so the model
      ///   knows the gating BEFORE it declares anything instead of being refuted after (Gabriel's ruling,
      ///   09/09/2026: "il faudrait que le LLM declare en connaissant deja le gating"). The twin of
      ///   <see cref="ExtraActionTeachings" /> and rendered immediately after it, deliberately as its OWN field
      ///   rather than appended to that string: the host reads that string's emptiness to mirror which verbs were
      ///   taught this turn, so folding refusals into it would report the extended verb set as TAUGHT on exactly
      ///   the turns it was refused. Null/empty means nothing worth naming is shut, which is the ordinary case.
      ///   SKIPPED in <see cref="LeanPromptLevel.Lean" />, like the teachings it mirrors.
      /// </summary>
      public string? UnavailableDeeds { get; init; }

      /// <summary>
      ///   The player-chosen NARRATIVE STYLE: a prompt-ready block of rules describing HOW the prose is written
      ///   (the voice, the rhythm, how much is shown), loaded by the host from an editable style file and
      ///   rendered verbatim. Complementary to the behaviour guidelines, which say WHO the character is: a style
      ///   never changes who they are or what they would do, only how the writing reads. GLOBAL by design, the
      ///   same style serves every conversation (adult scenes included) and BOTH models, since the roleplay/NSFW
      ///   model is chosen at the client layer while this rides the shared system prompt. Stable for a whole
      ///   conversation, so it sits in the cacheable prefix. Null or empty renders nothing.
      /// </summary>
      public string? NarrativeStyle { get; init; }

      /// <summary>
      ///   How THIS character speaks, host-composed in the second person: a habit of speech, how freely they curse, how
      ///   their piety shows (Gabriel, 10/11/2026: a voice of their own per character). Rendered verbatim under YOUR
      ///   VOICE; an authored backstory's own voice comes first. Derived from the character, never saved, so it is the
      ///   same in every conversation and sits in the cacheable prefix. Null or empty renders nothing.
      /// </summary>
      public string? CharacterVoice { get; init; }

      /// <summary>
      ///   How readily THIS character believes the player, host-composed in the second person (Gabriel, 10/11/2026): hard
      ///   to fool, or trusting, or wary because the player broke faith with them before. Null for the ordinary, who need
      ///   no word. Belief only: what they give or do on the player's word still follows the claims rule. Stable for a
      ///   conversation, so it sits in the cacheable prefix.
      /// </summary>
      public string? CredulityNote { get; init; }

      /// <summary>
      ///   The PLAYER's appearance in the THIRD person (Subject voice), composed by the host from derived body
      ///   facts plus any authored prose. Rendered under THE PLAYER so the NPC pictures the player consistently
      ///   and stops inventing their looks. Null/empty renders nothing.
      /// </summary>
      public string? PlayerAppearance { get; init; }

      /// <summary>
      ///   The SPEAKING NPC's OWN appearance in the SECOND person (Self voice), so it grounds its self-image and
      ///   never invents contradictory looks. Rendered near the NPC's identity. Null/empty renders nothing.
      /// </summary>
      public string? NpcSelfAppearance { get; init; }

      /// <summary>
      ///   More of who the speaking character is, written by other mods through the host's character-text door (Bhelogan,
      ///   Discord, 14/11/2026): facts of their life, already bounded and filtered for the prompt's level by the host. Stable
      ///   within a conversation (it sits in the cached part). Null/empty renders nothing.
      /// </summary>
      public string? NpcModBackstory { get; init; }

      /// <summary>
      ///   What the speaking character keeps to themself, written by other mods (a secret): true and known to them alone, never
      ///   shown to the player by the host. Already bounded by the host. Null/empty renders nothing.
      /// </summary>
      public string? NpcModPrivate { get; init; }

      /// <summary>
      ///   More of who the player is, written by other mods through the host's character-text door, rendered under THE PLAYER
      ///   after the player's own description. Already bounded by the host. Null/empty renders nothing.
      /// </summary>
      public string? PlayerModText { get; init; }

      /// <summary>
      ///   Equipment-awareness pillar (2026-08-29): the PLAYER's notable equipped gear in the THIRD person
      ///   (Subject voice), composed by the host from live equipped items via the pure EquipmentNotabilityPolicy
      ///   (CalradiaRemembers.Logic). A modder reported that CR feeds NO equipment to the prompt at all, so an
      ///   NPC's reaction to fine or shabby attire was pure guesswork. Rendered right after PlayerAppearance.
      ///   Null/empty when nothing stands out (an ordinary loadout is deliberately left unvoiced).
      /// </summary>
      public string? PlayerGear { get; init; }

      /// <summary>
      ///   The SPEAKING NPC's OWN notable equipped gear in the SECOND person (Self voice), so a gift they now
      ///   wield (a companion's mastercraft blade, a gifted legendary sword) is something they can actually
      ///   reference. Rendered right after NpcSelfAppearance. Null/empty when nothing stands out.
      /// </summary>
      public string? NpcSelfGear { get; init; }

      /// <summary>
      ///   A ready-to-inject second-person line telling a pregnant female NPC that she is aware of her own
      ///   pregnancy and must never deny being with child (fixes a player report: a pregnant NPC denied it
      ///   when asked, since her state was never injected into the prompt before this field existed). Built
      ///   game-side by <c>PregnancyNotePolicy</c>, mirroring <see cref="LifeStageDescriber" />'s pattern of
      ///   turning a raw fact into identity-section colour. Rendered right after the age/life-stage line, in
      ///   the NPC's own identity, never the player's. Empty string when the NPC is not pregnant.
      /// </summary>
      public string PregnancyNote { get; init; } = "";

      /// <summary>
      ///   True when a bandit captor has ALREADY dealt with the player (his profile carries memories of
      ///   them), so the "brigands do not know your name" perception no longer applies: he greets a captive
      ///   he knows of old, by name. False on a first encounter, where learning the name in-scene stays part
      ///   of the fiction.
      /// </summary>
      public bool CaptorKnowsPlayer { get; init; }

      /// <summary>
      ///   The GROUNDED quest menu: the tasks this giver can truly hand out RIGHT NOW, pre-validated
      ///   against the live world by the host (a real infested hideout, a real enemy lord, a real war),
      ///   one "- type (target_field: Name): cue" line each. When non-blank, the quest teaching offers
      ///   ONLY these, targets verbatim, so a registered quest succeeds by construction. Null/empty
      ///   falls back to the generic type catalogue (host supplied no scan). Per-conversation stable.
      /// </summary>
      public string? ViableQuestMenu { get; init; }

      /// <summary>
      ///   When true, NO quest is taught or offered this turn: the "YOUR QUESTS" list, the native-quest note,
      ///   and the [QUEST] offering vocabulary are all withheld, exactly as for a captive scene. The host sets it
      ///   for turns where a quest has no place (2026-08-23: NSFW mode, so an intimate scene never mints a quest
      ///   from a vow). Independent of <see cref="PlayerStatusVsNpc.Captive" />, which suppresses quests too.
      /// </summary>
      public bool SuppressQuests { get; init; }

      /// <summary>
      ///   The character holds a role in a written tale under way (fkasad, 07/10/2026: the tale's lord also handed out a
      ///   hideout task, and the journal showed two targets at once). The tale is their errand: no other task is taught.
      ///   Tasks already given are still listed.
      /// </summary>
      public bool InActiveWrittenTale { get; init; }

      /// <summary>
      ///   COUNCIL_ACTIONS.md Partie 5 (the "Caladog" case): true only when the host's own MCM opt-in
      ///   (mod: <c>ModSettings.AllowFiefAndMarriageQuestRewards</c>) is ON. Default FALSE preserves today's
      ///   behavior byte for byte: <c>PromptBuilder.AppendQuestInstructions</c> renders the existing
      ///   guardrail exactly as before (never promise a fief, a title, or yourself in marriage as the price
      ///   of a task) and teaches neither <c>grant_fief</c> nor <c>marriage_reward</c> as a reward_grant.
      ///   When true, the guardrail is relaxed to ALLOW a fief or a marriage as a quest reward, but only
      ///   through the reward_grant channel (never a bare narrative promise), and only when the giver's own
      ///   house can truly honor it: the consumer (<c>QuestFactory.ResolveReward</c>) re-checks that at
      ///   issuance regardless of what this flag teaches, and again at payout, so the flag only ever
      ///   widens what the NPC is TAUGHT to offer, never what the bridge will actually deliver.
      /// </summary>
      public bool FiefAndMarriageQuestRewardsAllowed { get; init; }

      /// <summary>
      ///   Who is acting this beat: the lead captor, another single member of the band taking
      ///   their turn, or the remaining members acting on the prisoner together at once.
      /// </summary>
      public CaptiveAggressorKind AggressorKind { get; init; } = CaptiveAggressorKind.Lead;

      /// <summary>
      ///   An optional "what already happened this scene" note for a REPEAT captive act, so the beat continues from
      ///   where the scene stands instead of restarting (re-undressing an already-stripped prisoner, acting as
      ///   though nothing has happened after a climax). The host fills it from
      ///   <c>CalradiaRemembers.Logic.Captivity.CaptiveSceneContinuityPolicy</c> only when its opt-in switch is on
      ///   and an act has already finished; null or empty otherwise, and the prompt is then unchanged. Rendered
      ///   inside the captive stage directive, which already gates on a Hardcore sexual player-captive scene.
      /// </summary>
      public string SceneContinuityNote { get; init; }

      /// <summary>
      ///   Opt-in (the "Voiced captive aggressors" switch): tell the captive scene to narrate the captors' actions
      ///   in the THIRD person ("she", "he", by name) with speech quoted, and the prisoner alone in the second
      ///   person ("you") so the player lives it from the inside, in place of the first-person captor actions the
      ///   default contract allows. Null/false: the default captive voice, unchanged.
      /// </summary>
      public bool CaptiveNovelNarration { get; init; }

      /// <summary>
      ///   How the captive scene is staged (Gabriel 05/12/2026): the opening framing, and for Blindfolded a scene-long
      ///   rule that the prisoner sees nothing. None (the default) leaves the scene as it was.
      /// </summary>
      public CaptiveSceneSetup CaptiveSetup { get; init; }

      /// <summary>
      ///   Opt-in: this captive beat is an ABUSE (<see cref="CaptiveSceneIntentRules.IsAbuse" />), so the captors
      ///   take their OWN pleasure from the prisoner and the prisoner's release is denied, never a treat given to
      ///   them. False: the stage directive says nothing either way (the default).
      /// </summary>
      public bool CaptiveAbuseTakesOnly { get; init; }

      /// <summary>
      ///   Opt-in: THIS turn is spoken by a stepped-up secondary aggressor in their OWN voice (not the lead captor
      ///   narrating them), paired with <see cref="LeadCaptorName" />. The stage directive then tells them to act
      ///   for their own appetite but with the lead's leave, fearing and never displacing the lead. False: the lead
      ///   narrates the other, as before.
      /// </summary>
      public bool SpeakerIsSteppingUpAggressor { get; init; }

      /// <summary>The lead captor's name, shown to a voiced stepped-up aggressor so they defer to them by name.</summary>
      public string LeadCaptorName { get; init; }

      /// <summary>
      ///   Opt-in: THIS beat is SHARED (<see cref="CaptiveSceneIntentRules" />-agnostic; drawn per beat by
      ///   <c>CaptiveSharedBeatPolicy</c>), so the captors present all act on the prisoner AT ONCE, each in their own
      ///   manner, rather than one taking a solo turn. False: the beat is focal (one actor leads), as before.
      /// </summary>
      public bool CaptiveSharedBeat { get; init; }

      /// <summary>
      ///   The acting captor's own appetite this scene (drawn per captor at scene start by
      ///   <c>CaptorAppetitePolicy</c>), so their character shapes how and whether they act (the lead's appetite is
      ///   what makes "takes first" and "only watches" two draws). <see cref="CaptorAppetite.Unset" /> renders
      ///   nothing, so a stock scene is unchanged.
      /// </summary>
      public CaptorAppetite CaptorAppetite { get; init; } = CaptorAppetite.Unset;

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the appoint_governor action (2026-08-05, the
      ///   reference personal-command verb brought to BOTH pipelines). The host's own EncounterContextBuilder has
      ///   proven, via CalradiaRemembers.Logic.Assemblies.GovernorAppointmentPolicy.CanOfferAppointment (the same
      ///   eligibility the council's own ResolutionOfferingResolver reduces to), that the player still leads their
      ///   clan, this NPC is an available member of that clan, and the clan holds at least one town or castle with
      ///   no governor. A PARALLEL, separate teaching path to the council's [RESOLUTION] offering
      ///   (<see cref="CouncilOfferedResolutionKinds" />): this drives a normal 1:1 [ACTION] instead, and the game
      ///   bridge re-checks every gate before seating anyone (the prompt is advice, the bridge is law). Default
      ///   false, so an ordinary conversation teaches nothing.
      /// </summary>
      public bool NpcCanBeAppointedGovernor { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="NpcCanBeAppointedGovernor" />: the player-clan fiefs (towns or castles)
      ///   with no governor seated that this NPC could be named to, as a ready "Name, Name" list the prompt names
      ///   verbatim so the model grounds the target_fief field on a real, currently-vacant holding rather than
      ///   inventing one. Null or empty otherwise.
      /// </summary>
      public string? AppointableFiefs { get; init; }

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the assign_party_role action (2026-08-05, the
      ///   party-command batch brought to BOTH pipelines). The host's own EncounterContextBuilder has proven, via
      ///   CalradiaRemembers.Logic.Assemblies.PartyCommandOfferPolicy.CanOfferAssignRole (the same
      ///   TargetInPlayerParty eligibility the council's own offering reads), that this NPC is one of the player's
      ///   companions who currently rides in the main party. A PARALLEL, separate teaching path to the council's
      ///   [RESOLUTION] offering: this drives a normal 1:1 [ACTION], and the game bridge re-checks every gate before
      ///   setting a role (the prompt is advice, the bridge is law). Default false.
      /// </summary>
      public bool NpcCanBeAssignedPartyRole { get; init; }

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the rejoin_party action (2026-08-05, the
      ///   party-command batch). The host has proven, via
      ///   CalradiaRemembers.Logic.Assemblies.PartyCommandOfferPolicy.CanOfferRejoinParty (the council's own
      ///   TargetOutOfPlayerParty fact), that this NPC is one of the player's companions, alive and free, currently
      ///   OUTSIDE the main party and not leading a company of their own. A PARALLEL path to the council's
      ///   [RESOLUTION] offering; the game bridge re-checks every gate before adding anyone back. Default false.
      /// </summary>
      public bool NpcCanRejoinParty { get; init; }

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the dispatch_mission action (2026-08-05, the
      ///   party-command batch). The host has proven, via
      ///   CalradiaRemembers.Logic.Assemblies.PartyCommandOfferPolicy.CanOfferDispatchMission (the same
      ///   TargetInPlayerParty fact assign_party_role reads, plus that they are free to ride out), that this NPC is
      ///   a companion in the main party not already away on an errand. A PARALLEL path to the council's [RESOLUTION]
      ///   offering; the game bridge re-checks every gate, and the mission system picks the destination. Default false.
      /// </summary>
      public bool NpcCanBeDispatchedOnMission { get; init; }

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the grant_fief action (2026-08-05, the
      ///   suzerain-command batch brought to BOTH pipelines). The host's own EncounterContextBuilder has proven, via
      ///   CalradiaRemembers.Logic.Assemblies.FiefTransferPolicy.CanOfferGrant (the same eligibility the council's own
      ///   offering reduces to), that the player actually RULES a kingdom, this NPC is a vassal of a separate house in
      ///   that kingdom, and the player's own clan holds a grantable crown fief. A PARALLEL, separate teaching path to
      ///   the council's [RESOLUTION] offering; the game bridge re-checks every gate before any fief moves. Default false.
      /// </summary>
      public bool NpcCanBeGrantedFief { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="NpcCanBeGrantedFief" />: the player-clan crown fiefs (towns or castles) the
      ///   sovereign could grant to this vassal, as a ready "Name, Name" list the prompt names verbatim so the model
      ///   grounds the target_fief field on a real holding rather than inventing one. Null or empty otherwise.
      /// </summary>
      public string? GrantableFiefs { get; init; }

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the revoke_fief action (2026-08-05, the
      ///   suzerain-command batch). The host has proven, via
      ///   CalradiaRemembers.Logic.Assemblies.FiefTransferPolicy.CanOfferRevoke, that the player actually RULES a
      ///   kingdom, this NPC is a vassal of a separate house in that kingdom, and that vassal's own clan holds a
      ///   revocable fief. A PARALLEL path to the council's [RESOLUTION] offering; the game bridge re-checks every gate
      ///   before any fief is stripped. Default false.
      /// </summary>
      public bool NpcCanHaveFiefRevoked { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="NpcCanHaveFiefRevoked" />: this NPC's own clan's fiefs (towns or castles)
      ///   the sovereign could strip from them, as a ready "Name, Name" list the prompt names verbatim so the model
      ///   grounds the target_fief field on a real fief the vassal actually holds. Null or empty otherwise.
      /// </summary>
      public string? RevocableFiefs { get; init; }

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the expel_from_clan action (2026-08-05, the
      ///   suzerain-command batch). The host has proven, via
      ///   CalradiaRemembers.Logic.Assemblies.ExpulsionPolicy.CanOfferExpel, that the player still LEADS their clan
      ///   and this NPC is a live, present companion of it who is not the player's own spouse and not away on an
      ///   errand. A PARALLEL path to the council's [RESOLUTION] offering; the game bridge re-checks every gate before
      ///   casting anyone out. Default false.
      /// </summary>
      public bool NpcCanBeExpelledFromClan { get; init; }

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the grant_stipend action (2026-08-05, one of the two
      ///   personal-command verbs that touch PERSISTED save state, brought to BOTH pipelines). The host's own
      ///   EncounterContextBuilder has proven, via CalradiaRemembers.Logic.Assemblies.StipendPolicy.CanOfferStipend
      ///   (the same eligibility the council's own offering reduces to), that this NPC is one of the player's own clan
      ///   companions, no stipend is already running for them, and the player can cover at least the cheapest tranche.
      ///   A PARALLEL, separate teaching path to the council's [RESOLUTION] offering; the game bridge re-checks every
      ///   gate (including the already-running one, against live persisted state) before funding a tranche. Default false.
      /// </summary>
      public bool NpcCanBeGrantedStipend { get; init; }

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the swear_oath action (2026-08-05, one of the two
      ///   personal-command verbs that touch PERSISTED save state). The host has proven, via
      ///   CalradiaRemembers.Logic.Assemblies.OathOfferPolicy.CanOfferOath (the same eligibility the council's own
      ///   ChatViewModel.AnySeatedMemberCanSwearOath reduces to), that this NPC is alive, free, not the player, carries
      ///   no oath already outstanding, and plausibly qualifies for at least one verifiable oath kind. A PARALLEL path
      ///   to the council's [RESOLUTION] offering; the game bridge re-checks every gate before recording an oath. Default false.
      /// </summary>
      public bool NpcCanSwearOath { get; init; }

      /// <summary>
      ///   True when the 1:1 conversation path may teach this NPC the mediate_peace action (2026-08-06, third-party
      ///   war mediation). The host's own EncounterContextBuilder has proven, via
      ///   CalradiaRemembers.Logic.PeaceMediationPolicy.CanMediate, that this NPC is a FACTION LEADER whose faction
      ///   is at war with at least one other realm AND the player carries genuine noble standing (clan tier) and
      ///   the leader's deep trust. The player, acting as a MEDIATOR, brokers peace between this leader's faction
      ///   and a NAMED enemy realm (see <see cref="MediatablePeaceFactions" /> for the grounded target list); the
      ///   player's own faction need not be involved. Distinct from the council Parley's make_peace, which ends a
      ///   war of the player's OWN faction: this is a THIRD-PARTY peace. The game bridge re-checks every gate
      ///   before any war ends (the prompt is advice, the bridge is law), and in v1 only this talked-to leader
      ///   consents (the enemy's assent is abstracted). Default false, so an ordinary conversation teaches nothing.
      /// </summary>
      public bool PlayerCanMediatePeace { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="PlayerCanMediatePeace" />: the enemy realms this leader's faction is
      ///   currently at war with, as a ready "Name, Name" list the prompt names verbatim so the model grounds the
      ///   target_faction field on a real war rather than inventing one. Since a leader may hold several wars at
      ///   once, this lets the model name WHICH enemy realm the peace is brokered with. Null or empty otherwise.
      /// </summary>
      public string? MediatablePeaceFactions { get; init; }

      /// <summary>
      ///   The captor's intent for this encounter. Only meaningful when
      ///   <see cref="PlayerStatus" /> == <see cref="PlayerStatusVsNpc.Captive" />.
      ///   Controls the specific framing injected into the captive prompt section
      ///   and the scene-opening cue sent to the LLM as the first stimulus.
      /// </summary>
      public CaptiveSceneIntent CaptiveIntent { get; init; } = CaptiveSceneIntent.Interrogation;

      /// <summary>In a captor's talk: the ransom the game names, which the player has on them; 0 when none is on offer.</summary>
      public int CaptorRansomPrice { get; init; }

      /// <summary>In a captor's talk: the days of the oath he would free the player on; 0 when he asks none.</summary>
      public int CaptorParoleDays { get; init; }

      /// <summary>In a captor's talk: the name of his own man the player holds, whom he would take in exchange; null when there is none.</summary>
      public string? CaptorExchangeCaptive { get; init; }

      /// <summary>In a captor's talk: the realm the oath of parole is sworn about.</summary>
      public string? CaptorParoleRealm { get; init; }

      /// <summary>The one legend this character carries, with what it is to them; null when none has reached them (DepaHN, 27/10/2026).</summary>
      public string? LegendKnown { get; init; }

      /// <summary>True when this character, at war with the player, has resolved not to raid the player's villages.</summary>
      public bool SparesPlayerVillages { get; init; }

      /// <summary>
      ///   True when the captive scene is physically happening ABOARD A SHIP on open water (the captor's
      ///   holding party, or the captor's own live party, is at sea right now). Distinct from
      ///   <see cref="AtSea" />: that flag tracks the PLAYER's own <c>MobileParty.MainParty</c>, which is
      ///   moot once the player is a captive (they no longer command a party of their own). Player report:
      ///   captured by Sea Raiders, the captive scene was narrated as a land camp with a tent and a
      ///   campfire, because nothing told the model the scene was still aboard the captor's ship. When true,
      ///   the captive prompt section injects an explicit ABOARD A SHIP cue so the narrator stops inventing
      ///   a land camp. Meaningless outside a captive scene.
      /// </summary>
      public bool CaptiveSceneAtSea { get; init; }

      /// <summary>
      ///   The driving THROUGHLINE of this captive scene (e.g. "an interrogation dressed as intimacy",
      ///   "silence and stillness stretched past bearing"), chosen once when the scene opens and carried on
      ///   EVERY turn so it governs the whole scene, not just the opening line. Null for a scene with no
      ///   focus (the non-sexual bandit intents). Ratified with Gabriel (2026-07-19): the focus used to flavour
      ///   only turn 1 and then evaporate, so every scene reverted to the same escalate-to-a-physical-climax
      ///   spine; persisting it lets a psychological focus stay psychological and reach its OWN resolution.
      /// </summary>
      public string? CaptiveSceneFocus { get; init; }

      /// <summary>
      ///   This captive scene's WRITING LENS (AUDIT-CAPTIVE-STYLE T1, 2026-07-24), drawn once when the scene
      ///   opens and never the same two scenes running: an angle for HOW the prose is written (which senses,
      ///   what sentence rhythm, how close the narration sits), NOT what happens. The reported problem was
      ///   cross-scene lexical sameness ("sweet", "tendons of his neck") from a byte-identical prompt each
      ///   scene; a rotating lens breaks that without a fixed vocabulary list (which was the cause, not the
      ///   cure). Null when no scene is running. Rendered by AppendSceneStyleDirective in the dynamic tail.
      /// </summary>
      public string? CaptiveSceneStyle { get; init; }

      /// <summary>
      ///   A brigand captor has learned the player's name (the prisoner gave it up in a scene), so he MAY
      ///   use it despite otherwise living apart from any register. Fed from
      ///   <see cref="NpcProfile.CaptorLearnedPlayerName" />. Meaningless for a lord captor.
      /// </summary>
      public bool CaptorKnowsPlayerName { get; init; }

      /// <summary>
      ///   True when the captor is a faceless bandit/pirate rather than a named lord.
      ///   Bandits live apart from the world of nobles: they do NOT know the player's
      ///   name, clan, or titles. The prompt suppresses the player's identity and lets
      ///   the bandit only SUSPECT high birth from outward signs (see
      ///   <see cref="PlayerLooksWealthy" /> / <see cref="PlayerLooksImportant" />).
      /// </summary>
      public bool CaptorIsBandit { get; init; }

      /// <summary>
      ///   True when the captor is a BRIGAND by station, whether a faceless bandit (<see cref="CaptorIsBandit" />)
      ///   or a named, persistent bandit boss (a nemesis) who is still a member of a bandit clan. Governs the
      ///   coarse VOICE overlay in a captive scene (crude, blunt, unlettered, no courtly eloquence or scheming),
      ///   so a nemesis does not read like the lord his profiled traits would otherwise make him. Distinct from
      ///   <see cref="CaptorIsBandit" />: a nemesis keeps his name and his memory of the player (he is not
      ///   faceless), so the "does not know who you are" perception stays gated on <see cref="CaptorIsBandit" />.
      /// </summary>
      public bool CaptorIsBrigand { get; init; }

      /// <summary>
      ///   The asking price (denars) for hiring this NPC into the player's party, when
      ///   they are a recruitable companion — computed game-side from the same model the
      ///   vanilla tavern hire uses. Null = not recruitable (a lord, a notable, already
      ///   in service, or the player's clan has no room): the recruitment section and
      ///   the join_party action are then not taught at all.
      /// </summary>
      public int? CompanionAskingPrice { get; init; }

      /// <summary>
      ///   Set when talking to one of the player's companions who feels strongly (warmly or bitterly)
      ///   about ANOTHER of the player's companions — a one-line directive inviting them to bring that
      ///   camp friendship or feud up with the player. Null when they hold no strong opinion of a peer.
      /// </summary>
      public string? CompanionCampNote { get; init; }

      /// <summary>
      ///   Set when talking to one of the player's OWN companions who has grown unhappy in their service:
      ///   a ready directive for them to voice their discontent (and, at the worst, that they mean to
      ///   leave). Null when the companion is content or this is not one of the player's companions.
      /// </summary>
      public string? CompanionMoodNote { get; init; }

      /// <summary>
      ///   Why this companion asked the player for a private audience (the popup's "Let us speak of it" opened a
      ///   real conversation). <see cref="CompanionAudienceReason.None" /> for an ordinary talk. Drives the
      ///   companion's opening turn and, for <see cref="CompanionAudienceReason.Retirement" />, the in-chat surface
      ///   that lets the player grant their leave (the <c>retire</c> action) or persuade them to stay.
      /// </summary>
      public CompanionAudienceReason CompanionAudience { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="CompanionAudience" /> = Retirement: true when this companion is LANDED
      ///   (a governor or party-leader), so their retirement is to STEP BACK from the field and tend their
      ///   holdings while remaining in the clan; false when landless, so it is to leave the player's service.
      /// </summary>
      public bool AudienceRetirementIsLanded { get; init; }

      /// <summary>
      ///   With <see cref="CompanionAudience" />: the one who asked is of the player's own family travelling with them (a
      ///   wife, a brother), not a hired companion (HakiTakiUmba, 09/10/2026), so the audience speaks as kin, never as
      ///   one in the player's service.
      /// </summary>
      public bool AudienceFromKin { get; init; }

      /// <summary>
      ///   Set on the first conversation after this companion has RETURNED from a news errand: a ready
      ///   directive + the news they gathered, for them to deliver in their own voice. Consumed once (the
      ///   host clears it after this build), so it colours only the homecoming exchange. Null otherwise.
      /// </summary>
      public string? CompanionNewsReport { get; init; }

      /// <summary>
      ///   Companion-briefing pillar, revised per Gabriel's ruling (2026-09-07): the briefing chat must be a
      ///   REAL conversation, not a scripted acknowledgment, so a companion answering here needs to know WHAT
      ///   this scene is or they will answer as though <see cref="CompanionBriefingTargetName" /> were standing
      ///   right there. True only for a turn inside the private briefing chat ITSELF (the player drawing this
      ///   companion aside, out of the target's hearing, before going in to speak with them); false for every
      ///   other conversation, including the later one the private memory it leaves behind reaches.
      ///   Drives a bespoke framing section telling the model this is not that meeting, and that it must answer
      ///   honestly (agree, question the plan, or plead unsuited), never reduced to a bare acknowledgment.
      ///   Default false.
      /// </summary>
      public bool IsCompanionBriefingScene { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="IsCompanionBriefingScene" />: the name of the person the player is
      ///   about to go speak with, so the companion reacts to WHO this concerns rather than an abstract
      ///   "a meeting". Null/empty falls back to a generic "someone" in the rendered section.
      /// </summary>
      public string? CompanionBriefingTargetName { get; init; }

      /// <summary>
      ///   True when THIS NPC is one of the player's own companions currently AWAY on an errand (the player has
      ///   ridden out and met them on the road / in a town). It lets the LLM accept an order to abandon the
      ///   errand and come home — emitting the recall_companion action. The game bridge then actually brings
      ///   them back: a verified deed, never a hollow "yes, I'll return" that the engine ignores.
      /// </summary>
      public bool CompanionOnErrand { get; init; }

      /// <summary>
      ///   Which party, if either, could conceive from a completed vaginal act this scene — drives the
      ///   impregnation_risk teaching OUTSIDE captivity (consensual intimacy), for both a female player and a
      ///   female NPC. None when the pairing is same-sex or neither is a fertile female. The captive path
      ///   teaches conception separately (it is always the captive female player who conceives).
      /// </summary>
      public ConceptionRisk ConceptionRisk { get; init; }

      /// <summary>
      ///   True when the NPC and the player share a deep enough romantic bond (≥ Intimate,
      ///   reputation ≥ 60) that they could form a consort bond — a committed partnership
      ///   that is real but not recognised by Calradian law. Available whether or not the
      ///   player is already wed. When true, the prompt teaches the <c>take_as_consort</c>
      ///   action alongside (or instead of) the legal-marriage path.
      /// </summary>
      public bool ConsortEligible { get; init; }

      /// <summary>
      ///   True when this NPC is one of the player's own companions, bonded deeply enough through shared service
      ///   that they could become the player's discreet SECRET LOVER (an intimate bond kept hidden to avoid
      ///   jealousy), via the <c>take_as_secret_lover</c> action. Distinct from <see cref="ConsortEligible" />
      ///   (an open, committed bond). Adult-gated in the prompt.
      /// </summary>
      public bool SecretLoverEligible { get; init; }

      /// <summary>
      ///   The NPC <see cref="SecretLoverEligible" /> names is NOT one of the player's companions (a lord, a lady, a notable):
      ///   the section then speaks of a discreet bond between the two of them, not of a comrade in arms. Gabriel
      ///   (22/11/2026), asked whether the secret lover should stay with companions: "il ne devrait pas y avoir de
      ///   restrictions". False (the companion text) in hosts that never set it.
      /// </summary>
      public bool SecretLoverNotACompanion { get; init; }

      /// <summary>
      ///   True when this NPC is a COMMITTED partner of the player (spouse or consort) with whom an OPEN
      ///   ARRANGEMENT could be named, and one is not already in force. When true, the prompt teaches the
      ///   <c>open_relationship</c> action in BOTH directions: the player may offer reciprocal open terms, or
      ///   the partner herself may raise it (ask leave to love another, or propose the player take another).
      ///   Only ever set for a committed partner, never a stranger or a non-partner.
      /// </summary>
      public bool OpenRelationshipEligible { get; init; }

      /// <summary>
      ///   True when this committed partner may be asked to accept that the PLAYER keeps other partners while
      ///   she remains his alone: the closed, one-sided household yozakura12 asked for (22/09/2026), which is
      ///   NOT the reciprocal <see cref="OpenRelationshipEligible" />. Gated by PluralAcceptancePolicy, which
      ///   asks devotion of a woman whose own people hold marriage to one alone and nothing extra of one whose
      ///   people already share partners.
      /// </summary>
      public bool AcceptOtherPartnersEligible { get; init; }

      /// <summary>
      ///   Inc 3b-b: true when this COMMITTED partner has taken a lover the player already KNOWS about (her
      ///   <c>TakenLoverId</c> is set AND <c>LoverKnownToPlayer</c>), so the conversation may turn to that lover.
      ///   Gates <see cref="Prompts.PromptBuilder.AppendPartnerLoverKnown" />, which teaches her to speak of an
      ///   OPEN lover openly, to answer a CONFRONTATION over a discovered secret affair per her nature, and gives
      ///   the model the vocabulary for the two player levers (<c>end_affair</c>, <c>close_relationship</c>).
      ///   Never set before the lover is known to the player. Default false, so an ordinary conversation renders
      ///   nothing. Not persisted (EncounterContext is rebuilt each turn).
      /// </summary>
      public bool PartnerLoverKnown { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="PartnerLoverKnown" />: the partner's lover named through
      ///   <c>HeroLabel</c> ("Luichan of Fen Company (Battanian)"), so she can speak of him by name rather than
      ///   the model inventing one. Null or empty when the lover cannot be resolved.
      /// </summary>
      public string? PartnerLoverName { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="PartnerLoverKnown" />: true when the lover is a DISCOVERED SECRET
      ///   affair (a scandal the player uncovered), false when he is an OPEN lover held under reciprocal open
      ///   terms (nothing hidden). Drives whether the section frames the beat as a confrontation or as an openly
      ///   acknowledged bond. Default false.
      /// </summary>
      public bool PartnerLoverIsSecret { get; init; }

      /// <summary>
      ///   Mystery-lover pillar (phase 3b): set to the secret-lover SUBJECT's label (through <c>HeroLabel</c>,
      ///   namesake-safe) when THIS NPC is recorded in the knowledge ledger as knowing the player is that subject's
      ///   secret lover. That identity is never DEDUCED, only learned because the player confessed it (or it
      ///   propagated from one who was told), so an ordinary conversation leaves this null. The game-side gate holds
      ///   the adult-content check. Drives <see cref="Prompts.PromptBuilder.AppendHeldSecret" />, whose framing
      ///   (keep it in trust, hold it discreetly, or use it as leverage) turns on the NPC's regard and war status
      ///   via <see cref="HeldSecretPolicy" />. Not persisted (EncounterContext is rebuilt each turn).
      /// </summary>
      public string? HeldSecretLoverSubject { get; init; }

      /// <summary>
      ///   Mystery-lover pillar (phase 3b-3): true when the player has paid THIS NPC to hush the held secret recently
      ///   enough that the leverage framing should ease off (no fresh shakedown this visit). Only meaningful with
      ///   <see cref="HeldSecretLoverSubject" /> set and a leverage-disposed NPC. Set game-side from the hush-payment
      ///   ledger via <c>HushMoneyPolicy.IsRecentlyPaid</c>. Default false.
      /// </summary>
      public bool HeldSecretHushRecentlyPaid { get; init; }

      /// <summary>
      ///   Ready-to-inject hint about heroes the player mentioned in their last message.
      ///   Null when no hero names were detected. Built by the game-side resolver so the
      ///   NPC can accurately answer questions about third parties — friends, enemies, or
      ///   strangers — and ask for clarification when several people share a name.
      /// </summary>
      public string? ContextualNames { get; init; }

      /// <summary>
      ///   Where this conversation takes place and who holds it — e.g. "You are in Pravend, a town
      ///   held by Derthert's clan; it is not your own holding, you are here as a visitor." Stops
      ///   an NPC from claiming another lord's hall as their own (tester report). Null when the
      ///   conversation is not in a settlement, or ownership is unknown.
      /// </summary>
      public string? CurrentLocationNote { get; init; }

      /// <summary>
      ///   The bare name of the settlement or scene the player is in ("Pravend"), for the {{location}}
      ///   prompt variable. Null/empty when the player is roaming the world map (in no settlement), so the
      ///   token resolves to an empty string rather than a stale place. Distinct from
      ///   <see cref="CurrentLocationNote" />, which is a whole composed sentence.
      /// </summary>
      public string? CurrentLocationName { get; init; }

      /// <summary>
      ///   Ready-to-inject geography grounding, built game-side from the engine's own map data: the
      ///   encyclopedia blurb of the settlement the NPC stands in, plus compact facts (owner, culture,
      ///   bearing) for any place named in the conversation, so the NPC never invents where places sit
      ///   relative to one another. Null when there is nothing concrete to ground.
      /// </summary>
      public string? GeographyNote { get; init; }

      /// <summary>True when this conversation happens aboard a ship on open water (player party at sea).</summary>
      public bool AtSea { get; init; }

      /// <summary>
      ///   How the player is currently dressed, so an NPC can perceive and remark on it (free
      ///   characterisation now; the foundation for a later increment where a captor can genuinely strip a
      ///   prisoner). Host-resolved from the live equipment, never a raw engine type. <see cref="PromptBuilder" />
      ///   renders a note only for a REMARKABLE state (<see cref="PlayerDressState.Naked" /> /
      ///   <see cref="PlayerDressState.Rags" />); <see cref="PlayerDressState.Civilian" /> and
      ///   <see cref="PlayerDressState.Armoured" /> are the ordinary states and render nothing, so an
      ///   ordinarily-dressed or properly armoured player does not grow every single prompt for free.
      /// </summary>
      public PlayerDressState PlayerDress { get; init; } = PlayerDressState.Unknown;

      /// <summary>
      ///   Ready-to-inject "first impression" guidance for a barely-known NPC: how their traits and the player's
      ///   standing colour their OPENING TONE (warm, reserved, arrogant, suspicious, demeaning), built game-side.
      ///   It steers tone only, never the relation numbers (deeds still govern regard). Null for an already-known
      ///   NPC or an ordinary neutral opening.
      /// </summary>
      public string? OpeningDisposition { get; init; }

      public int DaysSinceLastMeeting { get; init; } = -1;

      /// <summary>
      ///   A prompt-ready note of how long it has been since the NPC last saw the player (host-resolved via
      ///   <c>MeetingGapDescriber</c>), or null when the gap is too short or unknown to be worth remarking on.
      ///   Surfaced only for a genuinely long absence, with restraint guidance, so NPCs stop opening every
      ///   conversation with the elapsed time (a short gap is unremarkable when the player travels the map fast).
      /// </summary>
      public string? MeetingGapNote { get; init; }

      /// <summary>
      ///   A present-tense line telling the NPC how they are at the player's side right now (riding in the
      ///   party, marching in the army, or sharing a town), host-resolved from the live presence tier. Null when
      ///   the NPC is away. Rendered plainly, without the "time apart" restraint the gap note carries: a shared
      ///   road is a bond to lean into, not a lapse to excuse. It is why a companion travelling with the player
      ///   no longer opens as though abandoned for a season between two ports.
      /// </summary>
      public string? PresenceNote { get; init; }

      /// <summary>
      ///   A prompt-ready list of the LORD captives the player currently holds (name + faction),
      ///   or null/empty when they hold none. Lets a lord demand a captive as the price of a favor:
      ///   a match the player already holds is an immediate hand-over, one they do not is a
      ///   capture-and-deliver task. Drives the deliver_prisoner / give_prisoner teaching.
      /// </summary>
      public string? HeldLordPrisoners { get; init; }

      /// <summary>
      ///   Set on the FIRST turn of a conversation the NPC initiated by riding out to intercept the
      ///   player: a directive to open on that footing (a territorial challenge, or a reaction to
      ///   fresh news) rather than waiting on the player. Null in an ordinary conversation. Consumed
      ///   by the host so it only colours the opening turn.
      /// </summary>
      public string? InterceptionReason { get; init; }

      /// <summary>
      ///   True for EVERY turn of a conversation the NPC began by seeking the player out, where
      ///   <see cref="InterceptionReason" /> only ever colours the first one.
      ///   <para>
      ///     Fakade (Nexus, 19/09/2026), on a local model: "it says that it knows they approached me, and the
      ///     dialogue begins normally. I respond, then the AI treats the conversation as if I approached them."
      ///     He was right, and the prompt was the reason: who sought whom was stated once and never again, so
      ///     from turn two the only trace of it was the transcript, whose most recent voice is the player's.
      ///   </para>
      ///   Renders as one short standing line in the per-turn tail, in the compact prompt as well as the full
      ///   one, since a small model is exactly the one that loses the thread.
      /// </summary>
      public bool NpcSoughtThePlayer { get; init; }

      /// <summary>
      ///   Third-party <c>{{variables}}</c> ALREADY RESOLVED by the host, on the host's own thread, before the
      ///   call was handed to the network.
      ///   <para>
      ///     tashmetu (Nexus, 21/09/2026) asked the question nobody had asked: "do CrPrompt.RegisterVariable
      ///     callbacks always run on the main thread, synchronously, before the prompt is sent off?" They did
      ///     not. The mod calls ChatAsync inside a Task.Run, and the prompt, variables included, is built at the
      ///     top of it, so a provider reading Hero.MainHero or Campaign.Current was touching campaign objects
      ///     from a thread-pool thread while the simulation ran. His own bridge reads them live on purpose.
      ///   </para>
      ///   When this is set, the builder uses it and never calls a provider itself. Null keeps the old
      ///   behaviour for any host that has not moved its resolution earlier.
      /// </summary>
      public IReadOnlyDictionary<string, string>? ExternalPromptVariables { get; init; }

      /// <summary>
      ///   A one-line FEEDBACK note for the model when its PREVIOUS reply emitted a [QUEST] or [ACTION] block
      ///   the host could not register (unknown / ungroundable target, unparseable). Without it, only the player
      ///   was ever told, so a weak model kept referencing a task the game never recorded. The host sets this on
      ///   the turn AFTER the refusal and consumes it, so it nudges once. Null in an ordinary turn.
      /// </summary>
      public string? LlmFormatFeedbackNote { get; init; }

      /// <summary>
      ///   When set, this conversation is a rival suitor's COURTSHIP-DUEL challenge, and this holds the courted
      ///   hero's name. The speaking NPC (the rival) opens by declaring his love for her, his knowledge of the
      ///   player's interest, and his demand to settle it with steel. Null in an ordinary conversation.
      /// </summary>
      public string? CourtshipRivalLadyName { get; init; }

      /// <summary>
      ///   Why a marriage cannot be sealed right now, when <see cref="LoveMatchEligible" /> is false. The host
      ///   resolves exactly one reason from the same ordered checks that decide eligibility, so the two can
      ///   never disagree. <see cref="MarriageBlockReason.None" /> in every conversation where the question
      ///   does not arise. Lets the NPC name the obstacle in character instead of the prompt stating a
      ///   generality the player can neither see nor act on.
      /// </summary>
      public MarriageBlockReason MarriageBlockedBecause { get; init; }

      /// <summary>
      ///   When <see cref="MarriageBlockedBecause" /> is <see cref="MarriageBlockReason.LeadsTheirOwnHouse" />: why her one
      ///   road (the player giving up the rule of their own house) is closed for a reason the player could mend, so she
      ///   names it. <see cref="LeaveHouseObstacle.None" /> when the road is open or the question does not arise.
      /// </summary>
      public LeaveHouseObstacle LeaveHouseClosedBecause { get; init; }

      /// <summary>
      ///   When <see cref="MarriageBlockedBecause" /> is <see cref="MarriageBlockReason.LeadsTheirOwnHouse" />: true when the
      ///   player could really leave their house to wed this character now (the host teaches its action). With it false and
      ///   no obstacle to name, that road is not offered at all: Aporo (Discord, 14/11/2026) was told to leave his house, the
      ///   model filled the missing road with "dissolve your clan and dismiss your companions", and he did.
      /// </summary>
      public bool LeaveHouseRoadOpen { get; init; }

      /// <summary>
      ///   True when marriage is on offer ONLY through the family's blessing (ratified 2026-07-23): the match
      ///   is clear in law but this NPC's own regard for the player is still below the marriage bar. A
      ///   POLITICAL union: the NPC may accept out of duty to their house, coldly, and must never be made to
      ///   pretend a love that is not there. The host plants the matching resentment when such a union is
      ///   actually sealed; this flag only shapes the voice of the proposal.
      /// </summary>
      public bool LoveMatchReluctant { get; init; }

      /// <summary>
      ///   True when this NPC is the player's SPOUSE and still resents how the union was sealed (a live
      ///   forced-marriage grievance, read fresh each turn from the host's ledger). While it is true, the
      ///   marital consent exemption must NOT apply: the vows bound their status in law, never their heart,
      ///   and their own nature's intimacy thresholds stand exactly as they would for an unmarried person.
      ///   Flips back to false by itself once the grievance fades or is resolved, which is the redemption
      ///   arc: a marriage begun in duty can be won over into an ordinary one.
      /// </summary>
      public bool SpouseMarriedUnwillingly { get; init; }

      /// <summary>
      ///   True when the host has already ruled that a duel between the player and this NPC is admissible
      ///   RIGHT NOW (both able, peers, face to face, not kin, neither holding the other, off cooldown) AND
      ///   that a venue exists to stage it. Conditional teaching, the same contract as
      ///   <see cref="CompanionAskingPrice" />: the challenge verb is taught exactly when the game can honour
      ///   it, so the NPC can never agree to a field that never opens. False in every ordinary conversation.
      /// </summary>
      public bool DuelChallengeAvailable { get; init; }

      /// <summary>
      ///   The fight on offer is a brawl with fists, not a duel of honour (Gabriel, 28/10/2026: the duel is noble, the street
      ///   brawl a settling of scores, a companion only brawls). Only read when <see cref="DuelChallengeAvailable" /> is set.
      /// </summary>
      public bool DuelIsBrawl { get; init; }

      /// <summary>
      ///   This character may not start the fight themselves, only answer the player's (avalanche24, 28/10/2026: a new hire
      ///   called him out for being told to follow orders). Only read when <see cref="DuelChallengeAvailable" /> is set.
      /// </summary>
      public bool NpcMayNotCallOut { get; init; }

      /// <summary>
      ///   This character will NOT take up the player's challenge: the game has weighed it already (honour, valour, fear of
      ///   the player, a grudge, witnesses, the gap in station). Only read when <see cref="DuelChallengeAvailable" /> is set.
      ///   fearente (Nexus, 07/11/2026): a lord said "yeah lets do it" and the game then refused for him, because the
      ///   answer was weighed only after he had spoken. The mod declares it first; the character says it.
      /// </summary>
      public bool DuelRefusesPlayersChallenge { get; init; }

      /// <summary>
      ///   Where the duel would be staged, as a short phrase for the NPC's own line ("on the open field",
      ///   "at the gates of this town"). Flavour only, and only read when
      ///   <see cref="DuelChallengeAvailable" /> is set; null simply leaves the place unstated. The host, not
      ///   the model, chooses the venue, so a named place is one the game will actually open.
      /// </summary>
      public string? DuelVenueLabel { get; init; }

      /// <summary>
      ///   The most gold this character may agree to stake on the fight: its own purse, rounded down and held at one transfer's
      ///   ceiling; 0 when no wager can ride. Only read when <see cref="DuelChallengeAvailable" /> is set. Aporo (Discord,
      ///   18/11/2026) bet 30,000 on a duel the game held no wager for; Gabriel (18/11/2026): gold is the one stake the game
      ///   holds, and the character is told so before it agrees to anything else.
      /// </summary>
      public int DuelWagerCap { get; init; }

      /// <summary>
      ///   True when this conversation RESUMES right after a fought duel: the NPC just crossed blades with the
      ///   player and speaks from that, coloured by <see cref="PostDuelPlayerWon" />. Drives
      ///   <c>AppendPostDuelContext</c>, which holds the victor/loser register on every turn (a beaten NPC does
      ///   not fanfare, a victor does not grovel), not only the opener.
      /// </summary>
      public bool IsPostDuel { get; init; }

      /// <summary>
      ///   Read only when <see cref="IsPostDuel" />: true when the PLAYER won the duel (this NPC lost, and is
      ///   disposed to concede and grant a beaten person's favour), false when this NPC won (they prevailed and
      ///   make plain what the field settled).
      /// </summary>
      public bool PostDuelPlayerWon { get; init; }

      /// <summary>
      ///   Read only when <see cref="IsPostDuel" />: the fight was a brawl with fists, not a duel with steel (Gabriel,
      ///   28/10/2026), so the resumed conversation speaks of blows traded, never of crossed blades.
      /// </summary>
      public bool PostDuelWasBrawl { get; init; }

      /// <summary>
      ///   Read only when <see cref="IsPostDuel" />: the contested hero's name when the duel was fought over a
      ///   courtship rivalry, so the NPC yields or presses a claim to a NAMED person; null for a duel of honour.
      /// </summary>
      public string? PostDuelCourtedHeroName { get; init; }

      /// <summary>
      ///   Negotiation Phase 3 (adult-gated): true when this NPC is the exploiter archetype who may offer
      ///   the female player a favour in exchange for intimacy (a man of low scruple, unrelated). Off by
      ///   default; the prompt section double-checks the adult tier.
      /// </summary>
      public bool IntimacyBargainEligible { get; init; }

      /// <summary>
      ///   Phase 3: true when this NPC already HOLDS such leverage over the player from a past
      ///   transaction — he remembers, and may press for more on the same terms.
      /// </summary>
      public bool IntimacyLeverageActive { get; init; }

      /// <summary>
      ///   Set when this NPC is the mother of a still-hidden bastard of the player's, to one of
      ///   "mercenary" / "longing" / "resentful" / "pragmatic" — her disposition toward him. The prompt
      ///   teaches her to raise the child in that register (extort, long, reproach, or ask for its keep).
      ///   Null when she is not such a mother. Adult-gated by the prompt section.
      /// </summary>
      public string? BastardMotherTone { get; init; }

      /// <summary>The gold a mercenary bastard-mother would demand for her silence (0 otherwise) — for the prompt.</summary>
      public int BastardBlackmailDemand { get; init; }

      /// <summary>
      ///   Lords with aims of their own (tashmetu, 14/10/2026): the aim this character holds, in their own terms, as
      ///   another mod registered it and the host bounded it. Null when they hold none, and then nothing is written.
      /// </summary>
      public string? OwnAimWant { get; init; }

      /// <summary>One line on what the player has to do with the aim. Null when the registering mod gave none.</summary>
      public string? OwnAimPlayerPart { get; init; }

      /// <summary>How this character goes after the aim, from their traits, composed by the host (never a lie, never an unmade promise).</summary>
      public string? OwnAimApproach { get; init; }

      /// <summary>
      ///   True when the host gave leave, for this whole conversation, to bring the aim up unbidden. The host decides it
      ///   once at the opening, so it never flips between two replies. False: the aim stands, but they wait to be asked.
      /// </summary>
      public bool OwnAimMayRaise { get; init; }

      /// <summary>
      ///   True when the player is the NPC's captive AND the witnesses present are
      ///   active participants rather than bystanders (Sprint 17 collective captive scene).
      ///   Causes the prompt to instruct the NPC to involve the witnesses explicitly.
      /// </summary>
      public bool IsCollectiveCaptiveScene { get; init; }

      /// <summary>
      ///   When set, the captive scene's VICTIM is this named companion of the player (held alongside them), not
      ///   the player themselves: the captor torments the companion to break the watching, bound player. Null for
      ///   the ordinary player-as-victim scene. Drives <c>AppendCaptiveCompanionRules</c>.
      /// </summary>
      public string? CaptiveVictimName { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="CaptiveVictimName" /> set: true when the captor is forcing the PLAYER to
      ///   harm their own companion (coerced perpetrator), false when the player is a restrained witness to the
      ///   captor's men doing it. Either way, refusal escalates the cruelty rather than ending the scene.
      /// </summary>
      public bool PlayerCoercedAgainstCompanion { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="CaptiveVictimName" /> set: true when the captive companion is a woman,
      ///   false when a man. Lets the prompt refer to the victim with the correct pronouns throughout, instead of
      ///   the model defaulting them to the player's gender (a reported bug — the victim's sex was confused with
      ///   the player's).
      /// </summary>
      public bool CaptiveVictimIsFemale { get; init; }

      /// <summary>
      ///   Only meaningful with <see cref="CaptiveVictimName" /> set (opt-in): true when the captive companion is
      ///   BONDED to the player -- she holds a deep regard or an intimacy memory of them (decided by the mod's
      ///   CompanionBondPolicy from her own ledger). It turns her reactions from a stranger's into fear FOR the
      ///   player and grief at their suffering, NEVER complicity; and it lets the captors, who NOTICE the two matter
      ///   to each other, seize on the bond to punish harder. False: the plain co-victim scene, so a stock prompt is
      ///   unchanged. The captor is told only that a bond is there to notice, never her private history.
      /// </summary>
      public bool CaptiveVictimBond { get; init; }

      /// <summary>
      ///   This turn is the captive COMPANION voicing her OWN beat (opt-in): the speaker is the companion held
      ///   alongside the player, not a captor and not the player. The prompt then gives her a victim-POV directive
      ///   (her fear, resistance, and -- with <see cref="CaptiveVictimBond" /> -- her bond to the player, never
      ///   complicity) and skips all captor / consent / romantic teaching, so she is voiced as a person living the
      ///   ordeal, not a willing party. False: no voiced-victim beat, so a stock prompt is unchanged.
      /// </summary>
      public bool CaptiveVictimVoicing { get; init; }

      /// <summary>
      ///   Only with <see cref="CaptiveVictimName" /> set (opt-in): the OPEN two-prisoner scene -- the player AND the
      ///   companion are both captive and available, and the captor chooses the target FREELY each beat (the player,
      ///   the companion, or both), letting the scene develop rather than the framing pre-committing a victim. Replaces
      ///   the directed companion-victim framing (where the captor works on the companion to break the player).
      ///   False: the directed scene, so a stock prompt is unchanged.
      /// </summary>
      public bool CaptiveOpenBothTargets { get; init; }

      /// <summary>
      ///   The player's character is a woman (true) or a man (false); null when the host does not say. The action
      ///   interpreter writes the NPC's memory of the turn and knew the player only by name, so it guessed "he" for a
      ///   woman (Gabriel, 17/10/2026: "I pledged my eyes and ears to Fercread against the threat he described").
      /// </summary>
      public bool? PlayerIsFemale { get; init; }

      /// <summary>
      ///   True when the PLAYER is the captor and the NPC is their prisoner in a deliberate captor scene (the
      ///   inverse of the captive scene). The player directs; the NPC reacts as a captive of their own nature.
      ///   Drives <c>AppendPlayerCaptorSceneRules</c>; the player's intent is carried by <see cref="CaptiveIntent" />.
      /// </summary>
      public bool IsCaptorScene { get; init; }

      /// <summary>
      ///   Bring-participants-to-a-captor-scene, increment 1 (2026-08-21): true when THIS turn's speaker is a
      ///   brought companion (a witness, <see cref="WitnessEntry.IsPlayerCompanion" />) whom the player has just
      ///   addressed or handed the prisoner to, inside an <see cref="IsCaptorScene" /> encounter. Set by the mod
      ///   from the same sticky addressed-speaker routing that already decides WHOSE profile this turn's call
      ///   uses (a companion holding the floor stays "acting" for as long as the player keeps speaking with
      ///   them, not only on the exact turn they were first named), combined with the captor-scene fact. Only
      ///   ever true alongside <see cref="IsCaptorScene" />; never set in an ordinary conversation. Drives the
      ///   dedicated agency teaching in <c>AppendCompanionActingOnCaptive</c> (full prompt only, see
      ///   <c>AppendWitnessTurnDirectives</c>) and suppresses <c>AppendPlayerCaptorSceneRules</c> for this turn
      ///   (that section assumes the "npc" IS the bound captive, which a companion is not).
      /// </summary>
      public bool CompanionActingOnCaptive { get; init; }

      /// <summary>
      ///   Bring-participants-to-a-captor-scene, increment 2 (2026-08-21): true when THIS turn's speaker is a
      ///   BROUGHT CAPTIVE (another of the player's own prisoners, <see cref="WitnessEntry.IsBroughtCaptive" />)
      ///   whom the player has just addressed, inside an <see cref="IsCaptorScene" /> encounter. Set by the mod
      ///   from the SAME sticky addressed-speaker routing increment 1 uses for <see cref="CompanionActingOnCaptive" />,
      ///   but keyed on a brought captive instead of a companion; the two are mutually exclusive by construction
      ///   (a witness is either a free companion or a brought captive, never both). Drives
      ///   <c>AppendBroughtCaptiveTurn</c> (full prompt only): the brought captive answers as a COERCED CAPTIVE of
      ///   their own nature, fear and subordination, mirroring the primary captive's own voice rules, never as an
      ///   acting captor (<c>AppendCompanionActingOnCaptive</c> stays gated on companions only) and never as an
      ///   ordinary free witness reacting on its own standing (<c>AppendWitnessTurnDirectives</c>'s witness-exchange
      ///   framing). Only ever true alongside <see cref="IsCaptorScene" />; never set in an ordinary conversation.
      /// </summary>
      public bool IsBroughtCaptiveTurn { get; init; }

      /// <summary>
      ///   Stance mechanical behaviour-gating (increment 1, Fear): true when the held captive is frightened
      ///   enough of the player, per the consumer's coercion gate, that a freedom bargain should ask for
      ///   notably harsher terms than pride alone would allow. Only meaningful alongside
      ///   <see cref="PlayerStatusVsNpc.NpcIsCaptive" />; the consumer computes this from the SAME pure
      ///   policy the game bridge re-checks before actually releasing the captive, so the prompt's ask and
      ///   the bridge's law never disagree. This is advice only: the bridge still re-validates everything
      ///   and plants the hidden grudge on an actual yield. Default false.
      /// </summary>
      public bool CaptiveFearCoerced { get; init; }

      /// <summary>
      ///   Captivity release (2026-07-05): true when the captor could be TALKED into freeing the captive
      ///   player (a disposed, non-vendetta captor, per <c>CaptorReleasePolicy</c>). Teaches the captor the
      ///   release_player action; the bridge re-validates and makes the freeing real. Default false.
      /// </summary>
      public bool CaptorAllowsPersuasionRelease { get; init; }

      /// <summary>
      ///   Captivity release (2026-07-05): true when the captor would accept a RANSOM in gold for the
      ///   player's freedom (any non-vendetta captor). Reserved for the ransom path; the gold handling is a
      ///   follow-up, so the current increment teaches persuasion release only. Default false.
      /// </summary>
      public bool CaptorAllowsRansomRelease { get; init; }

      /// <summary>
      ///   Captivity EXECUTION (2026-08-04, player request via the "AI Executes" mod, COUNCIL_ACTIONS.md 10.6):
      ///   true when the captor MAY, as a deliberate, final choice at the peak of a Torture/Domination captive
      ///   scene, end the player's life for real. Gated all the way down before this is ever true: the MCM
      ///   opt-in (AllowCaptorExecutions, default OFF), the player genuinely captive to THIS captor, and the
      ///   same Hardcore/Adult gate the rest of the captive-scene vocabulary already requires. Teaches the
      ///   execute_player action ONLY when true (see <c>PromptBuilder.AppendCaptorExecutionRule</c>); false
      ///   means the action is neither taught nor mentioned, so a stray RP line can never end the run. The
      ///   bridge re-validates everything again before it calls KillCharacterAction: this flag only proposes.
      ///   Irreversible by design (game over, or heir succession). Default false.
      /// </summary>
      public bool CaptorMayExecutePlayer { get; init; }

      /// <summary>
      ///   Native/vanilla quests (from the game's own quest journal) that THIS NPC gave the player and are
      ///   still open, prebuilt into a prompt note by the host (the SDK cannot read the engine quest manager).
      ///   Stops the NPC acting baffled about a task they themselves set outside CR dialogue. Null when none.
      /// </summary>
      public string? NativeQuestNote { get; init; }

      /// <summary>
      ///   Nemesis pillar (2026-07-05): set when THIS captor is a nemesis who has recaptured the player after
      ///   a prior escape, so the prompt has him acknowledge it in character ("you slipped me once, not
      ///   again") and play colder/more careful. Null otherwise.
      /// </summary>
      public string? NemesisRecaptureNote { get; init; }

      /// <summary>
      ///   The item the player held out with the bag this turn, by name, or null (3chmidt, 13/10/2026: a sale's price
      ///   was the model's free invention, with no idea what the item was worth or what the buyer could pay).
      /// </summary>
      public string? ItemOnOffer { get; init; }

      /// <summary>The offered item's market value in denars (with <see cref="ItemOnOffer" />).</summary>
      public int ItemOnOfferValue { get; init; }

      /// <summary>The most any buyer pays for the offered item, stated before a price is named. Null when unknown.</summary>
      public int? ItemOnOfferMost { get; init; }

      /// <summary>
      ///   What this character's purse holds, given so a sum is never promised beyond it (Gabriel's rule: gate before the
      ///   character declares, never refute after). Null when unknown.
      /// </summary>
      public int? Purse { get; init; }

      /// <summary>
      ///   The most this character would give the player now with nothing in return, the host's own ruling on the give_gold
      ///   action (RaveN017Mod, Gabriel, 01/11/2026). Per turn: a gift moves it. Null when unknown, and no line is written.
      /// </summary>
      public int? GiftCeiling { get; init; }

      /// <summary>
      ///   The part of <see cref="GiftCeiling" /> this character owes the player (a task reward the game recorded done, a
      ///   sworn payment), so the model can tell a debt it pays from a gift it makes (Aporo, Discord, 10/11/2026). Null or
      ///   zero when nothing is owed.
      /// </summary>
      public int? GiftOwed { get; init; }

      /// <summary>
      ///   What things are worth, read from the running game, for a character to reason from before naming a sum (Gabriel,
      ///   01/11/2026). Stable through a session, so it sits in the cached prefix. Null when unread.
      /// </summary>
      public string? PriceReference { get; init; }

      /// <summary>The same in one line, for a compact prompt.</summary>
      public string? PriceReferenceCompact { get; init; }

      /// <summary>
      ///   The sums this character may name this turn, by the token that stands for each (Parsing.MoneyTokens): taught below
      ///   the marker with their figures and filled in the raw reply before it is read (Gabriel, 01/11/2026). Set on a live
      ///   conversation only. Null is a road with no fill, and no token is taught there.
      /// </summary>
      public IReadOnlyDictionary<string, int>? MoneyTokens { get; init; }

      /// <summary>
      ///   True on the final beat of a captive scene continuation (mirrors
      ///   <see cref="IsLastWitnessExchange" /> for the 15C loop). When set, the prompt
      ///   instructs the NPC to bring the scene to a definitive conclusion this turn —
      ///   resolve the act and dismiss the prisoner with end_conversation — rather than
      ///   continuing to escalate.
      /// </summary>
      public bool IsFinalSceneBeat { get; init; }

      /// <summary>
      ///   True on the final witness-exchange turn before control returns to the player
      ///   (Sprint 15C, cap enforcement). The prompt instructs the NPC not to pose a
      ///   question to another NPC — they may close the beat or redirect to the player.
      /// </summary>
      public bool IsLastWitnessExchange { get; init; }

      /// <summary>
      ///   True on a turn fired by the round-table group mode: the floor is open to everyone present, so the
      ///   NPC should speak at more length than a normal reply and may address the other people present by name,
      ///   not only the player. Set by the game-side round-table orchestrator; false in ordinary turns.
      /// </summary>
      public bool IsRoundTableTurn { get; init; }

      /// <summary>
      ///   Council narrator model (2026-08-02): true on a real, player-led council turn, ALONGSIDE
      ///   <see cref="IsRoundTableTurn" /> (which stays true so every other council rule sharing that block still
      ///   applies: NO DEED IS SEALED, the [RESOLUTION] channel, the regard-shift ACTION). This flag alone swaps
      ///   the "whole table / per-member, each will speak in turn" framing for a NARRATOR framing: the LLM is not
      ///   any single seated member, and does not answer as one leader presiding over the rest. It describes the
      ///   scene briefly in [NARRATION], then gives the floor to whichever seated member(s) are genuinely moved to
      ///   speak this turn (each attributed via [WITNESS_REACTION]), picking naturally rather than polling
      ///   everyone every turn. The profile backing this call (the anchor) is seated like any other member and
      ///   may use [DIALOGUE] for their own line, never privileged, and may also stay silent. False for the older
      ///   whole-table/per-member council spike and for the unrelated, non-council round-table lap, both of
      ///   which keep the original "each will speak in turn" text.
      /// </summary>
      public bool IsCouncilNarratorTurn { get; init; }

      /// <summary>
      ///   Set when the player's last message addressed one seated council member by name (reusing Sprint 15B's
      ///   address detector): that member must answer THIS turn, in their own [WITNESS_REACTION] (or their own
      ///   [DIALOGUE], when the addressed member is the anchor themselves), though others may still add their
      ///   own word. Null when nobody in particular was addressed. Only meaningful alongside
      ///   <see cref="IsCouncilNarratorTurn" />.
      /// </summary>
      public string? AddressedCouncilMemberName { get; init; }

      /// <summary>
      ///   ASSEMBLY pillar, council resolution offering (2026-08-03): the executable resolution kind keys
      ///   (the same strings the [RESOLUTION] "type:" line takes, e.g. "quest", "appoint_governor") a REAL
      ///   council turn may currently teach, computed by the mod (CalradiaRemembers.Assemblies.ResolutionOfferingResolver)
      ///   from live world facts run through ResolutionEligibilityPolicy, so a kind is only taught here when the
      ///   lift could actually honour it (an unmet condition, e.g. no vacant fief, withholds it rather than
      ///   promising a deed the lift would later fail). Null or empty on any non-council turn, and on a council
      ///   turn whose facts satisfy nothing beyond the universal quest pledge; <see cref="Prompts.PromptBuilder" />
      ///   then falls back to teaching quest alone, exactly as before this offering was wired.
      /// </summary>
      public IReadOnlyList<string>? CouncilOfferedResolutionKinds { get; init; }

      /// <summary>
      ///   True when this turn is an automatic NPC response to a witness who just
      ///   reacted (Sprint 15C). The final user message in the session is a witness
      ///   statement ([Name]: …), not a player message. When set, the prompt instructs
      ///   the NPC to address the witness rather than the player.
      /// </summary>
      public bool IsWitnessExchangeTurn { get; init; }

      /// <summary>
      ///   Set ONLY when the player's last message asks where to find a companion to recruit,
      ///   so the NPC answers with REAL wanderers instead of inventing one. A bulleted list of
      ///   actual hireable wanderers and where they are (host-gathered) when any are known; an
      ///   empty string when the player asked but the NPC truly knows of none about (the prompt
      ///   then sends them to the taverns); null when the player did not ask, so the section is
      ///   skipped entirely and costs no tokens.
      /// </summary>
      public string? KnownWanderers { get; init; }

      /// <summary>
      ///   True when the game confirms this lord could be persuaded to leave their own house and
      ///   join the player's clan — a genuinely deep bond, the player's house outranking theirs,
      ///   and the lord vulnerable (landless, their clan broken, or estranged from their liege).
      ///   When true, the prompt teaches the <c>join_clan</c> action; the bridge re-checks every
      ///   gate before any defection is sealed. Only ever set for lords, never wanderers.
      /// </summary>
      public bool LordRecruitEligible { get; init; }

      /// <summary>
      ///   v1.34.3 recruit_prisoner: true when the game confirms this NPC is a HERO the player currently
      ///   holds prisoner, is not their own clan's leader, and the player's personal regard has reached the
      ///   strong floor (<c>PrisonerRecruitmentPolicy.RegardFloor</c>) needed to persuade a captured enemy to
      ///   switch sides. When true, the prompt teaches the <c>recruit_prisoner</c> action; the bridge re-checks
      ///   every gate before the defection is sealed (freed from captivity and sworn into the player's clan and
      ///   party). Distinct from <c>join_clan</c> (which excludes prisoners) and <c>turn_nemesis</c> (a tracked
      ///   bandit nemesis in a captor scene), so it is never taught in a captor scene.
      /// </summary>
      public bool CanRecruitPrisoner { get; init; }

      /// <summary>
      ///   A captive of the player: the terms she may offer for her freedom, decided by the host before she speaks
      ///   ("ransom", "fealty", "service", "intimacy"; Maifailun and Gabriel, 14/10/2026). Empty when she is no captive
      ///   of the player.
      /// </summary>
      public IReadOnlyList<string> CaptiveTerms { get; init; } = new List<string>();

      /// <summary>The most she can pay as ransom (with "ransom" in <see cref="CaptiveTerms" />).</summary>
      public int CaptiveRansomCeiling { get; init; }

      /// <summary>The realm the player serves, which she may swear her house to (with "fealty").</summary>
      public string? CaptiveFealtyRealm { get; init; }

      /// <summary>
      ///   How readily she bargains: "offers_first" (no honor to die for), "bargains", or "stands_on_pride"; null when she
      ///   is no captive of the player.
      /// </summary>
      public string? CaptiveDisposition { get; init; }

      /// <summary>
      ///   The vassal war duty (Maifailun and Gabriel, 15/10/2026): this character is the player's liege and holds them to
      ///   account for sitting out his war. The host words what is owed, by when, how it may be paid here, and the one
      ///   consequence the game will carry out. Null when the player owes this character nothing.
      /// </summary>
      public string? WarDutyTerms { get; init; }

      /// <summary>
      ///   True when this NPC is a LORD the player currently holds prisoner, and recruit_prisoner is NOT
      ///   (yet) taught to them, either because their personal regard has not reached
      ///   <c>PrisonerRecruitmentPolicy.RegardFloor</c> or because they lead their own clan (never
      ///   recruitable, the anti-orphan guard). Player report: a held captive lord below the floor could still
      ///   narrate accepting the player's offer to switch sides, though no <c>recruit_prisoner</c> teaching
      ///   ever reached the model and nothing happened, an empty promise. Mutually exclusive with
      ///   <see cref="CanRecruitPrisoner" /> by construction (the host derives both from the SAME verdict), so
      ///   the two are never both true. When set, the prompt teaches the NPC, in their own captive voice, that
      ///   they will NOT forsake their side or swear into their captor's clan, closing the class of bug that
      ///   <see cref="CanRecruitPrisoner" />'s positive teaching already guards for the eligible case. False for
      ///   an ordinary conversation, a non-lord prisoner, or a prisoner who has not yet been proven ineligible.
      /// </summary>
      public bool CaptiveLordWithheldFromDefection { get; init; }

      /// <summary>
      ///   recruit_notable: true when the game confirms this NPC is a settlement NOTABLE (a gang leader,
      ///   headman, merchant, artisan, rural notable or preacher) who is free (not a prisoner), not already in
      ///   the player's clan, still has a supporter or eligible commoner in their settlement who can inherit
      ///   the gang/role, and the player's personal regard has reached the strong floor
      ///   (<c>NotableRecruitmentPolicy.RegardFloor</c>) needed to persuade them to leave their post. When true,
      ///   the prompt teaches the <c>recruit_notable</c> action; the bridge re-checks every gate before the
      ///   notable is converted to a companion, their role bequeathed to the chosen successor, and a starting
      ///   relation bonus applied. Distinct from <c>join_clan</c> (lords), <c>join_party</c> (wanderers) and
      ///   <c>recruit_prisoner</c> (a held prisoner), and never taught in a captor scene.
      /// </summary>
      public bool CanRecruitNotable { get; init; }

      /// <summary>
      ///   take_into_service: the player's own companions THIS NPC could take into their household, one
      ///   display name each (e.g. "Nabb the Bloody Handed, Coll the Unbroken"). Host-computed via
      ///   <c>CalradiaRemembers.Logic.Companions.CompanionServiceTransferPolicy</c>, so a companion who is the
      ///   player's spouse, governs one of their fiefs, or is away on an errand never appears here.
      ///   <para>
      ///     Null or empty means there is nobody to take, and the verb is not taught. THE DIRECTION IS WHAT
      ///     MAKES IT DISTINCT: every other recruiting verb brings somebody INTO the player's household
      ///     (<c>recruit_notable</c>, <c>join_clan</c>, <c>join_party</c>, <c>recruit_prisoner</c>); this one
      ///     is the only one that gives somebody away.
      ///   </para>
      ///   <para>
      ///     Built 13/09/2026 on Gabriel's ruling after a lord agreed in prose to take his companion under her
      ///     banner and the game had no way to do it, so the model reached for <c>recruit_notable</c> and the
      ///     scene's payoff evaporated.
      ///   </para>
      /// </summary>
      public string? CompanionsOfferableToThisLord { get; init; }

      /// <summary>
      ///   teach_skill: the skills THIS NPC has genuine mastery in right now, one display name per teachable
      ///   skill (e.g. "One Handed, Riding, Steward"), host-computed via
      ///   <c>CalradiaRemembers.Logic.TeachSkillPolicy.CanTeach</c> against the NPC's own live skill values, so
      ///   the model is only ever invited to give a lesson it can genuinely give. Null or empty means this NPC
      ///   has nothing worth teaching right now (or is not a live hero the host tracks skills for), and the
      ///   teaching section is skipped entirely.
      /// </summary>
      public IReadOnlyList<string>? TeachableSkills { get; init; }

      /// <summary>
      ///   Council Tier 2: still-standing council-born accords between THIS NPC and the player (a tribute they owe,
      ///   a stipend they receive, a non-aggression pact, a hostage), one pre-rendered first-person clause each
      ///   (host-composed from the live accord behaviors via
      ///   <c>CalradiaRemembers.Logic.Assemblies.CouncilAccordClause</c>). Null or empty means no accord stands
      ///   right now, and the section is skipped entirely. Full prompt only, never in the Lean budget.
      /// </summary>
      public IReadOnlyList<string>? StandingAccords { get; init; }

      /// <summary>
      ///   True when the family's formal blessing has already been granted for a marriage
      ///   between the player and this NPC (A.2 was completed). Used to inform the prompt
      ///   so the NPC can reference the blessing (or note its absence) in their dialogue.
      ///   Only meaningful when <see cref="LoveMatchEligible" /> is true.
      /// </summary>
      public bool LoveMatchBlessed { get; init; }

      /// <summary>
      ///   True when the NPC THEMSELVES is a viable marriage candidate for the player:
      ///   player is single, NPC is of the right sex, adult, unmarried,
      ///   from a different clan, AND the personal relation is deep enough (≥50).
      ///   When true, <see cref="AppendLoveMatchProposal" /> teaches the <c>marry</c> action.
      /// </summary>
      public bool LoveMatchEligible { get; init; }

      /// <summary>
      ///   True when the eligible marriage partner is one of the player's OWN companions (the "marry your own
      ///   companion" carve-out). Wedding them promotes a hired wanderer retainer into the player's spouse and a
      ///   full member of the house; the prompt adds a line so the NPC does not narrate themselves as still a
      ///   mere companion after the vow. Only meaningful when <see cref="LoveMatchEligible" /> is true.
      /// </summary>
      public bool PartnerIsOwnCompanion { get; init; }

      /// <summary>
      ///   True when THIS NPC's own spouse IS the player themselves. Distinguishes the "married to
      ///   the player" case from the ordinary "married to some third party" case in the RELATIONSHIP
      ///   STATUS &amp; CONSENT block: with a third-party spouse, intimacy with the player is an act of
      ///   infidelity gated behind deep trust; when the spouse IS the player, intimacy is marital and
      ///   natural, and none of the stranger-resistance thresholds or infidelity framing apply. Fixes
      ///   a player report: after <c>cr.marry</c> the NPC still treated the player as a third party
      ///   distinct from their own spouse.
      /// </summary>
      public bool NpcSpouseIsPlayer { get; init; }

      /// <summary>
      ///   When the bond with the player took its present form, as the host's calendar names it ("spring 1091"), or null when
      ///   no day was recorded. avalanche24 (Nexus, 04/11/2026): a courtship told without a date read as a mood the character
      ///   could deny. A season, not a count of days, so the cached part of the prompt only moves when the bond does.
      /// </summary>
      public string? RomanticBondSince { get; init; }

      /// <summary>
      ///   This character is the player's HIRED companion: the game counts them in the player's clan, so the prompt read
      ///   them as kin of the house, and a model gave a week-old hireling a childhood shared with the player (fearente,
      ///   26/10/2026). The identity says what they are: a hired companion, no blood, no shared past.
      /// </summary>
      public bool IsHiredCompanion { get; init; }

      /// <summary>
      ///   The noun this character's race is called by ("elf woman"), from the host's race file, or null for "woman"/"man".
      ///   CatWithFourEyes (Discord, 26/11/2026): overhaul mods with non-human races read every character as a man or woman.
      /// </summary>
      public string? NpcKindNoun { get; init; }

      /// <summary>The noun the player's race is called by ("dwarf man"), or null for "woman"/"man".</summary>
      public string? PlayerKindNoun { get; init; }

      /// <summary>
      ///   The race noun of each witness the host names one for, by hero id ("elf woman"); a witness missing here is "a woman" or
      ///   "a man" as before. races.json (CatWithFourEyes, Discord 26/11/2026; 2.9.0 left these saying man/woman): the identity line named the elf while the witness list still said "a man".
      /// </summary>
      public IReadOnlyDictionary<string, string>? WitnessKindNouns { get; init; }

      /// <summary>
      ///   Whose word sends each witness out, by hero id, read for the one this prompt is for. A witness missing here, or
      ///   Unstated, prints nothing. Coffee (Discord, 13/12/2026) asked to send one person out of a talk; Gabriel ruled that
      ///   the power between those present decides it (WitnessAuthority).
      /// </summary>
      public IReadOnlyDictionary<string, WitnessAuthority>? WitnessAuthorities { get; init; }

      /// <summary>
      ///   Where the player stands beside this character, in rank and at arms, as one sentence or two (the host's
      ///   PlayerRungPolicy). Gabriel (28/10/2026): a villager is ruder to a nobody than to the head of a tier 3 house;
      ///   avalanche24 (28/10/2026): a weakling spoke to a master of arms as his better. Null when the host says nothing.
      /// </summary>
      public string? BesideThePlayer { get; init; }

      /// <summary>
      ///   Who this character is by station, from the host's definition of that station (a companion, a landowner, a
      ///   gang leader...): Gabriel (28/10/2026), one definition per social status. Null when the host has none.
      /// </summary>
      public string? OwnStation { get; init; }

      /// <summary>
      ///   What this character is to the player by blood ("son", "granddaughter", "aunt", "cousin"), or null. DepaHN
      ///   (26/10/2026): kin were told they are family only while they shared no memory with the player, and grandchildren,
      ///   nephews and cousins never; identity now says it in every prompt, as it does for a spouse.
      /// </summary>
      public string? KinshipToPlayer { get; init; }

      /// <summary>Days since the hired companion joined the player's company, when known (null on older saves).</summary>
      public int? DaysSinceJoiningPlayer { get; init; }

      /// <summary>
      ///   True when this NPC belongs to the player's own house: their spouse, a committed consort, or close kin
      ///   (a parent, child, or sibling). Used so a first conversation on a campaign CR only just joined does not
      ///   greet an established spouse or close relative as a stranger: when there are no recorded shared events
      ///   yet, the history block still frames the bond as already established rather than a first encounter.
      /// </summary>
      public bool NpcIsPlayerHousehold { get; init; }

      /// <summary>
      ///   True when this NPC belongs to the player's own clan (spouse, kin, companion, any member). Aporo (Discord,
      ///   13/11/2026): "I don't need that 100 denars for bringing 20 grain when it's my money either way"; Gabriel:
      ///   "tout le clan". A task they give pays no coin; the host enforces it, the teaching says it.
      /// </summary>
      public bool NpcInPlayerClan { get; init; }

      /// <summary>
      ///   Stolen Love pillar gate for an NPC married to a THIRD PARTY: whether the player has genuinely won them
      ///   past their marriage and their own nature. <see cref="MarriedSeductionStance.NotApplicable" /> (the
      ///   default) leaves the ordinary infidelity rule untouched (the pillar is off, or this is not a third-party
      ///   marriage), so shipped behavior is unchanged unless the host opts in. <see cref="MarriedSeductionStance.Seducible" />
      ///   opens the affair as before; <see cref="MarriedSeductionStance.Resistant" /> makes the NPC hold firm to
      ///   their vows no matter how high the player's standing, because their honour or a happy marriage refuses.
      /// </summary>
      public MarriedSeductionStance MarriedSeductionStance { get; init; }

      /// <summary>
      ///   Ready-to-inject block describing a marriage the player could seek from THIS NPC's
      ///   house: the unmarried, suitable kin of the NPC's clan (and the NPC themselves when
      ///   eligible), built game-side so the NPC names only real, marriageable people. Null
      ///   when a marriage request does not apply — the NPC is not their clan's head, has no
      ///   eligible kin, the player is already wed, or this is the player's own clan. When
      ///   present, the prompt teaches the NPC to grant or withhold the family's blessing.
      /// </summary>
      public string? MarriageProspects { get; init; }

      /// <summary>
      ///   Matchmaker feature: the SPEAKING NPC's own unwed kin (of another clan) that they could give in
      ///   marriage, prebuilt by the host as a short "Name (age)" list. Null/empty when the NPC has no such kin
      ///   or cannot give any. Paired with <see cref="MatchmakerPlayerKin" /> to teach the arrange_marriage offer.
      /// </summary>
      public string? MatchmakerNpcKin { get; init; }

      /// <summary>
      ///   Matchmaker feature: the PLAYER's own unwed adult kin (of the player's clan) who could be married off,
      ///   prebuilt by the host as a short "Name (age)" list. Null/empty when the player has no such kin. The
      ///   matchmaker block is taught only when BOTH this and <see cref="MatchmakerNpcKin" /> are present.
      /// </summary>
      public string? MatchmakerPlayerKin { get; init; }

      /// <summary>
      ///   Name of the kingdom the NPC belongs to when the player is free (not already
      ///   sworn to any kingdom) and the NPC is a lord who could extend a mercenary
      ///   contract on the kingdom's behalf. Null when the player is already in a kingdom,
      ///   the NPC has no kingdom, or the NPC is not a lord. When non-null, the prompt
      ///   teaches the NPC the join_as_mercenary action.
      /// </summary>
      public string? MercenaryOfferKingdom { get; init; }

      /// <summary>
      ///   True when the player's clan is CURRENTLY under mercenary service to any kingdom, right now (host
      ///   fact: <c>Clan.PlayerClan.IsUnderMercenaryService</c>). Unlike <see cref="MercenaryOfferKingdom" />,
      ///   this is not scoped to the speaking NPC's own kingdom: either the employer's King, one of his lords,
      ///   or the player themselves may raise ending the contract in ANY conversation, so the teaching does
      ///   not require this NPC to be the exact employer. Drives the <c>end_mercenary</c> action, the mirror
      ///   of <c>join_as_mercenary</c>. Player report (2026-08-04): "The King agreed to free me from my
      ///   mercenary contract. Nothing happens." False when the player's clan owes no such contract.
      /// </summary>
      public bool PlayerIsMercenary { get; init; }

      /// <summary>
      ///   Name of the kingdom the NPC rules when the NPC is that kingdom's actual ruler (host fact:
      ///   <c>Kingdom.Leader == npcHero</c>, not merely a lord of it, unlike <see cref="MercenaryOfferKingdom" />)
      ///   AND the player's clan is not already a full vassal of a kingdom (a clan currently under mercenary
      ///   service still counts as free, since <c>ApplyByJoinToKingdom</c> ends that contract on its own). Null
      ///   otherwise. When non-null, the prompt teaches the <c>join_as_vassal</c> action: a permanent oath of
      ///   fealty, distinct from a mercenary contract. Player report (2026-08-05): "asked the legitimate ruler
      ///   to become her vassal, the LLM narrated acceptance and threw 6000 denars, but the game only ever
      ///   registered the player as a mercenary" - the missing executor this action closes.
      /// </summary>
      public string? VassalOfferKingdom { get; init; }

      /// <summary>
      ///   The realm this NPC actually RULES (host fact: <c>Kingdom.Leader == npcHero</c>), or null when they rule
      ///   nothing. Unlike <see cref="VassalOfferKingdom" /> this carries NO further condition: it says who the
      ///   person IS, not what may be offered them.
      ///   <para>
      ///     Player report 2026-09-08: "Kings and Emperors sometimes do not know they are king. I addressed
      ///     Derthert and Garios as kings and they denied it, claiming to be just a lord serving the throne."
      ///     They were not being modest, they were never told. The only rulership fact in the prompt was the
      ///     vassal offer, which is doubly gated, so a ruler learned his own rank ONLY in the one conversation
      ///     where fealty could be sworn. That gate is exactly the reporter's "sometimes".
      ///   </para>
      /// </summary>
      public string? RuledRealmName { get; init; }

      /// <summary>
      ///   That realm's own word for its ruler, from the game's <c>Kingdom.EncyclopediaRulerTitle</c>: King,
      ///   Emperor, Khan, Sultan, and so on. Taken from the engine rather than assumed, because the reporter
      ///   wrote "Kings AND Emperors" and flattening every crown into "king" would answer only half of it.
      /// </summary>
      public string? RuledRealmRulerTitle { get; init; }

      /// <summary>
      ///   True when this NPC heads their own clan (host fact: <c>Clan.Leader == npcHero</c>). The same blind
      ///   spot one rung down: the identity line already names the house, and never said whether they lead it.
      /// </summary>
      public bool LeadsOwnClan { get; init; }

      /// <summary>
      ///   The town or castle this NPC GOVERNS, from the engine's own <c>Hero.GovernorOf</c>, or null when they
      ///   govern nothing. The same blind spot one rung further down again.
      ///   <para>
      ///     Player report 2026-09-11 (fkasad): he appointed a companion governor through the vanilla interface,
      ///     came back a year later, and found the man "totally oblivious that 1. I own the city. and 2. He's
      ///     governor." He told him so in conversation, it worked, and the memory it left reads: "Amfildor
      ///     REVEALED that he conquered Hargendorf... and he officially appointed me as his governor."
      ///   </para>
      ///   <para>
      ///     That word is the bug, stated precisely by the model itself. The mod has always KNOWN this fact: it
      ///     reads <c>GovernorOf</c> to decide whether appoint_governor may even be offered. It used the fact to
      ///     GATE AN ACTION and never to STATE A TRUTH, so the one man in Calradia certain to know he governs
      ///     Hargendorf was the only one never told.
      ///   </para>
      /// </summary>
      public string? GovernedSettlementName { get; init; }

      /// <summary>
      ///   True when the settlement in <see cref="GovernedSettlementName" /> belongs to the PLAYER'S house. Both
      ///   halves of the report are one fact from the governor's side: he keeps that town, and he keeps it for
      ///   someone. Knowing the first without the second is how a man ends up congratulating you on news he has
      ///   been living inside for a year.
      /// </summary>
      public bool GovernsForPlayerHouse { get; init; }

      /// <summary>
      ///   The standing of this character's OWN house: what it holds, who it fights. Composed rather than added
      ///   as three more flat fields, because this record already carries 170 of those and what a character
      ///   knows had become implicit in which of them the host happened to fill (ROADMAP, "WHAT A CHARACTER
      ///   KNOWS"). New knowledge arrives as a pack from here on; the existing fields migrate by family.
      ///   <para>
      ///     Null means the host supplied nothing, which is NOT the same as a house with no lands: the
      ///     completeness sweep reads exactly that difference to catch the fkasad class of bug, where the fact
      ///     existed in the engine and nobody put it in the context.
      ///   </para>
      /// </summary>
      public Knowledge.HouseStandingFacts? HouseStanding { get; init; }

      /// <summary>
      ///   Who this character is and what they are to the player, as the knowledge factory weighs it. Supplied
      ///   by the host; null means nothing is composed, which refuses rather than guessing.
      /// </summary>
      public Knowledge.KnowledgeBearer? Bearer { get; init; }

      /// <summary>
      ///   The people this character carries who are NOT the player. Until now every relational field here was
      ///   player-centric by construction (GrudgeNote is "against the player"; every romance field is about the
      ///   player or the player's partner), while the simulation quietly ran NPC-to-NPC lives that nobody could
      ///   mention: in one cr.test all pass a lady took a secret lover, another bore a lord's child, and a
      ///   companion nursed a grudge against his captor rather than against the player.
      /// </summary>
      public Knowledge.PersonalBondsFacts? PersonalBonds { get; init; }

      /// <summary>
      ///   Who is listening and under what conditions, so a pack can decide what would actually be SAID rather
      ///   than only what is known. Null is read as a stranger in a crowded room.
      /// </summary>
      public Knowledge.ListeningAudience? Audience { get; init; }

      /// <summary>
      ///   The season, the hour, the weather. Everyone knows it and nobody had been told: a grep of this file
      ///   returned ZERO for season, night, weather and terrain before 2026-09-12, so a character would wish you
      ///   a fine morning at midnight in a blizzard.
      ///   <para>
      ///     <c>CouncilPromptInput</c> has carried a Season all along, which is the finding rather than the
      ///     excuse: the mod had already decided this was worth saying, for ONE surface, and never generalised
      ///     it. The council can migrate onto this later; it is left alone here so one increment changes one
      ///     thing.
      ///   </para>
      /// </summary>
      public Knowledge.HereAndNowFacts? HereAndNow { get; init; }

      /// <summary>
      ///   The kind of day this character is having (THE MOOD OF THE DAY, increment 2, 30/09/2026): drawn by the host
      ///   from the day's facts and a seed of hero and day, so the same man all day. Null when the host drew none.
      ///   Colours how he speaks; never what he may do (Ruling 1).
      /// </summary>
      public Mood.DayMood? DayMood { get; init; }

      /// <summary>Why the day began as it did (Lordfadooboo, 18/10/2026): a fact of the game when one leaned it, else a trifle. Null on an ordinary day.</summary>
      public Mood.DayCause? DayMoodCause { get; init; }

      /// <summary>Whether a dry remark may surface in this conversation (rare by design, see MoodOfTheDay.WitIsPermitted).</summary>
      public bool WitPermitted { get; init; }

      /// <summary>
      ///   Where the player has brought the mood so far in this conversation (increment 4): the host moves it along
      ///   MoodLadder from what the character reports. Null when unmoved; the prompt then speaks of DayMood alone.
      /// </summary>
      public Mood.DayMood? DayMoodNow { get; init; }

      /// <summary>How the character regards himself lately (SELF-ESTEEM, 30/09/2026). Null when unknown or not met.</summary>
      public Mood.SelfEsteemBand? SelfEsteem { get; init; }

      /// <summary>
      ///   How the places this character answers for are actually doing. Added 2026-09-12 after the first live
      ///   cr.memory_bench run, where the two inventions worth chasing were inside PASSING probes: handed two
      ///   fief names and nothing else, the character produced a harvest, grain lost to rot, granary stores and
      ///   a garrison "at strength", none of which was in her prompt.
      ///   <para>
      ///     These are facts the GAME HAS - WorldConditionsFeeder already reads food and prosperity per town -
      ///     so a player can open the town screen and catch the lie. In bands rather than figures: a lord knows
      ///     how his seat fares and has never counted its stores.
      ///   </para>
      /// </summary>
      public Knowledge.SeatStandingFacts? SeatStanding { get; init; }

      /// <summary>
      ///   What this character's own house can bring to bear today: coin, men under arms, weight at court.
      ///   The half of fkasad's report ("territories, armies, treasury, wars") that <see cref="HouseStanding" />
      ///   did not answer.
      ///   <para>
      ///     Kept apart from standing because the two come apart the moment knowledge acquires a date: a man in
      ///     a cell still knows where his family's lands are, and has no idea what is in the coffers this
      ///     morning.
      ///   </para>
      /// </summary>
      public Knowledge.HouseMeansFacts? HouseMeans { get; init; }

      /// <summary>
      ///   Whether this character is hurt, and whether they carry a lasting maiming. Added 2026-09-12 after an
      ///   audit of this file returned ZERO for wound, injury and health while the engine kept all of it, so a
      ///   lord carried off a field talked as though nothing had happened.
      ///   <para>
      ///     Age is deliberately NOT here: the identity block already states their years and life stage.
      ///   </para>
      /// </summary>
      public Knowledge.OwnBodyFacts? OwnBody { get; init; }

      /// <summary>
      ///   What a trader knows of their own market: what the place makes, and what is dear or cheap in it.
      ///   Added 2026-09-12 - the one knowledge category the audit found had NO representation here at all
      ///   (a grep for trade, price, market, goods and caravan returned only CompanionAskingPrice, a hiring
      ///   fee), in the one profession where it is the entire conversation.
      /// </summary>
      public Knowledge.MarketWordFacts? MarketWord { get; init; }

      /// <summary>
      ///   What the streets know: how badly the player is wanted in this character's realm, and who holds the
      ///   criminal trade of this place. Added 2026-09-12 for the players who run criminal campaigns, after an
      ///   audit found the underworld's VOICE had existed for a long time (the station-matched behaviour
      ///   guidelines already say "you are an outlaw and a cutthroat") while its KNOWLEDGE had never existed
      ///   at all.
      /// </summary>
      public Knowledge.UnderworldFacts? Underworld { get; init; }

      /// <summary>
      ///   The tales of this character's own people, known as tales, the favourite first (Gabriel, 03/11/2026: tales
      ///   NPCs know are tales, may allude to, or tell when asked). Null when their people has none on file.
      /// </summary>
      public Knowledge.FolkloreFacts? Folklore { get; init; }

      /// <summary>
      ///   The SPEAKING character's own house name. Added 2026-09-12 when station became a knowledge pack: a
      ///   pack reads the context and not the profile, and the clan-head line needs the name. The host has it
      ///   either way, so this is a seam rather than a new fact.
      /// </summary>
      public string? SpeakerClanName { get; init; }

      /// <summary>
      ///   What word has brought this character about the wider world, supplied RAW and uncapped. Added
      ///   2026-09-12: the news already reached the prompt through <see cref="RealmNewsLine" /> and
      ///   <see cref="WorldRumorsBlock" />, but its REACH was a constant four lines for a village headman and
      ///   a marshal of the realm alike. How much of it a character carries is a rule about people, so it
      ///   belongs to the knowledge pack rather than to the host.
      /// </summary>
      public Knowledge.RealmNewsFacts? RealmNews { get; init; }

      /// <summary>
      ///   True when THIS character's own culture accepts the player keeping several partners at once, at the
      ///   player's current standing.
      ///   <para>
      ///     Player report 2026-09-12, and it is the internal conflict he suspected: the romantic profile
      ///     already tells such a character they are "comfortable with multiple committed partners", while the
      ///     jealousy ledger quietly docked them for exactly that, and nothing anywhere explained the
      ///     difference. The tolerance existed in the code (JealousyCulture.ToleratesSharedPartners) and fed
      ///     only the selector that picks who is most aggrieved - it never reached the prompt, so the
      ///     character could not say what the number was doing.
      ///   </para>
      /// </summary>
      public bool SharedPartnersAreCustomary { get; init; }

      /// <summary>
      ///   How the player's own company is faring, for the people riding in it. Added 2026-09-12 with the post
      ///   below: telling a man he is quartermaster and nothing else does not stop him inventing the stores, it
      ///   gives him a reason to.
      /// </summary>
      public Knowledge.PartyStandingFacts? PartyStanding { get; init; }

      /// <summary>
      ///   The post this character holds in the player's company, as the engine records it. Empty for an
      ///   ordinary member.
      ///   <para>
      ///     Found by the role audit: the context carried three OFFER gates and only ONE matching "post
      ///     actually held". The mod assigns party roles through its own verb and never told the holder, which
      ///     is exactly fkasad's governor a second time.
      ///   </para>
      /// </summary>
      public string? PartyPostHeld { get; init; }

      /// <summary>
      ///   True when this character rides in the player's company as a RETAINER: a lord of another house who
      ///   agreed to ride along for a time and remains of his own clan.
      ///   <para>
      ///     The last of the posts the player grants that nobody had told the holder about. PresenceNote
      ///     already says "you travel at the player's side, sharing camp and road" - which, on its own, invites
      ///     a lord of another house to conclude he has joined the household. What it cannot say is the part
      ///     that makes him a retainer: it is temporary, it was HIS agreement, and his own house is still his.
      ///   </para>
      /// </summary>
      public bool RidesAsRetainer { get; init; }

      /// <summary>
      ///   The caravans and workshops this character owns. The last gap the role audit named - Gabriel raised
      ///   caravans unprompted, and Hero.OwnedCaravans and Hero.OwnedWorkshops reached the context nowhere.
      /// </summary>
      public Knowledge.OwnVenturesFacts? OwnVentures { get; init; }

      /// <summary>
      ///   How long this character has been a captive, in the words a person would use ("some weeks now").
      ///   Null when they are free.
      ///   <para>
      ///     Added 2026-09-12 to close a hole the CUT-OFF RULE had opened. Gabriel ruled that a captive does
      ///     not carry the news packs, which is right - no courier reaches a cell - but a man whose knowledge
      ///     has been quietly REMOVED does not know it is missing. He answers as though he still had it, and
      ///     invents. Withholding without saying so is just another way of causing the invention.
      ///   </para>
      /// </summary>
      public string? HeldFor { get; init; }

      /// <summary>
      ///   What the world knows this captive as ("a ruler"), when her capture is talked of; null otherwise. Lordfadooboo
      ///   (03/10/2026): Rhagaea, empress in an Aserai cell, said few would trouble themselves with her, because the
      ///   cut-off above told her she hears nothing and nothing told her the world hears of her.
      /// </summary>
      public string? CaptiveNotoriety { get; init; }

      /// <summary>
      ///   The block for an authored quest this character is part of now (their knowledge at this stage; for the giver,
      ///   the stage's canvas and facts). Written by the mod; null when they have no part in one.
      /// </summary>
      public string? AuthoredQuestBlock { get; init; }

      /// <summary>
      ///   Passages of earlier conversations, word for word, that bear on this turn (Goeth, 17/11/2026: long memory). The
      ///   host picks them from words this character heard; written below the cache marker since they change every turn,
      ///   and only in the Full prompt. Null or empty: nothing is written.
      /// </summary>
      public IReadOnlyList<RecalledExchange>? RecalledExchanges { get; init; }

      /// <summary>
      ///   The choices a written tale lets the player take BY WORDS in this very conversation (branching tales,
      ///   04/10/2026): each declared id with what the player's words must mean, and how to report one. Taught to
      ///   whoever reads this turn's actions: the interpreter (<see cref="Prompts.ActionInterpreterContextBuilder" />)
      ///   on an interpreter turn, the character's own prompt below the marker when <see cref="ProseReadsItsOwnActions" />
      ///   (Gabriel, 25/10/2026: Enhanced reproduces Standard, so a door open in one is open in the other). In Enhanced
      ///   the character is still never told the ways ahead. Null when no such choice is open with this character.
      /// </summary>
      public string? StoryChoicesForInterpreter { get; init; }

      /// <summary>
      ///   True when this turn's [ACTION] tags are read from the character's own reply (Standard composition, or any
      ///   path the interpreter does not read), false when a second call, the action interpreter, reads them. Set by
      ///   the host from its action-reader decision. Gates the per-turn action blocks the prose prompt carries only
      ///   when it is the reader (a tale's choices by words and its arc's signals), so in Enhanced the character is not told
      ///   them. Settable: the host flips it when the reader changes inside a turn (the prose fallback reads its own tags).
      /// </summary>
      public bool ProseReadsItsOwnActions { get; set; }

      /// <summary>
      ///   True when the game confirms this lord could genuinely escort the player's party across the map
      ///   right now (host fact: leads their own mobile party, not at war with the player, not bound to an
      ///   army or a siege, not already escorting; see the mod's own <c>EscortEligibilityPolicy.CanEscort</c>).
      ///   Drives the <c>follow_me</c> action: a 1:1 bridge action distinct from <c>join_party</c> (the lord
      ///   keeps their own troops and command, riding alongside the player for a bounded term rather than
      ///   joining their party or clan). False when the game cannot honour it right now.
      /// </summary>
      public bool NpcCanEscortPlayer { get; init; }

      /// <summary>
      ///   Set when this lord CAN escort but his own realm is at war with somebody, so the muster may call him
      ///   away mid-escort. He is told to say so as he agrees, rather than leaving the player to discover it when
      ///   he rides off (Gabriel's condition, 2026-09-10, on relaxing the gate that used to refuse such a lord
      ///   outright and thereby made the whole feature nearly unreachable). Meaningless when
      ///   <see cref="NpcCanEscortPlayer" /> is false. Also set for ride_with_me since 03/11/2026 (Lordfadooboo,
      ///   Maifailun): a lord of a warring realm may ride in the player's party and leaves when his liege leads an army.
      /// </summary>
      public bool NpcMayBeCalledToMuster { get; init; }

      /// <summary>
      ///   True while THIS NPC's own party is CURRENTLY escorting the player (an active <c>follow_me</c> in
      ///   force), the mirror of <see cref="NpcCanEscortPlayer" />. Drives the <c>dismiss_escort</c> action,
      ///   which ends the escort early, before its bounded term runs out.
      /// </summary>
      public bool NpcIsEscortingPlayer { get; init; }

      /// <summary>
      ///   True when the game confirms this lord could raise ONE army with the player right now to attack an enemy (host
      ///   fact: same realm, own party, neither already in an army, a siege or a battle, an enemy within reach; see the
      ///   mod's <c>JointAttackPolicy.CanRaise</c>). Drives the <c>attack_together</c> action. froggyluv (Nexus, 25/11/2026): a lord planned at length how they would attack an enemy party together, and "once the conversation ended, she took off the other direction." Gabriel (25/11/2026): the lord who agrees raises ONE army of the two parties, the most powerful leads, and it attacks the right target.
      /// </summary>
      public bool NpcCanAttackTogether { get; init; }

      /// <summary>Meaningful with <see cref="NpcCanAttackTogether" />: the player commands the joint army (else this lord does).</summary>
      public bool JointAttackPlayerLeads { get; init; }

      /// <summary>
      ///   Meaningful with <see cref="NpcCanAttackTogether" />: the enemies within reach the army may be raised against, one
      ///   line each, "id: name (what it is)". The model names one by its id; nothing else may be the target.
      /// </summary>
      public IReadOnlyList<string> JointAttackTargets { get; init; } = new List<string>();

      /// <summary>
      ///   True when the game confirms this lord could genuinely ride IN the player's OWN party right now (host
      ///   fact: a lord/lady who does NOT lead a field party of their own, alive, free, not of the player's clan,
      ///   at peace with the player, and holding them in sufficient regard; see the mod's own
      ///   <c>RideWithMeEligibilityPolicy.CanRideWithPlayer</c>). Drives the <c>ride_with_me</c> action, the exact
      ///   complement of <see cref="NpcCanEscortPlayer" />: where follow_me is for a lord who leads their own
      ///   party (that party escorts the player's), ride_with_me is the idle-lord case, they ride personally in
      ///   the player's party while staying in their OWN clan (no marriage, no clan-join). The two are mutually
      ///   exclusive on the leads-a-party fact, so a hero is ever offered at most one. Gated OFF by the host until
      ///   the party-screen feel is validated in-game.
      /// </summary>
      public bool NpcCanRideWithPlayer { get; init; }

      /// <summary>
      ///   True while THIS NPC is CURRENTLY riding in the player's party as a retainer (an active
      ///   <c>ride_with_me</c> in force), the mirror of <see cref="NpcCanRideWithPlayer" /> and the exact analogue
      ///   of <see cref="NpcIsEscortingPlayer" />. Drives the <c>part_ways</c> action, which ends the arrangement
      ///   and hands the lord back to their own clan.
      /// </summary>
      public bool NpcIsRidingWithPlayer { get; init; }

      /// <summary>Display name of the faction holding this NPC captive, for the rescue bargain. Null when free.</summary>
      public string? NpcCaptorName { get; init; }

      /// <summary>
      ///   What the NPC is currently doing on the campaign map (laying siege, marching
      ///   with an army toward an objective, traveling to a settlement). Null when it
      ///   cannot be read with confidence — the prompt then tells the NPC not to invent
      ///   a destination rather than feeding it a guess it would treat as fact.
      /// </summary>
      public string? NpcCurrentActivity { get; init; }

      /// <summary>
      ///   The armies and war parties in sight of a conversation held on the campaign map, nearest first, each as the eye
      ///   reads it ("an enemy army of Vlandia under Lord Derthert, some 1,800 men"). Null or empty when nothing is in
      ///   sight or the talk is not on the open map. 3chmidt (Nexus, 05/11/2026): a lord did not notice an enemy army of
      ///   1,800 five meters away and acted surprised when it was mentioned.
      /// </summary>
      public IReadOnlyList<string>? ForcesInSight { get; init; }

      /// <summary>
      ///   The army this character marches in, one line per party, the leader's first, then the total, as a captain reckons
      ///   men ("Ingalther, some 150 men."). Null when they march in no army. Schmidt (Discord, 11/11/2026): lords should
      ///   know which lords they summoned, how many each brought, and the whole.
      /// </summary>
      public IReadOnlyList<string>? NpcArmyRoster { get; init; }

      /// <summary>
      ///   The tournaments under way the character would know of, own realm first ("at Pravend, in your own realm, the prize
      ///   a Noble Bow"). Null or empty when none. 3chmidt (Nexus, 05/11/2026): "lords know in what town currently tournaments
      ///   happen, at least in the same kingdom or a neighbouring one".
      /// </summary>
      public IReadOnlyList<string>? TournamentsHeld { get; init; }

      /// <summary>
      ///   True when this NPC is a captive of someone OTHER than the player (a lord held in an enemy
      ///   dungeon the player is visiting). Lets the captive bargain to be broken out — a rescue deed,
      ///   verified when the player actually frees them. Distinct from PlayerStatus.NpcIsCaptive (which
      ///   is the player's OWN captive, handled by the immediate free_prisoner bargain).
      /// </summary>
      public bool NpcIsPrisonerOfAnother { get; init; }

      /// <summary>
      ///   The player's rank in the world-wide tournament leaderboard (1 = champion,
      ///   0 = never won a tournament / not on the leaderboard). A rank ≤ 10 means the
      ///   player has a genuine reputation as a tournament fighter — the kind that turns
      ///   heads for reasons that have nothing to do with clan prestige.
      /// </summary>
      public int PlayerArenaRank { get; init; } = 0;

      /// <summary>Total tournament victories for the player. Accompanies <see cref="PlayerArenaRank" />.</summary>
      public int PlayerArenaWins { get; init; } = 0;

      /// <summary>
      ///   The player's clan tier (0–6). Tier 0 means no clan or a landless household;
      ///   tier 3+ represents genuine nobility with a fief. Used to signal to NPCs
      ///   whether the player is a credible prospect for an official match (marriage).
      /// </summary>
      public int PlayerClanTier { get; init; } = 0;

      /// <summary>
      ///   The total troop count in the player's own party right now — or of the whole army when the
      ///   player leads one (companions and hero party members are counted separately by the game; this
      ///   is the rank-and-file roster). 0 = not provided (the player is a captive, or no main party).
      ///   Fed to ANY face-to-face interlocutor: the force at the player's back is a visible fact, and
      ///   the prompt renders it as a coarse qualitative band (see PromptBuilder), never the exact
      ///   figure, so no metagame number leaks. Fixes a reported immersion break: NPCs taunting the
      ///   player for "approaching alone" while an army stood behind them.
      /// </summary>
      public int PlayerPartyTroopCount { get; init; } = 0;

      /// <summary>
      ///   The total troop count of the NPC's OWN party right now, or of the whole army when they
      ///   lead one (the rank-and-file roster). 0 = not provided (the NPC is a captive, or leads no
      ///   field party, a governor keeping to their settlement). A lord's own strength is a fact
      ///   they know intimately, so no hiding rule applies; the prompt renders it as a coarse
      ///   qualitative band (see PromptBuilder), never the exact figure, so no metagame number
      ///   leaks. Player report: a lord asked about his command could not say how many men rode
      ///   with him.
      /// </summary>
      public int NpcPartyTroopCount { get; init; } = 0;

      /// <summary>
      ///   Pre-formatted "what is said of you" block — deeds of the PLAYER's that word has carried to
      ///   this NPC, attributed to the very person they are speaking with, each tagged with how it lands
      ///   on them ("(this cut against you or your own)" / "(this served your side)"). Null when none
      ///   have reached them. The influence loop: the world reflects the player's own acts back at them.
      ///   Distinct from <see cref="WorldRumorsBlock" />, which is third-party news the player is not in.
      /// </summary>
      public string? PlayerDeedsHeard { get; init; }

      /// <summary>
      ///   How far the player's name has reached this character, who does not know them in person (Gabriel, 22/10/2026):
      ///   never heard, a name heard, known by reputation (with what is said of them), or famous. One line, worded game-side
      ///   by PlayerFamePolicy; null for anyone who knows the player in person, who needs no word of the name.
      /// </summary>
      public string? PlayerFameLine { get; init; }

      /// <summary>
      ///   The player's name is news to this character: a stranger who has never heard it, or heard it only in passing
      ///   (PlayerFamePolicy's two lowest bands). THE PLAYER then gives the name without bidding them use it, and says they
      ///   may once the player gives it or someone names them. VonLemberg (Discord, 16/11/2026): the fame line said "You
      ///   have never heard the name X" and THE PLAYER said "address them by this name". False for everyone else. The same
      ///   stranger is told they know nothing of the player's parents, rather than their names (Gabriel, 16/11/2026).
      /// </summary>
      public bool PlayerNameIsNewsToSpeaker { get; init; }

      /// <summary>
      ///   The edicts where this character lives (Gabriel, 22/10/2026): the one holding on their town, their realm's, one
      ///   their town forced off, one line each, worded game-side by EdictNote. Null when no edict touches them.
      /// </summary>
      public string? EdictsNote { get; init; }

      /// <summary>
      ///   Name of the player's father, or null if unknown. Injected so an NPC that
      ///   refers to the player's parentage uses the real name instead of inventing one.
      ///   A "(the late …)" form is built game-side when the parent is deceased.
      /// </summary>
      public string? PlayerFatherName { get; init; }

      /// <summary>
      ///   True when the player carries enough political weight (high clan standing /
      ///   influence) that word of someone important may have reached even the wilds —
      ///   so a bandit might suspect a valuable, ransomable noble without knowing who.
      /// </summary>
      public bool PlayerLooksImportant { get; init; }

      /// <summary>
      ///   True when the player's gear is rich enough that a captor could guess they are
      ///   no common traveler (fine armor, a costly mount, a noble's weapons). Only used
      ///   to shape a bandit captor's suspicion; never reveals the actual name.
      /// </summary>
      public bool PlayerLooksWealthy { get; init; }

      /// <summary>Name of the player's mother, or null if unknown. See <see cref="PlayerFatherName" />.</summary>
      public string? PlayerMotherName { get; init; }

      /// <summary>
      ///   DEPRECATED — intentionally left unfed (always null). It once told a recruitable
      ///   NPC the player's exact gold so it would not seal an unaffordable hire, but an NPC
      ///   cannot see the player's liquid coin and naming the sum to the denar broke
      ///   immersion. Affordability is now enforced by the game bridge at execution time, not
      ///   foreseen in the prompt. Kept only to preserve the model's shape; do not re-feed it.
      /// </summary>
      public int? PlayerPurseGold { get; init; }

      /// <summary>
      ///   Name of the player's current spouse, or null if the player is single or widowed.
      ///   Used to inject the player's marital status into the NPC's consent section so the
      ///   NPC can react according to their own character — refusing to enable infidelity,
      ///   being indifferent, or finding the forbidden element appealing.
      /// </summary>
      public string? PlayerSpouseName { get; init; }

      /// <summary>
      ///   Temptation pillar (Gabriel 03/12/2026): what this NPC, who wants the MARRIED player, is after (a consort beside
      ///   the marriage, or a hidden lover who will later ask to be chosen). Decided by the host once per conversation from
      ///   her traits and culture (TemptationIntentPolicy). None, the default, renders nothing: the shipped game is unchanged.
      /// </summary>
      public TemptationGoal TemptationGoal { get; init; }

      /// <summary>
      ///   Temptation pillar: how she goes about it, from her temperament (what he would lose, her body, being known, his
      ///   pride). Read only when <see cref="TemptationGoal" /> is set.
      /// </summary>
      public TemptationTactic TemptationTactic { get; init; }

      public PlayerStatusVsNpc PlayerStatus { get; init; } = PlayerStatusVsNpc.Unknown;

      /// <summary>
      ///   This is the conversation's FIRST exchange. The scene has not been established yet, so the opening
      ///   turn carries a [NARRATION] that sets it (where they are, the light, the sound) instead of leaving
      ///   the model to decide the moment is not worth one. After the opening, narration goes back to being
      ///   sparing, which is what keeps it meaningful.
      /// </summary>
      public bool IsConversationOpening { get; init; }

      /// <summary>
      ///   How many memories this character already held when the CURRENT conversation opened. Everything past
      ///   it was recorded during this very exchange and is deliberately kept out of the history block.
      ///
      ///   <para>
      ///     Player report (17/09/2026): "the ai just keeps talking about the same thing over and over… even
      ///     though the conversation has moved beyond that question, the ai keeps including the answer to that
      ///     question in every single response", and "the longer the conversation goes, the longer their
      ///     replies get because they feel the need to state the entire conversation in each reply."
      ///   </para>
      ///   <para>
      ///     The cause is a loop. ProfileMutator runs EVERY turn, so an [EVENT] emitted on turn two is in the
      ///     profile for turn three; AppendHistory then renders it as a notable memory — "earlier today" — and
      ///     closes with "Respond as someone who lived through these events. Reference them when relevant."
      ///     The model is being told to reference something it said twenty seconds ago, which is also still in
      ///     the raw messages. Every turn adds one more, so the block grows into a restatement of the
      ///     conversation, which is precisely what he described.
      ///   </para>
      ///   <para>
      ///     NULLABLE on purpose, and this is not a detail: ZERO is a real and extremely common answer - a
      ///     character the player has never met held no memories when the conversation opened - so zero cannot
      ///     also mean "nobody said". Null is unset and renders everything, which is what every caller that
      ///     does not supply one has today.
      ///   </para>
      /// </summary>
      public int? HistoryKnownThrough { get; init; }

      /// <summary>
      ///   The most memories lived with the player the prompt shows (the latest ones), as the player set it for a
      ///   short-context model (avalanche24, Nexus, 07/11/2026: a local model "taking too much tokens just analyzing each
      ///   memory entry", past 16k). Null or below 1 keeps the level's own window: all in Full,
      ///   <see cref="Prompts.LeanPromptPolicy.LeanMemoryEventLimit" /> in Compact. It only ever narrows, never widens Compact.
      /// </summary>
      public int? HistoryMemoryCap { get; init; }

      /// <summary>
      ///   How many quests this character already held when the conversation opened. Anything past this count
      ///   was agreed DURING it, and must not be spoken of as an errand already under way.
      ///   <para>
      ///     Player report (raphareish, 18/09/2026): "after accepting a quest and talking about the deal that
      ///     was just made, NPCs behave like it happened hours before on the same day, even though the chat has
      ///     never been closed and there had been no roleplay about time passing."
      ///   </para>
      ///   The same shape as <see cref="HistoryKnownThrough" /> and for the same reason, because the day stamp
      ///   cannot answer this: a quest given a minute ago and one given at dawn share it, and "the same day" is
      ///   exactly what he was describing. Null means unset, which renders everything the way it always did.
      /// </summary>
      public int? QuestsKnownThrough { get; init; }

      /// <summary>
      ///   Set by a conversation: the prompt shows <see cref="MeetingMemoryAtOpening" /> (null shows nothing) rather than the
      ///   profile's live record. The record is updated in the background when a chat closes; a talk opened meanwhile must not
      ///   see it change mid-way, nor see the sitting it continues described back to it (the same reason as
      ///   <see cref="HistoryKnownThrough" />). Unset, the profile's own record is shown.
      /// </summary>
      public bool MeetingMemoryFrozen { get; init; }

      /// <summary>The character's <see cref="NpcProfile.MeetingMemory" /> as it stood when this conversation opened (a copy).</summary>
      public MeetingMemory? MeetingMemoryAtOpening { get; init; }

      /// <summary>
      ///   Set by a conversation when the character had no <see cref="NpcProfile.GeneratedDepth" /> as it opened: the depth is
      ///   generated in the background and lands on the profile meanwhile, and it must not appear mid-talk (it would change the
      ///   cached prefix and the character's nature between two lines). It shows from the next conversation on.
      /// </summary>
      public bool GeneratedDepthHidden { get; init; }

      /// <summary>
      ///   What a composed opening left the main character for this conversation (Stage 3, 28/11/2026): what weighs on them
      ///   today and what could rub with the player, kept from the player. Set by the host at the opening and the same on
      ///   every turn after; null on every conversation that was not composed, and then nothing is written.
      /// </summary>
      public ComposedOpening? ComposedOpening { get; init; }

      /// <summary>
      ///   What the place holds, as the host drew it when the scene opened (the observations, Calradia Remembers 3.0.0,
      ///   06/12/2026): a closed list of objects, the same for everyone in the scene and the same on every turn, so it sits
      ///   in the cached part of the prompt. Written by the host, word for word; null or blank writes nothing.
      /// </summary>
      public string? SceneSheet { get; init; }

      /// <summary>
      ///   Where the character stands inside right now (Stage 6, 28/11/2026, the Dramaturge mode of Calradia Remembers): its
      ///   feeling, aim, tactic, what it shows and hides, its bond with the player, as a cheap reader kept them after the last
      ///   line. Lines the host wrote, one per row. Changes every turn, so it rides below the CURRENT ENCOUNTER marker. Null on
      ///   every turn of every other mode, and then nothing is written. Settable: the host fills it once the reader answers.
      /// </summary>
      public string? InnerLifeNote { get; set; }

      /// <summary>
      ///   Why the character's first draft of THIS reply was refused by the scene keeper (Stage 6, 28/11/2026): a lie against
      ///   what it knows, a repeat, a contradiction or an invention, with the detail. Set only for the one rewrite that follows;
      ///   null otherwise, and then nothing is written.
      /// </summary>
      public string? DraftRefusedNote { get; set; }

      /// <summary>
      ///   The dramaturge's word for THIS reply (Stage 7, 28/11/2026, the Dramaturge mode of Calradia Remembers): an event the
      ///   world just brought into the scene (true, drawn from the game's facts), or that the scene has said what it had to say
      ///   and may be brought to a close in character. Lines the host wrote. Set for one reply, then cleared; null otherwise, and
      ///   then nothing is written.
      /// </summary>
      public string? SceneDirectionNote { get; set; }

      /// <summary>
      ///   The codes of the memories already marked as discussed when this speaker's conversation opened, captured once as
      ///   <see cref="HistoryKnownThrough" /> is, so a tag written on turn two leaves the cached lines as they were and the
      ///   character is not told to leave alone what it is in the middle of saying (kurushimi00, 01/11/2026). Set means a
      ///   conversation: the memory lines then show their codes and the [DISCUSSED] tag is taught. Null is any other prompt.
      /// </summary>
      public IReadOnlyCollection<string>? MemoriesDiscussedAtOpening { get; init; }

      /// <summary>
      ///   The realm that binds the two of them, when one of them RULES it: the kingdom the player has sworn
      ///   to (<see cref="PlayerStatusVsNpc.Vassal" />) or the one the player rules and this NPC serves
      ///   (<see cref="PlayerStatusVsNpc.Liege" />). Null when unknown or when neither applies, in which case
      ///   the feudal note falls back to its bare form. Grounds the conclusion so a wrong one is visible.
      /// </summary>
      public string? SharedRealmName { get; init; }

      /// <summary>
      ///   A pre-computed prose note describing the power differential between the player's
      ///   realm and this NPC's position — fief counts, war state, and who holds the
      ///   stronger hand. Null when the balance is roughly even, the context cannot be
      ///   determined, or neither party belongs to a kingdom. When non-null, the prompt
      ///   teaches the NPC to factor this imbalance into how they speak: not servility,
      ///   but calibrated realism. Relation is warmth; power is the fear/respect axis.
      /// </summary>
      public string? PowerBalanceNote { get; init; }

      /// <summary>
      ///   True when the player has requested a private audience this turn.
      ///   Injected once — cleared after the NPC responds (accepted or refused).
      /// </summary>
      public bool PrivacyRequested { get; init; }

      /// <summary>
      ///   True when the player just resisted, negotiated, or otherwise intervened: the captor
      ///   should REACT to it within the current beat rather than ignore it, but the scene's
      ///   structure still holds.
      /// </summary>
      public bool ReactToPlayerIntervention { get; init; }

      /// <summary>
      ///   This turn's PRE-DECIDED verdict for a physical attempt by the captive player (strike, twist free,
      ///   seize something, conceal it): true = it lands, false = it comes to nothing. The host draws it fresh
      ///   each turn from the player's health, so the model NARRATES the outcome and never adjudicates it (an
      ///   LLM judging a player-versus-NPC struggle always favours the story it meant to tell, which is what
      ///   made captive scenes railroad). Null when there is no verdict to impose (not a captive turn, or a
      ///   synthetic scene cue rather than a real player message).
      /// </summary>
      public bool? PlayerAttemptSucceeds { get; init; }

      /// <summary>
      ///   The single greatest realm-level happening the NPC has heard of right now — a war declared, a
      ///   peace struck — phrased as the talk of the whole realm. CR's light take on "kingdom statements":
      ///   the big news everyone is abuzz with, distinct from the personal/local <see cref="WorldRumorsBlock" />.
      ///   Null when no such realm event has reached them.
      /// </summary>
      public string? RealmNewsLine { get; init; }

      public SceneType Scene { get; init; } = SceneType.Unknown;

      /// <summary>
      ///   The current dramatic stage of a captive scene, advanced by the host's scene director
      ///   and injected as a single per-turn directive (Intro → Initiate → Intensify → Climax →
      ///   Conclude). Steering the STRUCTURE from outside the model — one named beat at a time,
      ///   with a reminder of what is already done — stops it looping a beat or cramming the arc.
      /// </summary>
      public CaptiveSceneStage SceneStage { get; init; } = CaptiveSceneStage.Intro;

      /// <summary>
      ///   When this NPC is secretly plotting against a rival and could draw the player in as a
      ///   discreet agent, the target's name; null otherwise. When set, the prompt teaches the
      ///   <c>scheme_assist</c> action so the NPC may sound the player out, and the host re-checks
      ///   eligibility before the player's help is applied. Only set for a still-secret plot whose
      ///   plotter trusts the player and is not aimed at the player's own ally.
      /// </summary>
      public string? SchemeAgentTargetName { get; init; }

      /// <summary>
      ///   True when a still-secret scheme is aimed at THIS NPC — the player may warn them of it.
      ///   The NPC has no firm knowledge of the plot; the prompt teaches <c>scheme_heed</c> so they
      ///   can act ONLY on a credible warning from the player, never volunteer paranoia. On heed the
      ///   host drags the scheme into the light, giving the target a chance to counter it.
      /// </summary>
      public bool SchemeTargetsThisNpc { get; init; }

      /// <summary>
      ///   The NPC's posture toward the player, as one line per axis that is not neutral (warmth,
      ///   trust, respect, fear), pre-composed by the consumer's StanceDescriptor. Null when the NPC
      ///   is wholly neutral. Injected so the NPC speaks in keeping with every axis at once — they
      ///   may dislike the player yet respect and fear them.
      /// </summary>
      public string? StanceNote { get; init; }

      /// <summary>
      ///   How the NPC's posture inclines them to ACT toward the player this meeting — composed by the
      ///   consumer from its stance-consequence policy (cold-shoulder, secret murderous intent, eager to aid,
      ///   ready to warn of a plot…). Distinct from <see cref="StanceNote" /> (what they feel): this is what
      ///   they would DO, and it shapes whether they deal, help, stonewall, or stay falsely civil. Null when
      ///   nothing is warranted.
      /// </summary>
      public string? StanceConsequenceHint { get; init; }

      /// <summary>
      ///   The dominant, resolvable grievance(s) this NPC nurses against the player — the Grudges pillar,
      ///   coexisting with (not diluted into) <see cref="StanceNote" />'s blended regard. Host-composed
      ///   (the consumer's GrudgeNarrator, at most a per-NPC cap of dominant grudges joined by newlines),
      ///   already mirroring the knownness gate: a grudge the NPC KNOWS may be named openly, one they
      ///   conceal instructs the NPC to stay smooth and never name the true cause. Rendered verbatim, right
      ///   after <see cref="StanceConsequenceHint" />. Null when the NPC nurses no live grudge worth voicing.
      ///   Per-conversation stable (does not change turn to turn), so it sits in the prefix-cacheable prefix.
      /// </summary>
      public string? GrudgeNote { get; init; }

      /// <summary>
      ///   Grudges pillar tone arbiter: a short clause appended right after the CURRENT STANCE regard line
      ///   (<see cref="NpcProfile.ReputationWithPlayer" />) when the dominant live grudge's tone ruling is
      ///   Tempered or Dominates, pointing the LLM at <see cref="GrudgeNote" /> before it even reaches it.
      ///   Host-composed (the consumer's GrudgeToneArbiter); null when no live grudge shadows the regard at
      ///   all, so the regard line renders exactly as before. Per-conversation stable, like <see cref="GrudgeNote" />.
      /// </summary>
      public string? RegardShadowNote { get; init; }

      /// <summary>
      ///   The Appreciations pillar's positive mirror of <see cref="GrudgeNote" />: the dominant LIVE
      ///   kindness(es) this NPC feels toward the player, host-composed (the consumer's
      ///   AppreciationNarrator, at most a per-NPC cap joined by newlines), each one already TARNISHED by
      ///   the holder's own dominant live grudge (a fresh grievance sours a standing warmth — see
      ///   AppreciationPolicy.TarnishedMagnitude) before rendering, so a line that tarnishes to zero is
      ///   dropped rather than shown at full warmth. Rendered right after <see cref="GrudgeNote" />. Null
      ///   when the NPC feels no live kindness worth voicing this turn. Per-conversation stable, like
      ///   <see cref="GrudgeNote" />.
      /// </summary>
      public string? AppreciationNote { get; init; }

      /// <summary>
      ///   Divorce, Phase 2b: set when this NPC is the player's OWN spouse and is currently pressing a
      ///   divorce demand (host-composed, mirroring <see cref="GrudgeNote" />'s additive-field pattern,
      ///   with the accept_divorce / decline_divorce teaching folded in rather than routed through
      ///   <see cref="ExtraActionTeachings" />, since it is a single, stable, per-conversation directive
      ///   naming exactly one NPC's demand, not a composed set of independently-eligible verbs). Rendered
      ///   verbatim right after <see cref="ExtraActionTeachings" />; SKIPPED in <see cref="LeanPromptLevel.Lean" />
      ///   like that field (a small model still gets the demand voiced in dialogue via the NPC's own
      ///   history/letters, but not the extended [ACTION] contract). Null when this NPC is not the
      ///   player's demanding spouse.
      /// </summary>
      public string? SpouseDivorceDemandNote { get; init; }

      /// <summary>
      ///   Divorce, Phase 2a: set when this NPC IS the player's own living spouse, teaching the player-
      ///   initiated end_own_marriage action (host-composed, same additive-field pattern as
      ///   <see cref="SpouseDivorceDemandNote" />, folding its own [ACTION] teaching in directly rather than
      ///   routed through <see cref="ExtraActionTeachings" />). Coexists cleanly with
      ///   <see cref="SpouseDivorceDemandNote" /> when the spouse is ALSO demanding: both notes may render
      ///   together, since accepting the spouse's demand and the player choosing to end it themselves are
      ///   not contradictory. Rendered verbatim right after <see cref="SpouseDivorceDemandNote" />; SKIPPED
      ///   in <see cref="LeanPromptLevel.Lean" /> like that field. Null when this NPC is not the player's
      ///   spouse.
      /// </summary>
      public string? PlayerEndOwnMarriageNote { get; init; }

      /// <summary>
      ///   Divorce escalation: set when this NPC IS the player's own living spouse AND their estrangement
      ///   is currently under way (<c>SpouseDivorceDemandBehavior.IsEstranging</c>), after repeated
      ///   refusals of their Phase 2b demand. Host-composed, the same additive-field pattern as
      ///   <see cref="SpouseDivorceDemandNote" />, folding the accept_divorce <c>[ACTION]</c> teaching in
      ///   directly (decline_divorce no longer applies here: an estrangement already under way is not
      ///   something to refuse in words, only to accept or to genuinely repair through deeds). Rendered
      ///   verbatim right after <see cref="PlayerEndOwnMarriageNote" />; SKIPPED in
      ///   <see cref="LeanPromptLevel.Lean" /> like the sibling notes. Mutually exclusive with
      ///   <see cref="SpouseDivorceDemandNote" /> in practice (beginning the estrangement clears the
      ///   pending-demand flag), though nothing here depends on that. Null when this NPC's estrangement is
      ///   not active.
      /// </summary>
      public string? SpouseEstrangementNote { get; init; }

      /// <summary>
      ///   Stolen Love pillar (Increment 2): set when THIS NPC is married to a third party and their marriage is
      ///   fraying because of an ongoing affair with the player (host-composed by the mod from
      ///   NpcMarriageEstrangementBehavior, the same additive-field pattern as the notes above). It voices the
      ///   growing rift, the NPC torn between the spouse they have and the player they now want, WITHOUT promising
      ///   a divorce (that outcome and its verb are a later increment). Rendered verbatim, skipped in
      ///   <see cref="LeanPromptLevel.Lean" />. Null when no such estrangement is fraying for this NPC.
      /// </summary>
      public string? NpcMarriageFrayingNote { get; init; }

      /// <summary>
      ///   A full replacement for the BEHAVIOR GUIDELINES section, matched to the NPC's social station
      ///   (gang leader, town notable, wanderer...). Host-composed from the station guideline files; when
      ///   null or blank the builder falls back to the global guidelines override, then to the built-in
      ///   noble register. Fixes the "gang leader waving guards away from her throne" class of bug: the
      ///   voice register finally follows the speaker's station, not the lordly default. Per-conversation
      ///   stable, so it sits in the prefix-cacheable region like the rest of the guidelines.
      /// </summary>
      public string? StationGuidelinesOverride { get; init; }

      /// <summary>
      ///   The order of this character's prompt sections, chosen by the host from the player's prompt profile and the
      ///   character's kind (the Prompt Composer, increment 2); null for the stock order. Stable for a conversation, so
      ///   the cacheable prefix stays one.
      /// </summary>
      public PromptLayout? PromptLayout { get; init; }

      /// <summary>
      ///   The sections the player's prompt profile rewords, by key (the Prompt Composer, increment 3); null for none. Read
      ///   once per session by the host. Each meets its section's own rendering, so a shut gate stays shut.
      /// </summary>
      public IReadOnlyDictionary<string, PromptSectionText>? PromptTexts { get; init; }

      /// <summary>
      ///   Who the player is in the world today (a crown, an oath, a contract, their house's holdings), for a character who
      ///   knows them; rendered by <see cref="Prompts.PlayerStationNote" /> in THE PLAYER. Null says nothing. Never given to a
      ///   stranger the player's name is news to (<see cref="PlayerNameIsNewsToSpeaker" />). Dutch [CHIM], 10/12/2026: "I
      ///   became an Archon but NPC still thinks me a mercenary".
      /// </summary>
      public PlayerStationFacts? PlayerStation { get; init; }

      public DiplomaticStatus WarStatus { get; init; } = DiplomaticStatus.Unknown;

      /// <summary>
      ///   NPCs present during this encounter who can hear the conversation.
      ///   When non-empty, the prompt instructs the NPC to adjust candor accordingly.
      ///   Null or empty list means the conversation is private.
      /// </summary>
      public IReadOnlyList<WitnessEntry>? Witnesses { get; init; }

      /// <summary>
      ///   Pre-formatted "what you've heard" block — recent world happenings this NPC would
      ///   plausibly know of (their faction, their region, recency), drawn from the world-event
      ///   store (v1.2). One line each, prefixed "- ". Null when nothing relevant has reached
      ///   them. Injected as hearsay so the NPC can reference current events without claiming
      ///   firsthand knowledge.
      /// </summary>
      public string? WorldRumorsBlock { get; init; }

      /// <summary>
      ///   Pre-formatted "what you know that touches on this" block: known facts (already cleared by the
      ///   same awareness gate as <see cref="WorldRumorsBlock" />) that bear specifically on the player's
      ///   CURRENT message, deterministic (no extra LLM call). Distinct from <see cref="WorldRumorsBlock" />,
      ///   which is picked by ambient awareness alone and never consults what the player just said, so a
      ///   fact that IS known but ranks low on that ambient top-N was previously invisible to a pointed
      ///   question and the model would hallucinate an answer instead. One line each, prefixed "- ". Null
      ///   when nothing relevant surfaces (the common case), in which case the block renders nothing and the
      ///   prompt is byte-identical to before this field existed.
      /// </summary>
      public string? QueryRelevantFactsBlock { get; init; }

      /// <summary>
      ///   Pre-formatted "what you remember of the past that touches on this" block: long-term events (older than the
      ///   news, authored history included) that name a person, a place or a realm the player named in this message,
      ///   already cleared by the long-term knowledge gate (the speaker is in it, its kin, clan, place or realm, or was
      ///   told). Each line says how long ago, and whether the speaker lived it or knows it only as told. Null when the
      ///   player named nothing in the speaker's past (the common case): nothing renders.
      /// </summary>
      public string? PastOnMentionBlock { get; init; }

      /// <summary>
      ///   Pre-formatted past bonds the speaker lived with someone in the scene, someone just named, or the player (Lufaine,
      ///   Discord, 18/11/2026: old romances and rivalries authored in a character override). One line each, prefixed "- ".
      ///   Its own heading, since a bond with someone standing there was not raised by the player. Null when none: nothing
      ///   renders.
      /// </summary>
      public string? PastBondsBlock { get; init; }

      /// <summary>
      ///   Produces a natural-language description of this encounter, suitable
      ///   for injection into the LLM system prompt. Returns an empty string
      ///   when all fields are Unknown.
      /// </summary>
      public string ToPromptDescription()
      {
         var parts = new List<string>();

         switch (Scene)
         {
            case SceneType.Outdoor: parts.Add("The encounter takes place outdoors, on the open road or wilderness."); break;
            case SceneType.Settlement: parts.Add("The encounter takes place inside a settlement."); break;
            case SceneType.Keep: parts.Add("The encounter takes place within the walls of a keep."); break;
            case SceneType.Tavern: parts.Add("The encounter takes place in a tavern, surrounded by patrons."); break;
            case SceneType.Dungeon: parts.Add("The encounter takes place in a dungeon."); break;
            case SceneType.Battlefield: parts.Add("The encounter takes place on a battlefield, immediately after combat."); break;
         }

         switch (WarStatus)
         {
            case DiplomaticStatus.AtWar: parts.Add("Your faction and the player's faction are currently at war."); break;
            case DiplomaticStatus.AtPeace: parts.Add("Your factions are at peace."); break;
            case DiplomaticStatus.Allied: parts.Add("Your factions are formally allied or the same."); break;
         }

         // The player's STANDING used to be rendered here, which put it below the CURRENT ENCOUNTER marker
         // and paid for it on every turn of every conversation. It is a fact about who two people are to
         // each other: it moves when an oath is sworn or a war begins, not between one reply and the next.
         // It now lives in PlayerStandingNote, rendered up in the cacheable prefix by
         // PromptBuilder.AppendPlayerStanding. Stated once, in one place, and billed once.

         // The time-since-last-meeting note is rendered separately (PromptBuilder.AppendEncounterContext) with
         // its own restraint guidance, and only for a long-enough gap — see EncounterContext.MeetingGapNote.

         return string.Join(" ", parts);
      }
   }

   /// <summary>
   ///   The dramatic beats of a captive scene, walked by the host's scene director. Each captor
   ///   turn performs exactly one stage; the director advances it so the model cannot loop a beat.
   /// </summary>
   public enum CaptiveSceneStage
   {
      Intro, // brought before the captor; intent stated, menace — no physical act yet
      Initiate, // the aggression begins — the first act
      Intensify, // escalation — a different / harder act, never a repeat
      Climax, // the aggressor finishes / reaches satisfaction
      Conclude, // the scene wraps: prisoner removed, end_conversation

      // ── Appended 01/07/2026 for director arc variety (see CaptiveSceneArcPolicy in the mod).
      //    Transient per-turn scene state, never persisted, but still appended at the end. ──

      /// <summary>
      ///   Between Intro and the physical act: the captor circles, inspects, closes distance, and
      ///   builds dread through word, gaze, and the smallest touch, without beginning the act proper.
      /// </summary>
      RisingTension,

      /// <summary>
      ///   After the final Climax, before Conclude: nothing new starts; the beat lingers on the
      ///   immediate consequence (the prisoner's state, parting words, any mark left, the room going
      ///   cold again) before they are sent back.
      /// </summary>
      Aftermath
   }

   /// <summary>Who acts this beat in a (possibly collective) captive scene.</summary>
   public enum CaptiveAggressorKind
   {
      Lead, // the chief / lead captor
      AnotherSingle, // another single member of the band takes their turn
      GroupTogether // the remaining members act on the prisoner together, at once
   }

   public enum PlayerStatusVsNpc
   {
      Unknown,
      Stranger,
      Free,
      Captive,
      NpcIsCaptive,
      ClanMember,
      Vassal,
      Liege,
      Mercenary,

      /// <summary>
      ///   Both serve the same crown, neither commanding the other: fellow vassals. Appended last so any
      ///   ordinal-sensitive reader keeps its footing.
      /// </summary>
      SameRealm,

      /// <summary>
      ///   The player's realm employs THIS NPC's clan as mercenaries. The player is their paymaster, which
      ///   is emphatically not their liege: no fealty is owed in this direction either.
      /// </summary>
      Employer
   }

   public enum DiplomaticStatus
   {
      Unknown,
      AtPeace,
      AtWar,
      Allied
   }

   public enum SceneType
   {
      Unknown,
      Outdoor,
      Settlement,
      Keep,
      Tavern,
      Dungeon,
      Battlefield
   }

   /// <summary>Which party, if any, could conceive from a completed vaginal act in the current scene.</summary>
   public enum ConceptionRisk
   {
      None,
      PlayerCanConceive,
      NpcCanConceive
   }

   /// <summary>
   ///   The band an onlooker would perceive at a glance in how the player is currently dressed, from wholly
   ///   bare to genuine battle harness. Mirrors the mod-side pure classification
   ///   (<c>CalradiaRemembers.Logic.PlayerDressBand</c>) one-for-one; kept as its own SDK-local enum because
   ///   this project stays engine- and mod-agnostic and cannot reference the mod's Logic assembly.
   /// </summary>
   public enum PlayerDressState
   {
      /// <summary>Host never resolved a dress state (e.g. no live hero): renders nothing, same as Civilian/Armoured.</summary>
      Unknown,

      /// <summary>Genuinely nothing worn on the torso or legs, in either equipment set. Rendered: remarkable.</summary>
      Naked,

      /// <summary>Poor, ragged civilian clothing (low tier). Rendered: remarkable.</summary>
      Rags,

      /// <summary>Ordinary, presentable civilian clothing. The unremarkable default: renders nothing.</summary>
      Civilian,

      /// <summary>Genuine battle protection worn. The ordinary state for a traveller or a fighter: renders nothing.</summary>
      Armoured
   }
}
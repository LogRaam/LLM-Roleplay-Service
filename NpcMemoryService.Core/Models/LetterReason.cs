// Code written by Gabriel Mailhot, 02/06/2026.
// Sprint 12b: NPC-initiated letter correspondence.

namespace NpcMemoryService.Core.Models
{
   /// <summary>
   ///   The circumstance that prompted an NPC to write to the player. Used both as
   ///   a label (so the LLM knows the occasion) and as a categorisation for future
   ///   filtering. Only a subset of values are evaluated in Sprint 12b; the rest are
   ///   reserved for later sprints.
   /// </summary>
   public enum LetterReason
   {
      // ── Event-triggered ────────────────────────────────────────────────────

      /// <summary>Player won a tournament — admirers or rivals may write.</summary>
      TournamentVictory,

      /// <summary>Player won a notable battle — allies may congratulate.</summary>
      BattleVictory,

      /// <summary>An ongoing quest's deed was stamped — giver may check in.</summary>
      QuestUpdate,

      // ── Political / military ────────────────────────────────────────────────

      /// <summary>A parent wishes to propose a match between their child and the player.</summary>
      MarriageProposal,

      /// <summary>A friend, kinsman or ally calls on the player for help in a crisis: troops, coin or food.</summary>
      ReinforcementRequest,

      /// <summary>A gang leader asks the player to strike a rival gang.</summary>
      GangFavor,

      /// <summary>A faction leader proposes or hints at a political alliance.</summary>
      PoliticalAlliance,

      // ── Personal ────────────────────────────────────────────────────────────

      /// <summary>
      ///   An NPC in a romantic relationship with the player misses them or wants to
      ///   deepen the connection — written when they have not met in several days.
      /// </summary>
      RomanticCorrespondence,

      /// <summary>The player's vanilla spouse or <c>SecretLover</c> writes from afar.</summary>
      SpouseCorrespondence,

      // ── Adversarial ─────────────────────────────────────────────────────────

      /// <summary>An enemy tries to bribe or pressure the player for sensitive information.</summary>
      CorruptionAttempt,

      /// <summary>
      ///   A third party threatens to expose the player's secret lover unless paid.
      ///   Requires player to have a spouse AND a <c>SecretLover</c> NPC.
      /// </summary>
      Blackmail,

      // ── Family ──────────────────────────────────────────────────────────────

      /// <summary>
      ///   A woman informs the player that she has given birth to his child —
      ///   whether the child is legitimate (player's vanilla spouse) or born
      ///   outside of marriage.
      /// </summary>
      BirthAnnouncement,

      /// <summary>
      ///   A mother asks the player for financial support to help raise their child.
      ///   Translates into a <c>ProvideGold</c> quest in the vanilla quest journal.
      /// </summary>
      ChildSupportRequest,

      // ── Sprint 12d ──────────────────────────────────────────────────────────

      /// <summary>
      ///   NPC is replying to a letter the player sent via courier. The LLM decides
      ///   whether to write at all; if so, a visible reply courier travels to the player.
      /// </summary>
      PlayerLetterReply,

      // ── Sprint 23 ───────────────────────────────────────────────────────────

      /// <summary>
      ///   The NPC sent a romantic letter but received no reply after several days.
      ///   They write again — impatient, longing, or a little wounded — asking whether
      ///   the player received their first letter and why they have not answered.
      /// </summary>
      AwaitingReply,

      // ── Sprint 24 (jealousy) ─────────────────────────────────────────────────

      /// <summary>
      ///   A jealous party — the wronged spouse of someone the player courted, the player's
      ///   own slighted spouse, a rival suitor, or a spurned admirer — writes to confront,
      ///   warn, or threaten the player over a romantic act. Tone and severity scale with the
      ///   writer's stake and their culture's view of exclusivity vs. shared partners.
      /// </summary>
      JealousThreat,

      // ── Bastards ─────────────────────────────────────────────────────────────

      /// <summary>
      ///   The mother of the player's hidden bastard writes — but not to extort (that is
      ///   <see cref="Blackmail" />). Her tone follows her disposition: a fond woman longs for him and the
      ///   child, a wronged one writes coldly, a pragmatic one asks for the child's keep. Added last to
      ///   preserve the serialized ordinals of existing saves.
      /// </summary>
      BastardMotherNote,

      // ── Stance with teeth ────────────────────────────────────────────────────

      /// <summary>
      ///   A lord whose posture has hardened into OPEN enmity writes unbidden — a cold word of displeasure, or
      ///   a bold lord's open challenge to settle things blade to blade. (Secret hatred — a schemer, a would-be
      ///   assassin — does NOT write; it would tip its hand.) Added last to preserve old-save ordinals.
      /// </summary>
      StanceHostility,

      /// <summary>
      ///   A lord who holds the player in genuine regard writes unbidden to offer friendship, aid, or a
      ///   promise to warn them of anything moving against them. Added last to preserve old-save ordinals.
      /// </summary>
      StanceFavor,

      // ── Companion retention ──────────────────────────────────────────────────

      /// <summary>
      ///   A companion who grew unhappy in the player's service, asked repeatedly for an audience, and was
      ///   refused each time, writes a final farewell: they tried to speak with the player and could not, and
      ///   so they have left. The companion departs when this letter arrives. Added last to preserve old-save
      ///   ordinals.
      /// </summary>
      CompanionFarewell,

      // ── Divorce, Phase 2b (the player's own spouse demands) ──────────────────

      /// <summary>
      ///   The player's own spouse, grown deeply unhappy, writes to announce that they can no longer bear
      ///   the marriage and mean to press the player to end it when next they speak. The demand itself is
      ///   then resolved entirely in conversation (accept or refuse, no button). Added last to preserve
      ///   old-save ordinals.
      /// </summary>
      SpouseDivorceDemand,

      // ── Divorce escalation (the refused spouse begins ending it themselves) ──────────────────

      /// <summary>
      ///   The player's own spouse, refused too many times, writes to announce that they no longer wait
      ///   on the player's consent: they have begun ending the marriage themselves, on a deadline. Only a
      ///   genuinely repaired bond, not mere words, can still call it off. Added last to preserve old-save
      ///   ordinals.
      /// </summary>
      SpouseDivorceEscalation,

      // ── Interception fallback ─────────────────────────────────────────────────

      /// <summary>
      ///   A lord who rode out to intercept the player (a territorial challenge, or reacting to fresh news
      ///   of the player's deeds) never managed to force the meeting: the chase went stale or was outrun.
      ///   Rather than the whole thing evaporating, the lord writes the same intent by letter instead. Added
      ///   last to preserve old-save ordinals.
      /// </summary>
      InterceptionMissed,

      // ── Realm tidings (news of the realm) ─────────────────────────────────────

      /// <summary>
      ///   An NPC who holds the player in genuine regard writes unbidden with news stirring in their realm
      ///   (a looming war, hard times fallen on a town, a rumour that reached them). They RELAY a real world
      ///   event they know of, in character, never inventing a fact. Added last to preserve old-save ordinals.
      /// </summary>
      RealmTidings,

      // ── Intercepted correspondence (a leaked letter falls into the wrong hands) ────

      /// <summary>
      ///   An antagonist has come into possession of a private letter the player sent to someone else, intercepted
      ///   on the road after its courier was waylaid by bandits, and writes to the player to exploit what they
      ///   learned. Added last to preserve old-save ordinals.
      /// </summary>
      LeakedCorrespondence,

      // ── Lord offers (a proposition the player can accept or decline) ──────────────

      /// <summary>
      ///   A lord who is NOT the player's own liege writes to poach them: leave your lord and enter my service,
      ///   and I will make it worth your while. The letter names a concrete enticement (a purse of gold, a castle
      ///   of their own, a company of soldiers). A light offer: accepting warms the bond and opens the door, it
      ///   does not itself change the player's allegiance. Added last to preserve old-save ordinals.
      /// </summary>
      ServiceOffer,

      /// <summary>
      ///   A lord writes offering to buy or ransom a specific prisoner the PLAYER currently holds (their own kin,
      ///   a clansman, an ally, or an enemy they want in hand), naming their price. Accepting settles the trade:
      ///   the prisoner passes to the lord and the player is paid. Added last to preserve old-save ordinals.
      /// </summary>
      PrisonerOffer,

      /// <summary>
      ///   A tournament has just concluded in which both this lord and the player competed, and the lord writes
      ///   about how it went BETWEEN them rather than a generic acclaim: to crow over having bested the player, to
      ///   congratulate them graciously, or to acknowledge a hard-fought bout. The Context carries the exact bracket
      ///   fact (who bested whom, in which round) and the spirit to write in. Distinct from <see cref="TournamentVictory" />
      ///   (bystanders acclaiming a player who WON). Added last to preserve old-save ordinals.
      /// </summary>
      TournamentResult,

      /// <summary>
      ///   The player's liege summons them, a sworn vassal who has sat out the realm's war, to come before them in
      ///   person and answer for it (Maifailun and Gabriel, 15/10/2026). The Context carries the war, how long, the
      ///   days given to come, and what follows if they do not. Added last to preserve old-save ordinals.
      /// </summary>
      WarSummons,

      /// <summary>
      ///   The summoned vassal never came: the liege demands, by letter, a levy in coin (or troops, horses or arms to its
      ///   value) to stand for their absence from the front, by a deadline, and says what follows if nothing is given.
      ///   The Context carries the sum, the deadline and the consequence. Added last to preserve old-save ordinals.
      /// </summary>
      WarLevyDemand,

      /// <summary>
      ///   A companion patrolling a place for the player writes each month with the patrol's real record and asks whether
      ///   to keep on (Gabriel, 16/10/2026). The Context carries the place, the days out, the battles and the men fit.
      ///   Added last to preserve old-save ordinals.
      /// </summary>
      PatrolReport,

      /// <summary>
      ///   A letter another mod wrote in full for one of its heroes and handed to Calradia Remembers to deliver
      ///   (CrLetters.Deliver; tashmetu, 18/10/2026: a lord's tournament invitation from Regard and Standing, shown in
      ///   the courier window rather than the game's plain popup). Its body is never generated. Added last to
      ///   preserve old-save ordinals.
      /// </summary>
      FromAnotherMod,

      /// <summary>
      ///   A lord writes to the player about an aim of his own that another mod registered for him through CrAims
      ///   (tashmetu, 14/10/2026: "nobody takes the first step with the player"; Gabriel, 28/10/2026). The Context
      ///   carries the want, the player's part and how he puts such a thing; nothing else. Added last to preserve
      ///   old-save ordinals.
      /// </summary>
      StandingAim,

      /// <summary>
      ///   Someone who called on the player for help, was left without it, and lost the place (Gabriel, 01/11/2026): the
      ///   last letter, a reproach that asks nothing. The Context carries what was asked and what followed. Added last to
      ///   preserve old-save ordinals.
      /// </summary>
      AbandonedReproach,

      /// <summary>
      ///   A friend or relative now at war with the player, who has resolved to leave the player's villages alone and says
      ///   so (DepaHN, 27/10/2026; Gabriel, 01/11/2026): the closest one, once per war. Added last to preserve old-save
      ///   ordinals.
      /// </summary>
      VillagesSpared,

      /// <summary>
      ///   A character who has come to love the player, and never said so, writes to confess it (Gabriel, 23/11/2026: "Une
      ///   lettre d'aveux ou d'amour serait tres bien"). Written only when the conversation itself would let them say it
      ///   first; said once; no follow-up if the player stays silent. Added last to preserve old-save ordinals.
      /// </summary>
      LoveConfession,

      /// <summary>
      ///   A spectator taken by the player's win in the lists writes as an admirer (Gabriel, 10/12/2026: "une lettre d'un ou
      ///   d'une admiratrice qui pourrait etre seduite par le succes et la visibilite du joueur"). Chaste when adult content
      ///   is off, bolder when it is on, as the Context says. Added last to preserve old-save ordinals.
      /// </summary>
      TournamentAdmirer,

      /// <summary>
      ///   A woman who holds the player dear tells him, privately, that she carries his child (Gabriel, 14/12/2026: a letter
      ///   asking for money breaks the secret, so the mother first tells him of the child, born or on the way; whiskeypatt,
      ///   12/12/2026, learned of his son by a bill). Added last to preserve old-save ordinals.
      /// </summary>
      PregnancyAnnouncement,

      /// <summary>
      ///   A mother who holds the player dear asks him for help in raising their child, naming no sum and opening no quest
      ///   (Gabriel, 14/12/2026: "je vais m'occuper d'elever notre fils.. un montant d'argent m'aiderait beaucoup a assurer sa
      ///   protection"). Replaces the 750-denar demand for her. Added last to preserve old-save ordinals.
      /// </summary>
      ChildHelpRequest
   }
}

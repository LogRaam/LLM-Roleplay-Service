// Code written by Gabriel Mailhot, 22/08/2026.
// Input shape for CouncilPromptBuilder, the council's dedicated ONE-CALL GROUP SCENE prompt: it does not reuse
// EncounterContext (that type carries the whole 1:1/whole-table/narrator machinery the council is being taken
// OFF of) but a small, purpose-built input the mod fills fresh each council turn.

using System.Collections.Generic;

namespace NpcMemoryService.Core.Prompts
{
   /// <summary>
   ///   One seated councillor for a <see cref="CouncilPromptInput" />. Deliberately lighter than
   ///   <see cref="Models.WitnessEntry" />: a council seat needs its regard and culture stated explicitly (both
   ///   colour how that member argues and votes), which an ordinary passive witness never needs.
   /// </summary>
   public sealed class CouncilMemberInput
   {
      /// <summary>
      ///   The member's display name. This is the EXACT string the model is taught to echo back in its own
      ///   <c>[SPEAKER: Name]</c> and <c>[RESOLUTION] actor:</c> blocks, and the exact string
      ///   <see cref="Parsing.CouncilResponseParser" /> resolves a spoken block against.
      /// </summary>
      public required string Name { get; init; }

      /// <summary>A short persona/role line ("a blunt old marshal, proud of his own troops"). Null renders no persona clause for this seat.</summary>
      public string? PersonaLine { get; init; }

      /// <summary>
      ///   True when the member is a woman, false (the default) for a man. A real bug this closes: with no sex
      ///   stated the model guessed one from the name alone and got it wrong, voicing a male councillor as a
      ///   woman. <see cref="CouncilPromptBuilder" /> renders this explicitly and unmissably on every roster
      ///   line, right beside the name, so the model never has to guess.
      /// </summary>
      public bool IsFemale { get; init; }

      /// <summary>The race noun the host names this member by ("elf woman"), or null for "a woman"/"a man" (races.json (CatWithFourEyes, Discord 26/11/2026; 2.9.0 left these saying man/woman)).</summary>
      public string? KindNoun { get; init; }

      /// <summary>This member's current regard toward the player (the mod's own ledger, not vanilla relation), so their tone at the table is calibrated rather than generic.</summary>
      public int RegardTowardPlayer { get; init; }

      /// <summary>The member's culture (e.g. "Battanian"), when known. Null omits the clause.</summary>
      public string? Culture { get; init; }

      /// <summary>
      ///   The member's age in years, when known. Stated so each seat speaks true to their life stage: a child
      ///   as a child, not a small adult; a green youth as a youth; an elder with the weight of years. Null omits
      ///   the clause.
      /// </summary>
      public int? Age { get; init; }

      /// <summary>
      ///   What this seat HOLDS, in one clause: "rules Vlandia as its King", "governs Sargot", "your
      ///   quartermaster". Produced by StationPack.DescribeBriefly from the same facts a private word uses,
      ///   so the table and the tete-a-tete cannot disagree about who somebody is.
      ///
      ///   The council carried NONE of this until 16/09/2026. A seated governor did not know he governed and
      ///   a seated king did not know he ruled - the Derthert/Garios failure StationPack was written to end,
      ///   still live in a whole conversation mode because the table built its own, emptier idea of a person
      ///   (audit, 15/09/2026). Null for the many who hold no station, which is a life and not a gap.
      /// </summary>
      public string? StationLine { get; init; }

      /// <summary>
      ///   Who this seat is to the others at the table and to the player, in one clause: "father of Lady Ira; the
      ///   player's wife". fearente (Nexus, 29/10/2026): a lady governor spoke to her father, the head of her clan, like
      ///   a servant. The chat now tells each speaker who the others in the room are; the whole-table call writes every
      ///   seat at once, so it states the kinship between seats instead. Null when the seat is kin to no one present.
      /// </summary>
      public string? KinAtTable { get; init; }

      /// <summary>
      ///   Another mod's text about THIS seat: the council_seat.txt template (contributed through cr_patch) expanded
      ///   with this member's own {{variables}} by <see cref="CouncilSeatNote" />, on the host's game thread. Null when
      ///   no template exists or every variable came back empty, which is the ordinary case. tashmetu (Bellum Civile
      ///   bridge, 26/09/2026) asked for it: the council carried no modder text at all.
      /// </summary>
      public string? ModderNote { get; init; }

      /// <summary>
      ///   What this seat remembers of the PLAYER, bounded: the oldest kept memory and the most recent, joined.
      ///   Null for somebody who has never dealt with them, which is common and is not a gap.
      ///
      ///   The council carried no memory at all until 16/09/2026, so a lord who had fought beside the player,
      ///   been refused by them, or married into their house sat at the table with none of it — every seat
      ///   met the player fresh, every sitting.
      ///
      ///   PRIVATE MEMORIES MUST NEVER ARRIVE HERE. A council is one prompt covering the whole table, so a
      ///   seat's recall is read by the voice writing every OTHER seat, which makes this the second path by
      ///   which one hero's memories reach another's prompt. The host filters NotableEvent.IsPrivate on the
      ///   way in, through the same builder the witness path uses.
      /// </summary>
      public NpcMemoryService.Core.Memory.SharedRecall? Memory { get; init; }

      /// <summary>
      ///   What this seat KNOWS — their house's holdings and wars, its means, the word from the realm, the
      ///   town they keep — composed by NpcKnowledgeFactory.Compose at the COMPACT budget from the same facts
      ///   a private word uses.
      ///
      ///   The council rendered no knowledge pack at all until 16/09/2026: a whole conversation mode outside
      ///   the pillar, and invisible to the completeness sweep because the sweep only ever looked at the 1:1
      ///   path (audit, 15/09/2026). A lord who could name his fiefs in a private word could name nothing at
      ///   his own table.
      ///
      ///   COMPACT and not Full, whatever the player's own prompt setting: a council renders EVERY seat at
      ///   once, so this cost multiplies by the size of the table rather than by one speaker. The budget is
      ///   the pillar's own (NpcKnowledgeFactory.AffordableInCompact), so which facts survive is a decision
      ///   the packs already know how to make, by their own DropPriority, rather than a truncation here.
      /// </summary>
      public string? Knowledge { get; init; }
   }

   /// <summary>
   ///   Everything <see cref="CouncilPromptBuilder.Build" /> needs to assemble one council group-scene turn.
   ///   Pure data: the mod is responsible for gathering it fresh (the seated roster, what has been said so far
   ///   this sitting, and which <c>[RESOLUTION]</c> kinds the lift could currently honour) each call.
   /// </summary>
   public sealed class CouncilPromptInput
   {
      /// <summary>Every seat at the table this turn. The prompt lists each one and requires each to speak at least once.</summary>
      public IReadOnlyList<CouncilMemberInput> Roster { get; init; } = new List<CouncilMemberInput>();

      /// <summary>The player's own line this turn (what they just said to the table). Empty for the sitting's opening turn, where the table speaks first.</summary>
      public string PlayerLine { get; init; } = string.Empty;

      /// <summary>The player's own name/label, as used elsewhere in the prompt vocabulary. Null falls back to a neutral "the player".</summary>
      public string? PlayerName { get; init; }

      /// <summary>
      ///   The language every seat speaks in (the player's Reply Language, else the game's). Null or blank: the table
      ///   follows the language the player writes in, as before. RaveN017Mod (17/10/2026): councils opened in English.
      /// </summary>
      public string? ReplyLanguage { get; init; }

      /// <summary>
      ///   A one-time scene-setting stage direction for the sitting's OPENING turn only: who has gathered and
      ///   why, and the mood (e.g. a wary enemy envoy at a parley). Null on every later turn, where
      ///   <see cref="PlayerLine" /> and <see cref="TranscriptSoFar" /> carry the scene instead. Rendered as a
      ///   situation the table opens on, never as a spoken player line.
      /// </summary>
      public string? OpeningCue { get; init; }

      /// <summary>The current campaign day, when known. Null omits the day clause.</summary>
      public int? Day { get; init; }

      /// <summary>The current season, when known (e.g. "spring"). Null omits the clause.</summary>
      public string? Season { get; init; }

      /// <summary>Where the council sits (e.g. "the great hall of Pravend"). Null omits the clause.</summary>
      public string? Place { get; init; }

      /// <summary>
      ///   The conversation so far THIS sitting, Discord-style ("Name: their words") lines, oldest first. Empty
      ///   for the opening turn. Kept as the caller's own pre-rendered lines (like every other builder's
      ///   "conversation so far" tail) rather than a richer structure the SDK would have to re-render.
      /// </summary>
      public IReadOnlyList<string> TranscriptSoFar { get; init; } = new List<string>();

      /// <summary>
      ///   The recap of the older part of THIS sitting, folded by the host once it ran long (the player's words, stances and
      ///   what was settled), shown before <see cref="TranscriptSoFar" />, which then holds only the lines after it. Null
      ///   when nothing was folded (Gabriel, 10/11/2026: "la memoire du conseil").
      /// </summary>
      public string? SittingRecap { get; init; }

      /// <summary>
      ///   The <c>[RESOLUTION] type:</c> values the mod's own <c>ResolutionOfferingResolver</c> has proven the
      ///   lift could honour right now, beyond the always-available <c>quest</c> kind. Empty means only
      ///   <c>quest</c> is on offer this turn.
      /// </summary>
      public IReadOnlyList<string> OfferedResolutionKinds { get; init; } = new List<string>();

      /// <summary>
      ///   Set when this sitting is a TRIAL (the mod's arrests, 26/09/2026): what the player is charged with, in plain
      ///   words ("treason and flight from arrest"). Null for every ordinary council. A trial turns the table from
      ///   the player's counsel into their judges: see <see cref="TrialPresiding" />.
      /// </summary>
      public string? TrialCharges { get; init; }

      /// <summary>The seated member who presides over a trial and pronounces its verdict (the player's liege).</summary>
      public string? TrialPresiding { get; init; }

      /// <summary>
      ///   The men in the player's own company, by the game's count; null omits the company line. bdionysis80 (Nexus,
      ///   10/11/2026): a war council kept saying the army was starving, the waggons empty, although the stores were full.
      /// </summary>
      public int? CompanyMen { get; init; }

      /// <summary>The days the player's company's food will last, by the game's count; null omits it.</summary>
      public int? CompanyFoodDays { get; init; }

      /// <summary>
      ///   The company eats no more than it gains (a mod, a perk, provisioning), so its food does not run down and the day
      ///   count means nothing. EvilPoptart1987 (Nexus, 14/12/2026): "If you manage to get food consumption to 0 [...] the
      ///   AI treats it as if you have no food at all". Wins over <see cref="CompanyFoodDays" />.
      /// </summary>
      public bool CompanyFoodNotRunningDown { get; init; }

      /// <summary>
      ///   The tasks already set the player and still open, or done lately, each a pre-rendered line ("Athina: scout an
      ///   army of Sturgia, done: 1,257 men under Olek"). bdionysis80 (10/11/2026): a second council set the very task a
      ///   first had seen done. Empty omits the block.
      /// </summary>
      public IReadOnlyList<string> TasksAtHand { get; init; } = new List<string>();
   }
}

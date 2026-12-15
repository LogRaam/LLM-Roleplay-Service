// Code written by Gabriel Mailhot, 22/08/2026.
// The council's OWN ONE-CALL GROUP SCENE prompt. The existing council path (PromptBuilder.AppendCouncilNarratorFraming
// and the plain whole-table framing beside it) piggybacks the ordinary 1:1 CHAT prompt: one "anchor" NPC speaks
// the real [DIALOGUE] and every other seated member only gets an optional [WITNESS_REACTION], which a model may
// simply leave silent. The result Gabriel flagged: one councillor dominates a sitting, the rest fade. This
// builder replaces that shape for a NEW, dedicated council call: every seated member speaks in their own
// [SPEAKER: Name] block, Discord/chat style, equally required, none privileged as the "real" speaker. It KEEPS
// the two rules the old framing already got right, reworded for the new format: (1) nothing is CARRIED OUT at
// the table (no gold, troops, marriage, scheme, no [QUEST]/[QUEST_COMPLETE]/[EVENT]); a real commitment is
// recorded as a [RESOLUTION], settled only when the council rises; (2) a genuine regard shift IS immediate, an
// actor-attributed change_relation [ACTION], never a promise. The [RESOLUTION] block's own field names
// (type/actor/target_settlement/detail, plus every catalogue-specific grounding field) are BYTE-FOR-BYTE the
// existing format, so the mod's existing FinalizeCouncilResolutions/SealCouncilEngagements/CouncilLift keep
// parsing it unchanged regardless of which of the two council prompt paths produced it.
//
// Refinement (22/08/2026, same day): (1) a real player-reported bug, a male councillor voiced as a woman
// because the roster never stated anyone's sex and the model guessed from the name; CouncilMemberInput.IsFemale
// is now rendered explicitly and unmissably on every roster line. (2) the author wants brief narrator "camera"
// hand-offs between speakers, not just a single leading beat; [SCENE] may now appear anywhere, interspersed
// between [SPEAKER] blocks, optional and brief rather than mandatory or singular.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

#endregion

namespace NpcMemoryService.Core.Prompts
{
   /// <summary>
   ///   Builds the system prompt for one council one-call group-scene turn. Pure and stateless: every fact comes
   ///   from the <see cref="CouncilPromptInput" /> the caller passes to <see cref="Build" />.
   ///   <para>
   ///     Assembled STABLE-HEAD first (<see cref="StableHead" />, identical on every call regardless of roster or
   ///     turn, so a provider can prompt-cache it) followed by the VARIABLE per-turn tail: the seated roster, the
   ///     world state, the transcript so far, the player's line, and which extra [RESOLUTION] kinds are on offer.
   ///   </para>
   /// </summary>
   public static class CouncilPromptBuilder
   {
      private static readonly string _stableHead = BuildStableHead();

      /// <summary>
      ///   The invariant head of every council group-scene prompt: the framing, the output format, the
      ///   every-member-speaks rule, the [RESOLUTION] channel, and the actor-attributed change_relation channel.
      ///   Exposed so a test can assert a built prompt STARTS with it.
      /// </summary>
      internal static string StableHead => _stableHead;

      /// <summary>Builds the full council group-scene prompt for <paramref name="input" />.</summary>
      public static string Build(CouncilPromptInput input)
      {
         var sb = new StringBuilder();

         sb.Append(_stableHead);
         AppendRoster(sb, input.Roster);
         AppendTrial(sb, input);
         AppendPlayerIdentity(sb, input);
         AppendWorldState(sb, input);
         AppendCompany(sb, input);
         AppendTasksAtHand(sb, input.TasksAtHand);
         AppendTranscript(sb, input.TranscriptSoFar, input.SittingRecap);
         AppendOfferedKinds(sb, input.OfferedResolutionKinds);
         AppendPlayerLine(sb, input);
         AppendLanguage(sb, input.ReplyLanguage);

         return sb.ToString();
      }

      // The council never carried the player's Reply Language, so every sitting opened in English (RaveN017Mod,
      // 17/10/2026). Last in the prompt, after the variable tail, so the stable head stays the cacheable prefix and the
      // rule is the last thing read.
      private static void AppendLanguage(StringBuilder sb, string? language)
      {
         sb.AppendLine();
         sb.AppendLine("LANGUAGE OF THE SCENE:");

         if (string.IsNullOrWhiteSpace(language))
         {
            sb.AppendLine("Every seat speaks the language of the player's last line; English when there is none yet.");
         }
         else
         {
            sb.AppendLine($"Every seat speaks, and every [SCENE] beat is written, in {language!.Trim()}, from the very first line,");
            sb.AppendLine("whatever language the player or anything above is written in.");
         }

         sb.AppendLine("Keep the block labels ([SCENE], [SPEAKER: Name], [RESOLUTION] ...) and every keyword in English;");
         sb.AppendLine("proper names stay exactly as given.");
      }

      #region private

      private static string BuildStableHead()
      {
         var sb = new StringBuilder();

         sb.AppendLine("YOU ARE NARRATING A COUNCIL: A ROUND-TABLE GROUP SCENE, ONE CALL, EVERY SEAT VOICED:");
         sb.AppendLine("This is a single reply covering the WHOLE table. Every seated councillor present speaks a");
         sb.AppendLine("full, substantive contribution this turn, in their own voice, Discord/chat style: their name,");
         sb.AppendLine("then their words. No one member presides over the rest or answers on the table's behalf. The");
         sb.AppendLine("floor is open to everyone: you may respond to, build on, agree or disagree with, or address by");
         sb.AppendLine("name another person present, not only the player. Do not simply defer back to the player, and");
         sb.AppendLine("never write another person's reply, only your own.");
         sb.AppendLine();

         sb.AppendLine("KEEP EACH VOICE TRUE: every member speaks here in the SAME manner they would in a private word.");
         sb.AppendLine("A courteous, composed soul stays courteous at the table; a blunt one stays blunt. Being among");
         sb.AppendLine("others, or the weight of the matter, does not coarsen a well-mannered person's speech nor soften a");
         sb.AppendLine("gruff one's. Let each seat's OWN nature and courtesy, not merely the custom of their people, set");
         sb.AppendLine("their tone and their level of politeness.");
         sb.AppendLine();

         sb.AppendLine("OUTPUT FORMAT (produce ONLY these blocks, freely interleaved in this shape, nothing else):");
         sb.AppendLine("[SCENE] a brief connective narrator beat, one or two lines, belonging to no single speaker: a");
         sb.AppendLine("hand-off of the floor (\"Ajin turns to Hophtalamos, who takes up the thread\"), a reaction");
         sb.AppendLine("(\"Sophia startles at his words\"), the room, the mood. [SCENE] beats are OPTIONAL and may");
         sb.AppendLine("appear anywhere: before the first speaker, between any two [SPEAKER] blocks, or not at all.");
         sb.AppendLine("Keep each one brief, and use one only where it genuinely helps the scene flow; do NOT insert");
         sb.AppendLine("one between every pair of speakers, or the scene bloats.");
         sb.AppendLine("[SPEAKER: Name]");
         sb.AppendLine("That member's full contribution, exactly as themselves. A block may also open with the");
         sb.AppendLine("member's own brief reaction before their words proper.");
         sb.AppendLine("[SPEAKER: Name]");
         sb.AppendLine("A further block, from the same or a different member: cross-talk, a retort, an aside,");
         sb.AppendLine("optionally preceded by its own [SCENE] hand-off. Take as many [SPEAKER] blocks as the scene");
         sb.AppendLine("genuinely calls for.");
         sb.AppendLine("Use the member's name EXACTLY as it is listed below in every [SPEAKER: Name] tag.");
         sb.AppendLine();

         sb.AppendLine("EVERY SEATED MEMBER LISTED BELOW MUST SPEAK, AT LEAST ONCE, THIS TURN:");
         sb.AppendLine("Equal participation. No one is left silent, and no one monopolises the floor at the expense of");
         sb.AppendLine("another member's turn to speak. A member may take a second [SPEAKER: Name] block for");
         sb.AppendLine("cross-talk, but only after every other seated member has had their own first word.");
         sb.AppendLine();

         sb.AppendLine("NO DEED IS SEALED AT THIS TABLE, BUT YOUR REGARD IS REAL:");
         sb.AppendLine("This is counsel, not a contract. Nothing is CARRIED OUT here and now: no gold changes hands,");
         sb.AppendLine("no troops are lent, no marriage or scheme is sealed, and no one emits a [QUEST],");
         sb.AppendLine("[QUEST_COMPLETE] or [EVENT] block. A real commitment is RECORDED below as a [RESOLUTION] and");
         sb.AppendLine("settled only when the council rises.");
         sb.AppendLine("What DOES change here and now is how each of you FEELS. If what is said at this table genuinely");
         sb.AppendLine("moves a member's regard for the player, warmer or colder, let it show and let it count: that is");
         sb.AppendLine("not a deed but an honest reaction. Register it as an [ACTION] change_relation, attributed to");
         sb.AppendLine("whichever member it belongs to, never as a promise for later.");
         sb.AppendLine();

         sb.AppendLine("RECORDING WHAT THE TABLE DECIDES:");
         // jaserms1 (Nexus, 16/10/2026): a member's own offer ("I will patrol the villages") was recorded as a quest,
         // and the game handed it to the player as the player's task. A quest IS the player's task, so it is taught as one.
         sb.AppendLine("When a SEATED MEMBER sets the PLAYER a task the game should verify (a deed for the player to");
         sb.AppendLine("carry out), name that member and record it instead of just speaking it:");
         sb.AppendLine("[RESOLUTION]");
         sb.AppendLine("type: quest");
         sb.AppendLine("actor: <the member's name exactly as listed below>");
         sb.AppendLine("quest_type: <one of: siege, scout_army, scout_place, raid_village, bandit_hideout, bandit_clear>");
         sb.AppendLine("target_settlement: <the town or village the deed concerns, spelled exactly as a real place>");
         sb.AppendLine("detail: <the task set for the player, in plain words>");
         sb.AppendLine("[/RESOLUTION]");
         sb.AppendLine("quest_type names the DEED itself, so each pledge is its own task the game can verify on its");
         sb.AppendLine("own: siege to take part in capturing a town or castle, scout_army to locate and observe an");
         sb.AppendLine("enemy host and report its strength, scout_place to ride close to a town, castle or village of");
         sb.AppendLine("another realm and report its walls, garrison and militia, raid_village to plunder a village, bandit_hideout to");
         sb.AppendLine("storm the bandits' lair near a place, bandit_clear to defeat the bandits infesting a place's");
         sb.AppendLine("roads and fields. Pick the one that matches what is pledged; when the deed matches none of");
         sb.AppendLine("these, leave quest_type out entirely rather than forcing one.");
         // bdionysis80 (Nexus, 10/11/2026): a pledge to scout Hvalvik's garrison was set as scout_army and the game, finding
         // no army there, bound "an army of Sturgia". No deed scouts a place; scout_army is a host of a realm already at war.
         sb.AppendLine("scout_army is an army in the field of a realm ALREADY at war with the player, near target_settlement;");
         sb.AppendLine("to scout a town, a castle, a village or its garrison, use scout_place with that place as target_settlement.");
         sb.AppendLine("A quest is ALWAYS the player's own task. A member who offers to ride out and do something");
         sb.AppendLine("THEMSELVES (patrol, scout, fight) is NOT a quest: recording it as one hands their deed to the player.");
         sb.AppendLine("target_settlement is REQUIRED for a quest pledge: a task the table sets always concerns a");
         sb.AppendLine("PLACE, and without a real settlement named the game cannot act on the decision. Worked example:");
         sb.AppendLine("[RESOLUTION]");
         sb.AppendLine("type: quest");
         sb.AppendLine("actor: Ajin the Hawk");
         sb.AppendLine("quest_type: bandit_clear");
         sb.AppendLine("target_settlement: Pravend");
         sb.AppendLine("detail: Ajin sets the player the task of clearing the bandits raiding Pravend's roads.");
         sb.AppendLine("[/RESOLUTION]");
         sb.AppendLine();

         sb.AppendLine("REGISTERING A LIVE REGARD SHIFT:");
         sb.AppendLine("[ACTION]");
         sb.AppendLine("type: change_relation");
         sb.AppendLine("actor: <the member whose regard moved, exactly as listed below>");
         sb.AppendLine("delta: <a small signed number, e.g. 2 or -2>");
         sb.AppendLine("[/ACTION]");
         sb.AppendLine("Worked example:");
         sb.AppendLine("[ACTION]");
         sb.AppendLine("type: change_relation");
         sb.AppendLine("actor: Hophtalamos the Shipwright");
         sb.AppendLine("delta: 2");
         sb.AppendLine("[/ACTION]");
         sb.AppendLine();

         sb.AppendLine("Emit NO section other than [SCENE], [SPEAKER: Name], [RESOLUTION], and [ACTION] type:");
         sb.AppendLine("change_relation. No other [ACTION] type, no [QUEST], [QUEST_COMPLETE], [EVENT], [DIALOGUE], or");
         sb.AppendLine("[WITNESS_REACTION] block belongs in this reply.");

         return sb.ToString();
      }

      /// <summary>
      ///   A pack composition rendered for a ROSTER line: its paragraph breaks become one flowing line, since
      ///   six seats of paragraphs is a wall rather than a table. Nothing is dropped here — what a seat can
      ///   afford was already decided by the Compact budget, which is the packs' own rule.
      /// </summary>
      private static string Flatten(string text)
      {
         var flat = new StringBuilder();

         foreach (string line in text.Split('\r', '\n'))
         {
            string t = line.Trim();

            if (t.Length == 0) continue;
            if (flat.Length > 0) flat.Append(' ');

            flat.Append(t);
         }

         return flat.ToString();
      }

      private static void AppendRoster(StringBuilder sb, IReadOnlyList<CouncilMemberInput> roster)
      {
         sb.AppendLine();
         sb.AppendLine("THE COUNCIL PRESENT (every one of these must speak this turn):");
         sb.AppendLine("Voice EACH member true to their AGE and life stage: a child speaks and reasons as a child");
         sb.AppendLine("(short attention, play, blunt or shy, not political counsel), a green youth as a youth, an");
         sb.AppendLine("elder with the weight of years. Never write a young child as a small, articulate adult.");

         if (roster == null || roster.Count == 0)
         {
            sb.AppendLine("(the roster is empty)");
            return;
         }

         foreach (CouncilMemberInput member in roster)
         {
            if (member == null || string.IsNullOrWhiteSpace(member.Name)) continue;

            var clauses = new List<string>();

            // The RANK leads, ahead of age and manner, because it is the one clause that changes what a
            // person may say rather than how they say it: a king who is not told he rules will deny the crown.
            if (!string.IsNullOrWhiteSpace(member.StationLine)) clauses.Add(member.StationLine!.Trim());

            // Kin beside rank (fearente, 29/10/2026): a father at the table is not spoken to as a stranger.
            if (!string.IsNullOrWhiteSpace(member.KinAtTable)) clauses.Add(member.KinAtTable!.Trim());

            if (member.Age.HasValue) clauses.Add("aged " + member.Age.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (!string.IsNullOrWhiteSpace(member.PersonaLine)) clauses.Add(member.PersonaLine!.Trim());
            if (!string.IsNullOrWhiteSpace(member.Culture)) clauses.Add(member.Culture!.Trim());
            clauses.Add("current regard toward the player: " + FormatRegard(member.RegardTowardPlayer));

            // Bug fix: with no sex stated the model guessed one from the name alone and got it wrong, voicing a
            // male councillor as a woman. Stated right beside the name, before anything else, so it is the very
            // first fact read about this seat and can never be missed or overridden by a later clause.
            sb.AppendLine("- " + member.Name.Trim() + ", " + PromptBuilder.KindPhrase(member.IsFemale, member.KindNoun) + ": "
                           + string.Join("; ", clauses));

            // Indented UNDER its own seat rather than folded into the clause list: a recall is a sentence or
            // two in the character's own voice, and running it into a semicolon-separated line of attributes
            // reads as one more attribute. The indent is what keeps it attached to the right person at a table
            // where several are being described in a row.
            if (!string.IsNullOrWhiteSpace(member.Memory?.Text))
               sb.AppendLine("    remembers of you: " + member.Memory!.Text.Trim());

            // Indented under its own seat like the recall, and flattened to one line: the packs render in
            // paragraphs for a private word, which is right there and unreadable in a roster of six.
            if (!string.IsNullOrWhiteSpace(member.Knowledge))
               sb.AppendLine("    knows: " + Flatten(member.Knowledge!));

            // Another mod's view of this seat (council_seat.txt). Named, because "you" is the PLAYER at this table:
            // a note announced only as "own view" under a roster line could be read as said to or about the player.
            if (!string.IsNullOrWhiteSpace(member.ModderNote))
               sb.AppendLine("    " + member.Name.Trim() + "'s own view (not common knowledge; it shows only when the matter touches it): "
                              + Flatten(member.ModderNote!));
         }
      }

      /// <summary>
      ///   Names the player and forbids the "the player" system label in the output. The stable head necessarily
      ///   uses "the player" as instruction vocabulary; without this the model echoed it into narration ("he turns
      ///   his gaze toward the player") instead of using the character's name (player report 2026-08-23).
      /// </summary>
      private static void AppendPlayerIdentity(StringBuilder sb, CouncilPromptInput input)
      {
         string? name = string.IsNullOrWhiteSpace(input.PlayerName) ? null : input.PlayerName!.Trim();
         if (name == null) return;

         sb.AppendLine();
         sb.AppendLine("THE PLAYER AT THIS TABLE IS NAMED " + name + ".");
         sb.AppendLine("Call them " + name + " (or address them directly as \"you\") in every [SCENE] beat and every");
         sb.AppendLine("[SPEAKER] line. NEVER write \"the player\" in your output: it is a system label, not a name.");
      }

      private static string FormatRegard(int regard)
         => (regard >= 0 ? "+" : string.Empty) + regard.ToString(System.Globalization.CultureInfo.InvariantCulture);

      private static void AppendWorldState(StringBuilder sb, CouncilPromptInput input)
      {
         var clauses = new List<string>();
         if (input.Day.HasValue) clauses.Add("day " + input.Day.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
         if (!string.IsNullOrWhiteSpace(input.Season)) clauses.Add(input.Season!.Trim());
         if (!string.IsNullOrWhiteSpace(input.Place)) clauses.Add("at " + input.Place!.Trim());

         if (clauses.Count == 0) return;

         sb.AppendLine();
         sb.AppendLine("WORLD STATE: " + string.Join(", ", clauses) + ".");
      }

      /// <summary>
      ///   The player's company as the game counts it, for the whole table (bdionysis80, Nexus 10/11/2026: the council,
      ///   the quartermaster included, insisted the army was starving while the stores were full; a seat learned of the
      ///   food only when it rode with the player, and between 7 and 21 days of food nothing at all was said).
      /// </summary>
      internal static void AppendCompany(StringBuilder sb, CouncilPromptInput input)
      {
         if (!input.CompanyMen.HasValue && !input.CompanyFoodDays.HasValue && !input.CompanyFoodNotRunningDown) return;

         var clauses = new List<string>();
         if (input.CompanyMen.HasValue) clauses.Add(input.CompanyMen.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + " men");
         // EvilPoptart1987 (Nexus, 14/12/2026): a company that eats nothing read as "food for 0 days" and "going hungry".
         if (input.CompanyFoodNotRunningDown) clauses.Add("food that does not run down");
         else if (input.CompanyFoodDays.HasValue) clauses.Add("food for " + Math.Max(0, input.CompanyFoodDays.Value).ToString(System.Globalization.CultureInfo.InvariantCulture) + " days");

         sb.AppendLine();
         sb.AppendLine("THE PLAYER'S COMPANY (the game's own count, true whatever anyone at the table believes): " + string.Join("; ", clauses) + ".");
         if (input.CompanyFoodNotRunningDown) sb.AppendLine(NotRunningDownSentence);
         else if (input.CompanyFoodDays.HasValue) sb.AppendLine(FoodSentence(input.CompanyFoodDays.Value));
      }

      private const string NotRunningDownSentence = "The company eats no more than it brings in: no one is hungry, no member says otherwise, and no raid is needed for food.";

      private static string FoodSentence(int days)
         => days <= 0 ? "The food is gone and the men are going hungry."
            : days < 7 ? "The food will not last the week."
            : days < 21 ? "There is food enough for now: no one is hungry, and no member says otherwise."
            : "The stores are well found: no one is hungry, no member says otherwise, and no raid is needed for food.";

      /// <summary>
      ///   The tasks the game already holds for the player (bdionysis80, 10/11/2026: a second council set the scouting a
      ///   first council had seen done), so the table builds on them instead of setting them again.
      /// </summary>
      internal static void AppendTasksAtHand(StringBuilder sb, IReadOnlyList<string> tasks)
      {
         List<string>? lines = tasks?.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
         if (lines == null || lines.Count == 0) return;

         sb.AppendLine();
         sb.AppendLine("TASKS ALREADY SET THE PLAYER (the game's record): never set one of these again; build on what was found.");
         foreach (string line in lines)
            sb.AppendLine("- " + line.Trim());
      }

      private static void AppendTranscript(StringBuilder sb, IReadOnlyList<string> transcriptSoFar, string? recap)
      {
         // Gabriel (10/11/2026): "la memoire du conseil". A long sitting is folded by the host; the recap keeps what the
         // player said and what was settled before the lines still shown whole.
         if (!string.IsNullOrWhiteSpace(recap))
         {
            sb.AppendLine();
            sb.AppendLine("EARLIER IN THIS SITTING (a recap of what was said before the lines below, the player's words and what was");
            sb.AppendLine("settled included; hold to it, never re-decide it):");
            sb.AppendLine(recap!.Trim());
         }

         List<string>? lines = transcriptSoFar?.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
         if (lines == null || lines.Count == 0) return;

         sb.AppendLine();
         sb.AppendLine("THE SITTING SO FAR (earlier turns this council, for continuity only, already spoken and not");
         sb.AppendLine("to be re-decided):");
         foreach (string line in lines)
            sb.AppendLine(line.Trim());
      }

      /// <summary>
      ///   A TRIAL turns the table from the player's counsel into their judges (the mod's arrests, 26/09/2026:
      ///   "le joueur doit sentir qu'il confronte une assemblee"). The seats hear, accuse and weigh; the presiding
      ///   member pronounces the verdict as a [RESOLUTION] of type verdict, once the accused has been heard.
      /// </summary>
      private static void AppendTrial(StringBuilder sb, CouncilPromptInput input)
      {
         if (string.IsNullOrWhiteSpace(input.TrialCharges)) return;

         string accused = string.IsNullOrWhiteSpace(input.PlayerName) ? "the player" : input.PlayerName!.Trim();
         string presiding = string.IsNullOrWhiteSpace(input.TrialPresiding) ? "the presiding lord" : input.TrialPresiding!.Trim();

         sb.AppendLine();
         sb.AppendLine("THIS SITTING IS A TRIAL. YOU ARE NOT THE PLAYER'S COUNSEL: YOU ARE THEIR JUDGES.");
         sb.AppendLine($"{accused} stands before you, a prisoner, accused of {input.TrialCharges!.Trim()}. {presiding} presides.");
         sb.AppendLine("Each of you judges as yourself: press the charges, question the accused, answer their defence,");
         sb.AppendLine("and let your own regard for them show, whether it is hard or merciful. The accused may still win");
         sb.AppendLine("you over; a bench that is truly persuaded may acquit. No task is set and nothing else is decided");
         sb.AppendLine("here: the trial's one business is the verdict.");
         sb.AppendLine($"Once the accused has been heard, {presiding} pronounces the verdict, for the whole bench:");
         sb.AppendLine("[RESOLUTION]");
         sb.AppendLine("type: verdict");
         sb.AppendLine($"actor: {presiding}");
         sb.AppendLine("detail: convict");
         sb.AppendLine("[/RESOLUTION]");
         sb.AppendLine("or, if the bench is persuaded of their innocence, detail: acquit. Pronounce it only once, and");
         sb.AppendLine("never before the accused has had a chance to answer.");
      }

      private static void AppendOfferedKinds(StringBuilder sb, IReadOnlyList<string> offeredResolutionKinds)
      {
         List<string>? kinds = offeredResolutionKinds?.Where(k => !string.IsNullOrWhiteSpace(k)).ToList();
         if (kinds == null || kinds.Count == 0) return;

         sb.AppendLine();
         // A trial offers only its verdict (taught in the TRIAL block); the quest line would contradict it.
         if (kinds.Count == 1 && kinds[0] == "verdict") return;

         sb.AppendLine("BEYOND THE ALWAYS-AVAILABLE \"quest\" KIND, THIS COUNCIL MAY ALSO RESOLVE: "
                        + string.Join(", ", kinds) + ".");
         sb.AppendLine("Each still uses the exact [RESOLUTION] block shape above (type/actor/detail, plus whatever");
         sb.AppendLine("grounding field that kind needs); never propose a kind not named here.");
      }

      private static void AppendPlayerLine(StringBuilder sb, CouncilPromptInput input)
      {
         // Opening turn only: set the scene (who gathered, why, the mood) as a stage direction, never as a
         // spoken player line. The table then opens on its own below (PlayerLine is empty this turn).
         if (!string.IsNullOrWhiteSpace(input.OpeningCue))
         {
            sb.AppendLine();
            sb.AppendLine("THE SITTING IS JUST OPENING. THE SITUATION:");
            sb.AppendLine(input.OpeningCue!.Trim());
         }

         sb.AppendLine();
         sb.AppendLine(string.IsNullOrWhiteSpace(input.PlayerLine)
            ? "THE PLAYER HAS NOT YET SPOKEN THIS TURN: the table opens on its own."
            : "THE PLAYER SAYS THIS TURN, TO THE WHOLE TABLE:");

         if (!string.IsNullOrWhiteSpace(input.PlayerLine))
         {
            string player = string.IsNullOrWhiteSpace(input.PlayerName) ? "The player" : input.PlayerName!.Trim();
            sb.AppendLine(player + ": " + input.PlayerLine.Trim());
         }
      }

      #endregion
   }
}

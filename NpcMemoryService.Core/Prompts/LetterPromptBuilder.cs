// Code written by Gabriel Mailhot, 02/06/2026.
// Sprint 12b: NPC-initiated letter correspondence.

#region

using System.Text;
using NpcMemoryService.Core.Models;

#endregion

namespace NpcMemoryService.Core.Prompts
{
   /// <summary>
   ///   Builds the player-facing message that is injected into the LLM pipeline to
   ///   trigger letter generation. The "player message" is a meta-instruction that
   ///   tells the NPC to write a letter rather than hold a conversation; the NPC's
   ///   normal <c>[DIALOGUE]</c> response then becomes the letter body.
   ///
   ///   This deliberately reuses <see cref="NpcChatService" /> rather than a new
   ///   LLM path so the NPC's full personality, history, and romantic context are
   ///   automatically included in the prompt at no extra cost.
   /// </summary>
   public static class LetterPromptBuilder
   {
      // A letter carries no encounter context, so the writer is not told where they currently are.
      // Left to itself the model invents a location from the most salient memory (the last town it
      // saw named), and writes as if still there long after both parties have marched off to war.
      // This guard stops that confident, stale claim: keep the setting unstated unless it is certain.
      private const string LocationGuard =
         "You are writing from wherever you presently are, which may well be on the march, at war, or " +
         "travelling. Do NOT state or assume a specific place that you or the player are in, and do NOT " +
         "treat a town named in an old memory as where either of you is now. When in doubt, leave the " +
         "letter's setting unstated rather than name a stale location.";

      // When the host knows where the writer currently is, ground the letter there and forbid drifting to
      // a remembered town; when it does not (null/blank), fall back to the guard against naming any place.
      // Modslave (Discord, 09/12/2026): letters invited the player to a place the writer had already left, so he crossed
      // the map for nothing. A lord does not wait. So when the writer invites the player, it must say, IN ITS OWN WORDS (not
      // a set phrase), that it is only where it is for now and may have moved by the time the letter arrives. This holds the
      // no-appointments rule (no fixed day, no promise to wait) while letting an honest "seek me near here" through.
      private static string WhereaboutsLine(string? whereabouts)
         => string.IsNullOrWhiteSpace(whereabouts)
            ? LocationGuard
            : $"You are presently {whereabouts!.Trim()}. If your letter mentions where you are, it is there and " +
              "nowhere else; never place yourself in a town merely because an old memory named it. By the time this reaches " +
              "the player you may well have moved on, so if you ask them to come to you, convey in your own words that they " +
              "should seek you there but may have to look nearby, that something could yet draw you from the region, and " +
              "never promise to wait or name a day to meet.";

      // Appends where the writer is, then (when the host knows it) where the PLAYER is / whether they are
      // together, so a letter does not summon a player home who is standing in the same hall.
      private static void AppendPlace(StringBuilder sb, string? whereabouts, string? playerSituation)
      {
         sb.AppendLine(WhereaboutsLine(whereabouts));
         if (!string.IsNullOrWhiteSpace(playerSituation)) sb.AppendLine(playerSituation);
      }

      // Player report: letters never named their sender, so the player could not tell who to answer (worse when
      // the writer wears a helmet in their portrait, or is challenging them to a duel / naming a meeting place).
      // The window heading shows "A LETTER FROM X", but the letter itself read anonymously; make the writer sign
      // it, and introduce themselves plainly when they are barely known.
      private static string SignOffLine(NpcProfile npc, string playerName)
         => $"Sign the letter at the end with your own name, {npc.Name}, so {playerName} knows at a glance who "
          + "wrote it and whom to answer. If the two of you are barely acquainted, also name yourself and your "
          + "house plainly in the opening.";

      // Gabriel (28/09/2026): an empress does not write in her own hand to a landless newcomer. The host decides the
      // rank (CorrespondenceRankPolicy); here the letter is dictated, and it reads like it: no clerk is named or
      // invented, the writer speaks of their lord in the third person, and it is signed with the title alone.
      private static string DictatedLine(NpcProfile npc, string playerName, string writtenBy)
         => $"You do not write this letter in your own hand: {playerName} does not stand high enough for that. It is "
          + $"written at your dictation by {writtenBy}, in a formal, measured register, speaking of you in the third "
          + $"person (by your title or as {npc.Name}), never as \"I\". Say through it only what you would have your "
          + $"household write. Sign it: \"{Capitalised(writtenBy)}\". Name no clerk.";

      // The writer's mood of the day (Ruling 6). A letter written by the household at dictation keeps its formal
      // register instead: the steward does not write grimly because his lord is grim.
      private static void AppendDay(StringBuilder sb, Mood.DayMood? mood, string? writtenBy)
      {
         if (!string.IsNullOrWhiteSpace(writtenBy)) return;

         string? line = Mood.MoodLine.ForLetter(mood);
         if (line != null) sb.AppendLine(line);
      }

      private static string Capitalised(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

      /// <summary>
      ///   bdionysis80 (Nexus, 12/11/2026): "current date Summer 9 1084 while receiving letters with timestamp summer
      ///   1085". The writer was given the absolute day count and no date, and worked a year out of it one too many. The
      ///   host now gives the calendar date in CURRENT WORLD STATE; this says that date is the only one to write.
      /// </summary>
      internal const string DateLine = "If you date the letter, use the date given in CURRENT WORLD STATE exactly; never work a date out from the day count.";

      private static string SignatureLine(NpcProfile npc, string playerName, string? writtenBy)
         => string.IsNullOrWhiteSpace(writtenBy) ? SignOffLine(npc, playerName) : DictatedLine(npc, playerName, writtenBy!);

      /// <summary>
      ///   Builds the trigger message for an NPC-initiated letter (no player reply).
      /// </summary>
      public static string BuildInitialLetterMessage(
         NpcProfile npc, LetterReason reason, string triggerContext, string playerName, string? whereabouts = null, string? playerSituation = null,
         string? writtenBy = null, Mood.DayMood? mood = null)
      {
         var sb = new StringBuilder();
         sb.AppendLine("[LETTER GENERATION — INTERNAL INSTRUCTION, DO NOT INCLUDE IN YOUR RESPONSE]");
         sb.AppendLine($"You have decided to write a personal letter to {playerName}.");
         sb.AppendLine();
         sb.AppendLine($"Occasion: {DescribeReason(reason)}");
         if (!string.IsNullOrWhiteSpace(triggerContext))
            sb.AppendLine($"Context: {triggerContext}");
         sb.AppendLine();
         // Your recent history with this player is already in the system prompt's own history section
         // (AppendHistory); repeating a 3-event digest here just to write a letter is redundant.
         sb.AppendLine("Write the letter now, in your own voice. This is correspondence,");
         sb.AppendLine("not a face-to-face conversation. Keep it to 2-3 paragraphs.");
         sb.AppendLine($"Address {playerName} by name. Do not use modern expressions.");
         sb.AppendLine(SignatureLine(npc, playerName, writtenBy));
         sb.AppendLine(DateLine);
         AppendDay(sb, mood, writtenBy);
         AppendPlace(sb, whereabouts, playerSituation);
         sb.AppendLine("Write ONLY the letter body in [DIALOGUE]. Do not emit [EVENT], [ACTION], [STANCE], or any");
         sb.AppendLine("section other than the letter text. No section headers, no meta-text.");
         return sb.ToString();
      }

      /// <summary>
      ///   Asks the NPC to decide whether to send a written reply to a player-sent
      ///   courier letter. The LLM outputs either "PASS" (no reply) or a "DELAY: N"
      ///   header followed by the letter body. The delay is how many days the NPC
      ///   waits before dispatching the courier — 1 (urgent) to 7 (considered).
      /// </summary>
      public static string BuildPlayerLetterReplyDecisionMessage(
         NpcProfile npc, string playerLetterContent, string playerName, string? whereabouts = null, string? playerSituation = null,
         string? writtenBy = null, Mood.DayMood? mood = null, bool onPatrol = false)
      {
         var sb = new StringBuilder();
         sb.AppendLine("[PLAYER LETTER RECEIVED — INTERNAL INSTRUCTION, DO NOT INCLUDE IN YOUR RESPONSE]");
         sb.AppendLine($"You have just received the following letter from {playerName} via courier:");
         sb.AppendLine();
         sb.AppendLine($"\"{playerLetterContent}\"");
         sb.AppendLine();
         // Your recent history with this player is already in the system prompt's own history section
         // (AppendHistory); repeating a 3-event digest here just to decide on a reply is redundant.
         sb.AppendLine("A courier letter is a deliberate act, and it deserves a written reply.");
         sb.AppendLine("Reply unless the letter is entirely nonsensical, in a language you cannot read,");
         sb.AppendLine("or so offensive that your character would refuse all contact. PASS should be rare.");
         sb.AppendLine();
         sb.AppendLine("If you truly will NOT reply, write \"PASS: [one sentence reason]\" in [DIALOGUE].");
         sb.AppendLine("Otherwise, start [DIALOGUE] with exactly:");
         sb.AppendLine("  DELAY: N");
         sb.AppendLine("where N is the days you would wait before sending (1=urgent, 2-3=normal, 4-7=considered).");
         sb.AppendLine("Leave one blank line, then write your reply letter in 2-3 paragraphs.");
         sb.AppendLine($"Address {playerName} by name. Period-appropriate language only.");
         sb.AppendLine(SignatureLine(npc, playerName, writtenBy));
         sb.AppendLine(DateLine);
         // The weaker form of AppendNothingIsSettledByLetter: this path answers a letter the PLAYER chose to
         // write, so the host cannot know what is being answered and cannot name the debt. The invariant still
         // holds for every reason, and it is the only guard on this path.
         sb.AppendLine("Coin and goods do not travel with a letter. If they promise a payment here, it has NOT");
         sb.AppendLine("been made: never write as though you had received it, and settle such things in person.");
         AppendDay(sb, mood, writtenBy);
         AppendPlace(sb, whereabouts, playerSituation);
         sb.AppendLine($"Write your reply in the SAME language as the letter from {playerName} you have just received, not the");
         sb.AppendLine("language of this internal instruction.");
         sb.AppendLine("Write ONLY the letter body after the DELAY line. Do not emit [EVENT], [ACTION], [STANCE], or");
         sb.AppendLine("any section other than the letter text, with the narrow exceptions below. No section headers.");
         sb.AppendLine();
         sb.AppendLine("If, and only if, the player's letter clearly asks for MORE or FEWER letters going forward,");
         sb.AppendLine("append exactly one further line, on its own, after the letter body:");
         sb.AppendLine("  [CORRESPONDENCE_PREFERENCE] scope=<sender|subject|all> direction=<less|more> strength=<mild|strong>");
         sb.AppendLine("scope=sender is about letters from you specifically; subject is about this kind of news; all");
         sb.AppendLine("is about correspondence in general. Omit the line entirely when the player asked for no such");
         sb.AppendLine("thing; never invent one. It is metadata for the courier system, never part of the letter.");
         sb.AppendLine();
         AppendToneLine(sb, playerName);
         if (onPatrol) AppendPatrolOrderLine(sb, playerName);
         sb.AppendLine("Even when you PASS, add that line after the PASS line.");
         sb.AppendLine();
         sb.AppendLine("Example output:");
         sb.AppendLine("DELAY: 3");
         sb.AppendLine("(blank line, then 2-3 paragraphs of the letter)");
         sb.AppendLine("[LETTER_TONE] warmer");
         sb.AppendLine("Or, to decline: PASS: the message insults my house and I will not dignify it with a reply.");
         sb.AppendLine("[LETTER_TONE] cooler");
         return sb.ToString();
      }

      /// <summary>
      ///   Builds the trigger message for an NPC reply to the player's response.
      /// </summary>
      public static string BuildReplyLetterMessage(
         NpcProfile npc, string playerReply, LetterReason originalReason, string playerName, string? whereabouts = null, string? playerSituation = null,
         string? writtenBy = null, Mood.DayMood? mood = null, bool onPatrol = false, string? yourLetter = null, string? context = null)
      {
         var sb = new StringBuilder();
         sb.AppendLine("[LETTER REPLY GENERATION — INTERNAL INSTRUCTION, DO NOT INCLUDE IN YOUR RESPONSE]");
         sb.AppendLine($"You received a letter from {playerName} in reply to your previous message.");
         sb.AppendLine();
         sb.AppendLine($"{playerName} wrote:");
         sb.AppendLine($"\"{playerReply}\"");
         sb.AppendLine();
         sb.AppendLine($"Original occasion: {DescribeReason(originalReason)}");
         sb.AppendLine();
         // An occasion whose line defers to its Context (the tournament admirer: how far they may go, the player's
         // marriage) keeps that boundary in the reply too (Gabriel 10/12/2026: adult off, a congratulation only).
         if (!string.IsNullOrWhiteSpace(context))
         {
            sb.AppendLine($"Context: {context!.Trim()}");
            sb.AppendLine();
         }

         // A letter another mod wrote for this character was never generated here, so no memory of its substance may
         // exist yet: the character is shown what they wrote (tashmetu, 18/10/2026: a tournament invitation).
         if (!string.IsNullOrWhiteSpace(yourLetter))
         {
            sb.AppendLine("Your letter, which they answer:");
            sb.AppendLine($"\"{yourLetter!.Trim()}\"");
            sb.AppendLine();
         }

         bool isRomanticReply = originalReason == LetterReason.RomanticCorrespondence
                                || originalReason == LetterReason.AwaitingReply
                                || originalReason == LetterReason.SpouseCorrespondence;
         if (isRomanticReply)
         {
            sb.AppendLine("You had been anxiously awaiting this reply. Let the relief and warmth show —");
            sb.AppendLine("this answer matters to you. React to what they actually said before continuing");
            sb.AppendLine("your own thoughts. Do not open with a generic pleasantry.");
            sb.AppendLine();
         }

         if (RequiresInPersonSettlement(originalReason)) AppendNothingIsSettledByLetter(sb);

         sb.AppendLine("Write your reply letter in 2-3 paragraphs. Stay in character.");
         sb.AppendLine($"Address {playerName} by name. Do not use modern expressions.");
         sb.AppendLine(SignatureLine(npc, playerName, writtenBy));
         sb.AppendLine(DateLine);
         AppendDay(sb, mood, writtenBy);
         AppendPlace(sb, whereabouts, playerSituation);
         sb.AppendLine($"Write the letter in the same language as the letter from {playerName} you have just received, not the");
         sb.AppendLine("language of this internal instruction.");
         sb.AppendLine("Write ONLY the letter body in [DIALOGUE]. Do not emit [EVENT], [ACTION], [STANCE], or any");
         sb.AppendLine("section other than the letter text, with the one control line below. No section headers.");
         AppendToneLine(sb, playerName);
         if (onPatrol) AppendPatrolOrderLine(sb, playerName);
         return sb.ToString();
      }

      /// <summary>
      ///   Dutch [CHIM] (Discord, 10/12/2026): "you can get one letter that references the most recent letter you wrote, then
      ///   another letter that comes later and references a thing that you did/wrote way before", and nine answers to his
      ///   taunts that each said the same thing. A letter was written with no sight of the letters before it: only memories,
      ///   some a year old. This puts the latest letters of the exchange (rendered by the host, oldest first, cut at what the
      ///   writer knew) right under the instruction's heading, and asks the writer to go on from the last one without saying
      ///   again what was said: a model shown its own letters copies them otherwise. No lines, no change.
      /// </summary>
      public static string WithCorrespondence(string message, string? correspondence, string playerName)
      {
         if (string.IsNullOrWhiteSpace(correspondence) || string.IsNullOrEmpty(message)) return message;

         int firstLineEnd = message.IndexOf('\n');
         string head = firstLineEnd < 0 ? message + "\n" : message.Substring(0, firstLineEnd + 1);
         string rest = firstLineEnd < 0 ? "" : message.Substring(firstLineEnd + 1);

         var sb = new StringBuilder(head);
         sb.AppendLine($"YOUR LATEST LETTERS WITH {playerName}, oldest first (all of them came before the letter you write now):");
         sb.AppendLine(correspondence!.TrimEnd());
         sb.AppendLine(CorrespondenceRule);
         sb.AppendLine();

         return sb.Append(rest).ToString();
      }

      /// <summary>How the writer is to use the letters before theirs.</summary>
      // Neutral about which letter to answer: on a reply path the newest of these is the writer's own, and the letter to
      // answer is the one quoted below them.
      internal const string CorrespondenceRule =
         "Never raise an older matter again as though it were new, never say again what you already wrote, and do not reuse " +
         "its words, its arguments or its jests.";

      // ── Helpers ─────────────────────────────────────────────────────────────

      // Gabriel (16/10/2026): a patrolling companion keeps on until the player says stop, in chat or by letter. A letter
      // may emit no [ACTION], so the order rides a control line the host reads; no line means keep patrolling.
      private static void AppendPatrolOrderLine(StringBuilder sb, string playerName)
      {
         sb.AppendLine();
         sb.AppendLine($"You lead a patrol at {playerName}'s order. If this letter clearly orders you to end it and come");
         sb.AppendLine("back, add, on a line of its own after everything else:");
         sb.AppendLine("  [PATROL] stop");
         sb.AppendLine("If it tells you to keep on, or does not say, add nothing: you keep patrolling. Never add it on");
         sb.AppendLine("your own wish; it is the player's order. It is metadata for the game, never part of the letter.");
      }

      // Lordfadooboo (Nexus, 28/09/2026): a dozen letters and the reader's regard had not moved, because a letter may
      // emit no [ACTION]. The reader judges the letter here; the mod alone decides what that is worth (a small, paced
      // amount, less than a meeting), so the line asks for a direction, never a number.
      private static void AppendToneLine(StringBuilder sb, string playerName)
      {
         sb.AppendLine();
         sb.AppendLine($"Last, on a line of its own after everything else, say how {playerName}'s letter leaves you feeling");
         sb.AppendLine("toward them, with exactly one of:");
         sb.AppendLine("  [LETTER_TONE] warmer | same | cooler");
         sb.AppendLine("warmer: it was kind, thoughtful or welcome to you; cooler: it was rude, cold, threatening or");
         sb.AppendLine("unwelcome; same: neither. Judge THIS letter as your character would, not your feeling before it.");
         sb.AppendLine("It is metadata for the courier system, never part of the letter.");
      }

      /// <summary>
      ///   Reasons whose whole point is the player HANDING OVER COIN, which no letter can do: a letter is
      ///   forbidden from emitting any [ACTION] (see every builder above), and the payment only becomes real
      ///   when the live chat emits pay_blackmail (blackmail) or take_gold (which stamps the ProvideGold
      ///   quest for child support). Left to itself the model answered "your silence is bought" or "the child
      ///   is provided for", and the player then watched the secret break or the quest lapse anyway: they
      ///   were told a debt was discharged that the game never discharged. The same redirect
      ///   <see cref="LetterReason.SpouseDivorceDemand" /> already uses in its own description ("when you
      ///   next speak") is the fix, so the settlement happens where the mechanics actually live.
      /// </summary>
      private static bool RequiresInPersonSettlement(LetterReason reason)
         => reason == LetterReason.Blackmail || reason == LetterReason.ChildSupportRequest;

      // Kept as a shared block so the unknown-reason path (a player-initiated letter, where the host cannot
      // tell what the player is answering) can state the same invariant in its own weaker form.
      private static void AppendNothingIsSettledByLetter(StringBuilder sb)
      {
         sb.AppendLine("NOTHING IS SETTLED BY LETTER. Whatever they pledge here, no coin has reached you and no");
         sb.AppendLine("debt is discharged: a purse cannot travel in an envelope. Never write as though you had");
         sb.AppendLine("been paid, never call the matter closed, and never say your silence is bought or the");
         sb.AppendLine("child provided for. Take their pledge for what it is, then make plain that you expect it");
         sb.AppendLine("from their own hand when you next meet face to face.");
         sb.AppendLine();
      }

      /// <summary>
      ///   What a spouse or consort writes of while apart. Aporo (Discord, 12/11/2026): "she writes to me about someone who
      ///   won a lot of tournaments or that some random castle was taken"; Gabriel: a wife speaks of family, love and
      ///   personal things. Told only to bring "news", the writer filled the letter with the world's.
      /// </summary>
      internal const string SpouseLetterLine =
         "You are the player's spouse, writing to them while you are apart. Write of home and of the two of you: the household, your children if you have any, your own days, what you miss, what you feel. Bring news of the wider world ONLY when it touches your family, your house or the player directly; a tournament won by someone else or a far castle changing hands is not worth the ink. Let your CURRENT feeling toward them (stated in the Context) set the tone: a warm, contented marriage writes with warmth and affection, while a strained one may carry worry or reproach. Do not default to reproach or longing when the bond is in fact strong.";

      private static string DescribeReason(LetterReason reason) => reason switch
      {
         LetterReason.TournamentVictory     => "The player recently won a tournament. You are writing to congratulate — or to challenge.",
         LetterReason.BattleVictory         => "The player recently won a notable battle. You are acknowledging their victory.",
         LetterReason.QuestUpdate           => "You have a task outstanding with the player and wish to check on its progress.",
         LetterReason.MarriageProposal      => "You are writing about a marriage between the player and your house, a matter of alliance and honour. The Context tells you WHO you are in this match and in whose voice to write (the head of a house offering their kin, a parent blessing a child, or the prospective spouse themselves accepting), and what has moved you to write now. Follow it, and write as the person the Context names rather than as a generic matchmaker.",
         LetterReason.ReinforcementRequest  => "Something has gone badly for you and you are writing to ask the player for help, as kin or friend or ally. The Context below names what has happened and exactly what you ask. Ask for that and nothing else, in your own voice, with what pride or fear your nature allows. Do NOT invent ANY fact, number, name or place that is not in the Context, and do not write as though the help had already come.",
         LetterReason.GangFavor             => "You want the player to strike a rival gang on your behalf — a dangerous request that comes with a reward.",
         LetterReason.PoliticalAlliance     => "You are hinting at or proposing a formal political alignment between your interests.",
         LetterReason.RomanticCorrespondence => "You are writing the player a personal letter. Let your CURRENT feeling toward them (stated in the Context) set the tone: warm and tender when the bond is strong, cooler or more guarded when it is not. Do not default to longing if you do not truly feel it.",
         LetterReason.SpouseCorrespondence  => SpouseLetterLine,
         LetterReason.CorruptionAttempt     => "You want information about the player's liege or war plans, and are willing to pay — or threaten.",
         LetterReason.Blackmail             => "You know the player has a secret and you intend to use it unless they pay handsomely. The tone should be veiled menace.",
         LetterReason.BirthAnnouncement     => "You have just given birth to the player's child. Write to inform him — the tone depends on your relationship: tender if you love him, matter-of-fact if it was an arrangement, conflicted if it is a secret. Mention the child's name and sex.",
         LetterReason.ChildSupportRequest   => "Some weeks have passed since you informed the player of your child. You are now asking him to help provide financially for the child's upbringing. Be specific about what you need and why. The tone should reflect your character and your relationship.",
         LetterReason.PregnancyAnnouncement => "You have learned that you are carrying the player's child. Write to tell him, privately and in your own voice; the tone follows your bond with him. The child is not born: give it no name and no sex. Ask him for nothing in this letter, no money and no promise. If others must not know who the father is, say it is a secret between the two of you.",
         LetterReason.ChildHelpRequest      => "You have told the player of the child you share, and you are raising the child. Write to ask, as someone who holds him dear and not as a creditor, whether he could help with what the child needs, its keep and its safety. Name NO sum, set no deadline and make no demand: say how much any help would mean, and that he may give what he can when next you meet.",
         LetterReason.AwaitingReply         => "You wrote a personal letter to the player some days ago and have had no reply. Write again to ask whether it arrived. Let your CURRENT feeling toward them (stated in the Context) and your nature set the tone: a warm, secure partner writes lightly and fondly, unworried; a strained one may write impatiently or quietly wounded. Do not assume rejection when the bond is in fact strong.",
         LetterReason.JealousThreat         => "Word has reached you of a romantic act by the player that wounds or angers you. You are writing to confront, warn, or threaten them over it. The Context names your exact stake — whose affection was at issue and why it is yours to resent. Let your nature set the register: a cold warning, a wounded reproach, or an open threat to make them regret it. Do not be servile, and do not back down; make plain what you expect of them now.",
         LetterReason.SpouseDivorceDemand   => "You are the player's own spouse, and you have grown truly, deeply unhappy in this marriage. You are writing to announce, plainly and without cruelty, that you can no longer bear it, and that when you next speak you mean to press them to end it. Do not be pleading or servile; you have made up your mind. Let your nature set the register: cold resolve, quiet grief, or open reproach.",
         LetterReason.SpouseDivorceEscalation => "You are the player's own spouse. You have pressed them before to end this marriage and been refused, more than once. You have resolved to wait no longer, and are writing to say, plainly, that you begin to end it yourself now, whether or not they consent. Let your nature set the register (cold resolve, quiet grief, or open reproach), but make plain that this is no longer a request.",
         LetterReason.InterceptionMissed    => "You rode out meaning to speak with the player face to face, but the chase came to nothing before you could catch them. The Context below says exactly why you set out. Write now to say what you meant to say in person: do not apologise for writing instead of meeting, simply say it as you would have said it to their face.",
         LetterReason.RealmTidings          => "You count this player a friend, and you are writing unbidden to share news stirring in your realm that has reached you. The Context below is that news, told exactly as much as you know of it, and how surely it came to you (a faint whisper, word passed to you, or a thing confirmed). Relay ONLY that news, in your own voice and with your own concerns, as one friend passing word of the wider world to another; let your certainty match how it reached you rather than overstating a rumour. Do NOT invent or add ANY fact, number, name, place, date, or outcome that is not in the Context: if a detail is not there, you do not know it, and you say nothing of it. Bring no other news.",
         LetterReason.LeakedCorrespondence  => "You have come into possession of a private letter the player sent to someone else, intercepted on the road after its courier was waylaid. The Context below is what that letter revealed. Write to the player to exploit what you now know: make plain that you have read their words, and turn the knowledge to your advantage as your own nature dictates (a veiled threat, a demand, cold mockery, or a cynical offer). Draw ONLY on what the Context reveals; invent no fact, name, plan, or detail that is not there.",
         LetterReason.ServiceOffer          => "You are NOT the player's liege, and you are writing to win them into YOUR service. The Context below says whether they serve another realm now or none at all; write to what it says. It also names the enticement you dangle (a purse of gold, a castle of their own, or a company of soldiers) and why you want them at your side. Make your case in your own voice, name that enticement plainly, and be persuasive without grovelling. Do not pretend the matter is settled; this is an offer they may take or leave.",
         LetterReason.PrisonerOffer         => "You are writing to buy a prisoner the player currently holds. The Context below names WHO the prisoner is and why they matter to you, and the price you offer. State plainly whom you want and what you will pay, and make your case in your own voice. Do not pretend the trade is done; it is an offer the player may accept or refuse.",
         LetterReason.TournamentResult      => "A tournament has just concluded in which both you and the player competed, and you are their rival in the lists. The Context below tells you exactly how it went BETWEEN you (who bested whom, and in which round, or that you never met), what came of your earlier meetings if any, and the spirit in which you write now: to crow, to congratulate graciously, to acknowledge a hard-fought bout, or to needle them over a defeat you have not swallowed. Write in that spirit, as a competitor who means to meet them again, naming the bout as the Context gives it, in your own character. Draw ONLY on what the Context states; invent no other detail of the fighting.",
         LetterReason.WarSummons            => "You are the player's liege, and they are your sworn vassal. Your realm is at war and they have not ridden in it. You summon them to come before you in person and answer for their absence. The Context below names the war, how long they have been absent, how many days they have to come, and what follows if they do not. State the summons plainly in your own voice and your own temper (cold, wounded, stern or measured, as your nature and your regard for them dictate). Name only the consequence the Context gives; threaten nothing it does not.",
         LetterReason.WarLevyDemand         => "You are the player's liege. You summoned them, your sworn vassal, to answer in person for sitting out your war, and they did not come. You now demand a levy to stand for their absence from the front. The Context below gives the exact sum, what else may serve in its place, the days they have, and what follows if they give nothing. State the demand plainly, in your own voice, with the sum exactly as the Context gives it. Name only the consequence the Context gives; threaten nothing it does not.",
         LetterReason.PatrolReport          => "You are the player's companion, patrolling a place at their order with men of their party. Write your report for the month. The Context below is the patrol's real record: where, how long, the fights won and lost, the men fit now. Report ONLY what the Context gives; invent no fight, no foe, no name and no number. Then ask plainly whether you should keep patrolling or come back.",
         LetterReason.AbandonedReproach     => "You called on the player for help and the help never came, and the worst has happened. The Context below says what you asked and what followed. You are writing to tell them what it cost you. Let your nature set the register: cold contempt, quiet grief, or open anger. Ask for nothing and offer nothing: this letter is not a plea. Do NOT invent ANY fact, number, name or place that is not in the Context.",
         LetterReason.VillagesSpared        => "War has set your realm against the player, and you write as the friend or kin you remain. Tell them you have resolved not to raid or burn their villages in this war. It is your own resolve, not your realm's policy: you still serve your realm, you promise nothing else, and you do not ask for anything in return. The Context below says what stands between you.",
         LetterReason.LoveConfession        => "You have come to love the player, and you have never told them. You write now to confess it: what they have come to mean to you, and how you came to know it. The Context below says how you stand with them, what draws you to them, and whether you are bound to someone else. It is a confession, not a demand: ask nothing of them, promise nothing in their name, and leave the answer to them. Write it in your own voice, and let it cost you something to say.",
         LetterReason.TournamentAdmirer     => "You watched the player win a tournament, and their success and the name it is making them have caught your eye. You are not their rival: you write as an admirer, to congratulate them and to let them see your interest. The Context below says how far you may go, and you follow it exactly: a courteous, chaste admiration, or a bolder, more daring invitation. It also says whether the player is married, and anything the tournament showed of how they won. Draw ONLY on what the Context states about the tournament; invent no detail of the fighting. Ask nothing that binds them, and leave the answer to them.",
         LetterReason.StandingAim           => "You write to the player about a matter of your own: something you want, and what they could do in it. The Context below says what you want, in your own terms, what part the player could have in it, and how you put such a thing. Write ONLY of that: invent no promise, no reward, no deadline and no name the Context does not give, and never a falsehood; if your manner is guarded, keep your purpose close rather than lie about it.",
         LetterReason.FromAnotherMod        => "You wrote to the player on a matter of your own; your letter is quoted above. Answer their reply in its light, and add no new matter to what you wrote.",
         _                                  => "You have a matter of personal importance to communicate."
      };
   }
}

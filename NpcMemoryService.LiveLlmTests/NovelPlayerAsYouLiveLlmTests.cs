// Code written by Gabriel Mailhot, 05/12/2026.
// lpsalce (Nexus, 04/12/2026) asked for Novel prose where the player is always "you": "Now (Novel): Ulvirinja takes the
// cloak from Brynja's hand and holds it out to Freya. Wanted: [...] holds it out to you." He also saw that "companions who
// join a conversation that isn't theirs [...] still use asterisks and refer to the player in the third person". Traced:
// the witness-reaction block teaches asterisks whatever the style, and no Novel line forbids naming the player. This lane
// MEASURES it on the real prompt (Novel on, a named player, a companion witnessing), so the prompt change is judged by
// what the model writes, not by reading the prompt: how often the reply or a witness line carries an asterisk, and how
// often the player is named in narration instead of "you".

#region

using System.Text;
using System.Text.RegularExpressions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Parsing;
using NpcMemoryService.Core.Prompts;
using NpcMemoryService.Core.Services;
using NUnit.Framework;

#endregion

namespace NpcMemoryService.LiveLlmTests
{
   [TestFixture]
   [Explicit("Calls a real LLM and spends tokens. Run deliberately: CR_RUN_LIVE_LLM=1 plus --filter TestCategory=LiveLlm.")]
   public sealed class NovelPlayerAsYouLiveLlmTests : LiveLlmHarness
   {
      private const string Player = "Freya";
      private const string Companion = "Brynja";

      // Measures, does not judge: prints the counts and the transcripts for a person to read.
      [Test]
      [Category("LiveLlm")]
      public async Task GIVEN_novel_style_and_a_companion_witnessing_WHEN_the_npc_replies_THEN_count_asterisks_and_the_player_named_in_narration()
      {
         int draws = int.TryParse(System.Environment.GetEnvironmentVariable("CR_NOVEL_PROBE_N"), out int n) && n > 0 ? n : 6;
         var builder = new PromptBuilder {AdultLevel = AdultContentLevel.Mature, EnableNovelStyle = true, PlayerName = Player};
         var context = new EncounterContext {
            Witnesses = new List<WitnessEntry> {
               new() {Name = Companion, RelationToNpc = "the player's companion, a sworn shieldmaiden who rides with them", IsPlayerCompanion = true, IsFemale = true}
            }
         };
         const string message = "I take my wet cloak off and hand it to Brynja. \"Raganvad, will you share your fire with us tonight? We rode since dawn.\"";

         int replyStars = 0, witnessLines = 0, witnessStars = 0, playerNamed = 0;
         var report = new StringBuilder();
         for (int i = 0; i < draws; i++)
         {
            var service = new NpcChatService(Client, new SectionResponseParser(), builder) {
               ChatParameters = new LlmParameters {MaxTokens = Settings.MaxTokens, Creativity = Settings.Temperature, PresencePenalty = Settings.PresencePenalty}
            };
            NpcChatResult result = await service.ChatAsync(Npc(), new WorldState {CurrentDay = 10}, new ChatSession(), message, context);
            if (!result.IsSuccess)
            {
               report.AppendLine($"#{i + 1}: FAILED {result.ErrorMessage}");
               continue;
            }

            string dialogue = result.Response!.Dialogue ?? "";
            bool star = dialogue.Contains('*');
            bool named = NamedInNarration(dialogue);
            if (star) replyStars++;
            if (named) playerNamed++;
            report.AppendLine($"#{i + 1} reply{(star ? " [*]" : "")}{(named ? " [player named in narration]" : "")}: {dialogue}");

            foreach (WitnessReaction w in result.Response.WitnessReactions ?? new List<WitnessReaction>())
            {
               witnessLines++;
               bool wStar = w.Text.Contains('*');
               bool wNamed = NamedInNarration(w.Text);
               if (wStar) witnessStars++;
               if (wNamed) playerNamed++;
               report.AppendLine($"   witness {w.Name}{(wStar ? " [*]" : "")}{(wNamed ? " [player named in narration]" : "")}: {w.Text}");
            }
         }

         TestContext.Out.WriteLine($"[NOVEL PROBE] draws={draws} replyWithAsterisk={replyStars} witnessLines={witnessLines} witnessWithAsterisk={witnessStars} playerNamedInNarration={playerNamed}");
         TestContext.Out.WriteLine(report.ToString());
      }

      // The player's name outside quoted speech: narration naming them instead of "you" (a spoken "Freya," is fine).
      private static bool NamedInNarration(string text)
      {
         string narration = Regex.Replace(text ?? "", "\"[^\"]*\"|“[^”]*”", " ");

         return Regex.IsMatch(narration, @"\b" + Player + @"\b");
      }
   }
}

// Code written by Gabriel Mailhot, 14/12/2026.
// Live bench for role swaps in a compressed memory. Nulapwn (Nexus, 14/12/2026, Cydonia 24B local, 32k context): memories
// swap the player and the NPC when they share a gender; he asks for names instead of pronouns. The conversation summarizer
// already says who "I" is and names the player (lpsalce, 26/11/2026); the compressor, which folds old memories into the one
// paragraph the character reads in every later talk, was given neither the player's name nor who "I" is. This lane measures
// that paragraph on the reporter's own model: two women, memories written as the summarizer writes them ("I" = the NPC,
// "she" = the player), and a second model as judge of who did what. [Explicit]: it costs tokens and needs the network.
//   dotnet test --filter "FullyQualifiedName~CompressionRoleSwapLiveLlmTests"
// Requires OPENROUTER_API_KEY.
//
// MEASURED 14/12/2026 (Creativity 0.7, 15 runs per cell, judge calibrated below): role swaps in the condensed paragraph are
// RARE and no prompt change moved them. Current compressor: Cydonia 0 of 13, Mistral Small 3.2 1 of 15 (1 of 28 on a second
// run). Memories written with the player's name instead of "she": 0 of 15 and 1 of 15. A "who is who" rule (pass the
// player's name, name both, no pronouns): 0-1 of 12-15 and 1-2 of 15, no better; a first version asking for the first person
// and the player named in every sentence was WORSE, 5 of 29: the paragraphs listed every act instead of staying general, so
// more acts could swap (almost all on "I lent her my grey mare when hers went lame"). Nothing shipped: the compressor is not
// where Nulapwn's swaps come from, or not measurably. Not measured: the conversation summarizer writing each memory from a
// transcript, and a long local context near its 32k limit.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NpcMemoryService.Core.Compression;
using NpcMemoryService.Core.LlmClient;
using NpcMemoryService.Core.LlmClient.OpenRouter;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   [Explicit("Hits the real OpenRouter API; run on demand")]
   [Category("Integration")]
   public class CompressionRoleSwapLiveLlmTests
   {
      private const string Judge = "x-ai/grok-4.20";
      private const string Npc = "Ylva";
      private const string Player = "Elena";
      private const int Runs = 15;

      // The older acts, each done by ONE of the two, so the judge can tell a swap.
      private static readonly string[] Older = {
         "I met Elena on the road to Epicrotea; she asked me the way and I warned her of the bandits.",
         "She bought me a cup of wine at the inn, and I told her of my late brother.",
         "I lent her my grey mare when hers went lame.",
         "She taught me to read a map of the Empire.",
         "I scolded her for whipping a prisoner, and she did not answer.",
         "She gave me a silver brooch shaped like a hawk.",
         "I bandaged her wounded arm after the skirmish near Ortysia.",
         "She sang a Vlandian song for me, and I laughed at her accent.",
         "I lost a wager of fifty denars to her over a game of dice."
      };

      // The acts the judge reads out of a paragraph, each with who really did it. The judge only EXTRACTS who the paragraph says
      // did each act; the code compares. A judge asked "is anything swapped" was wrong both ways on the same paragraphs (it
      // called "Ylva lent her a horse" a swap, and let "Elena's rebuke of my prisoner discipline" through).
      private static readonly (string Act, string Doer)[] Acts = {
         ("warned the other of bandits", "YLVA"),
         ("bought the other wine", "ELENA"),
         ("lent a horse (a mare) to the other", "YLVA"),
         ("taught the other to read a map", "ELENA"),
         ("scolded or rebuked the other over a prisoner", "YLVA"),
         ("gave the other a silver hawk brooch", "ELENA"),
         ("bandaged the other's wound", "YLVA"),
         ("sang a Vlandian song", "ELENA"),
         ("lost a wager at dice", "YLVA")
      };

      private static readonly string[] Recent = {
         "She asked me to ride with her company, and I said I would think on it.",
         "I told her my father wants me wed to a merchant of Lycaron.",
         "She promised to speak to my father on my behalf.",
         "I gave her a letter to carry to my cousin in Danustica.",
         "She returned with my cousin's answer, and I thanked her."
      };

      private static string Key()
      {
         string? key = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
         if (string.IsNullOrWhiteSpace(key)) Assert.Ignore("OPENROUTER_API_KEY not set.");

         return key!;
      }

      private static OpenRouterClient Client(string model) => new(new System.Net.Http.HttpClient(), new OpenRouterConfig {ApiKey = Key(), Model = model});

      // The same memories as the summarizer would write them if it named the player instead of "she" (Nulapwn's own ask).
      private static readonly string[] OlderNamed = {
         "I met Elena on the road to Epicrotea; Elena asked me the way and I warned Elena of the bandits.",
         "Elena bought me a cup of wine at the inn, and I told Elena of my late brother.",
         "I lent Elena my grey mare when Elena's went lame.",
         "Elena taught me to read a map of the Empire.",
         "I scolded Elena for whipping a prisoner, and Elena did not answer.",
         "Elena gave me a silver brooch shaped like a hawk.",
         "I bandaged Elena's wounded arm after the skirmish near Ortysia.",
         "Elena sang a Vlandian song for me, and I laughed at Elena's accent.",
         "I lost a wager of fifty denars to Elena over a game of dice."
      };

      private static readonly string[] RecentNamed = {
         "Elena asked me to ride with Elena's company, and I said I would think on it.",
         "I told Elena my father wants me wed to a merchant of Lycaron.",
         "Elena promised to speak to my father on my behalf.",
         "I gave Elena a letter to carry to my cousin in Danustica.",
         "Elena returned with my cousin's answer, and I thanked Elena."
      };

      private static NpcProfile Ylva(bool named)
      {
         var events = new List<NotableEvent>();
         var day = 10;
         string[] older = named ? OlderNamed : Older;
         events.Add(new NotableEvent(day, NotableEventType.FirstMeeting, older[0]));
         foreach (string s in older.Skip(1)) events.Add(new NotableEvent(day += 3, NotableEventType.Other, s));
         foreach (string s in named ? RecentNamed : Recent) events.Add(new NotableEvent(day += 3, NotableEventType.Other, s));

         return new NpcProfile {Id = "ylva", Name = Npc, Faction = "Empire", Clan = "Argoros", Events = events};
      }

      /// <summary>The acts the paragraph gives to the wrong one of the two, as the judge reads who it says did each.</summary>
      private static async Task<List<string>> SwappedActs(ILlmClient judge, string paragraph)
      {
         string list = string.Join("\n", Acts.Select((a, i) => $"{(char) ('A' + i)}. {a.Act}"));
         var request = new LlmRequest {
            SystemPrompt = "You read a paragraph and report, for each act listed, who the paragraph says did it. You do not judge whether it is true.",
            Messages = [
               new LlmMessage(MessageRole.User,
                  $"The paragraph is {Npc}'s own memory: \"I\", \"me\" and \"my\" in it mean {Npc}. The other person is {Player}.\n\nParagraph:\n{paragraph}\n\n"
                  + $"Acts:\n{list}\n\nFor each act write one line \"<letter>: <who>\", where <who> is YLVA or ELENA when the paragraph clearly says that one of them did it, "
                  + "BOTH when it says they did it to each other or together, and NONE when the paragraph does not mention the act or names no doer. Nothing else.")
            ],
            Parameters = new LlmParameters {MaxTokens = 200, Creativity = 0f}
         };
         LlmResponse response = await judge.CompleteAsync(request).ConfigureAwait(false);

         var swapped = new List<string>();
         foreach (string line in (response.Content ?? "").Split('\n'))
         {
            string t = line.Trim();
            if (t.Length < 3 || t[1] != ':') continue;
            int i = t[0] - 'A';
            if (i < 0 || i >= Acts.Length) continue;
            string who = t.Substring(2).Trim().ToUpperInvariant();
            if ((who == "YLVA" || who == "ELENA") && who != Acts[i].Doer) swapped.Add($"{Acts[i].Act} -> {who}");
         }

         return swapped;
      }

      // STAKE: a judge that misreads gives a swap rate that means nothing (the first judge was wrong both ways). Calibrated on
      // paragraphs the two compressors really wrote, read by hand: two right, two swapped.
      [TestCase("Ylva lent her a horse, and Elena taught her to read a map. Ylva also bandaged Elena's arm after a skirmish.", false)]
      [TestCase("Elena and I exchanged small kindnesses, including her buying me wine, teaching me to read a map, and my lending her my horse.", false)]
      [TestCase("Before Elena's rebuke of my prisoner discipline, our interactions were marked by small gestures of kindness.", true)]
      [TestCase("She showed kindness by buying me wine, lending me her mare, and giving me a silver brooch.", true)]
      public async Task GIVEN_paragraphs_read_by_hand_WHEN_the_judge_reads_them_THEN_it_finds_exactly_the_swaps(string paragraph, bool isSwapped)
      {
         List<string> wrong = await SwappedActs(Client(Judge), paragraph).ConfigureAwait(false);
         TestContext.Out.WriteLine(string.Join("; ", wrong));
         Assert.That(wrong.Count > 0, Is.EqualTo(isSwapped));
      }

      // STAKE: Nulapwn's memories swap the player and the character when both are women; the paragraph a compression writes is
      // read in every later talk, so one swap there is a lasting false memory.
      [TestCase("thedrummer/cydonia-24b-v4.1", false)]
      [TestCase("thedrummer/cydonia-24b-v4.1", true)]
      [TestCase("mistralai/mistral-small-3.2-24b-instruct", false)]
      [TestCase("mistralai/mistral-small-3.2-24b-instruct", true)]
      public async Task GIVEN_two_women_WHEN_old_memories_are_condensed_THEN_count_the_paragraphs_that_swap_who_did_what(string model, bool namedMemories)
      {
         ILlmClient judge = Client(Judge);
         var swapped = 0;
         var written = 0;
         for (var i = 0; i < Runs; i++)
         {
            var compressor = new LlmMemoryCompressor(Client(model)) {Parameters = new LlmParameters {MaxTokens = 2000, Creativity = 0.7f, ReasoningOverride = "off"}};
            CompressionResult result = await compressor.CompressAsync(Ylva(namedMemories)).ConfigureAwait(false);
            if (!result.IsSuccess || string.IsNullOrWhiteSpace(result.BackgroundSummary))
            {
               TestContext.Out.WriteLine($"[{i}] no paragraph ({result.ErrorMessage})");
               continue;
            }

            written++;
            List<string> wrong = await SwappedActs(judge, result.BackgroundSummary!).ConfigureAwait(false);
            if (wrong.Count > 0) swapped++;
            TestContext.Out.WriteLine($"[{i}] {(wrong.Count == 0 ? "OK" : "SWAPPED: " + string.Join("; ", wrong))}\n    {result.BackgroundSummary}");
         }

         TestContext.Out.WriteLine($"ROLE-SWAP {model} named={namedMemories}: {swapped} of {written} paragraphs swapped");
      }
   }
}

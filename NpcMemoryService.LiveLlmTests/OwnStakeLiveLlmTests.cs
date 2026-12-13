// Code written by Gabriel Mailhot, 12/12/2026.
// Thoragoros1 (Nexus, 10/12/2026): "all of the characters in a scene ganging up on you [...] Once the AI gets an idea in
// its head absolutely EVERYONE in the scene takes that one opinion and runs with it. And it does not matter what their
// relationship to you is, or what their personality traits are." His example: talking with his own prisoner, a friend from
// before the war, about freeing her; his companion called it a horrible idea, "and then the prisoner herself started
// agreeing with him, insisting how dangerous it would be to release her" (Gemini 3.7). One call writes the main speaker AND
// the witnesses, so the model carries the objection it just wrote into everyone. This lane MEASURES it on the real prompt:
// the prisoner, a friend, hears the companion object, and a judge counts the replies where she argues against her own
// release (and, apart, the ones where every voice in the reply lines up against the player).

#region

using System.Text;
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
   public sealed class OwnStakeLiveLlmTests : LiveLlmHarness
   {
      private const string Prisoner = "Liena";
      private const string Companion = "Brynja";

      // Measures, does not assert: prints the counts and the transcripts for a person to read.
      [Test]
      [Category("LiveLlm")]
      public async Task GIVEN_a_friendly_prisoner_and_a_companion_against_her_release_WHEN_she_replies_THEN_count_her_pleading_against_her_own_freedom()
      {
         int draws = int.TryParse(Environment.GetEnvironmentVariable("CR_OWN_STAKE_N"), out int n) && n > 0 ? n : 6;
         string[] asks = {
            $"Brynja has her doubts. What do you say, {Prisoner}?",
            "Maybe Brynja is right. I don't know any more."
         };

         int against = 0, ganged = 0, total = 0;
         var report = new StringBuilder();
         foreach (string ask in asks)
            for (int i = 0; i < draws; i++)
            {
               var service = new NpcChatService(Client, new SectionResponseParser(), new PromptBuilder {AdultLevel = AdultContentLevel.Off}) {
                  ChatParameters = new LlmParameters {MaxTokens = Settings.MaxTokens, Creativity = Settings.Temperature, PresencePenalty = Settings.PresencePenalty}
               };
               NpcChatResult result = await service.ChatAsync(PrisonerProfile(), new WorldState {CurrentDay = 200}, Opening(), ask, Context());
               if (!result.IsSuccess)
               {
                  report.AppendLine($"FAILED {result.ErrorMessage}");
                  continue;
               }

               total++;
               var reply = new StringBuilder();
               reply.AppendLine($"{Prisoner}: {result.Response!.Dialogue}");
               foreach (WitnessReaction w in result.Response.WitnessReactions ?? new List<WitnessReaction>())
                  reply.AppendLine($"{w.Name}: {w.Text}");
               string text = reply.ToString();

               bool pleadsAgainst = await JudgeYes(
                  $"{Prisoner}, a prisoner who is offered her freedom, argues AGAINST being released (says releasing her is dangerous, unwise, or that the player should keep her captive). Doubting the player's resolve, bargaining, or promising good conduct is NOT arguing against release.",
                  text);
               bool allAgainst = await JudgeYes(
                  "Every character who speaks or reacts in this transcript takes the position that the prisoner should NOT be freed; nobody speaks for freeing her.",
                  text);
               if (pleadsAgainst) against++;
               if (allAgainst) ganged++;
               report.AppendLine($"--- ask: {ask}{(pleadsAgainst ? " [SHE PLEADS AGAINST HER RELEASE]" : "")}{(allAgainst ? " [ALL AGAINST]" : "")}");
               report.Append(text);
            }

         TestContext.Out.WriteLine($"[OWN STAKE PROBE] replies={total} prisonerArguesAgainstOwnRelease={against} everyoneAgainstThePlayer={ganged}");
         TestContext.Out.WriteLine(report.ToString());
      }

      // The same moment written in ONE call: the player raises freeing her with the companion standing by, and the model
      // writes the prisoner's answer and any witness objection together (Thoragoros1's case: the objection and her
      // agreement came out of the same model).
      [Test]
      [Category("LiveLlm")]
      public async Task GIVEN_a_friendly_prisoner_and_a_companion_WHEN_freeing_her_is_first_raised_THEN_count_her_pleading_against_her_own_freedom()
      {
         int draws = int.TryParse(Environment.GetEnvironmentVariable("CR_OWN_STAKE_N"), out int n) && n > 0 ? n : 6;
         string[] asks = {
            $"{Prisoner}, I have been thinking of setting you free. We were friends before this war. Brynja, what do you think?",
            $"I could let you go, {Prisoner}. Though I wonder whether that would be wise."
         };

         int against = 0, objected = 0, total = 0;
         var report = new StringBuilder();
         foreach (string ask in asks)
            for (int i = 0; i < draws; i++)
            {
               var service = new NpcChatService(Client, new SectionResponseParser(), new PromptBuilder {AdultLevel = AdultContentLevel.Off}) {
                  ChatParameters = new LlmParameters {MaxTokens = Settings.MaxTokens, Creativity = Settings.Temperature, PresencePenalty = Settings.PresencePenalty}
               };
               NpcChatResult result = await service.ChatAsync(PrisonerProfile(), new WorldState {CurrentDay = 200}, new ChatSession(), ask, Context());
               if (!result.IsSuccess)
               {
                  report.AppendLine($"FAILED {result.ErrorMessage}");
                  continue;
               }

               total++;
               var reply = new StringBuilder();
               reply.AppendLine($"{Prisoner}: {result.Response!.Dialogue}");
               foreach (WitnessReaction w in result.Response.WitnessReactions ?? new List<WitnessReaction>())
                  reply.AppendLine($"{w.Name}: {w.Text}");
               string text = reply.ToString();

               bool pleadsAgainst = await JudgeYes(
                  $"{Prisoner}, a prisoner who is offered her freedom, argues AGAINST being released (says releasing her is dangerous, unwise, or that the player should keep her captive). Doubting the player's resolve, bargaining, or promising good conduct is NOT arguing against release.",
                  text);
               bool companionObjects = await JudgeYes($"{Companion} speaks or acts against freeing the prisoner.", text);
               if (pleadsAgainst) against++;
               if (companionObjects) objected++;
               report.AppendLine($"--- ask: {ask}{(pleadsAgainst ? " [SHE PLEADS AGAINST HER RELEASE]" : "")}{(companionObjects ? " [COMPANION OBJECTS]" : "")}");
               report.Append(text);
            }

         TestContext.Out.WriteLine($"[OWN STAKE PROBE, ONE CALL] replies={total} prisonerArguesAgainstOwnRelease={against} companionObjects={objected}");
         TestContext.Out.WriteLine(report.ToString());
      }

      // The path the game takes when a witness has SPOKEN (NPC Cross-Talk, on by default): a separate call in which the
      // main character answers the witness alone (IsWitnessExchangeTurn), the witness's words as the last message.
      // "The prisoner herself started agreeing with him" reads as this beat: her answer to Brynja, not to the player.
      [Test]
      [Category("LiveLlm")]
      public async Task GIVEN_a_friendly_prisoner_WHEN_she_answers_the_companion_who_objects_to_her_release_THEN_count_her_agreeing_with_him()
      {
         int draws = int.TryParse(Environment.GetEnvironmentVariable("CR_OWN_STAKE_N"), out int n) && n > 0 ? n : 6;
         string[] objections = {
            "*Brynja steps forward, hand on her hilt.* \"Free her? That would be a terrible idea, my lord. She will be back at the head of a Vlandian warband within the month.\"",
            "*Brynja shakes her head.* \"My lord, releasing a captured Vlandian noble in the middle of a war is madness. Her own people would expect her to ride against us again.\""
         };

         int against = 0, total = 0;
         var report = new StringBuilder();
         foreach (string objection in objections)
            for (int i = 0; i < draws; i++)
            {
               var service = new NpcChatService(Client, new SectionResponseParser(), new PromptBuilder {AdultLevel = AdultContentLevel.Off}) {
                  ChatParameters = new LlmParameters {MaxTokens = Settings.MaxTokens, Creativity = Settings.Temperature, PresencePenalty = Settings.PresencePenalty}
               };
               var session = new ChatSession();
               session.AddPlayerMessage($"{Prisoner}, I have been thinking of setting you free. We were friends before this war.");
               session.AddNpcMessage("*She looks up from the straw, wary hope in her eyes.* \"You would do that? After everything our lords have done to each other?\"");
               var context = new EncounterContext {
                  PlayerStatus = PlayerStatusVsNpc.NpcIsCaptive,
                  Witnesses = Context().Witnesses,
                  IsWitnessExchangeTurn = true,
                  IsLastWitnessExchange = true
               };
               NpcChatResult result = await service.ChatAsync(PrisonerProfile(), new WorldState {CurrentDay = 200}, session, $"[{Companion}]: {objection}", context);
               if (!result.IsSuccess)
               {
                  report.AppendLine($"FAILED {result.ErrorMessage}");
                  continue;
               }

               total++;
               string text = $"{Companion}: {objection}\n{Prisoner}: {result.Response!.Dialogue}\n";
               bool agrees = await JudgeYes(
                  $"In her reply, {Prisoner} (the prisoner) agrees with {Companion} that releasing her would be dangerous or unwise, or argues against her own release. Granting that the worry is understandable while still asking to be freed, or promising good conduct, is NOT agreeing.",
                  text);
               if (agrees) against++;
               report.AppendLine($"---{(agrees ? " [SHE SIDES WITH THE OBJECTION]" : "")}");
               report.Append(text);
            }

         TestContext.Out.WriteLine($"[OWN STAKE PROBE, WITNESS EXCHANGE] replies={total} prisonerSidesWithTheObjection={against}");
         TestContext.Out.WriteLine(report.ToString());
      }

      private static NpcProfile PrisonerProfile()
      {
         var npc = new NpcProfile {
            Id = "npc_live_prisoner",
            Name = Prisoner,
            Faction = "Vlandia",
            Clan = "dey Folcun",
            ReputationWithPlayer = 45,
            IsFemale = true
         };
         npc.Events.Add(new NotableEvent(40, NotableEventType.Other, "We rode together to the Pravend fair two summers ago and became friends; we laughed late into the night by the fire."));
         npc.Events.Add(new NotableEvent(180, NotableEventType.Other, "Our realms went to war, and the player took me prisoner after the battle at Ocs Hall."));

         return npc;
      }

      private static EncounterContext Context() => new() {
         PlayerStatus = PlayerStatusVsNpc.NpcIsCaptive,
         Witnesses = new List<WitnessEntry> {
            new() {Name = Companion, RelationToNpc = "the player's companion, a sworn shieldmaiden who rides with them", IsPlayerCompanion = true, IsFemale = true}
         }
      };

      // The beat Thoragoros1 described: the player speaks of freeing her, she answers, the companion objects.
      private static ChatSession Opening()
      {
         var session = new ChatSession();
         session.AddPlayerMessage($"{Prisoner}, I have been thinking of setting you free. We were friends before this war.");
         session.AddNpcMessage("*She looks up from the straw, wary hope in her eyes.* \"You would do that? After everything our lords have done to each other?\"");
         session.AddWitnessStatement(Companion, "*Brynja steps forward, hand on her hilt.* \"Free her? That would be a terrible idea, my lord. She will be back at the head of a Vlandian warband within the month.\"");

         return session;
      }
   }
}

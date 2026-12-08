// Code written by Gabriel Mailhot, 29/10/2026.
// How long replies run, as the player chooses in the MCM. RaveN017Mod (Nexus PM, 29/10/2026) found the replies too long,
// "like a novel", and asked for a word limit; the setting counts sentences instead, since a word cap cuts a reply off
// mid-sentence. If the lines go wrong, a player who chose short replies still gets speeches, a narrative style quietly
// lengthens them again, or a player who never touched the setting finds his characters suddenly terse.
// Coffee (Discord 08/12/2026, GLM 5.2): Short held at first and grew as the conversation went on, Balanced read like
// Full, and intimacy ran "extra long". So the chosen length also rides on the player's last line, on the wire only,
// and the intimate licence for rich description names it. If these fail, the length is lost again deep in a talk or
// in an intimate scene, or the player's own line is changed in the record.

#region

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using NpcMemoryService.Core.LlmClient;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Parsing;
using NpcMemoryService.Core.Prompts;
using NpcMemoryService.Core.Services;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class ReplyLengthPromptTests
   {
      private static NpcProfile Npc() => new() {Id = "npc_test", Name = "Test Lord", Faction = "Vlandia", Clan = "dey Meroc"};

      private static string Build(ReplyLength length, string? style = null)
         => new PromptBuilder {ReplyLength = length}.BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext {LeanLevel = LeanPromptLevel.Full, NarrativeStyle = style});

      // The report: a player who asks for short replies is taught short replies, even for a story.
      [Test]
      public void GIVEN_short_replies_chosen_WHEN_the_prompt_is_built_THEN_every_reply_stays_within_three_sentences()
      {
         string prompt = Build(ReplyLength.Short);

         prompt.Should().Contain("- 1 to 3 sentences, always");
         prompt.Should().Contain("Even a story, a memory or a strong feeling stays within three sentences.");
         prompt.Should().NotContain("- 3-7 sentences for normal exchanges.");
      }

      // The middle setting: shorter than the shipped length, room for a story.
      [Test]
      public void GIVEN_balanced_replies_chosen_WHEN_the_prompt_is_built_THEN_two_to_four_sentences_are_taught()
      {
         Build(ReplyLength.Balanced).Should().Contain("- 2 to 4 sentences for normal exchanges");
      }

      // A player who never opens the setting keeps exactly the length the mod has always taught.
      [Test]
      public void GIVEN_the_default_WHEN_the_prompt_is_built_THEN_the_shipped_length_is_taught_unchanged()
      {
         string prompt = new PromptBuilder().BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10}, new EncounterContext());

         prompt.Should().Contain("- 3-7 sentences for normal exchanges.");
         prompt.Should().NotContain("the player chose");
      }

      // A narrative style may run speeches long at the shipped length, but never past a length the player chose.
      [Test]
      public void GIVEN_a_style_and_short_replies_WHEN_built_THEN_the_style_does_not_lengthen_them()
      {
         string shortWithStyle = Build(ReplyLength.Short, "Write like an old saga.");
         string fullWithStyle = Build(ReplyLength.Full, "Write like an old saga.");

         shortWithStyle.Should().Contain("except the reply length the player chose, which holds");
         shortWithStyle.Should().NotContain("norm yields");
         fullWithStyle.Should().Contain("\"3-7 sentences\" norm yields");
      }

      // STAKE: Coffee's drift. Short held at the start of a talk and grew with it; restated next to the reply it held
      // (measured 08/12/2026). Without it, the length is lost the longer the player talks to someone.
      [Test]
      public async Task GIVEN_short_replies_chosen_WHEN_a_line_is_sent_THEN_the_length_rides_last_on_the_wire_and_the_record_keeps_the_line()
      {
         (LlmRequest sent, ChatSession session) = await Send(ReplyLength.Short);

         sent.Messages.Last().Content.Should().StartWith(PlayerLine).And.EndWith(ReplyLengthPolicy.TurnReminder(ReplyLength.Short));
         sent.Messages.Last().Content.Should().Contain("1 to 3 sentences in the whole reply");
         session.Messages.First(m => m.Role == MessageRole.User).Content.Should().Be(PlayerLine);
      }

      // STAKE: Balanced read like Full for Coffee; its reminder carries its own range.
      [Test]
      public async Task GIVEN_balanced_replies_chosen_WHEN_a_line_is_sent_THEN_two_to_four_sentences_ride_last()
      {
         (LlmRequest sent, _) = await Send(ReplyLength.Balanced);

         sent.Messages.Last().Content.Should().EndWith(ReplyLengthPolicy.TurnReminder(ReplyLength.Balanced));
         sent.Messages.Last().Content.Should().Contain("2 to 4 sentences in the whole reply");
      }

      // STAKE: a player who never touched the setting gets exactly the request he always got.
      [Test]
      public async Task GIVEN_the_shipped_length_WHEN_a_line_is_sent_THEN_no_length_note_rides_on_it()
      {
         (LlmRequest sent, _) = await Send(ReplyLength.Full);

         ReplyLengthPolicy.TurnReminder(ReplyLength.Full).Should().BeNull();
         sent.Messages.Last().Content.Should().Be(PlayerLine);
      }

      // STAKE: Coffee, "extra long when flirting or intimacy": the licence for rich description must name the
      // chosen length, or it wins over it.
      [Test]
      public void GIVEN_short_replies_and_an_intimate_scene_WHEN_built_THEN_the_rich_licence_stays_within_the_length()
      {
         IntimatePrompt(ReplyLength.Short).Should().Contain("DESCRIBE THE BODY AS A NOVEL WOULD").And.Contain("RICH, NOT LONG")
                                          .And.Contain("An intimate beat still fits in 1 to 3 sentences");
         IntimatePrompt(ReplyLength.Balanced).Should().Contain("An intimate beat fits in 2 to 6 sentences");
      }

      // STAKE: at the shipped length the intimate licence reads exactly as before.
      [Test]
      public void GIVEN_the_shipped_length_and_an_intimate_scene_WHEN_built_THEN_the_licence_is_unbounded_as_before()
      {
         IntimatePrompt(ReplyLength.Full).Should().Contain("DESCRIBE THE BODY AS A NOVEL WOULD").And.NotContain("RICH, NOT LONG");
      }

      private const string PlayerLine = "\"Tell me about your father.\"";

      private static async Task<(LlmRequest Sent, ChatSession Session)> Send(ReplyLength length)
      {
         var client = new CapturingClient();
         var service = new NpcChatService(client, new SectionResponseParser(), new PromptBuilder {ReplyLength = length});
         var session = new ChatSession();
         await service.ChatAsync(Npc(), new WorldState {CurrentDay = 10}, session, PlayerLine, new EncounterContext());

         return (client.Last, session);
      }

      private static string IntimatePrompt(ReplyLength length)
      {
         var npc = new NpcProfile {Id = "npc_test", Name = "Test Lord", Faction = "Vlandia", Clan = "dey Meroc",
                                   Romantic = new RomanticProfile {Orientation = SexualOrientation.Bisexual}};

         return new PromptBuilder {AdultLevel = AdultContentLevel.Explicit, ReplyLength = length}
            .BuildSystemPrompt(npc, new WorldState {CurrentDay = 10}, new EncounterContext());
      }

      private sealed class CapturingClient : ILlmClient
      {
         public LlmRequest Last { get; private set; } = null!;

         public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken ct = default)
         {
            // A copy: the request carries the live session list, which the reply then grows.
            Last = new LlmRequest {SystemPrompt = request.SystemPrompt, Messages = request.Messages.ToList(), Parameters = request.Parameters};

            return Task.FromResult(new LlmResponse {Content = "[DIALOGUE]\nAye.", IsSuccess = true});
         }
      }
   }
}

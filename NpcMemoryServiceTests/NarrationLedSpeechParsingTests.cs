// whiskeypatt (Discord 04/12/2026, DeepSeek V4.1 Flash, v2.9.0): "only the narrator shows". The prompt asks an opening
// turn to put its [NARRATION] first; a model that then forgot the [DIALOGUE] tag wrote its speech after the closed
// narration, and the parser kept only the text BEFORE the first tag (nothing), so the NPC said nothing on screen.

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Parsing;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class NarrationLedSpeechParsingTests
   {
      private SectionResponseParser _parser = null!;

      [SetUp]
      public void SetUp() => _parser = new SectionResponseParser();

      [Test]
      public void GIVEN_a_leading_narration_and_untagged_speech_after_it_WHEN_parsed_THEN_the_speech_is_the_dialogue()
      {
         const string raw = "[NARRATION]\nRain drums on the tavern shutters.\n[/NARRATION]\n\n" +
                            "\"You took your time,\" Suna says, setting down her cup.";

         ParsedResponse parsed = _parser.Parse(raw);

         parsed.Dialogue.Should().Be("\"You took your time,\" Suna says, setting down her cup.");
         parsed.Narration.Should().Be("Rain drums on the tavern shutters.");
         parsed.NarrationBeforeDialogue.Should().BeTrue();
      }

      [Test]
      public void GIVEN_untagged_speech_after_the_narration_and_a_later_block_WHEN_parsed_THEN_the_speech_stops_at_the_block()
      {
         const string raw = "[NARRATION]\nThe fire cracks.\n[/NARRATION]\nSit, then.\n[MEMORY]\nm3\n[/MEMORY]";

         ParsedResponse parsed = _parser.Parse(raw);

         parsed.Dialogue.Should().Be("Sit, then.");
      }

      [Test]
      public void GIVEN_a_narration_alone_WHEN_parsed_THEN_the_dialogue_stays_empty()
      {
         const string raw = "[NARRATION]\nShe says nothing, only watches the door.\n[/NARRATION]";

         ParsedResponse parsed = _parser.Parse(raw);

         parsed.Dialogue.Should().BeEmpty();
         parsed.Narration.Should().Contain("only watches the door");
      }

      // The taught shape is untouched: a tagged [DIALOGUE] after the narration is read as before.
      [Test]
      public void GIVEN_a_tagged_dialogue_after_the_narration_WHEN_parsed_THEN_only_the_tagged_speech_is_the_dialogue()
      {
         const string raw = "[NARRATION]\nThe fire cracks.\n[/NARRATION]\n[DIALOGUE]\nSit.\n[/DIALOGUE]";

         ParsedResponse parsed = _parser.Parse(raw);

         parsed.Dialogue.Should().Be("Sit.");
      }

      // Speech written BEFORE the narration with no tag was already kept; it still is, and the narration follows it.
      [Test]
      public void GIVEN_untagged_speech_before_the_narration_WHEN_parsed_THEN_it_is_kept_and_the_narration_does_not_lead()
      {
         const string raw = "Sit, then.\n[NARRATION]\nThe fire cracks.\n[/NARRATION]";

         ParsedResponse parsed = _parser.Parse(raw);

         parsed.Dialogue.Should().Be("Sit, then.");
         parsed.NarrationBeforeDialogue.Should().BeFalse();
      }
   }
}

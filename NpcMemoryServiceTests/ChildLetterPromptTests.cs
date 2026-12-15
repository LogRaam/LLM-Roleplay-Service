// Code written by Gabriel Mailhot, 14/12/2026.
// The letters a mother who holds the player dear writes about their child. whiskeypatt (Discord, 12/12/2026): "So a NPC gave
// birth to our kid, she didnt mention anything about being pregnant. Theres a high regard and max attraction between us. Out
// of the blue she sends a letter 'our son thrives, pay 750 for upkeep'". Gabriel (14/12/2026): a letter asking for money
// breaks the secret, so she first tells him of the child, born or on the way; and a mother who holds him dear asks for help
// with no fixed sum ("je vais m'occuper d'elever notre fils.. un montant d'argent m'aiderait beaucoup a assurer sa
// protection"). If this regresses, the help letter names a figure like a creditor, the pregnancy letter names an unborn
// child, or an old save reads its letters under the wrong reason.

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class ChildLetterPromptTests
   {
      private static NpcProfile Mother() => new() {Id = "lidia", Name = "Lidia", Faction = "Vlandia", Clan = "dey Fortes"};

      // STAKE: the loving mother's letter reads like the 750 bill it replaces.
      [Test]
      public void GIVEN_a_help_request_WHEN_its_letter_is_written_THEN_it_names_no_sum_and_makes_no_demand()
      {
         string prompt = LetterPromptBuilder.BuildInitialLetterMessage(Mother(), LetterReason.ChildHelpRequest, "Illegitimate birth.", "Gabriel");

         prompt.Should().Contain("Name NO sum, set no deadline and make no demand");
         prompt.Should().NotContain("Be specific about what you need");
      }

      // STAKE: she names or sexes a child not yet born, or asks for money before he knows of it.
      [Test]
      public void GIVEN_a_pregnancy_announcement_WHEN_its_letter_is_written_THEN_the_unborn_child_has_no_name_and_nothing_is_asked()
      {
         string prompt = LetterPromptBuilder.BuildInitialLetterMessage(Mother(), LetterReason.PregnancyAnnouncement, "", "Gabriel");

         prompt.Should().Contain("give it no name and no sex");
         prompt.Should().Contain("Ask him for nothing in this letter");
      }

      // STAKE: a LetterReason is saved as its ordinal; the new ones must follow the last before them.
      [Test]
      public void GIVEN_the_two_child_letter_reasons_WHEN_their_ordinals_are_read_THEN_they_follow_the_tournament_admirer()
      {
         ((int) LetterReason.PregnancyAnnouncement).Should().Be((int) LetterReason.TournamentAdmirer + 1);
         ((int) LetterReason.ChildHelpRequest).Should().Be((int) LetterReason.TournamentAdmirer + 2);
      }
   }
}

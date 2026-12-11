// Code written by Gabriel Mailhot, 10/12/2026.
// The tournament letters: on a win, a rival writes and an admirer may too (Gabriel, 10/12/2026: "il faut alimenter la
// competition... Mais j'ajouterais aussi une lettre d'un ou d'une admiratrice qui pourrait etre seduite par le succes et
// la visibilite du joueur. Donc 1 lettre et potentiellement deux."). If this regresses, the admirer writes as a rival or
// ignores how far the Context lets them go, the rival letter forgets it is a competition, or an old save reads its
// letters under the wrong reason.

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class TournamentAdmirerLetterPromptTests
   {
      private static NpcProfile Lady() => new() {Id = "lady", Name = "Lady Test", Faction = "Vlandia", Clan = "dey Meroc"};

      // STAKE: the admirer is taken by the win, writes as an admirer and keeps to the boldness the Context allows.
      [Test]
      public void GIVEN_an_admirer_letter_WHEN_it_is_written_THEN_it_admires_and_follows_how_far_the_context_allows()
      {
         string prompt = LetterPromptBuilder.BuildInitialLetterMessage(Lady(), LetterReason.TournamentAdmirer, "Keep it courteous and chaste.", "Fercread");

         prompt.Should().Contain("You are not their rival: you write as an admirer");
         prompt.Should().Contain("says how far you may go, and you follow it exactly");
         prompt.Should().Contain("Keep it courteous and chaste.");
      }

      // STAKE: Gabriel: "C'est un sport de competition." The rival letter writes as a competitor who means to meet again.
      [Test]
      public void GIVEN_a_rival_letter_WHEN_it_is_written_THEN_it_is_a_competitor_s_letter()
      {
         string prompt = LetterPromptBuilder.BuildInitialLetterMessage(Lady(), LetterReason.TournamentResult, "The player bested you in the final.", "Fercread");

         prompt.Should().Contain("you are their rival in the lists");
         prompt.Should().Contain("as a competitor who means to meet them again");
      }

      // STAKE: a LetterReason is saved as its ordinal; the new one must follow the last before it.
      [Test]
      public void GIVEN_the_admirer_reason_WHEN_its_ordinal_is_read_THEN_it_follows_the_love_confession()
      {
         ((int) LetterReason.TournamentAdmirer).Should().Be((int) LetterReason.LoveConfession + 1);
      }
   }
}

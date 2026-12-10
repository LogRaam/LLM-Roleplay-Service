// Code written by Gabriel Mailhot, 09/12/2026.
// A letter that invites the player somewhere (Modslave, Discord 09/12/2026): "most of the time the AI character is like
// 'Come to Lycaron and see me' and then I run halfway across the map [...] and they're stuck on 'patrol' at Onira". A lord
// does not wait. So when the writer's whereabouts IS known, the letter must ground it there AND tell the writer, in its own
// words, that it may have moved on by the time the letter lands: seek me near here, I may be elsewhere, never a fixed day.
// When the whereabouts is NOT known, the old guard against naming any place still stands, with no such caveat (there is no
// place to look near). These pin that the caveat rides with a known place and not with an unknown one.

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class LetterWhereaboutsPromptTests
   {
      private static NpcProfile Npc() => new() {Id = "npc_test", Name = "Ira", Faction = "Battania", Clan = "Fen Duran"};

      private static string LetterWith(string? whereabouts)
         => LetterPromptBuilder.BuildInitialLetterMessage(Npc(), LetterReason.StandingAim, "What you want: to see the player.", "Gabriel", whereabouts);

      // STAKE: a writer on the march near a place grounds the letter there, and is told it may have moved on, so an honest
      // "seek me near here" replaces "come to Lycaron" when the writer is no longer at Lycaron.
      [Test]
      public void GIVEN_a_known_whereabouts_WHEN_the_letter_is_built_THEN_it_grounds_the_place_and_warns_it_may_have_moved()
      {
         string prompt = LetterWith("in the field near Lycaron, on the march with your own retinue");

         prompt.Should().Contain("in the field near Lycaron, on the march with your own retinue");
         prompt.Should().Contain("may well have moved on");
         prompt.Should().Contain("look nearby");
         prompt.Should().Contain("never promise to wait or name a day");
      }

      // STAKE: with no known whereabouts there is no place to look near, so the old guard against naming any place stands and
      // the may-move caveat does NOT appear (it would invite the writer to send the player chasing a place it never named).
      [Test]
      public void GIVEN_no_known_whereabouts_WHEN_the_letter_is_built_THEN_the_old_guard_stands_and_no_move_caveat_is_added()
      {
         string prompt = LetterWith(null);

         prompt.Should().Contain("Do NOT state or assume a specific place");
         prompt.Should().NotContain("may well have moved on");
      }
   }
}

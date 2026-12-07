// Code written by Gabriel Mailhot, 06/12/2026.
// The scene sheet (the observations of Calradia Remembers 3.0.0; Gabriel 06/12/2026: the scene "composee d'avance comme on
// le fait avec un Tale", and "tout envoye ne coute pas cher si on pense au CACHE"). The host draws what the place holds when
// the scene opens and hands every character the same closed list.
//
// These tests pin the section. If they are wrong: a conversation without a sheet sees its prompt move (and the golden
// prompts with it), or the sheet lands below the cache marker and costs the cache on every turn.

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class SceneSheetPromptTests
   {
      private const string Sheet = "WHAT THIS PLACE HOLDS (decided by the game): these objects, and nothing else of use.\n- a loose rock, within reach";

      private static NpcProfile Npc() => new() {Id = "lord_test", Name = "Alympia", Faction = "Empire", Clan = "Pethros"};

      private static string Prompt(EncounterContext ctx)
         => new PromptBuilder {AdultLevel = AdultContentLevel.Mature, PlayerName = "Arwa"}
           .BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 50}, ctx);

      // STAKE: the default must not move. A conversation with no sheet, or a blank one, writes the very same prompt.
      [Test]
      public void GIVEN_no_sheet_or_a_blank_one_WHEN_the_prompt_is_built_THEN_it_is_the_same_as_without()
      {
         string bare = Prompt(new EncounterContext());

         Prompt(new EncounterContext {SceneSheet = "  "}).Should().Be(bare);
      }

      // STAKE: the sheet is the same on every turn, so it must sit above the marker the cache is split on.
      [Test]
      public void GIVEN_a_sheet_WHEN_the_prompt_is_built_THEN_it_is_written_word_for_word_above_the_marker()
      {
         string prompt = Prompt(new EncounterContext {SceneSheet = Sheet}).Replace("\r\n", "\n");

         prompt.Should().Contain(Sheet + "\n");
         prompt.IndexOf("WHAT THIS PLACE HOLDS").Should().BeLessThan(prompt.IndexOf("CURRENT ENCOUNTER"));
      }
   }
}

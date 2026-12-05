// Code written by Gabriel Mailhot, 04/12/2026.
// HouseInNamePolicy tells when the player's name already ends with their house, so the prompt does not set the house beside
// it a second time. whiskeypatt (Discord, 01-04/12/2026) was called "Drake Ashborne Ashborne", then "Drake Ashborne
// Ashborne Ashborne Ashborne": his hero's name carried the family name his clan also bears. If the rule is wrong, the
// doubling stays, or a house that only begins like a name ("Ashborneson") is wrongly dropped.

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class HouseInNamePolicyTests
   {
      // STAKE: the report itself, a family name typed into the hero's name and borne by his clan.
      [TestCase("Drake Ashborne", "Ashborne")]
      [TestCase("Drake ashborne ", " Ashborne")]
      [TestCase("Ylva Ash-Borne", "Borne")]
      [TestCase("Ashborne", "Ashborne")]
      public void GIVEN_a_name_ending_with_the_house_WHEN_judged_THEN_it_carries_it(string name, string house)
         => HouseInNamePolicy.NameCarriesHouse(name, house).Should().BeTrue();

      // STAKE: an ordinary name and house ("Luichan" of "Fen Company"), or a word that only ends like the house, keeps its house.
      [TestCase("Luichan", "Fen Company")]
      [TestCase("Erik Ashborneson", "son")]
      [TestCase("Drake", "")]
      [TestCase("", "Ashborne")]
      public void GIVEN_a_name_without_the_house_as_a_word_WHEN_judged_THEN_it_does_not_carry_it(string name, string house)
         => HouseInNamePolicy.NameCarriesHouse(name, house).Should().BeFalse();

      // STAKE: the prompt the model reads tells it the house is already in the name, so it does not join the two.
      [Test]
      public void GIVEN_a_player_whose_name_ends_with_the_clan_WHEN_the_prompt_is_built_THEN_the_clan_line_forbids_repeating_it()
      {
         string prompt = Build("Drake Ashborne", "Ashborne");

         prompt.Should().Contain("Clan: Ashborne (already the last word of their name: never repeat it after the name)");
      }

      // STAKE: a player whose clan is not in his name sees the plain line, as before.
      [Test]
      public void GIVEN_a_player_whose_name_does_not_carry_the_clan_WHEN_the_prompt_is_built_THEN_the_clan_line_is_plain()
      {
         string prompt = Build("Drake", "Ashborne");

         prompt.Should().Contain("Clan: Ashborne" + System.Environment.NewLine).And.NotContain("already the last word");
      }

      private static string Build(string playerName, string clan)
         => new PromptBuilder {PlayerName = playerName, PlayerClanName = clan}.BuildSystemPrompt(
            new NpcProfile {Id = "npc_test", Name = "Test Lord", Faction = "Vlandia", Clan = "dey Meroc"}, new WorldState {CurrentDay = 10},
            new EncounterContext {LeanLevel = LeanPromptLevel.Full});
   }
}

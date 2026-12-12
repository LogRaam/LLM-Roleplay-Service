// Code written by Gabriel Mailhot, 12/12/2026.
// Two things a character writing or speaking to the player did not have, both from Dutch [CHIM]'s report (Discord,
// 10/12/2026) on letters:
//   "NPCs should, when writing a letter, reference the last letter + most notable ingame data about PC so they don't seem
//   stuck in the past (eg I became an Archon but NPC still thinks me a mercenary)".
// The STATION line tells a character who knows the player who the player is today (crown, oath or contract, the holdings
// of their house), in THE PLAYER, for a talk and a letter alike. The CORRESPONDENCE block puts the latest letters of the
// exchange under a letter's instruction, so a letter goes on from the last one instead of from a year-old memory. If the
// station is missing the character writes to the mercenary they once met; if the letters are shown without the rule
// against repeating them, the model copies its own letters ("each response he gave felt like 'I am not a fish'").

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class PlayerStationAndCorrespondenceTests
   {
      // STAKE: Dutch's report. A ruler must be told as a ruler, with the realm's own title, or the lord writes to the
      // mercenary he remembers.
      [Test]
      public void GIVEN_a_player_who_rules_a_realm_WHEN_their_station_is_said_THEN_the_realm_and_its_title_are_named()
      {
         PlayerStationNote.Line(new PlayerStationFacts {RuledRealmName = "Western Empire", RulerTitle = "Archon", ClanTier = 5, Towns = 3, Castles = 2})
                          .Should().Be("Their station today: they rule Western Empire as its Archon; their house is of great standing, holding 3 towns and 2 castles.");
      }

      // STAKE: a hired house is not a sworn one (the vassal/liege pair shipped inverted once): the contract is said as a
      // contract, and a landless house as landless.
      [Test]
      public void GIVEN_a_mercenary_without_land_WHEN_their_station_is_said_THEN_the_contract_and_no_holdings_are_named()
      {
         PlayerStationNote.Line(new PlayerStationFacts {ServedRealmName = "Vlandia", IsMercenary = true, ClanTier = 1})
                          .Should().Be("Their station today: they fight for Vlandia as mercenaries, for pay and not by oath; their house is of minor standing, holding no town or castle.");
      }

      // STAKE: a house serving no realm must be said to serve none, never left for the model to fill in.
      [Test]
      public void GIVEN_a_house_sworn_to_no_realm_WHEN_their_station_is_said_THEN_it_says_so()
      {
         PlayerStationNote.Line(new PlayerStationFacts {ClanTier = 2, Towns = 1})
                          .Should().Contain("they are sworn to no realm").And.Contain("holding 1 town");
      }

      // STAKE: the character who knows the player reads the station in THE PLAYER, with the rule that an older memory
      // is older news.
      [Test]
      public void GIVEN_a_character_who_knows_the_player_WHEN_the_prompt_is_built_THEN_the_station_and_the_older_news_rule_are_in_it()
      {
         string prompt = Build(new EncounterContext {LeanLevel = LeanPromptLevel.Full, PlayerStation = Ruler()});

         prompt.Should().Contain("they rule Western Empire as its Archon");
         prompt.Should().Contain(PlayerStationNote.OlderNews);
      }

      // STAKE: a stranger the name is news to learns only what the fame line gives, not the player's whole station. (The
      // host goes further: it sets the station only for one who knows the player in person.)
      [Test]
      public void GIVEN_a_stranger_who_never_heard_the_name_WHEN_the_prompt_is_built_THEN_the_station_is_not_given()
      {
         string prompt = Build(new EncounterContext {LeanLevel = LeanPromptLevel.Full, PlayerStation = Ruler(), PlayerNameIsNewsToSpeaker = true});

         prompt.Should().NotContain("Their station today");
      }

      // STAKE: on a small model the fact stays (it is the fix), the reading that goes with it is dropped for the budget.
      [Test]
      public void GIVEN_a_compact_prompt_WHEN_built_THEN_the_station_stays_and_its_reading_goes()
      {
         string prompt = Build(new EncounterContext {LeanLevel = LeanPromptLevel.Lean, PlayerStation = Ruler()});

         prompt.Should().Contain("Their station today");
         prompt.Should().NotContain(PlayerStationNote.OlderNews);
      }

      // STAKE: Dutch's mixed letters. The latest letters sit right under the instruction's heading, with the rule never to
      // say again what was said ("each response he gave felt like 'I am not a fish'").
      [Test]
      public void GIVEN_letters_before_this_one_WHEN_the_letter_is_asked_for_THEN_they_come_first_with_the_rule_against_repeating()
      {
         string message = LetterPromptBuilder.BuildInitialLetterMessage(Writer(), LetterReason.RomanticCorrespondence, "", "Aldric");
         string with = LetterPromptBuilder.WithCorrespondence(message, "- Summer 3, 1084: you wrote: \"I miss you.\"", "Aldric");

         with.Should().StartWith("[LETTER GENERATION");
         with.Should().Contain("YOUR LATEST LETTERS WITH Aldric");
         with.Should().Contain("you wrote: \"I miss you.\"");
         with.Should().Contain("never say again what you already wrote");
         with.IndexOf("YOUR LATEST LETTERS", System.StringComparison.Ordinal).Should().BeLessThan(with.IndexOf("Occasion:", System.StringComparison.Ordinal));
      }

      // STAKE: a first letter, or a thread the host could not read, leaves the message exactly as it was.
      [Test]
      public void GIVEN_no_letters_before_this_one_WHEN_the_letter_is_asked_for_THEN_the_message_is_unchanged()
      {
         string message = LetterPromptBuilder.BuildInitialLetterMessage(Writer(), LetterReason.RomanticCorrespondence, "", "Aldric");

         LetterPromptBuilder.WithCorrespondence(message, null, "Aldric").Should().Be(message);
         LetterPromptBuilder.WithCorrespondence(message, "  ", "Aldric").Should().Be(message);
      }

      #region helpers

      private static PlayerStationFacts Ruler() => new() {RuledRealmName = "Western Empire", RulerTitle = "Archon", ClanTier = 5, Towns = 3, Castles = 2};

      private static NpcProfile Writer() => new() {Id = "npc_test", Name = "Susada", Faction = "Empire", Clan = "Osticos", Age = 40};

      private static string Build(EncounterContext context)
      {
         var builder = new PromptBuilder {PlayerName = "Aldric", PlayerClanName = "Thais", PlayerIsFemale = false};

         return builder.BuildSystemPrompt(Writer(), new WorldState {CurrentDay = 10}, context);
      }

      #endregion
   }
}

// Code written by Gabriel Mailhot, 26/11/2026.
// The identity line names a character's people when the host gives a race noun. CatWithFourEyes (Discord, 26/11/2026):
// overhaul mods with non-human races (LOTR, GoT, Forgotten Realms) saw every character called a man or a woman; Gabriel
// (26/11/2026) chose a race file on the mod side, which hands its noun over as EncounterContext.NpcKindNoun. If this is
// wrong, an elf reads "an elf woman" in its appearance and "a woman" in the line that says who it is.

#region

using System.Collections.Generic;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class RaceKindNounTests
   {
      private static string Build(EncounterContext context) =>
         new PromptBuilder {AdultLevel = AdultContentLevel.Off}
            .BuildSystemPrompt(new NpcProfile {Id = "npc_test", Name = "Test Lady", Faction = "Vlandia", Clan = "dey Meroc", IsFemale = true, Age = 30}, new WorldState {CurrentDay = 10}, context);

      // STAKE: the elf the appearance names must be an elf in the line that says who she is.
      [Test]
      public void GIVEN_a_race_noun_WHEN_building_THEN_the_identity_line_names_the_people_with_its_article()
      {
         Build(new EncounterContext {NpcKindNoun = "elf woman"}).Should().Contain("YOU ARE TEST LADY, an elf woman of 30 years");
      }

      // STAKE: a stock game hands no race noun; the line must read exactly as before.
      [Test]
      public void GIVEN_no_race_noun_WHEN_building_THEN_the_identity_line_says_woman_as_before()
      {
         Build(new EncounterContext()).Should().Contain("YOU ARE TEST LADY, a woman of 30 years");
      }

      // STAKE (2.9.0 left these saying man/woman): an elf witness named an elf, not "a woman", in the list of who is present;
      // a witness the host names no people for reads as before.
      [Test]
      public void GIVEN_a_witness_with_a_race_noun_WHEN_building_THEN_the_witness_line_names_the_people()
      {
         string prompt = Build(new EncounterContext {
            Witnesses = new List<WitnessEntry> {
               new() {Name = "Aelin", HeroStringId = "w_elf", RelationToNpc = "a guest", IsFemale = true},
               new() {Name = "Borin", HeroStringId = "w_man", RelationToNpc = "a guest", IsFemale = false}
            },
            WitnessKindNouns = new Dictionary<string, string> {["w_elf"] = "elf woman"}
         });

         prompt.Should().Contain("- Aelin, an elf woman (").And.Contain("- Borin, a man (");
      }

      // STAKE: a player's own text that says {{char_gender}} or {{user_gender}} must not call the elf a woman.
      [Test]
      public void GIVEN_race_nouns_WHEN_a_text_uses_the_gender_variables_THEN_they_say_the_people()
      {
         string prompt = new PromptBuilder {AdultLevel = AdultContentLevel.Off, PlayerIsFemale = false}
            .BuildSystemPrompt(new NpcProfile {Id = "npc_test", Name = "Test Lady", Faction = "Vlandia", Clan = "dey Meroc", IsFemale = true, Age = 30},
                               new WorldState {CurrentDay = 10},
                               new EncounterContext {
                                  NpcKindNoun = "elf woman", PlayerKindNoun = "dwarf man",
                                  PromptTexts = new Dictionary<string, PromptSectionText> {["identity"] = new() {Text = "GENDERS: {{char_gender}} / {{user_gender}}"}}
                               });

         prompt.Should().Contain("GENDERS: elf woman / dwarf man");
      }

      // STAKE: the council roster and the floor judge's room name the people too, else the elf is "a woman" at the table.
      [Test]
      public void GIVEN_a_race_noun_WHEN_the_council_and_the_floor_judge_list_the_room_THEN_they_name_the_people()
      {
         CouncilPromptBuilder.Build(new CouncilPromptInput {
            Roster = new List<CouncilMemberInput> {new() {Name = "Aelin", IsFemale = true, KindNoun = "elf woman"}, new() {Name = "Borin"}}
         }).Should().Contain("- Aelin, an elf woman:").And.Contain("- Borin, a man:");

         FloorJudge.StablePrompt(new FloorJudgeListener {
            Name = "Borin", Room = new List<FloorJudgePresence> {new() {Name = "Aelin", Station = "a guest", IsFemale = true, KindNoun = "elf woman"}}
         }).Should().Contain("- Aelin: an elf woman, a guest");
      }
   }
}

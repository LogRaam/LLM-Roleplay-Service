// Code written by Gabriel Mailhot, 13/12/2026.
// Whose word sends a witness out. Coffee (Discord, 13/12/2026): "I want to talk but without a certain person. Instead of
// asking for private and re-inviting someone, perhaps we can ask an npc to leave." Gabriel (13/12/2026): asked in the chat,
// "c'est plutot le jeu de pouvoir qui doit determiner comment ca se passe": a man under the main character's orders is sent
// out by the main character, and the player's own companion leaves only if the player decides. If these break, a lord sends
// the player's companion away on his own say, or a peer obeys a request no one had the standing to make.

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
   public class WitnessAuthorityPromptTests
   {
      private static NpcProfile Npc() => new() {Id = "npc_test", Name = "Count Aldric", Faction = "Vlandia", Clan = "Aldric"};

      private static string Build(EncounterContext context) => new PromptBuilder().BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10}, context);

      private static WitnessEntry Witness(string id, string name, string role, bool companion = false)
         => new() {Name = name, HeroStringId = id, RelationToNpc = role, IsPlayerCompanion = companion, IsFemale = false};

      private static EncounterContext Room(LeanPromptLevel lean, IReadOnlyDictionary<string, WitnessAuthority> authorities, params WitnessEntry[] witnesses)
         => new() {LeanLevel = lean, Witnesses = new List<WitnessEntry>(witnesses), WitnessAuthorities = authorities};

      private static readonly Dictionary<string, WitnessAuthority> ThreeKinds = new() {
         ["oros"] = WitnessAuthority.AnswersToYou, ["halla"] = WitnessAuthority.AnswersToThePlayer, ["boyd"] = WitnessAuthority.AnswersToNoOneHere
      };

      // STAKE: the count must know, before he writes, that Oros is his to send out and Halla is not; otherwise he either
      // refuses a dismissal that is his to grant or orders the player's own people about.
      [Test]
      public void GIVEN_a_vassal_a_companion_and_a_peer_WHEN_the_prompt_is_built_THEN_each_line_says_whose_word_sends_them_out()
      {
         string prompt = Build(Room(LeanPromptLevel.Full, ThreeKinds,
            Witness("oros", "Sir Oros", "your vassal"), Witness("halla", "Halla", "the player's companion", true), Witness("boyd", "Lord Boyd", "a lord of another house")));

         prompt.Should().Contain("- Sir Oros, a man (your vassal; answers to you)");
         prompt.Should().Contain("- Halla, a man (the player's companion; answers to the player)");
         prompt.Should().Contain("- Lord Boyd, a man (a lord of another house; answers to no one here)");
      }

      // STAKE: the lines alone do not say what follows from them; a model told only "answers to the player" may still send
      // the companion out itself. The rule says the player decides, and that the count decides for his own man.
      [Test]
      public void GIVEN_a_stated_authority_WHEN_built_THEN_the_rule_says_the_players_people_leave_only_at_the_players_word()
      {
         string prompt = Build(Room(LeanPromptLevel.Full, ThreeKinds, Witness("halla", "Halla", "the player's companion", true)));

         prompt.Should().Contain("WHO SENDS WHOM OUT:");
         prompt.Should().Contain("only at the player's word, never at yours: if you want them gone, ask the player");
         prompt.Should().Contain("you decide, and if you agree you send them out yourself");
      }

      // STAKE: small models play the same rooms; the rule must not be the first thing Compact drops.
      [Test]
      public void GIVEN_compact_mode_WHEN_built_THEN_the_lines_and_the_rule_are_kept()
      {
         string prompt = Build(Room(LeanPromptLevel.Lean, ThreeKinds, Witness("oros", "Sir Oros", "your vassal")));

         prompt.Should().Contain("(your vassal; answers to you)");
         prompt.Should().Contain("WHO SENDS WHOM OUT:");
         prompt.Should().Contain("the player's only at the player's word, so ask the player");
      }

      // STAKE: a host that states nothing (an older host, a flavour witness) must get the prompt it always had, word for word.
      [Test]
      public void GIVEN_no_authority_stated_WHEN_built_THEN_neither_the_clause_nor_the_rule_appears()
      {
         string prompt = Build(Room(LeanPromptLevel.Full, null, Witness("oros", "Sir Oros", "your vassal")));

         prompt.Should().Contain("- Sir Oros, a man (your vassal)");
         prompt.Should().NotContain("answers to");
         prompt.Should().NotContain("WHO SENDS WHOM OUT:");
      }

      // STAKE: a prisoner the player brought cannot leave at all; telling the model whose word sends them out would invite a
      // departure the scene forbids.
      [Test]
      public void GIVEN_a_brought_prisoner_WHEN_an_authority_is_stated_for_them_THEN_no_clause_is_printed_for_them()
      {
         var prisoner = new WitnessEntry {Name = "Doran", HeroStringId = "doran", RelationToNpc = "another of the player's prisoners", IsBroughtCaptive = true};

         string prompt = Build(Room(LeanPromptLevel.Full, new Dictionary<string, WitnessAuthority> {["doran"] = WitnessAuthority.AnswersToThePlayer}, prisoner));

         prompt.Should().NotContain("answers to the player");
         prompt.Should().NotContain("WHO SENDS WHOM OUT:");
      }

      // STAKE: at a council every seat was invited to speak; sending one out is not what the table is for.
      [Test]
      public void GIVEN_a_council_turn_WHEN_an_authority_is_stated_THEN_nothing_is_printed()
      {
         EncounterContext council = Room(LeanPromptLevel.Full, ThreeKinds, Witness("oros", "Sir Oros", "your vassal"));
         council = new EncounterContext {LeanLevel = council.LeanLevel, Witnesses = council.Witnesses, WitnessAuthorities = ThreeKinds, IsRoundTableTurn = true};

         string prompt = Build(council);

         prompt.Should().NotContain("answers to you");
         prompt.Should().NotContain("WHO SENDS WHOM OUT:");
      }
   }
}

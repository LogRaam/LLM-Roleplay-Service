// Code written by Gabriel Mailhot, 03/12/2026.
// What this pins: an NPC who wants the MARRIED player (the Temptation pillar, the mirror of Stolen Love) is told what she
// is after, how she goes about it, and that she looks for openings all through the conversation, not only once.
//
// Gabriel 03/12/2026, after the Brenna showcase: "un NPC qui veut le joueur peut trouver des opportunites pour orienter la
// conversation vers ses objectifs", and "une femme ouverte a la polygamie voudra etre une seconde ou meme une tierce femme
// dans la vie du joueur. Mais une femme qui n'est pas ouverte a la polygamie preferera un amant cache.. et eventuellement
// elle souhaitera que le joueur la choisisse elle plutot que l'autre." The host decides goal and tactic once per
// conversation (TemptationIntentPolicy), so the section sits in the cached prefix. If these fail, either a temptress never
// takes her chances, or every NPC who has no such desire hears one, or she lies about the spouse (NPCs never lie), or a
// plain refusal from the player is ignored.

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class TemptationPromptTests
   {
      private const string Heading = "WHAT YOU WANT OF THE PLAYER";
      private const string Spouse = "Ingrith";

      private static string Prompt(EncounterContext context)
         => LeanRealPromptBudgetTests.RealBuilder().BuildSystemPrompt(LeanRealPromptBudgetTests.Npc(), new WorldState {CurrentDay = 10}, context);

      private static EncounterContext Tempting(TemptationGoal goal = TemptationGoal.HiddenLover, TemptationTactic tactic = TemptationTactic.Intimacy,
         LeanPromptLevel lean = LeanPromptLevel.Full, string? spouse = Spouse) => new() {
         TemptationGoal = goal, TemptationTactic = tactic, LeanLevel = lean, PlayerSpouseName = spouse
      };

      // STAKE: the whole increment. An NPC who wants the married player knows it, knows whom they married, and does not
      // pretend otherwise.
      [Test]
      public void GIVEN_an_npc_who_wants_the_married_player_WHEN_her_prompt_is_built_THEN_she_knows_her_desire_and_the_spouse()
      {
         string p = Prompt(Tempting());

         p.Should().Contain(Heading);
         p.Should().Contain($"you know they are married to {Spouse}");
      }

      // STAKE: Gabriel 03/12, "pas forcement uniquement au depart du joueur": she takes her openings all through the talk,
      // yet never forces it into every line (the repetition tashmetu feared for aims).
      [Test]
      public void GIVEN_a_temptress_WHEN_built_THEN_she_looks_for_openings_throughout_but_never_in_every_line()
      {
         string p = Prompt(Tempting());

         p.Should().Contain("Look for your openings and take them");
         p.Should().Contain("Never force it into every line.");
      }

      // STAKE: Gabriel 03/12, "une femme ouverte a la polygamie voudra etre une seconde ou meme une tierce femme": the
      // consort goal is to stand beside the spouse, not to drive them out.
      [Test]
      public void GIVEN_the_consort_goal_WHEN_built_THEN_she_means_to_stand_beside_the_spouse()
      {
         string p = Prompt(Tempting(goal: TemptationGoal.Consort));

         p.Should().Contain($"a partner beside {Spouse}, a second or even a third");
         p.Should().NotContain("choose you over");
      }

      // STAKE: Gabriel 03/12, "un amant cache.. et eventuellement elle souhaitera que le joueur la choisisse elle": the
      // hidden-lover goal is secret for now and asks, in time, to be chosen.
      [Test]
      public void GIVEN_the_hidden_lover_goal_WHEN_built_THEN_she_wants_a_secret_and_in_time_to_be_chosen()
      {
         string p = Prompt(Tempting(goal: TemptationGoal.HiddenLover));

         p.Should().Contain("in secret for now");
         p.Should().Contain($"choose you over {Spouse}");
      }

      // STAKE: the tactic follows her temperament (Gabriel 03/12, "suivre les traits"): each one reaches the prompt as its
      // own way, so two temptresses do not sound alike.
      [TestCase(TemptationTactic.WhatTheyWouldLose, "weigh what they give up")]
      [TestCase(TemptationTactic.Body, "your nearness and your body")]
      [TestCase(TemptationTactic.Intimacy, "the one who knows them")]
      [TestCase(TemptationTactic.Pride, "sting their pride")]
      public void GIVEN_a_tactic_WHEN_built_THEN_her_way_is_told(TemptationTactic tactic, string expected)
         => Prompt(Tempting(tactic: tactic)).Should().Contain(expected);

      // STAKE: the player's choice is real. A plain refusal holds for the rest of the conversation.
      [Test]
      public void GIVEN_a_temptress_WHEN_built_THEN_a_plain_refusal_holds_for_the_conversation()
         => Prompt(Tempting()).Should().Contain("you do not press again in this conversation");

      // STAKE: NPCs never lie (house rule). She may insinuate about the spouse, never invent a fact about them.
      [Test]
      public void GIVEN_a_temptress_WHEN_built_THEN_she_may_insinuate_but_never_invent_a_fact_about_the_spouse()
         => Prompt(Tempting()).Should().Contain($"never invent a fact about {Spouse}");

      // STAKE: the shipped game is unchanged. An NPC with no temptation decided hears none of it.
      [Test]
      public void GIVEN_no_temptation_WHEN_built_THEN_the_section_is_absent()
         => Prompt(Tempting(goal: TemptationGoal.None)).Should().NotContain(Heading);

      // STAKE: a campaign with romance switched off never hears a word of it, even if a host sent a goal by mistake.
      [Test]
      public void GIVEN_adult_content_off_WHEN_built_THEN_the_section_is_absent()
         => new PromptBuilder().BuildSystemPrompt(LeanRealPromptBudgetTests.Npc(), new WorldState {CurrentDay = 10}, Tempting())
            .Should().NotContain(Heading);

      // STAKE: no spouse name known must not print a blank or "null" where the name goes.
      [Test]
      public void GIVEN_no_spouse_name_WHEN_built_THEN_she_speaks_of_their_spouse()
      {
         string p = Prompt(Tempting(spouse: null));

         p.Should().Contain("married to their spouse");
         p.Should().NotContain("married to .");
      }

      // STAKE: a Lean prompt still carries the desire, the goal, the refusal and the never-lie guard, in one line.
      [Test]
      public void GIVEN_a_lean_prompt_WHEN_built_THEN_one_line_keeps_goal_refusal_and_honesty()
      {
         string p = Prompt(Tempting(lean: LeanPromptLevel.Lean));

         p.Should().Contain("WHAT YOU WANT OF THE PLAYER: you want them for yourself");
         p.Should().Contain("They may refuse you.");
         p.Should().Contain($"Never invent a fact about {Spouse}.");
      }

      // STAKE: the prompt cache. Goal and tactic are fixed for the conversation, so the section must sit before the
      // CURRENT ENCOUNTER marker; after it, it would be resent uncached every turn.
      [Test]
      public void GIVEN_a_temptress_WHEN_built_THEN_the_section_sits_in_the_cached_prefix()
      {
         string p = Prompt(Tempting());

         p.IndexOf(Heading, System.StringComparison.Ordinal).Should().BeLessThan(p.IndexOf(PromptBuilder.EncounterSectionHeading, System.StringComparison.Ordinal));
      }
   }
}

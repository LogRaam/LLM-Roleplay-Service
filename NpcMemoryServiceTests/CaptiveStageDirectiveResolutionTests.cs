// Code written by Gabriel Mailhot, 06/12/2026.
// The captive stage directive used to hand the model contradictory instructions and let it arbitrate: the ordinary
// "act on the prisoner" stage, then a paragraph saying "THIS BEAT OVERRIDES THE STAGE'S 'ACT ON THE PRISONER' ABOVE"
// for the coercion stagings, and five per-purpose ESCALATION tempos followed by "This OVERRIDES any earlier pace
// advice". In the bench the model inverted ForcedOnCompanion (Gabriel 06/12/2026: the captors took the player in front
// of the companion instead of forcing the player onto the companion). The engine knows the staging and whether the
// stage machine runs when it builds the prompt, so it now writes only the instruction that applies.
// These tests pin that resolution: if it breaks, the contradictory pair comes back and the model chooses again.

#region

using System.Text.RegularExpressions;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class CaptiveStageDirectiveResolutionTests
   {
      private static readonly CaptiveSceneStage[] ActStages =
      {
         CaptiveSceneStage.RisingTension, CaptiveSceneStage.Initiate, CaptiveSceneStage.Intensify, CaptiveSceneStage.Climax
      };

      // A fragment of each act stage's own text (the stage headings mix two dash styles, so the body is matched).
      private static string StageBody(CaptiveSceneStage stage) => stage switch
      {
         CaptiveSceneStage.RisingTension => "Circle the prisoner",
         CaptiveSceneStage.Initiate => "begin the physical aggression NOW",
         CaptiveSceneStage.Intensify => "you have ALREADY menaced and begun the act",
         _ => "NOW DEPICT the peak of this act"
      };

      private static string Build(CaptiveSceneSetup setup, CaptiveSceneStage stage, CaptiveSceneIntent intent = CaptiveSceneIntent.PersonalDesire)
      {
         var builder = new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore};
         var context = new EncounterContext {
            Scene = SceneType.Dungeon,
            PlayerStatus = PlayerStatusVsNpc.Captive,
            CaptiveIntent = intent,
            SceneStage = stage,
            CaptiveSetup = setup,
            CaptorAppetite = CaptorAppetite.Sadist,
            CaptiveAbuseTakesOnly = true,
            CaptiveSharedBeat = true,
            LeadCaptorName = "Chief"
         };
         var npc = new NpcProfile {Id = "npc_test", Name = "Test Lord", Faction = "Vlandia", Clan = "dey Meroc"};

         return builder.BuildSystemPrompt(npc, new WorldState {CurrentDay = 10}, context);
      }

      private static int Count(string text, string fragment) => Regex.Matches(text, Regex.Escape(fragment)).Count;

      // STAKE: in a scene where the player is forced onto the companion, a captor told to "begin the physical
      // aggression NOW" on the prisoner, to take the prisoner sexually through his appetite, or to join a shared beat
      // on the prisoner, takes the player himself, and the scene the player chose never happens.
      [Test]
      public void GIVEN_the_prisoner_forced_onto_the_companion_WHEN_an_act_stage_is_built_THEN_only_the_coercion_is_written_for_the_captor()
      {
         foreach (CaptiveSceneStage stage in ActStages)
         {
            string prompt = Build(CaptiveSceneSetup.ForcedOnCompanion, stage);

            prompt.Should().NotContain("OVERRIDES THE STAGE", $"stage {stage}");
            prompt.Should().NotContain(StageBody(stage), $"stage {stage}");
            prompt.Should().NotContain("a SEXUAL taking of the prisoner's body", $"stage {stage}");
            prompt.Should().NotContain("THIS IS A SHARED BEAT", $"stage {stage}");
            prompt.Should().NotContain("THIS IS ABUSE, NOT A GIFT", $"stage {stage}");
            Count(prompt, "THIS FORCED-ON-COMPANION BEAT: you do NOT use the prisoner").Should().Be(1, $"stage {stage}");
            prompt.Should().Contain("HARD LIMIT for EVERY captor", $"stage {stage}: the hard limit is a guard, not a beat");
         }
      }

      // STAKE: in the mirror scene the companion is made to use the player; a captor who keeps the ordinary stage
      // ("DEPICT the peak ... whatever the aggressor's body does") narrates himself as the one taking the player.
      [Test]
      public void GIVEN_the_companion_forced_onto_the_prisoner_WHEN_an_act_stage_is_built_THEN_only_the_coercion_is_written_for_the_captor()
      {
         foreach (CaptiveSceneStage stage in ActStages)
         {
            string prompt = Build(CaptiveSceneSetup.CompanionForcedOnPlayer, stage);

            prompt.Should().NotContain("OVERRIDES THE STAGE", $"stage {stage}");
            prompt.Should().NotContain(StageBody(stage), $"stage {stage}");
            prompt.Should().NotContain("a SEXUAL taking of the prisoner's body", $"stage {stage}");
            Count(prompt, "the COERCION OF THE COMPANION").Should().Be(1, $"stage {stage}");
         }
      }

      // STAKE: the intro, the aftermath and the close keep their own beat (the threat, the come-down, the dismissal),
      // and the captor still has to be told, once, that he does not use the prisoner himself.
      [Test]
      public void GIVEN_a_coercion_staging_WHEN_a_non_act_stage_is_built_THEN_the_stage_text_stays_and_the_coercion_follows_once()
      {
         string intro = Build(CaptiveSceneSetup.ForcedOnCompanion, CaptiveSceneStage.Intro);
         string conclude = Build(CaptiveSceneSetup.CompanionForcedOnPlayer, CaptiveSceneStage.Conclude);

         intro.Should().Contain("INTRO: the prisoner has just been brought before you");
         Count(intro, "THIS FORCED-ON-COMPANION BEAT").Should().Be(1);
         intro.IndexOf("THIS FORCED-ON-COMPANION BEAT", System.StringComparison.Ordinal)
              .Should().BeGreaterThan(intro.IndexOf("INTRO: the prisoner has just been brought", System.StringComparison.Ordinal));
         conclude.Should().Contain("CONCLUDE: the aggression is spent");
         Count(conclude, "the COERCION OF THE COMPANION").Should().Be(1);
      }

      // STAKE: when the band takes the companion and the player must join, the target has to be known BEFORE the stage
      // is read; told after it, as an override, the model had already aimed the act at the prisoner.
      [Test]
      public void GIVEN_the_band_takes_the_companion_WHEN_a_stage_is_built_THEN_the_target_is_stated_once_ahead_of_the_stage()
      {
         string prompt = Build(CaptiveSceneSetup.ForcedWithTheBand, CaptiveSceneStage.Intensify);

         prompt.Should().NotContain("OVERRIDES THE STAGE");
         Count(prompt, "the one you and your men take tonight is the").Should().Be(1);
         prompt.IndexOf("the one you and your men take tonight is the", System.StringComparison.Ordinal)
               .Should().BeLessThan(prompt.IndexOf("INTENSIFY: you have ALREADY menaced", System.StringComparison.Ordinal));
      }

      // STAKE: a staging where the captors do act (a public circle) must keep its full beat: stage, appetite, shared
      // beat. Gating them anywhere else would quietly empty the ordinary captive scene.
      [Test]
      public void GIVEN_a_staging_where_the_captors_act_WHEN_an_act_stage_is_built_THEN_the_ordinary_beat_is_unchanged()
      {
         string prompt = Build(CaptiveSceneSetup.PublicCircle, CaptiveSceneStage.Initiate);

         prompt.Should().Contain("STAGE - INITIATE");
         prompt.Should().Contain("a SEXUAL taking of the prisoner's body");
         prompt.Should().Contain("THIS IS A SHARED BEAT");
         prompt.Should().Contain("THIS IS ABUSE, NOT A GIFT");
         prompt.Should().NotContain("THIS FORCED-ON-COMPANION BEAT");
      }

      // STAKE: with the stage machine pacing the scene, a purpose's own tempo ("after 2-3 conversational exchanges,
      // move") fights the stage cue; it used to be written and then overridden, and the model had to pick one.
      [Test]
      public void GIVEN_the_stage_machine_paces_the_scene_WHEN_built_THEN_no_escalation_tempo_and_no_override_line_are_written()
      {
         foreach (CaptiveSceneIntent intent in new[] {CaptiveSceneIntent.PersonalDesire, CaptiveSceneIntent.Domination,
                     CaptiveSceneIntent.Torture, CaptiveSceneIntent.Training, CaptiveSceneIntent.Reward})
         {
            string paced = Build(CaptiveSceneSetup.None, CaptiveSceneStage.Intro, intent);

            paced.Should().Contain("THE BEAT TO PERFORM THIS TURN", $"{intent}: the stage machine runs");
            paced.Should().NotContain("ESCALATION:", intent.ToString());
            paced.Should().NotContain("OVERRIDES any earlier pace advice", intent.ToString());
         }
      }

      // STAKE: the mod's director (which captors take turns) and the prompt (what the captor is told to do) read one
      // list; if they disagreed, the director would queue the band while the prompt told it to keep its hands off.
      [Test]
      public void GIVEN_each_staging_WHEN_asking_whether_the_captors_act_themselves_THEN_only_the_two_hands_off_coercions_say_no()
      {
         foreach (CaptiveSceneSetup setup in System.Enum.GetValues(typeof(CaptiveSceneSetup)))
         {
            bool expected = setup != CaptiveSceneSetup.ForcedOnCompanion && setup != CaptiveSceneSetup.CompanionForcedOnPlayer;
            CaptiveSceneSetupRules.CaptorsActThemselves(setup).Should().Be(expected, setup.ToString());
         }
      }
   }
}

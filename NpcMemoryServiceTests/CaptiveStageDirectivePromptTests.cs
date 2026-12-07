// Code written by Gabriel Mailhot, 18/07/2026.
// Adult-prompt audit M5/M6/M9. The captive scene's pacing is externalized into a state machine, and the beat
// directive is how that machine speaks to the model: it is appended last, at the highest recency, and only
// when the machine is actually running. Three defects lived in it. The collective directives hard-coded a
// female prisoner, so a MALE captive player was narrated with the wrong sex from the moment the band joined
// in (since 05/12/2026, lpsalce/Gabriel, the deeper fix: the prisoner is "you" in the narration, never a gendered
// pronoun at all, so neither sex can be forced on them). "Advance the act every single turn" contradicted the machine's own opening stages ("do NOT begin any
// physical act yet"), leaving two authorities on pacing and letting the model obey whichever it read last.
// And the Lean format contract never mentioned [NARRATION] although the captive rules require it, which
// asked the smallest models for a block their own contract did not teach.

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class CaptiveStageDirectivePromptTests
   {
      // M5, the reported shape of the bug: a male prisoner must never be referred to as "her". Deepened 05/12/2026
      // (lpsalce/Gabriel): the prisoner is "you" in the narration, so NO gendered pronoun is forced on them, male or
      // female. The band directives name no pronoun for the prisoner now; "you" is the only word for them.
      [Test]
      public void GIVEN_a_male_captive_player_WHEN_the_beat_renders_THEN_the_prisoner_is_you_and_no_pronoun_is_forced()
      {
         string prompt = Build(playerIsFemale: false);

         prompt.Should().Contain("TAKE YOU TOGETHER");
         prompt.Should().Contain("The prisoner is \"you\", never a gendered pronoun");
         prompt.Should().Contain("The prisoner is a man");
         prompt.Should().NotContain("using her");
         prompt.Should().NotContain("using him");
         prompt.Should().NotContain("TAKE HER TOGETHER");
         prompt.Should().NotContain("TAKE HIM TOGETHER");
      }

      // The other half of the same rule: a female prisoner is "you" too, never "her" in the narration. The scene
      // still knows her sex (to word the captors' own pronouns), but the band takes "you", not "her".
      [Test]
      public void GIVEN_a_female_captive_player_WHEN_the_beat_renders_THEN_the_prisoner_is_you_not_her()
      {
         string prompt = Build(playerIsFemale: true);

         prompt.Should().Contain("TAKE YOU TOGETHER");
         prompt.Should().Contain("Narrate them using you");
         prompt.Should().Contain("The prisoner is a woman");
         prompt.Should().NotContain("using her");
      }

      // M6: the beat directive must be the only pacing authority. The per-intent ESCALATION tempos ("after 2-3
      // conversational exchanges, move") used to be written and then overridden by a line here; since 06/12/2026
      // the engine no longer writes them, so the prompt carries the stage cue alone and nothing to arbitrate.
      // Without that the model can read a licence to skip ahead of the stage it was given.
      [Test]
      public void GIVEN_a_running_scene_WHEN_the_beat_renders_THEN_the_stage_cue_is_the_only_pace_authority()
      {
         string prompt = Build(playerIsFemale: true);

         prompt.Should().NotContain("ESCALATION:");
         prompt.Should().NotContain("OVERRIDES any earlier pace advice");
         prompt.Should().Contain("below is the only authority on how far the scene has gone");
      }

      // M6 again, at the source: the old absolute licence to "advance the act on YOUR OWN initiative every
      // single turn" must be gone, or it simply contradicts the arbitration added above.
      [Test]
      public void GIVEN_the_drive_the_scene_block_WHEN_rendered_THEN_it_no_longer_licenses_advancing_the_act_freely()
      {
         string prompt = Build(playerIsFemale: true);

         prompt.Should().NotContain("You advance the act on YOUR OWN initiative every single turn");
         prompt.Should().Contain("the beat itself is FIXED");
      }

      // M9: a small model running a captive scene is told to produce [NARRATION] by the scene rules, so its
      // minimal format contract has to teach the block. Anything else asks the least capable model to infer
      // a format it was never shown.
      [Test]
      public void GIVEN_a_lean_prompt_in_a_captive_scene_WHEN_built_THEN_the_narration_block_is_taught()
      {
         Build(playerIsFemale: true, lean: LeanPromptLevel.Lean)
            .Should().Contain("[/NARRATION]");
      }

      // And the converse, which is why the teaching is conditional: an ordinary Lean conversation has no
      // narration channel, and its whole point is to stay minimal for a short context window.
      [Test]
      public void GIVEN_a_lean_prompt_in_an_ordinary_conversation_WHEN_built_THEN_the_contract_stays_minimal()
      {
         string prompt = new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore}
            .BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10},
               new EncounterContext {LeanLevel = LeanPromptLevel.Lean});

         prompt.Should().NotContain("[/NARRATION]");
      }

      // Repeat-act continuity: when the host fills SceneContinuityNote (a second act or later), the beat must
      // carry it, so the model continues from where the scene stands instead of re-stripping an already-naked
      // prisoner and acting as though nothing has happened (the 2026-08-14 rp_bench scene 4 flaw).
      [Test]
      public void GIVEN_a_scene_continuity_note_WHEN_the_beat_renders_THEN_it_is_carried_into_the_prompt()
      {
         string prompt = new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = true}
            .BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10},
               new EncounterContext {
                  PlayerStatus = PlayerStatusVsNpc.Captive,
                  CaptiveIntent = CaptiveSceneIntent.Domination,
                  SceneContinuityNote = "ZZTESTNOTE a full act has already taken place"
               });

         prompt.Should().Contain("ZZTESTNOTE a full act has already taken place");
      }

      // Why it is an optional field and not always-on: with no note set (the opening act, or the switch off) the
      // beat carries nothing extra, so a stock captive prompt is byte-for-byte as before.
      [Test]
      public void GIVEN_no_scene_continuity_note_WHEN_the_beat_renders_THEN_nothing_extra_is_added()
      {
         string prompt = new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = true}
            .BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10},
               new EncounterContext {
                  PlayerStatus = PlayerStatusVsNpc.Captive,
                  CaptiveIntent = CaptiveSceneIntent.Domination
               });

         prompt.Should().NotContain("ZZTESTNOTE");
      }

      // Voiced secondary aggressor (Gabriel 01/12/2026): when THIS turn is a stepped-up aggressor speaking in their
      // own voice, the beat must frame them as a SUBORDINATE who fears and defers to the named lead and never
      // displaces them, not as the owner. If this fails they usurp the chief (the rivalry the review rejected).
      [Test]
      public void GIVEN_a_stepping_up_aggressor_WHEN_the_beat_renders_THEN_it_is_a_subordinate_who_defers_to_the_named_lead()
      {
         string prompt = new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = false}
            .BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10},
               new EncounterContext {
                  PlayerStatus = PlayerStatusVsNpc.Captive,
                  CaptiveIntent = CaptiveSceneIntent.PersonalDesire,
                  AggressorKind = CaptiveAggressorKind.AnotherSingle,
                  SpeakerIsSteppingUpAggressor = true,
                  LeadCaptorName = "Yrsa"
               });

         prompt.Should().Contain("YOU ARE NOT THE ONE IN CHARGE");
         prompt.Should().Contain("Yrsa");
         prompt.Should().Contain("FEAR and DEFER");
         prompt.Should().NotContain("IT IS NOT YOU ACTING NOW"); // the lead-narrates-him block must NOT fire here
      }

      // Abuse direction (Gabriel 01/12/2026): an abuse beat must tell the captor to TAKE their own pleasure and
      // refuse the prisoner's release; a fellation given to the prisoner reads as a reward, not an abuse.
      [Test]
      public void GIVEN_an_abuse_beat_WHEN_it_renders_THEN_the_captor_takes_and_the_prisoners_release_is_refused()
      {
         string prompt = BuildCaptive(abuseTakesOnly: true);

         prompt.Should().Contain("THIS IS ABUSE, NOT A GIFT");
         prompt.Should().ContainEquivalentOf("the prisoner's own is refused");
      }

      // And the converse: without the flag (e.g. a Reward intent, or the switch off), the beat says nothing either
      // way, so a stock captive prompt is unchanged.
      [Test]
      public void GIVEN_no_abuse_flag_WHEN_the_beat_renders_THEN_nothing_about_refusing_release_is_added()
      {
         Build(playerIsFemale: false).Should().NotContain("THIS IS ABUSE, NOT A GIFT");
      }

      // Novel narration (Gabriel 01/12/2026: "la narration a la 3e personne plutot qu'a la premiere, sauf pour le
      // joueur"): when on, [DIALOGUE] is quoted speech only and actions move to third-person [NARRATION]; off, the
      // default first-person-captor contract is kept, so the goldens do not move.
      [Test]
      public void GIVEN_novel_narration_WHEN_the_captive_scene_renders_THEN_dialogue_is_quoted_speech_only()
      {
         string on = BuildCaptive(novelNarration: true);
         on.Should().Contain("ONLY your spoken words as the captor, in quotation marks");

         string off = Build(playerIsFemale: false);
         off.Should().Contain("ONLY what you say aloud, plus the actions you visibly");
         off.Should().NotContain("ONLY your spoken words as the captor, in quotation marks");
      }

      // Shared beat (Gabriel 01/12/2026: "plusieurs NPC en meme temps [...] chaque beat partage"): when the beat is
      // shared, the directive must tell the captors to act on the prisoner AT ONCE, each named, not in turn; off, the
      // beat is focal and nothing shared is added.
      [Test]
      public void GIVEN_a_shared_beat_WHEN_it_renders_THEN_the_captors_act_at_once_each_named()
      {
         BuildCaptive(sharedBeat: true).Should().Contain("THIS IS A SHARED BEAT");
         BuildCaptive().Should().NotContain("THIS IS A SHARED BEAT");
      }

      // Appetite (Gabriel 01/12/2026: "enrichir chaque NPC [...] un caractere propre qui influencera leurs actions"):
      // the chief's appetite is what makes "she takes first" and "she only watches" two draws. A Voyeur must bend the
      // beat toward directing the others and may decline to touch; a HandsOn must take her own turn. Off renders nothing.
      [Test]
      public void GIVEN_a_voyeur_captor_WHEN_the_beat_renders_THEN_it_directs_the_others_and_need_not_touch()
      {
         string prompt = BuildCaptive(appetite: CaptorAppetite.Voyeur);

         prompt.Should().Contain("YOUR APPETITE");
         prompt.Should().Contain("WATCH and command");
         prompt.Should().Contain("prisoner's body yourself at all");
      }

      [Test]
      public void GIVEN_a_hands_on_captor_WHEN_the_beat_renders_THEN_it_tells_them_to_take_their_own_turn()
      {
         BuildCaptive(appetite: CaptorAppetite.HandsOn).Should().Contain("use their body for your own");
         BuildCaptive().Should().NotContain("YOUR APPETITE");
      }

      // Stake: the collective bench drifted a sexual scene into torture/caging on a Sadist beat, because the appetite
      // had no sexual anchor. The anchor must keep every appetite inside the sexual act, never an interrogation or a
      // killing, and a Sadist in particular must not turn into torture.
      [Test]
      public void GIVEN_any_appetite_WHEN_it_renders_THEN_it_is_anchored_to_the_sexual_act()
      {
         string sadist = BuildCaptive(appetite: CaptorAppetite.Sadist);
         sadist.Should().Contain("never a licence to leave");
         sadist.Should().Contain("No matter how the prisoner defies");
         sadist.Should().Contain("do NOT replace it with torture");
      }

      // Stake: the drift was a Sadist escalating to weapons and mutilation over a long scene. The cap must forbid real
      // injury outright, so the cruelty stays inside the sexual act (grip, force, fear), not damage to the body.
      [Test]
      public void GIVEN_a_sadist_captor_WHEN_the_beat_renders_THEN_real_injury_is_capped()
      {
         string sadist = BuildCaptive(appetite: CaptorAppetite.Sadist);
         sadist.Should().Contain("NO weapons or blades");
         sadist.Should().Contain("cutting, carving or skinning");
         // The hard limit binds EVERY appetite, not only the Sadist: the chief (HandsOn) drove the carving in the bench.
         BuildCaptive(appetite: CaptorAppetite.HandsOn).Should().Contain("NO weapons or blades");
      }

      // Stake: the appetite is the reconciling LAST word, so it must never reopen a scene that the Conclude beat is
      // closing (the exact "ends mid-action" bug Gabriel reported). On the wind-down stages it renders nothing.
      [Test]
      public void GIVEN_a_hands_on_captor_on_the_conclude_beat_WHEN_it_renders_THEN_the_appetite_adds_nothing()
      {
         BuildCaptive(appetite: CaptorAppetite.HandsOn, stage: CaptiveSceneStage.Conclude)
            .Should().NotContain("YOUR APPETITE");
      }

      // Gesture-from-NPC rule (feedback_captive_gesture_from_npc): a Degrader's compulsion goes through the captor's
      // own hands, never narrated as the prisoner performing of their own will.
      [Test]
      public void GIVEN_a_degrader_captor_WHEN_the_beat_renders_THEN_the_compulsion_routes_through_the_captor()
      {
         string prompt = BuildCaptive(appetite: CaptorAppetite.Degrader);

         prompt.Should().Contain("force them with your OWN hands");
         prompt.Should().Contain("Never narrate the prisoner performing or debasing themselves of their own will");
      }

      // Implements (Gabriel 01/12/2026): the bench had a captor reach for a "strap-on", a modern word that broke
      // immersion. The scene must stay bodies-and-hands by default (not prompt the model to add toys), and name any
      // device in period terms, never with a modern word.
      [Test]
      public void GIVEN_a_captive_scene_WHEN_the_beat_renders_THEN_it_keeps_implements_in_period_terms_and_does_not_invite_them()
      {
         string prompt = BuildCaptive();

         prompt.Should().Contain("do NOT introduce sex toys or devices on your own");
         prompt.Should().Contain("leather phallus bound to the");
         prompt.Should().Contain("\"strap-on\"");
      }

      // IsAbuse: every sexual intent is an abuse except Reward, the one where the captor deliberately gives pleasure.
      [Test]
      public void GIVEN_the_sexual_intents_WHEN_classified_THEN_only_reward_is_not_an_abuse()
      {
         CaptiveSceneIntentRules.IsAbuse(CaptiveSceneIntent.PersonalDesire).Should().BeTrue();
         CaptiveSceneIntentRules.IsAbuse(CaptiveSceneIntent.Domination).Should().BeTrue();
         CaptiveSceneIntentRules.IsAbuse(CaptiveSceneIntent.Reward).Should().BeFalse();
         CaptiveSceneIntentRules.IsAbuse(CaptiveSceneIntent.Reckoning).Should().BeFalse(); // not sexual at all
      }

      #region private

      private static NpcProfile Npc() => new() {
         Id = "npc_test",
         Name = "Brigand Chief",
         Faction = "Looters",
         Clan = "Band"
      };

      private static string Build(bool playerIsFemale, LeanPromptLevel lean = LeanPromptLevel.Full)
         => new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = playerIsFemale}
            .BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10},
               new EncounterContext {
                  PlayerStatus = PlayerStatusVsNpc.Captive,
                  CaptiveIntent = CaptiveSceneIntent.Domination,
                  AggressorKind = CaptiveAggressorKind.GroupTogether,
                  LeanLevel = lean
               });

      // Stake: Gabriel read a collective run (02/12/2026) and the witness reactions had thinned to almost none -- the
      // other captors stood as silent furniture while the lead monologued. With other captors present, the beat must
      // keep the band alive and reacting; a solo scene (no band) must NOT carry the nudge, and a shared beat (where they
      // all already act) must not either.
      [Test]
      public void GIVEN_a_captive_beat_with_a_watching_band_WHEN_built_THEN_the_band_is_told_to_react()
      {
         string prompt = BuildCaptiveWithBand(sharedBeat: false);
         prompt.Should().Contain("THE WATCHING BAND IS ALIVE");
      }

      [Test]
      public void GIVEN_a_shared_beat_WHEN_built_THEN_the_watching_band_nudge_is_absent()
         => BuildCaptiveWithBand(sharedBeat: true).Should().NotContain("THE WATCHING BAND IS ALIVE");

      [Test]
      public void GIVEN_a_solo_captive_beat_with_no_band_WHEN_built_THEN_the_watching_band_nudge_is_absent()
         => BuildCaptive().Should().NotContain("THE WATCHING BAND IS ALIVE");

      private static string BuildCaptiveWithBand(bool sharedBeat)
         => new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = false}
            .BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10},
               new EncounterContext {
                  PlayerStatus = PlayerStatusVsNpc.Captive,
                  CaptiveIntent = CaptiveSceneIntent.PersonalDesire,
                  SceneStage = CaptiveSceneStage.Initiate,
                  CaptiveSharedBeat = sharedBeat,
                  Witnesses = new List<WitnessEntry> {new() {Name = "One of the brigands", IsFemale = false, RelationToNpc = "one of your band"}}
               });

      private static string BuildCaptive(bool novelNarration = false, bool abuseTakesOnly = false, bool sharedBeat = false,
         CaptorAppetite appetite = CaptorAppetite.Unset, CaptiveSceneStage stage = CaptiveSceneStage.Initiate)
         => new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = false}
            .BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10},
               new EncounterContext {
                  PlayerStatus = PlayerStatusVsNpc.Captive,
                  CaptiveIntent = CaptiveSceneIntent.PersonalDesire,
                  SceneStage = stage,
                  CaptiveNovelNarration = novelNarration,
                  CaptiveAbuseTakesOnly = abuseTakesOnly,
                  CaptiveSharedBeat = sharedBeat,
                  CaptorAppetite = appetite
               });

      #endregion
   }
}

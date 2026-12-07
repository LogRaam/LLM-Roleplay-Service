// The unified narrative voice (ratified 2026-07-17, audit P2): ordinary conversations carry three
// teachings — NARRATIVE VOICE (third-person narration from OUTSIDE the player's head; the player is
// "you" only for what reaches them from outside), READING THE PLAYER'S TURN (the player's *stage
// directions* are accomplished fact; what an act MEANS is judged in character), and VARY THE SHAPE
// (a conversation breathes like a novel, never the same *action*-speech-narration template). Captive
// scenes keep their own dedicated voice contract instead, which was rewritten from SECOND PERSON to
// a neutral third-person narrator at the same time. These tests pin both faces and the capteur
// contract that was deliberately left untouched.

#region

using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class NarrativeVoicePromptTests
   {
      private static NpcProfile Npc() => new() {
         Id = "npc_test",
         Name = "Test Lord",
         Faction = "Vlandia",
         Clan = "dey Meroc"
      };

      private static string BuildLordPrompt(AdultContentLevel level = AdultContentLevel.Off)
         => new PromptBuilder {AdultLevel = level}.BuildSystemPrompt(
            Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext());

      private static string BuildOpeningPrompt()
         => new PromptBuilder {AdultLevel = AdultContentLevel.Off}.BuildSystemPrompt(
            Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext {IsConversationOpening = true});

      private static string BuildCaptivePrompt()
         => new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = true}.BuildSystemPrompt(
            Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext {
               PlayerStatus = PlayerStatusVsNpc.Captive,
               CaptiveIntent = CaptiveSceneIntent.PersonalDesire
            });

      private static string BuildCompanionVictimPrompt(bool bond = false)
         => new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = true}.BuildSystemPrompt(
            Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext {
               PlayerStatus = PlayerStatusVsNpc.Captive,
               CaptiveIntent = CaptiveSceneIntent.Domination,
               CaptiveVictimName = "Tezzeret",
               CaptiveVictimIsFemale = false,
               CaptiveVictimBond = bond
            });

      private static string BuildOpenCaptivePrompt()
         => new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = false}.BuildSystemPrompt(
            Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext {
               PlayerStatus = PlayerStatusVsNpc.Captive,
               CaptiveIntent = CaptiveSceneIntent.Domination,
               CaptiveVictimName = "Tezzeret",
               CaptiveVictimIsFemale = false,
               CaptiveOpenBothTargets = true
            });

      private static string BuildVoicedVictimPrompt(bool bond = true)
         => new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = false}.BuildSystemPrompt(
            Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext {
               CaptiveVictimVoicing = true,
               CaptiveVictimBond = bond
            });

      private static string BuildCaptorScenePrompt()
         => new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore}.BuildSystemPrompt(
            Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext {
               IsCaptorScene = true,
               CaptiveIntent = CaptiveSceneIntent.Interrogation
            });

      // Gabriel 01/12/2026: the OPEN scene -- both the player and the companion before the captor, who chooses the
      // target freely (the player, the companion, or both), letting the LLM develop it; NOT the directed companion
      // framing where the captor works on the companion to break the player.
      [Test]
      public void GIVEN_the_open_two_prisoner_scene_WHEN_built_THEN_the_captor_chooses_the_target_freely()
      {
         string prompt = BuildOpenCaptivePrompt();

         prompt.Should().Contain("TWO PRISONERS BEFORE YOU");
         prompt.Should().Contain("or on BOTH");
         prompt.Should().Contain("READ YOUR PRISONERS");
         prompt.Should().Contain("THE BEAT TO PERFORM"); // the full collective stage directive runs with a companion present (exclusion lifted)
         prompt.Should().Contain("force the two prisoners UPON EACH OTHER"); // the captives-on-each-other humiliation is one emergent purpose (Gabriel 01/12/2026)
         prompt.Should().Contain("ANATOMY MATCHES YOUR SEX"); // the open scene returns early; without the rule here a captor's anatomy drifts (Gabriel 01/12/2026)
         prompt.Should().Contain("YOUR PURPOSE IS YOURS"); // objectives vary (interrogate / ransom / spoils for the men), not only torture
         prompt.Should().Contain("spoils");
         prompt.Should().NotContain("working on the companion to break"); // not the directed companion framing
      }

      // Stake: Gabriel read a collective companion bench and caught the fiction-breaker -- "Yrsa est une femme, mais elle
      // penetre le joueur": a female chief in an open scene was narrated growing a penis. The open/companion branches
      // return early, before the standard ANATOMY rule, so a FEMALE captor there must still be told she has no penis and
      // takes the prisoner another way (hands, body, implement, or ordering the men). Without this the scene breaks.
      [Test]
      public void GIVEN_a_female_captor_in_the_open_scene_WHEN_built_THEN_she_is_told_she_has_no_penis()
      {
         string prompt = new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = false}.BuildSystemPrompt(
            new NpcProfile {Id = "f", Name = "Yrsa", IsFemale = true, Faction = "Vlandia", Clan = "dey Meroc"}, new WorldState {CurrentDay = 10},
            new EncounterContext {
               PlayerStatus = PlayerStatusVsNpc.Captive,
               CaptiveIntent = CaptiveSceneIntent.Domination,
               CaptiveVictimName = "Elsa",
               CaptiveVictimIsFemale = true,
               CaptiveOpenBothTargets = true
            });

         prompt.Should().Contain("You are a WOMAN. You do NOT have a penis");
         prompt.Should().Contain("the men present to do the penetrating"); // anatomy-safe: she orders the men, she does not grow a cock
         prompt.Should().Contain("his cock included");        // she uses his cock for her own pleasure, not denial (Gabriel 02/12/2026), now stated as a concept not a scripted "ride it"
         // The stolen-child weaponising ("never be its father") moved out of the general anatomy rule and into the
         // BreedingCeremony setup (Gabriel 06/12/2026, de-anchoring): it must NOT colour an ordinary Domination scene.
         prompt.Should().NotContain("never be its father");
      }

      // Gabriel 01/12/2026: a companion ASSAULT scene (Domination) was reading as pure torture because the purpose
      // was vague ("set upon... abasement"). The assault case must name an explicit SEXUAL assault, distinct from the
      // torture case, so the scene is a violation and not an interrogation.
      [Test]
      public void GIVEN_a_companion_assault_scene_WHEN_built_THEN_the_purpose_is_an_explicit_sexual_assault()
      {
         string prompt = BuildCompanionVictimPrompt();

         prompt.Should().Contain("SEXUALLY ASSAULT");
         prompt.Should().Contain("SEXUAL taking");
         prompt.Should().Contain("NOT a beating and NOT an interrogation");
      }

      // Gabriel 01/12/2026: the captor must NOT be handed the bond ("au debut il ne le sache pas") -- he is told to
      // READ his prisoners and seize a bond only if their behaviour reveals it, so the LLMs develop it organically.
      // The companion's own voiced beat is what betrays it; the captor is never told it outright.
      [Test]
      public void GIVEN_a_companion_victim_WHEN_built_THEN_the_captor_must_read_the_bond_not_be_told_it()
      {
         string prompt = BuildCompanionVictimPrompt();

         prompt.Should().Contain("READ YOUR PRISONERS");
         prompt.Should().Contain("Do NOT assume a bond");
         prompt.Should().NotContain("THEY ARE BONDED"); // the captor is never handed the bond outright
      }

      // Gabriel 01/12/2026: the captive companion should take her OWN beats with depth, not just a witness line. When
      // she voices, she is the victim (her POV, fear FOR the player with a bond), NEVER a captor and never a willing
      // party -- so the captor framing and her own kink teaching must both be absent from her beat.
      [Test]
      public void GIVEN_the_captive_companion_voicing_her_beat_WHEN_built_THEN_it_is_her_victim_pov_not_a_captor_or_a_lover()
      {
         string prompt = BuildVoicedVictimPrompt();

         prompt.Should().Contain("THIS BEAT IS YOURS");
         prompt.Should().Contain("DRAWN TO THE PLAYER");
         prompt.Should().Contain("not a willing party");
         prompt.Should().NotContain("YOU HOLD THEM BOTH");   // not the captor framing
         prompt.Should().NotContain("YOUR KINKS");           // not her intimacy/kink teaching
      }

      // Stake: the collective-bench companion-voice context carries a CaptiveVictimName (she names herself in the
      // scene), which USED to route her beat into the captor-companion assault rules and the captor anatomy/register
      // rule addressed to her -- telling the VICTIM she sexually assaults the prisoner and has no penis to grow
      // (Gabriel 01/12/2026, routing caught via the advisor). A voiced victim must get ONLY her victim directive, never
      // any captor rule, whatever else her context carries.
      [Test]
      public void GIVEN_a_voiced_victim_WHOSE_context_also_names_her_WHEN_built_THEN_no_captor_rule_reaches_her()
      {
         string prompt = new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = false}.BuildSystemPrompt(
            Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext {
               PlayerStatus = PlayerStatusVsNpc.Captive,
               CaptiveIntent = CaptiveSceneIntent.Domination,
               CaptiveVictimVoicing = true,
               CaptiveVictimBond = true,
               CaptiveVictimName = "Elsa",
               CaptiveVictimIsFemale = true
            });

         prompt.Should().Contain("THIS BEAT IS YOURS");          // her victim directive is there
         prompt.Should().NotContain("ANATOMY MATCHES YOUR SEX"); // but no captor anatomy/register rule
         prompt.Should().NotContain("SEXUALLY ASSAULT");         // nor the directed-companion captor rules
         prompt.Should().NotContain("READ YOUR PRISONERS");      // nor the open-scene captor framing
         prompt.Should().NotContain("CRUEL, NEVER TENDER");      // nor the captor register
      }

      // Gabriel's correction, in game, 2026-07-18. The ratified voice told the model to weave gestures,
      // speech AND scene into "one flow", so all three landed inside [DIALOGUE] and the violet narration
      // line never appeared in an ordinary conversation (it had only ever been taught to captive scenes).
      // The two are different things and must stay apart: a gesture punctuates the speech it belongs to,
      // while the scene is a camera on the room. Pins that the gestures are told to stay in [DIALOGUE].
      [Test]
      public void GIVEN_a_standard_lord_prompt_WHEN_built_THEN_gestures_are_kept_inside_the_dialogue()
      {
         string prompt = BuildLordPrompt();

         prompt.Should().Contain("YOUR GESTURES BELONG WITH YOUR WORDS, inside [DIALOGUE]");
         prompt.Should().Contain("the rhythm of the speech they punctuate");
      }

      // The other half of the same rule, and the one that produces the violet line: the SETTING is the
      // only thing [NARRATION] carries in an ordinary conversation. Without this the model has no reason
      // to emit the block at all, which is exactly what the Mina transcript showed.
      [Test]
      public void GIVEN_a_standard_lord_prompt_WHEN_built_THEN_the_scene_is_routed_to_narration()
      {
         string prompt = BuildLordPrompt();

         prompt.Should().Contain("THE SCENE ITSELF IS NOT YOURS TO SPEAK: put it in [NARRATION]");
         prompt.Should().Contain("a neutral camera on the SETTING");
      }

      // Gabriel's refinement (2026-07-19), after several conversations produced no violet line at all: the
      // FIRST exchange establishes the scene, and only afterwards does narration go back to being sparing.
      // Rarity alone left the opening to the model's judgement, and it kept deciding the moment was not
      // worth one, so the feature was invisible in play.
      [Test]
      public void GIVEN_the_conversation_is_opening_WHEN_built_THEN_this_turn_is_told_to_set_the_scene()
      {
         string prompt = BuildOpeningPrompt();

         prompt.Should().Contain("THIS TURN OPENS THE SCENE");
         prompt.Should().Contain("the light, the sounds");
      }

      // And the restraint must NOT be preached on the same turn: telling the model the block is rare while
      // asking it to open with one is a split instruction, which a weaker model resolves by omitting it.
      [Test]
      public void GIVEN_the_conversation_is_opening_WHEN_built_THEN_the_contract_does_not_also_call_it_rare()
      {
         string prompt = BuildOpeningPrompt();

         prompt.Should().NotContain("optional, and rare");
         prompt.Should().NotContain("Many turns need none at all");
      }

      // The other side of the same rule: once past the opening, the sparing wording comes back, or every
      // turn would carry a scene note and the violet line would stop meaning anything.
      [Test]
      public void GIVEN_the_conversation_is_under_way_WHEN_built_THEN_narration_is_sparing_again()
      {
         string prompt = BuildLordPrompt();

         prompt.Should().NotContain("THIS TURN OPENS THE SCENE");
         prompt.Should().Contain("Many turns need none at all");
      }

      // A captive scene carries its OWN narration contract, and it is a DIFFERENT one, not a stricter
      // version of the general rule. There, narration exists to put the player inside their own body: the
      // prisoner is "you" for every sensation, named and unflinching, and that is the point of the channel.
      // The general rule is the opposite instinct, a camera on the SETTING that never touches the player.
      // Teaching both for one channel had the model pulling two ways at once (Gabriel, in play).
      [Test]
      public void GIVEN_a_captive_scene_WHEN_built_THEN_the_general_narration_contract_is_not_taught_beside_it()
      {
         string prompt = BuildCaptivePrompt();

         prompt.Should().NotContain("a neutral camera on the SETTING");
         prompt.Should().NotContain("optional, and rare");
         prompt.Should().NotContain("this turn: set the scene");
      }

      // The check above must not be satisfiable by teaching nothing: the captive scene still contracts the
      // block, AND it still asks for the bodily sensation in the second person, which is what a player
      // actually feels the scene through. Losing that to a tidy "never address the player" rule would gut
      // the pillar.
      [Test]
      public void GIVEN_a_captive_scene_WHEN_built_THEN_the_prisoners_bodily_sensations_are_still_demanded()
      {
         string prompt = BuildCaptivePrompt();

         prompt.Should().Contain("[NARRATION]");
         prompt.Should().Contain("what they PHYSICALLY FEEL");
         prompt.Should().Contain("for what their body endures");
      }

      // The ONE thing that actually went wrong in play: the narrator slipped into the captor's own voice
      // ("the spit lands near my boots") while keeping the prisoner correctly in the second. The rule always
      // said "your character by name or he/she"; it is now also stated as a prohibition, because that is the
      // form the model broke.
      [Test]
      public void GIVEN_a_captive_scene_WHEN_built_THEN_the_narrator_is_forbidden_the_captors_first_person()
      {
         BuildCaptivePrompt().Should().Contain("NEVER write \"I\" or \"my\" in [NARRATION]");
      }

      // Restraint is load-bearing, not politeness: the model reaches for every block the contract lists,
      // so a scene note offered without a rarity rule comes back each turn and the violet line stops
      // meaning anything. Pins that the ordinary format contract offers the block AND bounds it.
      [Test]
      public void GIVEN_a_standard_lord_prompt_WHEN_built_THEN_narration_is_offered_but_marked_rare()
      {
         string prompt = BuildLordPrompt();

         prompt.Should().Contain("[NARRATION]");
         prompt.Should().Contain("only when the scene itself is worth a line");
         prompt.Should().Contain("Many turns need none at all");
      }

      // The core of the ratified style: every ordinary reply is governed by a third-person narrative
      // voice — the player's interiority is never narrated, "you" only for what reaches them from
      // outside.
      [Test]
      public void GIVEN_a_standard_lord_prompt_WHEN_built_THEN_the_narrative_voice_block_is_present()
      {
         string prompt = BuildLordPrompt();

         prompt.Should().Contain("NARRATIVE VOICE (governs every reply)");
         prompt.Should().Contain("never from inside the player's head");
      }

      // Ratified with Gabriel's example turn: the player's *stage directions* are accomplished fact
      // (never contradicted, rewritten, or ignored); what the act MEANS is the NPC's to judge, in
      // character. This asymmetry is what keeps the exchange credible.
      [Test]
      public void GIVEN_a_standard_lord_prompt_WHEN_built_THEN_the_reading_the_players_turn_block_is_present()
      {
         string prompt = BuildLordPrompt();

         prompt.Should().Contain("READING THE PLAYER'S TURN:");
         prompt.Should().Contain("accomplished fact");
         prompt.Should().Contain("what it MEANS is yours to judge, in character");
      }

      // The most insidious repetition is structural: answering every turn with the same
      // *action*-speech-narration template. The vary-the-shape rule lets the form follow the moment —
      // with the guard-rail that a short reply is a dramatic choice, never a lazy one.
      [Test]
      public void GIVEN_a_standard_lord_prompt_WHEN_built_THEN_the_vary_the_shape_block_is_present()
      {
         string prompt = BuildLordPrompt();

         prompt.Should().Contain("VARY THE SHAPE OF YOUR REPLIES, AS A NOVEL DOES:");
         prompt.Should().Contain("A short reply is a dramatic choice, never a lazy one");
      }

      // Captive scenes define their OWN strict voice contract (AppendCaptiveVoiceAndPerspective /
      // AppendPlayerCaptorSceneRules / AppendCaptiveCompanionRules); the general guidance would
      // contradict it, so all three blocks must stay out of a captive prompt.
      [Test]
      public void GIVEN_a_captive_scene_WHEN_built_THEN_the_general_voice_blocks_are_absent()
      {
         string prompt = BuildCaptivePrompt();

         prompt.Should().NotContain("NARRATIVE VOICE (governs every reply)");
         prompt.Should().NotContain("READING THE PLAYER'S TURN:");
         prompt.Should().NotContain("VARY THE SHAPE OF YOUR REPLIES, AS A NOVEL DOES:");
      }

      // Lean is a hard token budget for small local models (pinned by LeanPromptPolicyTests): ~2k
      // chars of style guidance would bust it, so the voice blocks ride the Full prompt only.
      [Test]
      public void GIVEN_a_lean_prompt_WHEN_built_THEN_the_voice_blocks_are_not_carried()
      {
         string prompt = new PromptBuilder().BuildSystemPrompt(
            Npc(), new WorldState {CurrentDay = 10},
            new EncounterContext {LeanLevel = LeanPromptLevel.Lean});

         prompt.Should().NotContain("NARRATIVE VOICE (governs every reply)");
         prompt.Should().NotContain("VARY THE SHAPE OF YOUR REPLIES, AS A NOVEL DOES:");
      }

      // The 2026-07-17 reversal of the ratified SECOND PERSON design: the captive [NARRATION] is now
      // a NEUTRAL narrator in the third person, and the old teaching must be gone entirely. The
      // demarcation that replaced it: imposed physical sensations are fully narrated (they are what
      // makes the scene dramatic); the player's thoughts, decisions, words and voluntary deeds never.
      [Test]
      public void GIVEN_a_captive_scene_WHEN_built_THEN_narration_is_taught_in_the_third_person_never_the_second()
      {
         string prompt = BuildCaptivePrompt();

         prompt.Should().NotContain("SECOND PERSON");
         prompt.Should().NotContain("MAKE THE PLAYER FEEL IT");
         prompt.Should().Contain("in the third person");
         prompt.Should().Contain("their mind and their choices belong to the player");
      }

      // Same reversal for the companion-victim variant (the player is the bound onlooker): third
      // person neutral narrator, the player's mind and choices still off-limits.
      [Test]
      public void GIVEN_a_companion_victim_scene_WHEN_built_THEN_narration_is_taught_in_the_third_person_never_the_second()
      {
         string prompt = BuildCompanionVictimPrompt();

         prompt.Should().NotContain("SECOND PERSON");
         prompt.Should().Contain("in the third person");
         prompt.Should().Contain("their mind and their choices belong to the");
      }

      // STAKE (Gabriel, 17/11/2026, screenshot): the captor ordered "look at me... your hand travels down" and the narration
      // carried the order out on the player's body. An obeyed order is the player's choice taken from them.
      [Test]
      public void GIVEN_a_captive_scene_WHEN_built_THEN_an_order_is_never_narrated_as_obeyed()
      {
         string prompt = BuildCaptivePrompt();

         prompt.Should().Contain("AN ORDER IS NOT A DEED");
         prompt.Should().Contain("the narration never shows them obeying");
         prompt.Should().Contain("exactly as far as the player wrote");
         prompt.Should().Contain("The gesture must come from you or your men");
      }

      // The capteur scene (NPC held by the player) was deliberately NOT rewritten: its "you"
      // designates the player's own outward acts, which is conformant with the ratified style.
      [Test]
      public void GIVEN_a_captor_scene_WHEN_built_THEN_the_captor_voice_contract_is_unchanged()
      {
         string prompt = BuildCaptorScenePrompt();

         prompt.Should().Contain("VOICE AND POINT OF VIEW — THIS SCENE IS SEEN FROM THE CAPTOR'S SIDE:");
         prompt.Should().Contain("wrench her face up");
      }
   }
}

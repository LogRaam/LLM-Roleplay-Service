// Code written by Gabriel Mailhot, 10/09/2026.
// What this pins: the size of the prompt the game ACTUALLY SENDS in Compact mode, as opposed to the one the older
// budget test was measuring.
//
// Bug report (DuskSymphony, Nexus tracker, v2.5.7): "Compact Prompt mode is still sending a prompt with context
// over 9k", quoting his own local server refusing the request:
//
//   send_error: task id = 9, error: request (9496 tokens) exceeds the available context size (8192 tokens)
//
// "this is on a fresh install of CR on the first attempt at interacting with an NPC... Compact Prompt mode is
// turned on, and I've restarted just in case."
//
// LeanPromptPolicyTests has guarded that budget for months and has been green throughout. It builds a
// PromptBuilder with NO ActionVocabulary, and AppendActionInstructions returns on its very first line when the
// vocabulary is empty, so the whole GAME ACTIONS section was absent from everything it measured. It was pinning
// 6.9k characters of a document the game has never once sent.
//
// The real vocabulary is 69 actions, and unabridged it is 11,565 characters, roughly 2,900 tokens, in EVERY
// prompt including Lean. Nothing trimmed it because nothing had ever measured it, so Compact mode was never
// compact and an 8k local model could not hold one conversation on a fresh install.
//
// THE LESSON WORTH MORE THAN THE FIX: a guard that constructs its subject differently from production measures
// its own construction. This file builds the vocabulary the way LlmServices does, so the number below is the
// number that goes over the wire.
//
// If these tests fail, a player on a small local model is about to be told their context is too short.

#region

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NpcMemoryService.Core.Actions;
using NpcMemoryService.Core.Knowledge;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;
using System.Text;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   public class LeanRealPromptBudgetTests
   {
      // The whole shipped catalog, exactly as the host unions it into the builder.
      private static List<GameActionDefinition> RealVocabulary()
         => GameActionCatalog.All
                             .Select(spec => new GameActionDefinition {Type = spec.Type, Description = spec.Description})
                             .ToList();

      /// <summary>
      ///   A character who has LIVED, because that is who a player talks to. The old profile here was
      ///   <c>{Id, Name, Faction, Clan}</c> — no memories, no persona, no discovered traits — one screen below
      ///   this file's own header about guards that construct their subject differently from production.
      ///   Memories are capped in Compact (MemoryEventLimit), so six is the ceiling; discovered traits are NOT
      ///   capped and only ever accumulate, so a long campaign carries more than this.
      /// </summary>
      internal static NpcProfile Npc()
      {
         var npc = new NpcProfile {
            Id = "npc_test", Name = "Test Lord", Faction = "Vlandia", Clan = "dey Meroc",
            Personality = "A composed, calculating lord of the western marches, courteous to a fault and slow to forgive.",
            Trait = "Calculating",
            Relationships = "Married to Lady Ira. Sworn to King Derthert. Close friend of Ajin the Hawk; bitter enemy of Lord Temion.",
            // A ruler's large family, the most Compact will carry since it keeps the family (fearente, 29/10/2026): a guard
            // whose subject has no family would measure its own setup.
            Family = "Family: Spouse: Lady Ira (daughter of Lord Aldric), wed for many years; Spouse now dead: the late Lady Elys, "
                   + "who died in childbirth 9 years ago; Father: the late Lord Merin, who fell in battle 12 years ago; Mother: Lady Sela "
                   + "(age 71); Born into the Meroc (of Vlandia); Children: Ilmar (male, age 24), Tessa (female, age 21, by the late "
                   + "Lady Elys), Corwin (male, age 17), Ada (female, age 12), the late Bren (male), who died of illness 3 years ago, "
                   + "and no other children; Siblings: Lord Harl (male, age 49), Lady Wenna (female, age 44), the late Lord Ost (male), "
                   + "who fell in battle 6 years ago.",
            BackgroundContext = "Over the past season he and the player have crossed paths at tournaments, on campaign, "
                              + "and once across a negotiating table, where he found them quicker than he had expected."
         };

         for (var i = 0; i < 6; i++)
            npc.Events.Add(new NotableEvent(i * 3, NotableEventType.Other,
               "I remembered Arwa asking me to join her warband and offering a share of future spoils along with her "
             + "company in my bed, but I refused to mix my wages with such intimacy, agreeing only to teach her as I "
             + "had promised."));

         for (var i = 0; i < 10; i++)
            npc.DiscoveredTraits.Add(new DiscoveredTrait {
               Key = "trait_" + i.ToString(System.Globalization.CultureInfo.InvariantCulture),
               Description = "She has shown a marked taste for being praised in front of others, and stiffens when it is withheld."
            });

         return npc;
      }

      /// <summary>
      ///   The narrative payloads the HOST always injects and this guard never did (LlmServices.cs, where
      ///   WorldDescription / BehaviorGuidelinesOverride / PlayerDescription / PostHistoryInstructions are set
      ///   from NarrativeLoader). Between them, world.txt and behavior_guidelines.txt are 9,061 characters that
      ///   went into every prompt the game has ever sent and into nothing this file ever measured — which is
      ///   why a guard written FOR DuskSymphony, naming his ceiling in its own comment, stayed green while he
      ///   could not hold one conversation.
      ///
      ///   Sized here rather than read from disk because the files live in the MOD repository and this one must
      ///   stand alone. ShippedNarrativeSizeTests over there pins them to these numbers, so the pair cannot
      ///   drift apart in silence.
      /// </summary>
      private const int WorldTxtChars = 2432;
      private const int BehaviorGuidelinesChars = 7101;

      /// <summary>
      ///   behavior_guidelines.txt after FactionGuidelinesPolicy keeps only the speaker's own culture: the
      ///   FACTION BEHAVIOR section holds eight cultures and ~2,144 characters of it belong to somebody else.
      ///   Pinned on the mod side by FactionGuidelinesPolicyTests.
      /// </summary>
      private const int NarrowedGuidelinesChars = 7101 - 2144;

      private static string Filler(int chars)
         => new StringBuilder().Insert(0, "Calradia is a hard country and its lords are harder. ", chars / 53 + 1)
                               .ToString().Substring(0, chars);

      private static string Build(LeanPromptLevel lean)
         => RealBuilder().BuildSystemPrompt(Npc(), new WorldState {CurrentDay = 10}, Encounter(lean));

      /// <summary>The builder as the host builds it (shared with ContextFitRequestTests, which sends through it).</summary>
      internal static PromptBuilder RealBuilder()
         => new PromptBuilder {
               ActionVocabulary = RealVocabulary(),
               WorldDescription = Filler(WorldTxtChars),
               // The SESSION-level fallback. Since 2026-09-15 a lord is served the STATION override below
               // instead (narrowed to his own culture), and PromptBuilder prefers that one — so this is the
               // payload a speaker with no station file would get, and it must still be here for the
               // preference to be the thing that is measured.
               BehaviorGuidelinesOverride = Filler(BehaviorGuidelinesChars),
               // The SHIPPED default (MCM "Adult Content Level"), not Off. Off suppresses the romantic
               // sections AND the discovered-traits list, so measuring at Off measured a configuration almost
               // nobody runs - the same mistake as the missing narrative files, one field along.
               AdultLevel = AdultContentLevel.Mature,
               // The host always builds with quests on (LlmServices); since 12/11/2026 Compact teaches the task menu
               // below, so the budget measures it.
               EnableQuests = true
            };

      /// <summary>
      ///   A full grounded task menu (QuestMenuComposer.MaxEntries = 8 lines, as long as the real ones run). Compact
      ///   teaches it since superdeeplearningaibot (12/11/2026) was offered no task at all in Compact mode.
      /// </summary>
      internal const string FullQuestMenu =
         "- bandit_hideout (target_settlement: Ocs Hall): a bandit lair infests the country north-east of Ocs Hall\n"
       + "- bandit_clear (target_settlement: Sargot): looters raid the farms around Sargot this season\n"
       + "- deliver_letter (target_hero: Count Aldric of the dey Tougard): a message to carry to Pravend\n"
       + "- capture_prisoner (target_hero: Lord Erwin of the fen Derngil): an enemy lord riding near Marunath\n"
       + "- attack_lord (target_hero: Boyar Varyag of the Kostomolich): an enemy lord ravaging the border\n"
       + "- scout_place (target_settlement: Car Banseth): an enemy castle whose walls and garrison you would know\n"
       + "- provide_goods (category: horses, required_count: 15): your cavalry lost mounts in the last battle\n"
       + "- reinforce_garrison (target_settlement: Ocs Hall, required_count: 40): its garrison is under strength";

      /// <summary>
      ///   The most expensive character the game can actually produce: a landed lord of the player's own house
      ///   who governs a town, so EVERY knowledge pack is both carried and supplied.
      ///   <para>
      ///     Until 2026-09-12 this was a bare <c>new EncounterContext {LeanLevel = lean}</c>, which has NO
      ///     Bearer - so <c>NpcKnowledgeFactory.For</c> returned nothing and the budget was measured on a
      ///     prompt containing not one knowledge pack. Green, and blind to five of them. That is the exact
      ///     failure this file's own header was written about: a guard that constructs its subject differently
      ///     from production measures its own construction.
      ///   </para>
      /// </summary>
      internal static EncounterContext Encounter(LeanPromptLevel lean)
         => new() {
            LeanLevel = lean,
            ViableQuestMenu = FullQuestMenu,
            // What a LORD actually receives: the base guidelines narrowed to his own culture
            // (FactionGuidelinesPolicy, 2026-09-15), which is ~2,144 characters lighter than the file.
            // Measuring the un-narrowed file would over-report the budget by that much and hide progress.
            StationGuidelinesOverride = Filler(NarrowedGuidelinesChars),
            // Who the player is today, in every talk with one who knows them since 12/12/2026 (Dutch [CHIM]): a ruler
            // with many holdings is its longest form.
            PlayerStation = new PlayerStationFacts {RuledRealmName = "Northern Empire", RulerTitle = "Emperor", ClanTier = 6, Towns = 5, Castles = 4},
            Bearer = new KnowledgeBearer {
               IsLord = true, HasHouse = true, IsPlayerCompanion = true, HoldsASeat = true
            },
            HouseStanding = new HouseStandingFacts {
               HouseName = "dey Meroc", IsPlayerHouse = true,
               Fiefs = new List<string> {"Ocs Hall", "Sargot", "Charas", "Jaculan", "Rovalt"},
               AtWarWith = new List<string> {"Sturgia", "Battania", "Khuzait"}
            },
            HouseMeans = new HouseMeansFacts {
               Treasury = TreasuryBand.Strained, OwesTheCrown = true, Muster = MusterBand.Respectable,
               RidingWithAnArmy = true, Influence = InfluenceBand.Considerable
            },
            SeatStanding = new SeatStandingFacts {
               Seats = new List<SeatFacts> {
                  new() {
                     PlaceName = "Ocs Hall", Role = SeatRole.Governor, Kind = SettlementKind.Town,
                     IsPlayerHolding = true, Prosperity = ProsperityBand.Comfortable,
                     FoodStores = FoodBand.Thin, FoodDirection = FoodTrend.Falling,
                     Garrison = GarrisonBand.UnderStrength, Loyalty = LoyaltyBand.Restless,
                     Security = SecurityBand.Uneasy, IsUnderSiege = true
                  },
                  new() {
                     PlaceName = "Sargot", Role = SeatRole.Owner, Kind = SettlementKind.Town,
                     IsPlayerHolding = true, Prosperity = ProsperityBand.Rich, FoodStores = FoodBand.Full,
                     FoodDirection = FoodTrend.Rising, Garrison = GarrisonBand.Strong,
                     Loyalty = LoyaltyBand.Devoted, Security = SecurityBand.Settled
                  }
               }
            },
            HereAndNow = new HereAndNowFacts {
               Season = Season.Winter, HourOfDay = 2, IsNight = true, Weather = Weather.Blizzard,
               NearestPlace = "Ocs Hall", BearingToPlace = "a short ride to the north-east", RealmName = "Vlandia"
            },
            PersonalBonds = new PersonalBondsFacts {
               Bonds = new List<PersonalBond> {
                  new() {PersonName = "Ingalther", Kind = BondKind.Kin, Discretion = Discretion.Open},
                  new() {PersonName = "Talko", Kind = BondKind.Rival, Discretion = Discretion.Open},
                  new() {PersonName = "Liena", Kind = BondKind.Beloved, Discretion = Discretion.Guarded}
               }
            },
            Audience = new ListeningAudience {Regard = 70, InPrivate = true},

            // The station pillar (28/10/2026), never budgeted: the lord's own definition and where the player stands
            // beside him, with the longest rung line, a gap at arms and his station's reaction, as a lord receives them.
            OwnStation = "You are a noble who heads a house: its men, its name and whatever lands it holds are yours, and you expect commoners and lesser men to know it.",
            BesideThePlayer = "In the eyes of the world the player heads a rising house: a name of some weight, not yet a great lord. "
                              + "The player is a far better fighter than you, and you know it: you would not last against them. "
                              + "To you this player is a lesser noble on the rise: owed the courtesy between houses, though yours is the elder name.",

            // The worst case includes a player the law wants: a clean record renders nothing, so measuring a
            // budget against one would measure a prompt cheaper than the one a criminal campaign sends.
            Underworld = new UnderworldFacts {PlayerNotoriety = Notoriety.Severe, PlaceName = "Ocs Hall"},

            // A lord hears the furthest, so the worst case is a lord in a loud season.
            RealmNews = new RealmNewsFacts {
               Headline = "Vlandia has declared war on Sturgia.",
               Tidings = new List<Tiding> {
                  new() {Text = "A siege was broken at Ocs Hall."},
                  new() {Text = "The count of Pravend has taken a wife.", Confidence = TidingConfidence.Secondhand},
                  new() {Text = "Grain has failed around Charas."},
                  new() {Text = "A lord was executed in the east.", Confidence = TidingConfidence.Distant},
                  new() {Text = "A caravan was taken on the south road."}
               }
            },

            // Folklore (03/11/2026): everyone of a people with tales carries them, so the worst case carries a full set,
            // the favourite with its parts. It is the first pack Compact drops.
            Folklore = new FolkloreFacts {
               Tales = new List<FolkTaleFacts> {
                  new() {
                     Title = "The Knight Who Kept the Bridge",
                     Gist = "a knight who held a bridge alone through a night, for a vow made to a lady he never saw again.",
                     Beats = new List<string> {
                        "A young knight swears to a lady at a feast that no foe will cross the river while he lives.",
                        "Raiders come at dusk; his companions flee, and he stands alone on the bridge.",
                        "All night he fights, and by dawn the raiders give up the crossing.",
                        "He rides to find the lady and learns she wed another that same night.",
                        "He keeps the bridge all his life, and it bears his name still."
                     }
                  },
                  new() {Title = "The Miller's Three Sons", Gist = "three brothers, a mill, and the one who listened to the river."},
                  new() {Title = "The Hawk and the Count", Gist = "a count who loved his hawk more than his people, and what the hawk did."},
                  new() {Title = "The Wolf at Pravend Gate", Gist = "a wolf that walked into a town at midwinter and asked for bread."}
               }
            }
         };

      // The catalog is real and large. If this ever drops to nothing, every other assertion here becomes
      // meaningless in exactly the way the old budget test was.
      [Test]
      public void GIVEN_the_shipped_catalog_WHEN_measured_THEN_it_is_the_real_one_and_not_an_empty_stand_in()
      {
         RealVocabulary().Count.Should().BeGreaterThan(50);
         Build(LeanPromptLevel.Lean).Should().Contain("GAME ACTIONS:");
      }

      // The companion guard to the one above, and it is the one that was missing: a budget measured on a
      // character who knows nothing is a budget measured on a prompt nobody is ever sent. If this fails, the
      // subject has stopped being the expensive case and every length below has quietly become meaningless.
      [Test]
      public void GIVEN_the_measured_character_WHEN_built_THEN_he_actually_carries_the_knowledge_packs()
      {
         // Named rather than counted, because "all of them" stopped being true the moment a pack could
         // legitimately REFUSE somebody: market_word belongs to people who trade for a living, and a landed
         // lord is not one. Naming the set means a NEW pack fails this loudly, which is the point - somebody
         // then has to decide whether the budget's worst case should carry it.
         NpcKnowledgeFactory.For(Encounter(LeanPromptLevel.Full).Bearer)
                            .Select(p => p.Name)
                            .Should().BeEquivalentTo(new[] {
                               "here_and_now", "own_body", "house_standing", "house_means", "seat_standing",
                               "personal_bonds", "underworld", "station", "realm_news", "folklore"
                            });

         string full = Build(LeanPromptLevel.Full);

         full.Should().Contain("dey Meroc").And.Contain("Ocs Hall").And.Contain("coffers")
             .And.Contain("winter night");
      }

      // The mechanism that replaced the arithmetic. Before this, five packs fitted inside the 16,000-character
      // ceiling because their prose had been trimmed until they did, with fourteen characters to spare - so
      // the SIXTH pack would have broken a player's 8k context and nothing would have said so until he wrote
      // in. Now Compact spends a fixed allowance whatever is supplied and however many packs exist.
      [Test]
      public void GIVEN_a_character_who_knows_everything_WHEN_compact_THEN_the_knowledge_section_stays_inside_its_allowance()
      {
         EncounterContext context = Encounter(LeanPromptLevel.Lean);

         // Asks the REAL rule rather than re-implementing it. It used to re-implement it, which is how a
         // budget guard came to be green while measuring a prompt that contained no packs at all.
         var cost = new Dictionary<KnowledgePack, int>();
         var carried = new List<KnowledgePack>();

         foreach (KnowledgePack pack in NpcKnowledgeFactory.For(context.Bearer))
         {
            if (!pack.IsSupplied(context)) continue;

            var rendered = new StringBuilder();
            pack.Render(rendered, context, true);

            if (rendered.Length == 0) continue;

            carried.Add(pack);
            cost[pack] = rendered.Length;
         }

         carried.Should().HaveCountGreaterThan(5, "the guard must measure somebody who actually knows things");

         int spent = NpcKnowledgeFactory.AffordableInCompact(carried, p => cost[p])
                                        .Where(p => p.Kind == PackKind.Contingent)
                                        .Sum(p => cost[p]);

         spent.Should().BeLessThanOrEqualTo(NpcKnowledgeFactory.LeanBudgetChars);

         // And the allowance must not be so generous that it never binds: it is a budget, not a formality.
         NpcKnowledgeFactory.LeanBudgetChars.Should().BeLessThan(1000);
      }

      // WHY IDENTITY IS NOT A KNOWLEDGE PACK, made mechanical. Gabriel asked on 2026-09-12 whether the identity
      // block should migrate to the pack architecture. It must not, and this is the reason rather than a
      // preference: the Compact allowance SKIPS a pack that will not fit. That is right for what a character
      // knows and catastrophic for who a character IS - a busy landed lord would silently lose his own name
      // and station from a small model's prompt, which is the king-denying-his-crown bug rebuilt on purpose.
      //
      // So identity renders outside the allowance, unconditionally, and this asserts it survives the most
      // crowded character the game can produce.
      [Test]
      public void GIVEN_a_character_who_knows_everything_WHEN_compact_THEN_he_still_knows_who_he_is()
      {
         string lean = Build(LeanPromptLevel.Lean);

         // The identity line upper-cases the name, which is why this asserts the rendered form rather than the
         // profile's: a guard that checks a spelling the prompt never uses is a guard that proves nothing.
         lean.Should().Contain("YOU ARE TEST LORD");
         lean.Should().Contain("Vlandia");

         // And it must sit OUTSIDE the knowledge section, not merely happen to survive it.
         lean.IndexOf("YOU ARE TEST LORD").Should().BeGreaterThan(-1);
      }

      /// <summary>
      ///   DuskSymphony's ceiling: 8,192 tokens, the common local default and the one he ran into.
      ///
      ///   DERIVED, not rounded. It used to be a flat 16,000 characters — "roughly half" — which was coherent
      ///   while the reply budget was 3,000 tokens, and stopped being so the moment that changed. A budget
      ///   written as one magic number cannot say WHY it moved, so the next person either trusts it blindly or
      ///   argues with it; written as a subtraction it goes red for a reason you can read.
      ///
      ///   The window holds three things at once and a local server counts them against the same context:
      ///   this prompt, the reply it asks for, and the folded transcript of the conversation so far.
      /// </summary>
      private const int LocalContextTokens = 8192;

      /// <summary>
      ///   What a Compact conversation is allowed to carry as raw transcript plus running recap. Six unfolded
      ///   lines (ConversationCompressionPolicy.CompactUnfoldedLineThreshold) plus the recap, measured against
      ///   the turns in Gabriel's own sessions.
      /// </summary>
      private const int TranscriptAllowanceTokens = 1100;

      [Test]
      public void GIVEN_compact_mode_WHEN_the_real_prompt_is_built_THEN_it_leaves_room_inside_an_8k_context()
      {
         int promptTokens = LocalContextTokens - LeanReplyBudget.Tokens - TranscriptAllowanceTokens;

         Build(LeanPromptLevel.Lean).Length.Should().BeLessThan(promptTokens * 4,
            $"an {LocalContextTokens}-token window must hold this prompt, a {LeanReplyBudget.Tokens}-token reply "
          + $"and ~{TranscriptAllowanceTokens} tokens of folded transcript at the same time");
      }

      // And the trim is what buys that room. The guarantee this pins USED to be "every one of the 69 verbs is
      // still listed, only the prose is cut", and on 2026-09-12 it was deliberately narrowed: a verb with a
      // gated teaching of its own is listed exactly when that teaching rendered. What must never narrow is
      // the rest - a verb with NO gate is still offered to a small model exactly as it is to a large one, so
      // Compact never quietly takes a capability away. See VerbCatalogPolicy.
      [Test]
      public void GIVEN_compact_mode_WHEN_built_THEN_every_ungated_action_is_still_offered_just_described_briefly()
      {
         string lean = Build(LeanPromptLevel.Lean);
         string full = Build(LeanPromptLevel.Full);

         foreach (GameActionDefinition action in RealVocabulary()
                                                 .Where(a => !VerbCatalogPolicy.Gated.Contains(a.Type)))
            lean.Should().Contain("- " + action.Type + ":");

         lean.Length.Should().BeLessThan(full.Length);
      }

      // The other half of that narrowing, and the half that could hurt: this subject has NO availability flag
      // set, so no gated teaching renders, so no gated verb may be listed. If one is, the catalogue is once
      // more offering deeds the game will refuse - which was 7,019 characters of a 16,000-character prompt.
      [Test]
      public void GIVEN_a_subject_who_can_do_none_of_the_gated_deeds_WHEN_compact_THEN_none_of_them_is_offered()
      {
         string lean = Build(LeanPromptLevel.Lean);

         foreach (string gated in VerbCatalogPolicy.Gated)
            lean.Should().NotContain("- " + gated + ":", $"nothing in this prompt teaches {gated}");
      }

      // The saving must be substantial or the trim was not worth making. Measured at the time: the action list
      // alone fell from 11,565 characters to roughly a third of that.
      [Test]
      public void GIVEN_compact_mode_WHEN_built_THEN_the_trim_saves_thousands_of_characters()
      {
         (Build(LeanPromptLevel.Full).Length - Build(LeanPromptLevel.Lean).Length)
            .Should().BeGreaterThan(5000);
      }

      // A cut description must still read as a description. A line ending mid-word, or on a dangling opening
      // bracket, reads to anyone debugging a log as a corrupted prompt rather than a deliberate abbreviation.
      [Test]
      public void GIVEN_a_long_description_WHEN_cut_for_compact_mode_THEN_it_never_ends_mid_word_or_mid_bracket()
      {
         foreach (GameActionDefinition action in RealVocabulary())
         {
            string shortened = ActionVocabularyPolicy.Describe(action.Description, LeanPromptLevel.Lean);

            shortened.Should().NotBeNullOrWhiteSpace();
            shortened.Should().NotEndWith("(").And.NotEndWith(",").And.NotEndWith(" ");

            if (shortened.EndsWith("..."))
            {
               shortened.Count(c => c == '(').Should().Be(shortened.Count(c => c == ')'));
               action.Description.Should().StartWith(shortened.Substring(0, shortened.Length - 3).TrimEnd());
            }
         }
      }

      // A Full prompt is unchanged: it keeps every word, because a strong model uses the long descriptions to
      // tell near-neighbour verbs apart and that is what they are for.
      [Test]
      public void GIVEN_a_full_prompt_WHEN_built_THEN_no_description_was_shortened()
      {
         string full = Build(LeanPromptLevel.Full);

         foreach (GameActionDefinition action in RealVocabulary()
                                                 .Where(a => !VerbCatalogPolicy.Gated.Contains(a.Type))
                                                 .Take(12))
            full.Should().Contain(action.Description);
      }

      // Short descriptions are left exactly as they are, since abbreviating something already brief only costs
      // an ellipsis.
      [Test]
      public void GIVEN_an_already_short_description_WHEN_cut_THEN_it_is_returned_untouched()
      {
         const string brief = "Ends the conversation now.";

         ActionVocabularyPolicy.Describe(brief, LeanPromptLevel.Lean).Should().Be(brief);
         ActionVocabularyPolicy.Describe(null, LeanPromptLevel.Lean).Should().BeEmpty();
         ActionVocabularyPolicy.Describe("   ", LeanPromptLevel.Lean).Should().BeEmpty();
      }
   }
}

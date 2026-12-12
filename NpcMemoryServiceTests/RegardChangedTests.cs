// Code written by Gabriel Mailhot, 29/09/2026.
// tashmetu (Nexus, 29/09/2026): a player of his bridge wanted a character's regard to move the game's own relation. CR
// keeps the two apart on purpose (the native relation is clan-wide, and regard's pacing is an anti-farming rule), and
// offers a notice instead: every change of regard, from the one place regard changes, with why. A listener that misses
// changes (a letter, a quest) would drift out of step; one that hears a non-change would act on nothing; one that
// throws must never undo the change or silence the others.

#region

using System.Collections.Generic;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Services;
using NpcMemoryService.Core.Standing;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   [TestFixture]
   [NonParallelizable] // the event is static: a parallel test's changes would reach these listeners
   public class RegardChangedTests
   {
      private static NpcProfile Profile(int regard) => new() {Id = "npc_1", Name = "Rhagaea", Clan = "c", Faction = "f", ReputationWithPlayer = regard};

      // The notice a listener acts on: who, from what, to what, and why.
      [Test]
      public void GIVEN_a_listener_WHEN_regard_changes_THEN_it_hears_who_before_after_and_why()
      {
         var heard = new List<RegardChange>();
         void Listen(RegardChange c) => heard.Add(c);
         ProfileMutator.RegardChanged += Listen;
         try
         {
            ProfileMutator.ApplyReputationDelta(Profile(14), 1, RegardCause.Letter);
         }
         finally { ProfileMutator.RegardChanged -= Listen; }

         heard.Should().ContainSingle();
         heard[0].NpcId.Should().Be("npc_1");
         heard[0].Before.Should().Be(14);
         heard[0].After.Should().Be(15);
         heard[0].Cause.Should().Be(RegardCause.Letter);
      }

      // Regard already at the ceiling does not move, and a listener must not be told it did.
      [Test]
      public void GIVEN_regard_at_the_ceiling_WHEN_it_would_rise_THEN_nothing_is_heard()
      {
         var heard = new List<RegardChange>();
         void Listen(RegardChange c) => heard.Add(c);
         ProfileMutator.RegardChanged += Listen;
         try
         {
            ProfileMutator.ApplyReputationDelta(Profile(100), 5, RegardCause.Quest);
         }
         finally { ProfileMutator.RegardChanged -= Listen; }

         heard.Should().BeEmpty();
      }

      // One listener's fault is its own: the change stands, and the next listener still hears it.
      [Test]
      public void GIVEN_a_listener_that_throws_WHEN_regard_changes_THEN_the_change_stands_and_others_still_hear_it()
      {
         var heard = new List<RegardChange>();
         void Throws(RegardChange c) => throw new System.InvalidOperationException("a bad listener");
         void Listen(RegardChange c) => heard.Add(c);
         ProfileMutator.RegardChanged += Throws;
         ProfileMutator.RegardChanged += Listen;
         NpcProfile p = Profile(0);
         try
         {
            ProfileMutator.ApplyReputationDelta(p, -3, RegardCause.Violence);
         }
         finally
         {
            ProfileMutator.RegardChanged -= Throws;
            ProfileMutator.RegardChanged -= Listen;
         }

         p.ReputationWithPlayer.Should().Be(-3);
         heard.Should().ContainSingle();
      }
   
      // tashmetu (30/09/2026), testing his mirror: cr.test all moves regard on real characters and restores it behind the
      // listener's back, so a mod mirroring regard into the game's relation keeps what the test left (+3 then -1 from
      // the letter test alone). While a self-test runs, every change is reported as self_test, whatever its own cause.
      [Test]
      public void GIVEN_a_self_test_running_WHEN_a_change_is_reported_THEN_its_cause_is_self_test()
      {
         RegardCause.AsReported(RegardCause.Letter, selfTestRunning: true).Should().Be(RegardCause.SelfTest);
      }

      // Outside a self-test the real cause goes through untouched.
      [Test]
      public void GIVEN_no_self_test_WHEN_a_change_is_reported_THEN_its_own_cause_goes_through()
      {
         RegardCause.AsReported(RegardCause.Letter, selfTestRunning: false).Should().Be(RegardCause.Letter);
      }

      // tashmetu (12/12/2026) moves regard from his own mods (a night together, a duel, a rescue) through CR's public door;
      // Gabriel ruled no cap, a trace instead. The trace is the cause: a mirror into the game's relation, or a player
      // reading the log, must tell which mod moved regard and for what, and tell it apart from CR's own causes.
      // STAKE: a mod's change reported as "unspecified" leaves nobody able to say where a sudden +30 came from.
      [Test]
      public void GIVEN_a_mod_and_what_it_felt_WHEN_the_cause_is_built_THEN_it_names_the_mod_and_the_deed()
      {
         RegardCause.FromMod("bonds", "night").Should().Be("mod:bonds:night");
      }

      // tashmetu wrote he would send "bonds:<what>" as the cause; with the mod id "bonds" beside it the trace must not read
      // "mod:bonds:bonds:night".
      // STAKE: a doubled id splits one mod's changes across two names for a listener that groups by cause.
      [Test]
      public void GIVEN_a_what_that_already_names_the_mod_WHEN_the_cause_is_built_THEN_the_mod_is_not_named_twice()
      {
         RegardCause.FromMod("bonds", "bonds:night").Should().Be("mod:bonds:night");
      }

      // A caller that gives no mod id or no what still leaves a trace that says it came from outside CR.
      // STAKE: a blank id must never pass for one of CR's own causes.
      [Test]
      public void GIVEN_a_blank_mod_or_what_WHEN_the_cause_is_built_THEN_it_still_reads_as_a_mod_change()
      {
         RegardCause.FromMod("  ", "duel").Should().Be("mod:unnamed:duel");
         RegardCause.FromMod("bonds", null).Should().Be("mod:bonds");
      }
   }
}

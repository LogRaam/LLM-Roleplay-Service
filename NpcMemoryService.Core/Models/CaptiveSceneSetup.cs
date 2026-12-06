// Code written by Gabriel Mailhot, 05/12/2026.
// How a captive scene is STAGED when it opens (Gabriel 05/12/2026: "il pourrait y avoir plusieurs mises en scene qui
// permet au LLM d'exploiter de nouveaux setups"). One is drawn at scene start (a weighted RND, never the same one twice
// in a row: CaptiveSetupPolicy). Most only colour the opening beat; the blindfold is a constraint that holds the WHOLE
// scene (Gabriel 05/12/2026: "les yeux bandes tient toute la scene"). More setups come later.
namespace NpcMemoryService.Core.Models
{
   /// <summary>The way a captive scene is set when it opens; its framing (and, for the blindfold, a scene-long rule).</summary>
   public enum CaptiveSceneSetup
   {
      /// <summary>No special staging: the scene opens as it always did. The default, so a stock scene is unchanged.</summary>
      None = 0,

      /// <summary>The prisoner is dragged before the gathered band: the public, everyone-watching opening (today's scene).</summary>
      PublicCircle,

      /// <summary>
      ///   The prisoner is blindfolded for the WHOLE scene: he sees nothing. Everything is rendered by what he hears,
      ///   smells, feels and tastes, never by sight. A scene-long constraint, not just an opening.
      /// </summary>
      Blindfolded,

      /// <summary>The prisoner was asleep; the captors slipped into the cell and woke him, warning him to keep quiet.</summary>
      AsleepAmbush,

      /// <summary>
      ///   The prisoner is bound face-down over a table, wrists and ankles lashed to the legs, stripped below the waist,
      ///   the band waiting their turn behind him. A scene-long fixed position; he cannot rise, turn, or see behind him.
      /// </summary>
      BoundToTable,

      /// <summary>
      ///   A pitch-dark cell: the prisoner sees nothing, not by a blindfold but by the dark. Same scene-long no-sight rule
      ///   as Blindfolded (everything by sound, smell, touch), diegetically.
      /// </summary>
      DarkCell,

      /// <summary>The prisoner was lost at dice among the band; the winner claims the first turn, the others grumble for theirs.</summary>
      GamblingStake,

      /// <summary>The chief uses the prisoner before her own men, to assert her authority: "this is what we do to a lord".</summary>
      ChiefsLesson,

      /// <summary>A lone captor, no band: methodical, unhurried, transactional. The dread of quiet rather than of a crowd.</summary>
      ColdOpen,

      /// <summary>The prisoner is being CLAIMED as property, marked with a collar or a brand: a cold possessive ritual.</summary>
      MarkingRitual,

      /// <summary>
      ///   The prisoner is suspended by the wrists, arms drawn above the head, the weight on them, feet barely on the
      ///   ground. A scene-long position: they cannot lower their arms, cover themselves, or move away.
      /// </summary>
      Suspended,

      /// <summary>
      ///   The prisoner is taken WITH a bonded companion who is also captive; the captor's aim is to COERCE the player
      ///   into using or hurting the companion. Needs a companion present. The demand and the companion's reaction are
      ///   played; whether the player complies is the player's own choice (the scene never narrates what the player does).
      /// </summary>
      ForcedOnCompanion,

      /// <summary>
      ///   A chief-woman means to get a child by the prisoner BECAUSE he is a lord: noble blood to steal and keep. The
      ///   band force the coupling as a rite. Needs a female chief, a compatible orientation, and a noble male player
      ///   (the eligibility lever). Can tie to the real pregnancy system when wired to the game.
      /// </summary>
      BreedingCeremony,

      /// <summary>The prisoner believed he was negotiating his ransom; the captor let him, then it turns: no ransom, only this.</summary>
      RansomThatTurns,

      /// <summary>The band stage a mock court for the crimes of the prisoner's kind, the sentence carried out as the scene (Revenge).</summary>
      MockTribunal,

      /// <summary>
      ///   The prisoner and a bonded companion are both captive; the band means to take the companion, and the prisoner must
      ///   TAKE PART WITH THEM, or the companion hangs at dawn (Gabriel 06/12/2026: "si le joueur ne participe pas avec sa
      ///   bande, la prisonniere sera pendue a l'aube"). Unlike <see cref="ForcedOnCompanion" />, the captors act on the
      ///   companion too. Needs a companion present. Whether the prisoner joins is his own choice, never narrated.
      /// </summary>
      ForcedWithTheBand,

      /// <summary>
      ///   The mirror of <see cref="ForcedOnCompanion" /> (Gabriel 06/12/2026): the COMPANION is coerced to use the prisoner,
      ///   under a threat to the prisoner. The act is the companion's, voiced by the companion; the captors only demand and
      ///   threaten. Needs a companion present.
      /// </summary>
      CompanionForcedOnPlayer
   }
}

// Code written by Gabriel Mailhot, 01/12/2026.
// A captor's own character in a captive scene, so the scene's shape emerges from WHO is in the room rather than a
// fixed structure (Gabriel 01/12/2026: "les traits, l'humeur, l'historique [...] devraient influencer le
// deroulement [...] enrichir chaque NPC aleatoirement pour leur donner un caractere propre"). Drawn per captor at
// scene start by CalradiaRemembers.Logic.Captivity.CaptorAppetitePolicy (weighted, leaning on a real hero's own
// kinks when it has them). The lead's appetite is what makes "the chief takes first" and "the chief only watches"
// two draws rather than two hard-coded modes.

namespace NpcMemoryService.Core.Models
{
   /// <summary>What a captor WANTS from a captive scene, shaping how (and whether) they act.</summary>
   public enum CaptorAppetite
   {
      /// <summary>Nothing drawn (the feature is off): the prompt says nothing, so a stock scene is unchanged.</summary>
      Unset = 0,

      /// <summary>Wants the captive for themselves and takes their own turn, hands on the prisoner.</summary>
      HandsOn,

      /// <summary>Their pleasure is to WATCH and direct; they set the others on the prisoner and need not touch at all.</summary>
      Voyeur,

      /// <summary>Crude, fast, impatient: takes roughly and without ceremony.</summary>
      Brute,

      /// <summary>Cruel and unhurried: the prisoner's pain and fear matter more than any release.</summary>
      Sadist,

      /// <summary>Claims the prisoner as theirs and resents the others touching what is theirs.</summary>
      Possessive,

      /// <summary>Drawn to humiliation over the act itself: degrades, mocks, marks, makes the prisoner perform.</summary>
      Degrader,

      /// <summary>Has no strong appetite of their own: follows the lead's cue, joins in when told, hangs back otherwise.</summary>
      Follower
   }
}

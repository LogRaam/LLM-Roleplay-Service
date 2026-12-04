// Code written by Gabriel Mailhot, 03/12/2026.
// The Temptation pillar (an NPC who wants the married player, the mirror of Stolen Love): what she wants of him and how she
// goes about it. Decided per NPC by CalradiaRemembers.Logic.Romance.TemptationIntentPolicy from her traits and her
// culture, carried to the prompt by EncounterContext. Gabriel 03/12/2026: "une femme ouverte a la polygamie voudra etre
// une seconde ou meme une tierce femme dans la vie du joueur. Mais une femme qui n'est pas ouverte a la polygamie
// preferera un amant cache.. et eventuellement elle souhaitera que le joueur la choisisse elle plutot que l'autre."
// Defined here, once, so the mod's policy and the SDK's prompt read the same values (the CaptorAppetite precedent).

namespace NpcMemoryService.Core.Models
{
   /// <summary>What an NPC who wants the married player is after.</summary>
   public enum TemptationGoal
   {
      /// <summary>She does not pursue him: the prompt says nothing, so the shipped game is unchanged.</summary>
      None = 0,

      /// <summary>A bond beside the marriage, a second or third partner (the take_as_consort road).</summary>
      Consort,

      /// <summary>A hidden lover (SecretLover), the road that in time asks him to choose her over the spouse.</summary>
      HiddenLover
   }

   /// <summary>How she goes about it, from her temperament.</summary>
   public enum TemptationTactic
   {
      /// <summary>She does not pursue him.</summary>
      None = 0,

      /// <summary>She argues what he gives up by leaving, what he will wonder about for the rest of his life.</summary>
      WhatTheyWouldLose,

      /// <summary>She uses her body and her nearness.</summary>
      Body,

      /// <summary>She lures him by being the one who knows him, who listened.</summary>
      Intimacy,

      /// <summary>She stings his pride: a man like him should take what he wants, not heel to a vow.</summary>
      Pride
   }
}

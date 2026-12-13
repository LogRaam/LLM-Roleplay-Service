// Code written by Gabriel Mailhot, 13/12/2026.
// Coffee (Discord, 13/12/2026): "I want to talk but without a certain person. Instead of asking for private and re-inviting
// someone, perhaps we can ask an npc to leave." Gabriel (13/12/2026): one is asked to leave in the chat itself, and "c'est
// plutot le jeu de pouvoir qui doit determiner comment ca se passe": one under the main character's orders is sent out by
// the main character; the player's own companion leaves only if the player decides. So the speaker is told, beside each
// witness, whose word sends them out.

namespace NpcMemoryService.Core.Models
{
   /// <summary>Whose word sends a witness out of the conversation, as the host reads the room for the one speaking.</summary>
   public enum WitnessAuthority
   {
      /// <summary>Not stated: nothing is printed (a flavour witness, a council seat, an older host).</summary>
      Unstated,

      /// <summary>They answer to the one speaking (their vassal, their clan, a guest in their own hall): they leave at the speaker's word.</summary>
      AnswersToYou,

      /// <summary>They are the player's own (a companion, a prisoner, a vassal): they leave only at the player's word.</summary>
      AnswersToThePlayer,

      /// <summary>No one present commands them (a peer, a stranger, someone above the speaker): they decide for themselves.</summary>
      AnswersToNoOneHere
   }
}

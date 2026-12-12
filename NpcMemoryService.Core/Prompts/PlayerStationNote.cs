// Code written by Gabriel Mailhot, 12/12/2026.
// Who the player IS in the world today, said in the present tense to a character who knows them.
//
// Player report (Dutch [CHIM], Discord 10/12/2026): "NPCs should, when writing a letter, reference [...] most notable
// ingame data about PC so they don't seem stuck in the past (eg I became an Archon but NPC still thinks me a
// mercenary)". Nothing told a character who had met the player what the player had since become. PlayerStandingNote
// says what the player is to THIS character's realm (liege, paymaster, fellow vassal, nothing), so a lord of another
// realm read "bound by nothing"; the fame line is only for strangers; the clan tier was read only inside the attraction
// block; the world state lists realms and their holdings but never their rulers. The character's memories were all
// that was left, and the newest of them could be a year old: the player was still the mercenary they had once met.
//
// The line is public knowledge (a crown, an oath, a contract, the holdings of a house), so it is never given to a
// stranger for whom the player's name is news: the fame line decides what they know.

#region

using System.Collections.Generic;
using NpcMemoryService.Core.Models;

#endregion

namespace NpcMemoryService.Core.Prompts
{
   /// <summary>The one sentence that says who the player is in the world today, and the reading that goes with it.</summary>
   public static class PlayerStationNote
   {
      /// <summary>What a character is told to do with an older memory that shows the player as they once were.</summary>
      public const string OlderNews =
         "This is who they are now. A memory of yours that shows them as they were before (a mercenary, a captain without " +
         "land, a lesser house) is older news: speak or write to who they are today, and if their rise or fall is news to " +
         "you, you may remark on it.";

      /// <summary>"Their station today: they rule Vlandia as its King; their house is of noble standing, holding 2 towns and 1 castle." Null for null facts.</summary>
      public static string? Line(PlayerStationFacts? f)
      {
         if (f == null) return null;

         var parts = new List<string> {Realm(f), $"their house is of {PromptBuilder.ClanTierLabel(f.ClanTier)} standing, {Holdings(f)}"};

         return "Their station today: " + string.Join("; ", parts) + ".";
      }

      private static string Realm(PlayerStationFacts f)
      {
         if (!string.IsNullOrWhiteSpace(f.RuledRealmName))
            return string.IsNullOrWhiteSpace(f.RulerTitle)
               ? $"they rule {f.RuledRealmName!.Trim()}"
               : $"they rule {f.RuledRealmName!.Trim()} as its {f.RulerTitle!.Trim()}";
         if (string.IsNullOrWhiteSpace(f.ServedRealmName)) return "they are sworn to no realm";

         return f.IsMercenary
            ? $"they fight for {f.ServedRealmName!.Trim()} as mercenaries, for pay and not by oath"
            : $"they are sworn to {f.ServedRealmName!.Trim()}";
      }

      private static string Holdings(PlayerStationFacts f)
      {
         if (f.Towns <= 0 && f.Castles <= 0) return "holding no town or castle";

         var held = new List<string>();
         if (f.Towns > 0) held.Add(f.Towns == 1 ? "1 town" : $"{f.Towns} towns");
         if (f.Castles > 0) held.Add(f.Castles == 1 ? "1 castle" : $"{f.Castles} castles");

         return "holding " + string.Join(" and ", held);
      }
   }
}

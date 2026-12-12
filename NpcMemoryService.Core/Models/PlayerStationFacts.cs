// Code written by Gabriel Mailhot, 12/12/2026.
// The player's station today (Dutch [CHIM], Discord 10/12/2026: "I became an Archon but NPC still thinks me a
// mercenary"). Rendered by Prompts.PlayerStationNote; here because EncounterContext carries it.

namespace NpcMemoryService.Core.Models
{
   /// <summary>The player's station today, as the host reads it from the game.</summary>
   public sealed class PlayerStationFacts
   {
      /// <summary>The realm the player rules, or null when they rule none.</summary>
      public string? RuledRealmName { get; init; }

      /// <summary>That realm's own word for its ruler ("Emperor", "Khan"), or null.</summary>
      public string? RulerTitle { get; init; }

      /// <summary>The realm the player's house belongs to without ruling it (sworn or hired), or null.</summary>
      public string? ServedRealmName { get; init; }

      /// <summary>The house serves <see cref="ServedRealmName" /> under a mercenary contract, not by oath.</summary>
      public bool IsMercenary { get; init; }

      /// <summary>The game's tier of the player's house (0 to 6).</summary>
      public int ClanTier { get; init; }

      /// <summary>Towns the player's house holds.</summary>
      public int Towns { get; init; }

      /// <summary>Castles the player's house holds.</summary>
      public int Castles { get; init; }
   }
}

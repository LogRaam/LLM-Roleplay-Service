// Code written by Gabriel Mailhot, 04/12/2026.
// whiskeypatt (Discord, 01-04/12/2026): his character is called "Drake Ashborne Ashborne", then "Drake Ashborne Ashborne
// Ashborne Ashborne", whatever the writer style. The player can type a family name into the hero's own name, and the clan
// he founds often carries the same word. The prompt then showed "Name: Drake Ashborne" over "Clan: Ashborne", the
// prisoner's line and the hero labels wrote "Drake Ashborne of Ashborne", and the model joined the two and kept copying
// its own doubled form from the history. This tells when the name already ends with the house, so the house is not
// written a second time.

#region

using System;

#endregion

namespace NpcMemoryService.Core.Prompts
{
   /// <summary>Whether a character's name already carries their house as its last word or words.</summary>
   public static class HouseInNamePolicy
   {
      /// <summary>
      ///   True when <paramref name="name" /> ends with <paramref name="house" /> as whole words ("Drake Ashborne" and
      ///   "Ashborne"), ignoring case; false when either is blank or the house is only part of a word ("Ashborneson").
      /// </summary>
      public static bool NameCarriesHouse(string name, string house)
      {
         if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(house)) return false;

         string n = name.Trim();
         string h = house.Trim();
         if (!n.EndsWith(h, StringComparison.OrdinalIgnoreCase)) return false;
         if (n.Length == h.Length) return true;

         char before = n[n.Length - h.Length - 1];

         return char.IsWhiteSpace(before) || before == '-';
      }
   }
}

// Code written by Gabriel Mailhot, 31/07/2026.
// Age is never injected into the prompt today, so young lords (20-25) narrate themselves as if
// old and long-lived (player report). This turns a raw age into a natural life-stage phrase for
// the NPC identity prompt; kept pure so the bands are unit-tested independently of PromptBuilder.
// The number itself remains the anchor the LLM is told to respect; this phrase is only colour.

namespace NpcMemoryService.Core.Prompts
{
   /// <summary>
   ///   Maps a hero's age in years to a short life-stage phrase for the identity directive.
   /// </summary>
   public static class LifeStageDescriber
   {
      /// <summary>
      ///   Describes the life stage matching <paramref name="age" />. Returns an empty string for
      ///   an unknown age (0 or negative), so the caller can omit the age line entirely for a
      ///   profile whose age was never captured (e.g. loaded from a save predating this field).
      /// </summary>
      public static string Describe(int age)
      {
         if (age <= 0) return "";
         if (age < 25) return "in the flush of youth";
         if (age < 40) return "in the prime of life";
         if (age < 55) return "in your middle years";
         return "an elder of many winters";
      }

      /// <summary>
      ///   A worldliness cue for the identity directive: how much the world has tempered this character, by age.
      ///   whiskeypatt (Discord, 04/12/2026): an 18-year-old lady spoke "way beyond her age [...] bordering on an old
      ///   woman [...] or a seer". The life-stage phrase forbids CLAIMING a long life; this shapes the OUTLOOK -- a young
      ///   one green and unseasoned, an elder measured -- so the young do not speak with a sage's wisdom they cannot have.
      ///   Empty for an unknown age (0 or less), like <see cref="Describe" />, so the caller omits it.
      /// </summary>
      public static string Worldliness(int age)
      {
         if (age <= 0) return "";
         if (age < 25)
            return "Your sense of the world is still green and unfinished: you feel before you weigh, you speak with the heat and "
                   + "certainty of someone not yet often proven wrong, and you do NOT carry the wisdom of long years -- never sound "
                   + "like a sage or a seer.";
         if (age < 40) return "You have been proven wrong enough times to weigh your words, without the slow caution of old age.";
         if (age < 55) return "You have seen enough that little surprises you; your judgement is seasoned.";
         return "Long years have made you measured and wise: you have seen how things turn, and you speak with a patience you no longer need to prove.";
      }
   }
}

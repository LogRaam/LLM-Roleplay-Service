// Code written by Gabriel Mailhot, 29/10/2026.
// How long a character's replies run, as the player chooses. RaveN017Mod (Nexus PM, 29/10/2026) found the replies too
// long, "like a novel", next to the short replies he was used to, and asked for a minimum and maximum word count.
// Counted in sentences rather than words: a word cap cuts a reply off mid-sentence, and a model counts sentences far
// better than words. Full is the length the mod has always taught, so nothing changes for a player who never touches it.
// Coffee (Discord 08/12/2026, GLM 5.2): "Full or Balanced both seem to generate long replies... Short is better and
// actually short at start, but gets closer to the long replies... the more I speak to someone... it also seems to get
// extra long when flirting or intimacy." Measured the same day (ReplyLengthLiveTests, GLM 5.2): Balanced ran 6.3
// sentences, after twenty long exchanges 12.9, and Short 9.6; the length taught at the top of the prompt loses to the
// model's own earlier replies. Restated on the player's last line it held Short at 4.2 and Balanced at 4.8 even then.
// Gabriel (08/12/2026): "go pour la correction, intimite incluse".

#region

using System.Collections.Generic;

#endregion

namespace NpcMemoryService.Core.Prompts
{
   /// <summary>How long a character's spoken replies run.</summary>
   public enum ReplyLength
   {
      /// <summary>The shipped length: 3 to 7 sentences, longer for a story or strong feeling.</summary>
      Full,

      /// <summary>2 to 4 sentences, up to 6 for a story or strong feeling.</summary>
      Balanced,

      /// <summary>1 to 3 sentences, always.</summary>
      Short
   }

   /// <summary>The length lines DIALOGUE STYLE teaches for each <see cref="ReplyLength" />. Pure.</summary>
   public static class ReplyLengthPolicy
   {
      /// <summary>The lines that say how long a reply runs, in the order they are written.</summary>
      public static IReadOnlyList<string> Lines(ReplyLength length) => length switch {
         ReplyLength.Short => new[] {
            "- 1 to 3 sentences, always: the player chose short replies. Say the one thing that matters.",
            "- Even a story, a memory or a strong feeling stays within three sentences.",
            "- One sentence is often enough for a confirmation or a quick question.",
            "- A stage direction counts toward that length."
         },
         ReplyLength.Balanced => new[] {
            "- 2 to 4 sentences for normal exchanges: the player chose replies of middling length.",
            "- Up to 6 only when telling a story, recalling the past or expressing strong emotion.",
            "- One sentence for trivial confirmations or quick questions.",
            "- A stage direction counts toward that length."
         },
         _ => new[] {
            "- 3-7 sentences for normal exchanges.",
            "- Longer when telling stories, recalling past events, explaining politics,",
            "  or expressing strong emotion. Take your time when the moment warrants it.",
            "- Brief one or two sentences only for trivial confirmations or quick questions."
         }
      };

      /// <summary>
      ///   True when a narrative style may lengthen replies beyond the lines above. Only at Full: a length the player
      ///   set on purpose holds, whatever the style's own rhythm.
      /// </summary>
      public static bool StyleMayLengthen(ReplyLength length) => length == ReplyLength.Full;

      /// <summary>
      ///   The chosen length restated under the player's newest line, on the wire only, so it is the last thing the model
      ///   reads before it answers. Null at Full: the shipped length is left to the prompt, as it always was.
      /// </summary>
      public static string? TurnReminder(ReplyLength length) => length switch {
         ReplyLength.Short => "[A note to you, not words the player said. LENGTH: 1 to 3 sentences in the whole reply, narration "
                              + "and gestures included, even in an intimate or emotional moment. The player chose short replies.]",
         ReplyLength.Balanced => "[A note to you, not words the player said. LENGTH: 2 to 4 sentences in the whole reply, narration "
                                 + "and gestures included; up to 6 only for a story or a strong feeling, an intimate moment included. "
                                 + "The player chose replies of middling length.]",
         _ => null
      };

      /// <summary>
      ///   The line that keeps an intimate scene's licence for rich description within the chosen length. Null at Full,
      ///   where the licence reads as it always did.
      /// </summary>
      public static string? IntimateBound(ReplyLength length) => length switch {
         ReplyLength.Short => "RICH, NOT LONG: the player chose short replies. An intimate beat still fits in 1 to 3 sentences: "
                              + "choose the one or two strongest images, never a catalogue.",
         ReplyLength.Balanced => "RICH, NOT LONG: the player chose replies of middling length. An intimate beat fits in 2 to 6 "
                                 + "sentences: choose the strongest images, never a catalogue.",
         _ => null
      };
   }
}

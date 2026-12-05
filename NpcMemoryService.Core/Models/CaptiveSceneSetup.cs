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
      AsleepAmbush
   }
}

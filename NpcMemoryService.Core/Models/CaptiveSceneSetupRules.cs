// Code written by Gabriel Mailhot, 06/12/2026.
// WHY: in two coercion stagings the captors never lay a hand on the prisoner (Gabriel 06/12/2026: "L'autre scene ou
// seul le joueur agit est aussi valide. Et il pourrait y avoir une autre scene ou c'est le compagnon qui doit agir sur
// le joueur."). The prompt builder used to render the ordinary "act on the prisoner" beat for them and then append a
// paragraph saying "THIS BEAT OVERRIDES THE STAGE ... ABOVE", leaving the model to arbitrate between two contradictory
// instructions; it inverted the scene in the bench (the captors took the player in front of the companion). The engine
// knows the staging when it builds the prompt, so it resolves the conflict itself: one list, here, beside the enum it
// classifies. The mod's CaptiveCoercionPolicy.BandActs reads the same list.

namespace NpcMemoryService.Core.Models
{
    /// <summary>What a captive staging means for who the captors act on.</summary>
    public static class CaptiveSceneSetupRules
    {
        /// <summary>
        ///   True when the captors themselves act on the prisoner's body in this staging (every staging but two). False
        ///   for <see cref="CaptiveSceneSetup.ForcedOnCompanion" /> (the prisoner is made to act on the companion) and
        ///   <see cref="CaptiveSceneSetup.CompanionForcedOnPlayer" /> (the companion is made to act on the prisoner): there
        ///   the captors' part is the demand and the threat, and the coerced act is the WHOLE scene.
        ///   <see cref="CaptiveSceneSetup.ForcedWithTheBand" /> stays true for the band (they take the companion, and the
        ///   prisoner joins them).
        /// </summary>
        public static bool CaptorsActThemselves(CaptiveSceneSetup setup)
            => setup != CaptiveSceneSetup.ForcedOnCompanion && setup != CaptiveSceneSetup.CompanionForcedOnPlayer;
    }
}

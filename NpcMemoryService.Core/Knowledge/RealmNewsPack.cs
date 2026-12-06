// Code written by Gabriel Mailhot, 12/09/2026.
// Knowledge composition, increment 10. See RealmNewsFacts for the audit finding: the news already reached the
// prompt, and its REACH was the same four lines for a village headman and a marshal of the realm.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NpcMemoryService.Core.Models;

#endregion

namespace NpcMemoryService.Core.Knowledge
{
    /// <summary>
    ///   What word has brought this character about the wider world, in the amount their station actually
    ///   commands. The pack the depth axis was invented for.
    /// </summary>
    public sealed class RealmNewsPack : KnowledgePack
    {
        /// <summary>How many tidings a COMPACT prompt can carry, whatever the character's reach.</summary>
        public const int LeanTidings = 2;

        public override string Name => "realm_news";

        public override string Covers =>
            "The great happening of the realm, which everyone hears, and the lesser news that word has brought "
            + "this particular character - as much of it as somebody in their position would actually have. A "
            + "lord keeps couriers, a court, and men whose business is knowing things; a villager has the "
            + "market. Same world, different reach.";

        /// <summary>
        ///   News moves. Rendered below the encounter marker with the rest of what cannot be cached, rather
        ///   than up in the identity block where it would cost every later section its prefix.
        /// </summary>
        public override PackVolatility Volatility => PackVolatility.PerEncounter;

        /// <summary>The wider world. It matters, and it matters less than the room he is standing in.</summary>
        public override int DropPriority => 45;

        /// <summary>
        ///   Everybody hears something; how much depends on what they are. A lord's word reaches furthest, a
        ///   notable hears his own region well, and an ordinary soul hears what comes through the market.
        ///   <para>
        ///     This is the composition rule the pack exists for, and the one the host used to answer with a
        ///     constant four.
        ///   </para>
        /// </summary>
        public override KnowledgeDepth DepthFor(KnowledgeBearer? bearer)
        {
            if (bearer == null) return KnowledgeDepth.None;

            // NO POST, NO NEWS (Gabriel's rule, 12/09/2026). Reach is what this pack measures, and a man in a
            // cell has none: no couriers, no court, no market. He keeps what he knew when the door shut, which
            // is the ordinary history's business, not this pack's. house_means and seat_standing honoured this
            // from the day the flag existed; this pack and underworld did not, so a captive was reading the
            // CURRENT fortunes of his realm from a dungeon (audit, 15/09/2026).
            // Since 16/11/2026 (Schmidt; Gabriel): he keeps what he knew when the door shut, when the host stopped his
            // news on that day; told then as what he last heard, at the reach his station had.
            if (bearer.IsCutOff && !bearer.NewsStoppedOnCaptureDay) return KnowledgeDepth.None;

            // A ruler keeps the widest net of all (CatWithFourEyes, Discord 04/12/2026; Gabriel 06/12/2026: "go").
            if (bearer.IsRuler) return KnowledgeDepth.Deep;
            if (bearer.IsLord || bearer.OwnHouseIsPlayerHouse) return KnowledgeDepth.Knowing;
            if (bearer.IsNotable) return KnowledgeDepth.Ordinary;

            return KnowledgeDepth.Slight;
        }

        /// <summary>
        ///   Quiet times are real. A character who has heard nothing this season is not a character the host
        ///   failed to fill, so this must not be reported as a fault - the personal_bonds distinction.
        /// </summary>
        public override bool RequiresContent => false;

        public override bool IsSupplied(EncounterContext context)
            => context?.RealmNews != null && context.RealmNews.HasAnyReading;

        public override void Render(StringBuilder sb, EncounterContext context, bool lean)
        {
            RealmNewsFacts? news = context?.RealmNews;
            if (news == null) return;

            KnowledgeDepth depth = DepthFor(context!.Bearer);
            if (depth == KnowledgeDepth.None) return;

            bool fromBeforeTheCell = context.Bearer?.IsCutOff == true;
            AppendHeadline(sb, news.Headline, lean, fromBeforeTheCell, OfStanding(context.Bearer));
            AppendTidings(sb, Reaching(news.Tidings, depth, lean), lean, fromBeforeTheCell);
        }

        #region private

        /// <summary>
        ///   How many tidings reach somebody of this standing, and from how far. Deliberately a rule about
        ///   PEOPLE rather than a constant: it replaces a hard-coded four that applied to a headman and a
        ///   marshal alike.
        /// </summary>
        private static List<Tiding> Reaching(IReadOnlyList<Tiding> all, KnowledgeDepth depth, bool lean)
        {
            int room = depth switch {
                KnowledgeDepth.Slight => 1,
                KnowledgeDepth.Ordinary => 3,
                KnowledgeDepth.Knowing => 5,
                _ => 7
            };

            // A BOUNDED ALLOWANCE in Compact, and it is a budget rule rather than a depth rule - a lord's
            // reach has not shrunk, his prompt has. Measured 2026-09-12: a lord's five tidings made this pack
            // 358 characters of a 560-character Compact allowance, so it could almost never be afforded
            // beside anything, and what a small model then lost was the WHOLE pack - the headline with it.
            // Losing the war declaration to keep the fifth rumour about it is the wrong trade, so the list
            // yields and the headline never does. Same shape as the Lean witness allowance shipped in 2.5.5,
            // for the same reason: cost must not grow with how full a character's life is.
            if (lean) room = Math.Min(room, LeanTidings);

            // A distant, unverified rumour has travelled a long way to arrive, and it arrives where people
            // keep couriers. Somebody who hears what the market hears does not get it at all - which is a
            // FEWER-FACTS cut, never a vaguer one, the rule the depth axis is held to.
            bool distantReaches = depth >= KnowledgeDepth.Knowing;

            return (all ?? new List<Tiding>())
                   .Where(t => t != null && !string.IsNullOrWhiteSpace(t.Text))
                   .Where(t => distantReaches || t.Confidence != TidingConfidence.Distant)
                   .Take(room)
                   .ToList();
        }

        /// <summary>
        ///   The great news, which reaches everyone. Kept word for word from the block it replaces, because
        ///   this prose has been tuned in play and the migration was meant to move it, not rewrite it.
        /// </summary>
        /// <summary>
        ///   Someone whose business the realm's great news is: a ruler, a lord, the player's own house. Everyone else hears it
        ///   too, and does not open on it: "both titled noble and town artisan care about similar things as first topics in
        ///   talks" (CatWithFourEyes, Discord, 04/12/2026).
        /// </summary>
        private static bool OfStanding(KnowledgeBearer? bearer)
            => bearer != null && (bearer.IsRuler || bearer.IsLord || bearer.OwnHouseIsPlayerHouse);

        private static void AppendHeadline(StringBuilder sb, string? headline, bool lean, bool fromBeforeTheCell, bool ofStanding)
        {
            if (string.IsNullOrWhiteSpace(headline)) return;

            if (fromBeforeTheCell)
            {
                sb.AppendLine("THE TALK OF THE REALM WHEN YOU WERE TAKEN:");
                sb.AppendLine(headline);
                if (!lean) sb.AppendLine("It was the great news the day the door shut on you; no word has reached you since, so you do not know how it has turned out.");
                sb.AppendLine();

                return;
            }

            sb.AppendLine("THE TALK OF ALL THE REALM:");
            sb.AppendLine(headline);

            if (!lean && ofStanding)
            {
                sb.AppendLine("This is the great news of the moment — you may bring it up as the weighty matter it is,");
                sb.AppendLine("as anyone of standing would, with your own reading of what it means.");
            }
            else if (!lean)
            {
                sb.AppendLine("This is the great news of the moment, and you have heard it as everyone has; it is the");
                sb.AppendLine("business of lords, so you do not open on it yourself: you speak of it when it touches you or");
                sb.AppendLine("when the talk turns to it, with your own reading of what it means.");
            }

            sb.AppendLine();
        }

        private static void AppendTidings(StringBuilder sb, List<Tiding> tidings, bool lean, bool fromBeforeTheCell)
        {
            if (tidings.Count == 0) return;

            if (fromBeforeTheCell)
            {
                sb.AppendLine("WHAT YOU HAD HEARD BEFORE YOU WERE TAKEN:");
                if (!lean)
                {
                    sb.AppendLine("Word that reached you before your captivity, and nothing since. Speak of it as old news");
                    sb.AppendLine("('when I was taken, word was that'), in your own words, never as a list, and never as");
                    sb.AppendLine("though you knew how it stands today.");
                }

                foreach (Tiding tiding in tidings) sb.AppendLine($"- {Tag(tiding.Confidence)}{tiding.Text!.TrimEnd('.', ' ')}.");
                sb.AppendLine();

                return;
            }

            sb.AppendLine("WHAT YOU'VE HEARD (news that has reached you):");

            if (!lean)
            {
                sb.AppendLine("These are things word has brought to you: battles, sieges, marriages, deaths,");
                sb.AppendLine("wars. Mention them only if they naturally fit the conversation, as hearsay ('I");
                sb.AppendLine("heard', 'word came that'), never as a list. This is what you KNOW, not a line to");
                sb.AppendLine("read aloud: put it in your own words, as you would telling it to a neighbour, and");
                sb.AppendLine("NEVER repeat its wording word for word. Do not claim to have witnessed any of them");
                sb.AppendLine("firsthand unless your own memories say you were there. An item marked '(heard");
                sb.AppendLine("secondhand)' you hold loosely; one marked '(a distant, unverified rumour)' you");
                sb.AppendLine("repeat with real doubt, you may have the details wrong, and you say so.");
            }

            foreach (Tiding tiding in tidings) sb.AppendLine($"- {Tag(tiding.Confidence)}{tiding.Text!.TrimEnd('.', ' ')}.");

            sb.AppendLine();
        }

        private static string Tag(TidingConfidence confidence)
        {
            switch (confidence)
            {
                case TidingConfidence.Distant: return "(a distant, unverified rumour) ";
                case TidingConfidence.Secondhand: return "(heard secondhand) ";
                default: return "";
            }
        }

        #endregion
    }
}

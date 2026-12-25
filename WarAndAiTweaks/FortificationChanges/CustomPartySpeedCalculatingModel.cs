using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;

namespace WarAndAiTweaks.FortificationChanges 
{
    public class CustomPartySpeedCalculatingModel : DefaultPartySpeedCalculatingModel 
    {

        public override ExplainedNumber CalculateFinalSpeed(MobileParty mobileParty, ExplainedNumber explanation) 
        {
            ExplainedNumber result = base.CalculateFinalSpeed(mobileParty, explanation);
            if (!WarAndAiTweaks.Settings.SlowDownPenalty) return result;            

            var kingdom = mobileParty?.LeaderHero?.Clan?.Kingdom;
            if (kingdom == null || !Kingdom.All.Any(k => k != kingdom && !k.IsEliminated && FactionManager.IsAtWarAgainstFaction(kingdom, k)))
            {
                return result;
            }

            if (GetsSpeedPenalty(mobileParty))
            {
                result.AddFactor(-.30f, new TaleWorlds.Localization.TextObject("Nearby Enemy Fortifications"));
            }

            return result;
        }

        public static bool GetsSpeedPenalty(MobileParty party) 
        {
            var partyKingdom = party.LeaderHero.Clan.Kingdom;
            var distanceModel = Campaign.Current.Models.MapDistanceModel;

            foreach (Kingdom kingdom in Kingdom.All.Where(k => k != partyKingdom && !k.IsEliminated && FactionManager.IsAtWarAgainstFaction(partyKingdom, k)))
            {
                if (kingdom.Settlements.Any(x =>
                {
                    if (x.IsVillage) return false;

                    float distance = distanceModel.GetDistance(party, x, false, MobileParty.NavigationType.Default, out _);
                    return (x.IsCastle && distance <= 20f) || (x.IsTown && distance <= 30f);
                }))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

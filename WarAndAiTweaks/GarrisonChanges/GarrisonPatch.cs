using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace WarAndAiTweaks.Militia_And_Garrison_Changes 
{
    [HarmonyPatch(typeof(Town), "DailyGarrisonAdjustment")]
    public class GarrisonPatch 
    {
        public static void Prefix(ref Town __instance)
        {
            if (!WarAndAiTweaks.Settings.EnableRecruitmentChange)
            {
                return;
            }

            if (!__instance.GarrisonAutoRecruitmentIsEnabled || __instance.IsUnderSiege)
            {
                return;
            }

            Settlement currentSettlement = __instance.GarrisonParty.CurrentSettlement;
            Hero leader = currentSettlement.OwnerClan.Leader;
            int recruitedCount = 0;

            foreach (Hero hero in currentSettlement.Notables)
            {
                int maxIndex = Campaign.Current.Models.VolunteerModel.MaximumIndexHeroCanRecruitFromHero(leader, hero, leader.GetRelation(hero));
                for (int i = 0; i < maxIndex; i++)
                {
                    if (hero.VolunteerTypes[i] != null)
                    {
                        __instance.GarrisonParty.MemberRoster.AddToCounts(hero.VolunteerTypes[i], 1, false, 0, 0, true, -1);
                        recruitedCount++;
                        leader.Clan.AutoRecruitmentExpenses += Campaign.Current.Models.PartyWageModel.GetTroopRecruitmentCost(hero.VolunteerTypes[i], leader, false).RoundedResultNumber;
                        hero.VolunteerTypes[i] = null;
                    }
                }
            }

            foreach (Village village in currentSettlement.BoundVillages)
            {
                if (village.VillageState != Village.VillageStates.Normal)
                {
                    continue;
                }

                foreach (Hero hero2 in village.Settlement.Notables)
                {
                    int maxIndex = Campaign.Current.Models.VolunteerModel.MaximumIndexHeroCanRecruitFromHero(leader, hero2, leader.GetRelation(hero2));
                    for (int j = 0; j < maxIndex; j++)
                    {
                        if (hero2.VolunteerTypes[j] != null)
                        {
                            __instance.GarrisonParty.MemberRoster.AddToCounts(hero2.VolunteerTypes[j], 1, false, 0, 0, true, -1);
                            recruitedCount++;
                            leader.Clan.AutoRecruitmentExpenses += Campaign.Current.Models.PartyWageModel.GetTroopRecruitmentCost(hero2.VolunteerTypes[j], leader, false).RoundedResultNumber;
                            hero2.VolunteerTypes[j] = null;
                        }
                    }
                }
            }

            if (currentSettlement.OwnerClan == Clan.PlayerClan && recruitedCount > 0)
            {
                InformationManager.DisplayMessage(new InformationMessage($"{recruitedCount} were added to {currentSettlement.Name}'s Garrison from local regions."));
            }
        }
    }
}

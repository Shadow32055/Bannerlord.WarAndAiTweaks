using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors.AiBehaviors;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Settlements;

namespace WarAndAiTweaks 
{
    [HarmonyPatch(typeof(DefaultArmyManagementCalculationModel), "GetMobilePartiesToCallToArmy")]
    [HarmonyPriority(999)]
    public class PreventClanMembersBeingCalledToAiArmiesPatch 
    {
        public static void Postfix(MobileParty leaderParty, List<MobileParty> __result) {
            //If disabled, skip logic
            if (!WarAndAiTweaks.Settings.EnablePreventClanMembersFromBeingCalledToArmies) return;

            //Check for nulls
            if (leaderParty == null || leaderParty.LeaderHero == null || leaderParty.Army == null || __result == null || __result.Count == 0)
            {
                return;
            }

            //Start
            if (leaderParty.LeaderHero != Hero.MainHero) 
            {
                foreach (MobileParty party in __result.ToList()) 
                { 
                    if (party.LeaderHero.Clan != null && party.LeaderHero.Clan == Clan.PlayerClan) 
                    { 
                        __result.Remove(party); 
                    } 
                }
            }
            return;
        }
    }

    //Feature for changes the amount of influence clans can spend on armies******************************************
    [HarmonyPatch(typeof(DefaultArmyManagementCalculationModel), "GetMobilePartiesToCallToArmy")]
    [HarmonyPriority(998)]
    public class ArmyCallPartiesPatch {
        public static void Postfix(MobileParty leaderParty, List<MobileParty> __result) 
        {
            //If disabled, skip logic
            if (!WarAndAiTweaks.Settings.EnableArmyInfluenceChanges) return;

            //Check for nulls
            if (leaderParty == null || leaderParty.LeaderHero == null || leaderParty.LeaderHero.PartyBelongedTo == null || leaderParty.LeaderHero.Clan == null || leaderParty.Army == null)
            {
                return;
            }

            //Start
            List<MobileParty> partiesEligible = new List<MobileParty>();
            List<MobileParty> partiesToCall = new List<MobileParty>();
            float armyLeaderInfuenceToSpend = leaderParty.LeaderHero.Clan.Influence * 0.8f;
            foreach (WarPartyComponent warPartyComponent in leaderParty.MapFaction.WarPartyComponents) 
            {
                MobileParty mobileParty = warPartyComponent.MobileParty;
                Hero leaderHero = mobileParty.LeaderHero;
                if (mobileParty.IsLordParty && mobileParty.Army == null && mobileParty != leaderParty && leaderHero != null && !mobileParty.IsMainParty && leaderHero != leaderHero.MapFaction.Leader && !mobileParty.Ai.DoNotMakeNewDecisions) 
                {
                    Settlement currentSettlement = mobileParty.CurrentSettlement;
                    if (((currentSettlement != null) ? currentSettlement.SiegeEvent : null) == null && !mobileParty.IsDisbanding && mobileParty.Food > -(mobileParty.FoodChange * 3f) 
                        && leaderHero.CanLeadParty() && mobileParty.MapEvent == null && mobileParty.BesiegedSettlement == null) 
                    {
                        partiesEligible.Add(mobileParty);
                    }
                }
            }
            //If prevent clan calls to army is on, remove them here to stop AI from considering them.
            if (WarAndAiTweaks.Settings.EnablePreventClanMembersFromBeingCalledToArmies) 
            {
                foreach (MobileParty party in partiesEligible.ToList()) 
                {
                    if (party.LeaderHero.Clan == Clan.PlayerClan) 
                    {
                        partiesEligible.Remove(party);
                    }
                }
            }
            foreach (MobileParty eligibleParty in partiesEligible) 
            {
                float influenceToCall = (float)Campaign.Current.Models.ArmyManagementCalculationModel.CalculatePartyInfluenceCost(leaderParty, eligibleParty);
                if (influenceToCall <= 0) { break; } else if (armyLeaderInfuenceToSpend > (float)influenceToCall) 
                {
                    int num3 = Campaign.Current.Models.ArmyManagementCalculationModel.CalculatePartyInfluenceCost(leaderParty, eligibleParty);
                    float totalStrength = eligibleParty.Party.EstimatedStrength;
                    float num4 = 1f - (float)(eligibleParty.Party.MemberRoster.TotalWounded / eligibleParty.Party.MemberRoster.TotalManCount);
                    float valueOfEligableParty = totalStrength / ((float)num3 + 0.1f) * num4;
                    float valueThreshold = 0.01f;
                    //If the clan has less than 1000 influence, care about the value, otherwise, do not.
                    if (valueOfEligableParty > valueThreshold && leaderParty.LeaderHero.Clan.Influence <= 1000) 
                    {
                        armyLeaderInfuenceToSpend -= influenceToCall;
                        partiesToCall.Add(eligibleParty);
                    } 
                    else if (leaderParty.LeaderHero.Clan.Influence > 1000) 
                    {
                        armyLeaderInfuenceToSpend -= influenceToCall;
                        partiesToCall.Add(eligibleParty);
                    } 
                    else 
                    { 
                        continue; 
                    }
                }
            }
            __result = partiesToCall;
            return;
        }
    }

    //Feature to change the amount of influence it costs to call parties by ruler by 1/2
    [HarmonyPatch(typeof(DefaultArmyManagementCalculationModel), "CalculatePartyInfluenceCost")]
    [HarmonyPriority(999)]
    public class KingdomRulerCallPartyPatch 
    {
        public static void Postfix(MobileParty armyLeaderParty, ref int __result) 
        {

            //If disabled, skip logic
            if (!WarAndAiTweaks.Settings.EnableRulerInfluenceChange) return;

            //Check for nulls
            if (armyLeaderParty == null || armyLeaderParty.LeaderHero == null || armyLeaderParty.LeaderHero.Clan == null || armyLeaderParty.LeaderHero.Clan.Kingdom == null)
            {
                return;
            }

            //Start
            if (armyLeaderParty.LeaderHero == armyLeaderParty.LeaderHero.Clan.Kingdom.RulingClan.Leader) 
            {
                __result = __result / 2;

                return;
            }
        }
    }

    //Feature to change the amount of influence it costs to call parties by ruler by 1/2
    [HarmonyPatch(typeof(Kingdom), "CreateArmy")]
    [HarmonyPriority(999)]
    public class CreateArmyPatch 
    {
        public static bool Prefix(Hero armyLeader, Settlement targetSettlement, Army.ArmyTypes selectedArmyType) {
            if (!WarAndAiTweaks.Settings.EnableMilitaryLogicChanges) return true;

            if (armyLeader == Hero.MainHero) return true;

            if (selectedArmyType != Army.ArmyTypes.Besieger && selectedArmyType != Army.ArmyTypes.Defender) return false;

            return true;
        }
    }

    //Feature to change the behavior of faction military
    [HarmonyPatch(typeof(AiMilitaryBehavior), "AiHourlyTick")]
    [HarmonyPriority(999)]
    public class PartyThinkPartyPatch 
    {
        public static void Postfix(MobileParty mobileParty, ref PartyThinkParams p) 
        {
            if (!WarAndAiTweaks.Settings.EnableMilitaryLogicChanges) return;

            if (!mobileParty.IsLordParty || mobileParty.LeaderHero == null || mobileParty.LeaderHero.Clan == null || mobileParty.LeaderHero.Clan.Kingdom == null)
            {
                return;
            }

            if (mobileParty.Army != null && mobileParty.Army.LeaderParty != mobileParty) return;

            // Dont run changes on parties that are besieging, instead cancel the siege if the parties strength is lower than the settlement.
            if (mobileParty.BesiegedSettlement != null) 
            {
                if (mobileParty == MobileParty.MainParty) return;

                // Get besieged settlement total strength
                float besiegedSettlementStrength = 0;
                foreach (MobileParty party in mobileParty.BesiegedSettlement.Parties)
                {
                    besiegedSettlementStrength += party.Party.EstimatedStrength;
                }

                // END SIEGE IF SIEGING PARTY IS LESS STRENGTH THAN SETTLEMENT
                float partyStrength = mobileParty.Army != null && mobileParty.Army.LeaderParty == mobileParty
                    ? mobileParty.Army.EstimatedStrength
                    : mobileParty.Party.EstimatedStrength;

                if (partyStrength <= besiegedSettlementStrength)
                {
                    mobileParty.BesiegerCamp.RemoveAllSiegeParties();
                }
                // End any further logic
                return;
            }

            //If nothing to attack, stop the logic
            List<IFaction> factionsAtWarWithSettlements = new List<IFaction>();
            var myFaction = mobileParty.LeaderHero.Clan.Kingdom.MapFaction;
            var enemyFactions = Campaign.Current.Factions
                .Where(x => x != myFaction && !x.IsEliminated && FactionManager.IsAtWarAgainstFaction(myFaction, x) && x.Settlements.Count > 0);
            
            if (enemyFactions.Count() <= 0)
                return;

            foreach (IFaction faction in enemyFactions)
            {
                factionsAtWarWithSettlements.Add(faction);
            }

            if (factionsAtWarWithSettlements.Count <= 0) return;

            //If we need to send the lords to get troops, stop here
            //if (sendLordsToGetTroops(mobileParty, p)) { return; }

            bool hasArmy = mobileParty.Army != null;
            Clan clan = mobileParty.LeaderHero.Clan;
            Kingdom kingdom = clan.Kingdom;

            List<float> patrolScores = new List<float>();

            List<Settlement> weakSettlements = getWeakSettlementsToPatrol(mobileParty);

            foreach ((AIBehaviorData, float) keyValuePair in p.AIBehaviorScores.ToList())
            {
                int indexOfBehaviorScore = p.AIBehaviorScores.FindIndex(s => s.Item1 == keyValuePair.Item1 && s.Item2 == keyValuePair.Item2);
                if (indexOfBehaviorScore == -1)
                {
                    continue;
                }

                Settlement? targetSettlement = keyValuePair.Item1.Party as Settlement;
                AiBehavior behavior = keyValuePair.Item1.AiBehavior;

                if ((behavior == AiBehavior.BesiegeSettlement || behavior == AiBehavior.AssaultSettlement) && targetSettlement != null && targetSettlement.IsUnderSiege)
                {
                    p.AIBehaviorScores[indexOfBehaviorScore] = (keyValuePair.Item1, keyValuePair.Item2 * 10f);
                }

                // Update army logic
                if (hasArmy && ((behavior == AiBehavior.PatrolAroundPoint && !weakSettlements.Contains(targetSettlement)) || behavior == AiBehavior.RaidSettlement))
                {
                    p.AIBehaviorScores.Remove(keyValuePair);
                    continue;
                }

                // Clans should defend what is theirs
                if (behavior == AiBehavior.PatrolAroundPoint && (keyValuePair.Item1.Party == null || targetSettlement == null || (targetSettlement.OwnerClan != mobileParty.LeaderHero.Clan && !weakSettlements.Contains(targetSettlement))))
                {
                    patrolScores.Add(keyValuePair.Item2);
                    p.AIBehaviorScores.Remove(keyValuePair);
                    continue;
                }

                if (behavior == AiBehavior.DefendSettlement && !hasArmy && targetSettlement != null && targetSettlement.OwnerClan == mobileParty.LeaderHero.Clan)
                {
                    p.AIBehaviorScores[indexOfBehaviorScore] = (keyValuePair.Item1, keyValuePair.Item2 + 0.50f);
                }

                if (behavior == AiBehavior.DefendSettlement && targetSettlement != null && !targetSettlement.IsVillage && targetSettlement.OwnerClan == mobileParty.LeaderHero.Clan)
                {
                    p.AIBehaviorScores[indexOfBehaviorScore] = (keyValuePair.Item1, keyValuePair.Item2 * 10f);
                }
            }

            if (!hasArmy && mobileParty.PartySizeRatio > 0.6f && mobileParty.GetNumDaysForFoodToLast() > 3 && patrolScores.Count > 0 && kingdom.Armies.Count > 0) 
            {
                convertPatrolToHelpSiegeOrDefend(mobileParty, patrolScores, p);
            }
        }

        public static List<Settlement> getWeakSettlementsToPatrol(MobileParty party) {
            float strength = 0f;
            List<Settlement> ret = new List<Settlement>();
            foreach (Settlement settlement in party.LeaderHero.Clan.Kingdom.Settlements.Where(x => !x.IsVillage)) {
                foreach (MobileParty Setparty in settlement.Parties) {
                    strength += Setparty.Party.MemberRoster.Count;
                }
                if (strength <= 300f) { ret.Add(settlement); }
            }
            return ret;
        }

        public static void convertPatrolToHelpSiegeOrDefend(MobileParty party, List<float> scores, PartyThinkParams p)
        {
            if (scores == null || scores.Count == 0 || party?.LeaderHero?.Clan?.Kingdom == null)
            {
                return;
            }

            float maxScore = scores.Max();

            foreach (Army army in party.LeaderHero.Clan.Kingdom.Armies)
            {
                AiBehavior leaderBehavior = army.LeaderParty.DefaultBehavior;
                bool isSieging = leaderBehavior == AiBehavior.AssaultSettlement
                    || leaderBehavior == AiBehavior.BesiegeSettlement
                    || (army.ArmyType == Army.ArmyTypes.Besieger && leaderBehavior == AiBehavior.GoToSettlement);
                bool isDefendingNonVillage = leaderBehavior == AiBehavior.DefendSettlement
                    && army.AiBehaviorObject is Settlement settlement
                    && !settlement.IsVillage;

                if (isSieging || isDefendingNonVillage)
                {
                    AIBehaviorData key = new AIBehaviorData(army.LeaderParty, AiBehavior.EscortParty, MobileParty.NavigationType.Default, false, false, false);
                    if (p.AIBehaviorScores.Any(m => m.Item1 == key))
                    {
                        continue;
                    }

                    p.AIBehaviorScores.Add((key, maxScore));
                }
            }
        }
    }

    [HarmonyPatch(typeof(AiMilitaryBehavior), "FindBestTargetAndItsValueForFaction")]
    public class FindBestTargetAndItsValueForFactionPatch 
    {
        private static void Postfix(Army.ArmyTypes missionType, PartyThinkParams p)
        {
            if (!WarAndAiTweaks.Settings.EnableMilitaryLogicChanges || missionType != Army.ArmyTypes.Besieger)
            {
                return;
            }

            MobileParty? mobileParty = p?.MobilePartyOf;
            if (mobileParty == null || mobileParty.Army?.LeaderParty != mobileParty || mobileParty.LeaderHero?.Clan?.Kingdom == null)
            {
                return;
            }

            Settlement? originSettlement = mobileParty.LeaderHero.HomeSettlement ?? mobileParty.LastVisitedSettlement;
            if (originSettlement == null)
            {
                return;
            }

            var distanceModel = Campaign.Current.Models.MapDistanceModel;
            var candidates = new Dictionary<AIBehaviorData, float>(10);
            float minDistance = float.MaxValue;

            foreach ((AIBehaviorData data, float score) in p.AIBehaviorScores)
            {
                if (score > 0f && data.AiBehavior == AiBehavior.BesiegeSettlement && data.Party is Settlement targetSettlement)
                {
                    candidates[data] = score;
                    float distance = distanceModel.GetDistance(originSettlement, targetSettlement, false, false, MobileParty.NavigationType.Default);
                    if (distance < minDistance)
                    {
                        minDistance = distance;
                    }
                }
            }

            foreach (var kvp in candidates)
            {
                if (kvp.Key.Party is not Settlement targetSettlement)
                {
                    continue;
                }

                float distance = distanceModel.GetDistance(originSettlement, targetSettlement, false, false, MobileParty.NavigationType.Default);
                float updatedScore = kvp.Value * 1.2f * Math.Max(0f, 1f - (distance - minDistance));

                p.AIBehaviorScores.Remove((kvp.Key, kvp.Value));
                p.AIBehaviorScores.Add((kvp.Key, updatedScore));
            }
        }
    }
}
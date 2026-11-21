using RimWorld;
using System;
using System.Collections.Generic;
using Verse;
using Verse.AI.Group;
using Waylith.Math;

namespace AnomaliesExpected
{
    public class PsychicRitualDef_AECallWatcher : PsychicRitualDef_InvocationCircle
    {
        public float invokerMult = 1;
        public float chanterMult = 0.5f;
        public float facilityMult = 1.2f / 0.62f;
        public SimpleCurve psysensToQualityCurve = new SimpleCurve
        {
            new CurvePoint(0.00f, 0.00f),
            new CurvePoint(4.00f, 1.00f),
            new CurvePoint(5.15f, 2.00f),
            new CurvePoint(6.40f, 3.00f),
            new CurvePoint(7.70f, 4.00f)
        };

        public override List<PsychicRitualToil> CreateToils(PsychicRitual psychicRitual, PsychicRitualGraph graph)
        {
            List<PsychicRitualToil> list = base.CreateToils(psychicRitual, graph);
            list.Add(new PsychicRitualToil_AECallWatcher(InvokerRole));
            return list;
        }

        public override void CalculateMaxPower(PsychicRitualRoleAssignments assignments, List<QualityFactor> powerFactorsOut, out float power)
        {
            float totalPsysenValue = 0;
            Pawn invoker = assignments.FirstAssignedPawn(InvokerRole);
            float invokerPsysenValue = 0;
            if (invoker != null)
            {
                invokerPsysenValue = invoker.GetStatValue(StatDefOf.PsychicSensitivity) * invokerMult;
                totalPsysenValue += invokerPsysenValue;
            }
            float chanterPsysenValue = 0;
            int chanterCount = 0;
            if (ChanterRole != null)
            {
                foreach (Pawn chanter in assignments.AssignedPawns(ChanterRole))
                {
                    if (chanter != null)
                    {
                        chanterPsysenValue += chanter.GetStatValue(StatDefOf.PsychicSensitivity) * chanterMult;
                        chanterCount++;
                    }
                }
                totalPsysenValue += chanterPsysenValue;
            }
            float facilitiesPsysenValue = 0;
            Dictionary<ThingDef, RitualQualityOffsetCount> facilityDict = new Dictionary<ThingDef, RitualQualityOffsetCount>();
            if (assignments.Target.Thing is Building building)
            {
                List<Thing> linkedFacilitiesListForReading = building.GetComp<CompAffectedByFacilities>().LinkedFacilitiesListForReading;
                for (int i = 0; i < linkedFacilitiesListForReading.Count; i++)
                {
                    Thing thing = linkedFacilitiesListForReading[i];
                    CompFacility compFacility = thing.TryGetComp<CompFacility>();
                    if (compFacility?.StatOffsets == null)
                    {
                        continue;
                    }
                    for (int j = 0; j < compFacility.StatOffsets.Count; j++)
                    {
                        StatModifier statModifier = compFacility.StatOffsets[j];
                        if (statModifier.stat == StatDefOf.PsychicRitualQuality)
                        {
                            if (facilityDict.TryGetValue(thing.def, out var value))
                            {
                                value.count++;
                                value.offset += statModifier.value;
                            }
                            else
                            {
                                facilityDict.Add(thing.def, new RitualQualityOffsetCount(1, statModifier.value));
                            }
                            facilitiesPsysenValue += statModifier.value;
                        }
                    }
                }
                facilitiesPsysenValue *= facilityMult;
                totalPsysenValue += facilitiesPsysenValue;
            }

            power = psysensToQualityCurve.Evaluate(totalPsysenValue);

            if (invoker != null)
            {
                float invokerPower = power * invokerPsysenValue / totalPsysenValue;
                powerFactorsOut?.Add(new QualityFactor
                {
                    label = "AnomaliesExpected.Watcher.CallWatcher.QualityFactor.Invoker.Label".Translate().CapitalizeFirst(),
                    count = invokerPsysenValue.ToStringPercent(),
                    quality = invokerPower,
                    positive = invokerPower > 0f,
                    toolTip = "AnomaliesExpected.Watcher.CallWatcher.QualityFactor.Invoker.Tooltip".Translate().CapitalizeFirst().EndWithPeriod()
                });
            }
            if (chanterCount > 0)
            {
                float chanterPower = power * chanterPsysenValue / totalPsysenValue;
                powerFactorsOut?.Add(new QualityFactor
                {
                    label = "AnomaliesExpected.Watcher.CallWatcher.QualityFactor.Chanter.Label".Translate(chanterCount, ChanterRole.MaxCount).CapitalizeFirst(),
                    count = chanterPsysenValue.ToStringPercent(),
                    quality = chanterPower,
                    positive = chanterPower > 0f,
                    toolTip = "AnomaliesExpected.Watcher.CallWatcher.QualityFactor.Chanter.Tooltip".Translate().CapitalizeFirst().EndWithPeriod()
                });
            }
            foreach (KeyValuePair<ThingDef, RitualQualityOffsetCount> item in facilityDict)
            {
                float facilityPower = power * item.Value.offset / totalPsysenValue;
                powerFactorsOut?.Add(new QualityFactor
                {
                    label = Find.ActiveLanguageWorker.Pluralize(item.Key.label).CapitalizeFirst(),
                    count = item.Value.count + " / " + item.Key.GetCompProperties<CompProperties_Facility>().maxSimultaneous,
                    quality = facilityPower,
                    positive = true,
                    toolTip = "PsychicRitualDef_InvocationCircle_QualityFactor_Increase_Tooltip".Translate().CapitalizeFirst().EndWithPeriod()
                });
            }
        }

        public override TaggedString OutcomeDescription(FloatRange qualityRange, string qualityNumber, PsychicRitualRoleAssignments assignments)
        {
            List<string> outcomeDescriptionStrings = new List<string>();
            outcomeDescriptionStrings.Add(outcomeDescription.Formatted());
            int mainMult = Mathf.FloorToInt(qualityRange.min);
            float chanceMult = qualityRange.min - mainMult;
            if (chanceMult > 0f)
            {
                if (mainMult == 0)
                {
                    outcomeDescriptionStrings.Add("AnomaliesExpected.Watcher.CallWatcher.OutputDesc.Main".Translate(1));
                    outcomeDescriptionStrings.Add("AnomaliesExpected.Watcher.CallWatcher.OutputDesc.Fail".Translate((1 - chanceMult).ToStringPercent()));
                }
                else
                {
                    outcomeDescriptionStrings.Add("AnomaliesExpected.Watcher.CallWatcher.OutputDesc.Main".Translate(mainMult));
                    outcomeDescriptionStrings.Add("AnomaliesExpected.Watcher.CallWatcher.OutputDesc.Chance".Translate(mainMult + 1, chanceMult.ToStringPercent()));
                }
            }
            else
            {
                if (mainMult == 0)
                {
                    outcomeDescriptionStrings.Add("AnomaliesExpected.Watcher.CallWatcher.OutputDesc.Fail".Translate(1f.ToStringPercent()));
                }
                else
                {
                    outcomeDescriptionStrings.Add("AnomaliesExpected.Watcher.CallWatcher.OutputDesc.Main".Translate(mainMult));
                }

            }
            return String.Join("\n", outcomeDescriptionStrings);
        }

        public int MultFromQuality(float quality)
        {
            int mainMult = Mathf.FloorToInt(quality);
            if (Rand.Chance(quality - mainMult))
            {
                mainMult += 1;
            }
            return mainMult;
        }
    }
}

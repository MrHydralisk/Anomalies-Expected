using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace AnomaliesExpected
{
    public class PsychicRitualDef_AEAskingProvider : PsychicRitualDef_InvocationCircle
    {
        public ThingDef ProviderBoxDef;
        public float MaxWealth;
        public ResearchProjectDef researchProjectDef;
        public float maxResearchMult;
        public List<Vector2> multFromQuality = new List<Vector2>();
        private Building_Storage ProviderBox;

        public override List<PsychicRitualToil> CreateToils(PsychicRitual psychicRitual, PsychicRitualGraph graph)
        {
            List<PsychicRitualToil> list = base.CreateToils(psychicRitual, graph);
            PsychicRitualToil_InvokeHorax psychicRitualToil_InvokeHorax = list.FirstOrDefault((PsychicRitualToil prt) => prt is PsychicRitualToil_InvokeHorax) as PsychicRitualToil_InvokeHorax;
            list.Replace(psychicRitualToil_InvokeHorax, new PsychicRitualToil_AEAskingProvider(InvokerRole, psychicRitualToil_InvokeHorax.invokerPositions, TargetRole, psychicRitualToil_InvokeHorax.targetPositions, ChanterRole, psychicRitualToil_InvokeHorax.chanterPositions, DefenderRole, psychicRitualToil_InvokeHorax.defenderPositions, RequiredOffering)
            {
                hoursUntilHoraxEffect = psychicRitualToil_InvokeHorax.hoursUntilHoraxEffect,
                hoursUntilOutcome = psychicRitualToil_InvokeHorax.hoursUntilOutcome,
                ProviderBox = ProviderBox
            });
            return list;
        }

        public override IEnumerable<string> BlockingIssues(PsychicRitualRoleAssignments assignments, Map map)
        {
            foreach (string item in base.BlockingIssues(assignments, map))
            {
                yield return item;
            }
            CompAffectedByFacilities compAffectedByFacilities = (assignments.Target.Thing as ThingWithComps).GetComp<CompAffectedByFacilities>();
            ProviderBox = compAffectedByFacilities.LinkedFacilitiesListForReading.FirstOrDefault((Thing t) => t.def == ProviderBoxDef) as Building_Storage;
            if (ProviderBox == null)
            {
                yield return "AnomaliesExpected.ProviderScripture.Ritual.MissingTheBox".Translate();
            }
            if (ProviderBox.slotGroup.HeldThings.EnumerableNullOrEmpty())
            {
                yield return "AnomaliesExpected.ProviderScripture.Ritual.BoxEmpty".Translate();
            }
        }

        public override TaggedString OutcomeDescription(FloatRange qualityRange, string qualityNumber, PsychicRitualRoleAssignments assignments)
        {
            string desc = outcomeDescription.Formatted();
            Thing inputThing = ProviderBox?.slotGroup.HeldThings.FirstOrDefault() ?? null;
            if (inputThing != null)
            {
                float mult = MultFromQuality(qualityRange.min) * MultFromResearch();
                int inputAmount = InputAmount(inputThing);
                int outputAmount = Mathf.FloorToInt(inputAmount * mult);
                desc += "AnomaliesExpected.ProviderScripture.Ritual.OutputDesc".Translate($"{inputThing.def.label} x{inputAmount}", MultFromQuality(qualityRange.min).ToStringPercent(), MultFromResearch().ToStringPercent(), mult.ToStringPercent(), $"{inputThing.def.label} x{outputAmount}");
            }
            return desc;
        }

        public float MultFromQuality(float Quality)
        {
            return multFromQuality.FirstOrDefault((Vector2 v) => Quality <= v.x).y;
        }

        public float MultFromResearch()
        {
            float mult = 1f;
            if (researchProjectDef != null)
            {
                mult += researchProjectDef.ProgressReal / researchProjectDef.knowledgeCost * maxResearchMult;
            }
            return mult;
        }

        public int InputAmount(Thing inputThing)
        {
            return Mathf.Min(Mathf.FloorToInt(MaxWealth / inputThing.def.BaseMarketValue), inputThing.stackCount);
        }
    }
}

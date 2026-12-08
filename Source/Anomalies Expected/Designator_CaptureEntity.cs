using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;

namespace AnomaliesExpected
{
    public class Designator_CaptureEntity : Designator
    {
        private List<Building_HoldingPlatform> HoldingPlatforms = [];
        private List<CompHoldingPlatformTarget> HoldingTargets = [];

        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.FilledRectangle;

        protected override DesignationDef Designation => DesignationDefOfLocal.AE_CaptureEntity;

        public static readonly SimpleCurve BleedingPriorityCurve =
        [
            new CurvePoint(1000, 0.01f),
            new CurvePoint(6000, 0.25f),
            new CurvePoint(10000, 0.5f),
            new CurvePoint(30000, 1f),
            new CurvePoint(60000, 2f)
        ];

        IntVec3 checkedCell = IntVec3.Invalid;
        IEnumerable<Thing> captureEntitiesInCell = [];

        public Designator_CaptureEntity()
        {
            defaultLabel = "CaptureEntity".Translate();
            defaultDesc = "AnomaliesExpected.Designator.CaptureEntity.Desc".Translate();
            icon = ContentFinder<Texture2D>.Get("UI/Commands/CaptureEntity");
            soundDragSustain = SoundDefOf.Designate_DragStandard;
            soundDragChanged = SoundDefOf.Designate_DragStandard_Changed;
            useMouseIcon = true;
            soundSucceeded = SoundDefOf.Click;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            if (!c.InBounds(base.Map))
            {
                return false;
            }
            if (!StudyUtility.HoldingPlatformAvailableOnCurrentMap())
            {
                return "NoHoldingPlatformsAvailable".Translate();
            }
            checkedCell = c;
            captureEntitiesInCell = CaptureEntitiesInCell(c);
            if (!captureEntitiesInCell.Any())
            {
                return "AnomaliesExpected.Designator.MessageMustDesignateCapturable".Translate();
            }
            return true;
        }

        private IEnumerable<Thing> CaptureEntitiesInCell(IntVec3 c)
        {
            if (c.Fogged(base.Map))
            {
                yield break;
            }
            List<Thing> thingList = c.GetThingList(base.Map);
            for (int i = 0; i < thingList.Count; i++)
            {
                if (CanDesignateThing(thingList[i]).Accepted)
                {
                    yield return thingList[i];
                }
            }
        }

        public override AcceptanceReport CanDesignateThing(Thing t)
        {
            if (!t.Spawned)
            {
                return false;
            }
            CompHoldingPlatformTarget targetComp = t.TryGetComp<CompHoldingPlatformTarget>();
            if (targetComp == null || !targetComp.StudiedAtHoldingPlatform || targetComp.CurrentlyHeldOnPlatform || !targetComp.CanBeCaptured)
            {
                return false;
            }
            return true;
        }

        public override void DesignateMultiCell(IEnumerable<IntVec3> cells)
        {
            if (TutorSystem.TutorialMode && !TutorSystem.AllowAction(new EventPack(TutorTagDesignate, cells)))
            {
                return;
            }
            HoldingTargets.Clear();
            foreach (IntVec3 cell in cells)
            {
                if (CanDesignateCell(cell).Accepted)
                {
                    if (checkedCell != cell)
                    {
                        captureEntitiesInCell = CaptureEntitiesInCell(cell);
                    }
                    foreach (Thing thing in captureEntitiesInCell)
                    {
                        CompHoldingPlatformTarget targetComp = thing.TryGetComp<CompHoldingPlatformTarget>();
                        if (targetComp != null)
                        {
                            HoldingTargets.Add(targetComp);
                        }
                    }
                }
            }
            Finalize(DesignateHoldingTargets() > 0);
            if (TutorSystem.TutorialMode)
            {
                TutorSystem.Notify_Event(new EventPack(TutorTagDesignate, cells));
            }
        }

        protected int DesignateHoldingTargets()
        {
            int designatedCount = 0;
            List<Building_HoldingPlatform> reservedPlatforms = [];
            foreach (Designation des in Map.designationManager.AllDesignations)
            {
                if (des.def == DesignationDefOfLocal.AE_CaptureEntity && des.target.HasThing && des.target.Thing is Thing entity)
                {
                    CompHoldingPlatformTarget targetComp = entity.TryGetComp<CompHoldingPlatformTarget>()
                    ;
                    if (targetComp != null && targetComp.targetHolder is Building_HoldingPlatform platform && !platform.Destroyed && !platform.Occupied)
                    {
                        reservedPlatforms.Add(platform);
                    }
                }
            }
            HoldingPlatforms = [.. Map.listerBuildings.AllBuildingsColonistOfClass<Building_HoldingPlatform>().Where(b => !b.Occupied && !reservedPlatforms.Contains(b))];
            if (HoldingTargets.Count == 1)
            {
                DesignateThing(HoldingTargets.First().parent);
                designatedCount++;
            }
            else if (HoldingTargets.Count > 1)
            {
                int platformsAmount = HoldingPlatforms.Count;
                SortedDictionary<int, List<Building_HoldingPlatform>> platformGroups = new(HoldingPlatforms.GroupBy(bhp => bhp.GetComp<CompEntityHolder>() is CompEntityHolder compEntityHolder ? Mathf.FloorToInt(compEntityHolder.ContainmentStrength) : 0).ToDictionary(g => g.Key, g => g.ToList()));
                HoldingTargets = [.. HoldingTargets.Select(chpt => (chpt, EntityPriority(chpt.parent))).OrderByDescending(e => e.Item2).Select(e => e.chpt)];
                foreach (CompHoldingPlatformTarget targetComp in HoldingTargets)
                {
                    if (platformsAmount <= 0)
                    {
                        break;
                    }
                    ThingWithComps Entity = targetComp.parent;
                    IntVec3 pos = Entity.Position;
                    float containmentNeeded = Entity.GetStatValue(StatDefOf.MinimumContainmentStrength);
                    bool isDesignated = false;
                    for (int i = 0; i < platformGroups.Count; i++)
                    {
                        var kvp = platformGroups.ElementAt(i);
                        if (kvp.Key < containmentNeeded)
                        {
                            continue;
                        }
                        Thing building = GenClosest.ClosestThing_Global_Reachable(pos, Map, kvp.Value, PathEndMode.ClosestTouch, TraverseParms.For(TraverseMode.PassDoors));
                        if (building != null)
                        {
                            Designate(Entity, building);
                            kvp.Value.Remove(building as Building_HoldingPlatform);
                            if (kvp.Value.Count <= 0)
                            {
                                platformGroups.Remove(kvp.Key);
                            }
                            platformsAmount--;
                            isDesignated = true;
                            designatedCount++;
                            break;
                        }
                    }
                    if (!isDesignated)
                    {
                        for (int i = platformGroups.Count - 1; i >= 0; i--)
                        {
                            var kvp = platformGroups.ElementAt(i);
                            if (kvp.Key >= containmentNeeded)
                            {
                                continue;
                            }
                            Thing building = GenClosest.ClosestThing_Global_Reachable(pos, Map, kvp.Value, PathEndMode.ClosestTouch, TraverseParms.For(TraverseMode.PassDoors));
                            if (building != null)
                            {
                                Designate(Entity, building);
                                kvp.Value.Remove(building as Building_HoldingPlatform);
                                if (kvp.Value.Count <= 0)
                                {
                                    platformGroups.Remove(kvp.Key);
                                }
                                platformsAmount--;
                                isDesignated = true;
                                designatedCount++;
                                break;
                            }
                        }
                    }
                }
            }
            return designatedCount;
        }

        public static float EntityPriority(ThingWithComps entity)
        {
            float priority = 1;
            float study = 0.5f;
            CompStudiable studiable = entity.GetComp<CompStudiable>();
            if (studiable != null)
            {
                study = studiable.AnomalyKnowledge * 2 * GenDate.TicksPerDay / studiable.Props.frequencyTicks;
                if (studiable.KnowledgeCategory == KnowledgeCategoryDefOf.Advanced)
                {
                    study *= 2;
                }
            }
            priority *= Mathf.Max(study, 0.01f);
            float bioferrite = 0.01f;
            float bleeding = 2;
            if (entity is Pawn pawn)
            {
                bioferrite = CompProducesBioferrite.BioferritePerDay(pawn);
                bleeding = BleedingPriorityCurve.Evaluate(HealthUtility.TicksUntilDeathDueToBloodLoss(pawn));
            }
            else
            {
                CompProducesBioferrite bioComp = entity.GetComp<CompProducesBioferrite>();
                if (bioComp != null)
                {
                    bioferrite = bioComp.Props.bioferriteDensity;
                }
            }
            priority *= Mathf.Max(bioferrite / 2, 0.01f);
            priority *= bleeding;
            return priority;
        }

        public override void DesignateSingleCell(IntVec3 loc)
        {
            foreach (Thing thing in CaptureEntitiesInCell(loc))
            {
                DesignateThing(thing);
            }
        }

        public override void DesignateThing(Thing thing)
        {
            if (HoldingPlatforms.NullOrEmpty())
            {
                return;
            }
            CompHoldingPlatformTarget targetComp = thing.TryGetComp<CompHoldingPlatformTarget>();
            Thing building = GenClosest.ClosestThing_Global_Reachable(thing.Position, Map, HoldingPlatforms, PathEndMode.ClosestTouch, TraverseParms.For(TraverseMode.PassDoors), 9999f, null, delegate (Thing t)
            {
                CompEntityHolder holderComp = t.TryGetComp<CompEntityHolder>();
                return (holderComp != null && holderComp.ContainmentStrength >= t.GetStatValue(StatDefOf.MinimumContainmentStrength)) ? (holderComp.ContainmentStrength / Mathf.Max(t.PositionHeld.DistanceTo(t.Position), 1f)) : 0f;
            });
            if (building != null)
            {
                Designate(thing, building);
            }
        }

        public void Designate(Thing entity, Thing platform)
        {
            Map.designationManager.RemoveAllDesignationsOn(entity);
            Map.designationManager.AddDesignation(new Designation(entity, Designation));
            CompHoldingPlatformTarget targetComp = entity.TryGetComp<CompHoldingPlatformTarget>();
            if (targetComp != null)
            {
                targetComp.targetHolder = platform;
            }
        }

        public static void RemoveDesignation(Thing thing)
        {
            CompHoldingPlatformTarget targetComp = thing.TryGetComp<CompHoldingPlatformTarget>();
            if (targetComp?.targetHolder != null && !targetComp.CurrentlyHeldOnPlatform)
            {
                targetComp.targetHolder = null;
            }
        }

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                yield return new FloatMenuOption("AnomaliesExpected.Designator.CaptureAllEntity.Label".Translate(), () =>
                {
                    if (!StudyUtility.HoldingPlatformAvailableOnCurrentMap())
                    {
                        Messages.Message("NoHoldingPlatformsAvailable".Translate(), MessageTypeDefOf.RejectInput, false);
                    }
                    else
                    {
                        HoldingTargets.Clear();
                        foreach (Thing thing in Map.listerThings.AllThings.ToList())
                        {
                            if (!thing.Fogged() && CanDesignateThing(thing).Accepted)
                            {
                                CompHoldingPlatformTarget targetComp = thing.TryGetComp<CompHoldingPlatformTarget>();
                                if (targetComp != null)
                                {
                                    HoldingTargets.Add(targetComp);
                                }
                            }
                        }
                        int designatedCount = DesignateHoldingTargets();
                        if (designatedCount > 0)
                        {
                            Messages.Message("AnomaliesExpected.Designator.CaptureAllEntity.Message.Found".Translate(designatedCount), MessageTypeDefOf.NeutralEvent, false);
                        }
                        else
                        {
                            Messages.Message("AnomaliesExpected.Designator.CaptureAllEntity.Message.NotFound".Translate(), MessageTypeDefOf.RejectInput, false);
                        }
                    }
                });
            }
        }
    }
}

using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace AnomaliesExpected
{
    [StaticConstructorOnStartup]
    public class Comp_RubikCube : CompInteractable
    {
        private static readonly Material LineMatWhite = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.Transparent, Color.white, 4050);
        private static readonly Material LineMatYellow = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.Transparent, Color.yellow, 4051);

        public Dictionary<IntVec2, Rect> Facelets = [];
        public List<Rect> shiftingFacelets = [];
        public int curMove = 6;
        public int nextMove = -1;
        private static readonly List<(bool isHorizontal, int lineIndex, bool direction)> RubikMoves =
        [
            (true,  2, false),
            (true,  2, true),
            (true,  1, true),
            (true,  1, false),
            (true,  0, true),
            (true,  0, false),
            (false, 0, false),
            (false, 0, true),
            (false, 1, false),
            (false, 1, true),
            (false, 2, true),
            (false, 2, false)
        ];
        (bool isHorizontal, int lineIndex, bool direction) RubikMove => RubikMoves[curMove];
        public bool isHorizontalShift => RubikMove.isHorizontal;
        public int shiftLineIndex => RubikMove.lineIndex;
        public bool shiftDirection => RubikMove.direction;

        protected float lineWidth;

        public new CompProperties_RubikCube Props => (CompProperties_RubikCube)props;

        public int tickPerSjifting => Mathf.RoundToInt(Props.tickPerShift * curMapMult);
        public Vector2 mapMult = Vector2.one;
        public float curMapMult => isHorizontalShift ? mapMult.x : mapMult.y;
        public int tickLastState = -1;
        public int tickNewState = -1;
        public float TicksBetweenStates => tickNewState - tickLastState;

        public RubikCubeState State
        {
            get
            {
                return state;
            }
            set
            {
                if (state != value)
                {
                    state = value;
                    tickLastState = Find.TickManager.TicksGame;
                    switch (state)
                    {
                        case RubikCubeState.Passive:
                            {
                                parent.SetForbidden(isWasForbidden, warnOnFail: false);
                                tickNewState = -1;
                                break;
                            }
                        case RubikCubeState.Activating:
                            {
                                if (nextMove == -1)
                                {
                                    var move = RubikMoves.RandomElementByWeight(m => m.lineIndex == 1 ? 1 : 2);
                                    curMove = RubikMoves.IndexOf(move);
                                }
                                else
                                {
                                    curMove = nextMove;
                                }
                                tickNewState = tickLastState + Mathf.RoundToInt(Props.tickPerActivation * curMapMult);
                                isWasForbidden = parent.IsForbidden(Faction.OfPlayer);
                                parent.SetForbidden(true, false);
                                break;
                            }
                        case RubikCubeState.Shifting:
                            {
                                tickNewState = tickLastState + tickPerSjifting;
                                shiftingFacelets.Clear();
                                for (int i = 0; i < 3; i++)
                                {
                                    IntVec2 coord = isHorizontalShift ? new IntVec2(i, shiftLineIndex) : new IntVec2(shiftLineIndex, i);
                                    shiftingFacelets.Add(Facelets[coord]);
                                }
                                StartPawnShift();
                                if (AEMod.Settings.NotifyRubikCube)
                                {
                                    Messages.Message("AnomaliesExpected.RubikCube.ShiftStarted".Translate(parent.Label), parent, MessageTypeDefOf.NeutralEvent);
                                }
                                if (Find.CurrentMap == parent.Map)
                                {
                                    Find.CameraDriver.shaker.DoShake(Props.startShakeRange.ClampToRange(Props.startShakeBase * curMapMult));
                                }
                                break;
                            }
                        case RubikCubeState.Deactivating:
                            {
                                tickNewState = tickLastState + Mathf.RoundToInt(Props.tickPerDeactivation * curMapMult);
                                if (Find.CurrentMap == parent.Map)
                                {
                                    Find.CameraDriver.shaker.DoShake(Props.endShakeRange.ClampToRange(Props.endShakeBase * curMapMult));
                                }
                                break;
                            }
                    }
                }
            }
        }
        protected RubikCubeState state = RubikCubeState.Passive;
        public bool isShifting => State == RubikCubeState.Shifting;
        public bool isWasForbidden = false;

        public List<ShiftingPawnEntry> activeShiftingPawns = new List<ShiftingPawnEntry>();

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            Facelets.Clear();
            IntVec3 mapSize = parent.Map.Size;
            mapMult = mapSize.ToVector2() / 250;
            int secWidth = mapSize.x / 3;
            int secHeight = mapSize.z / 3;
            float inset = 0.15f;
            for (int x = 0; x < 3; x++)
            {
                for (int z = 0; z < 3; z++)
                {
                    int minX = x * secWidth;
                    int minZ = z * secHeight;
                    int maxX = (x == 2) ? (mapSize.x - 1) : ((x + 1) * secWidth - 1);
                    int maxZ = (z == 2) ? (mapSize.z - 1) : ((z + 1) * secHeight - 1);
                    Facelets.Add(new IntVec2(x, z), Rect.MinMaxRect(minX + inset, minZ + inset, maxX + 1f - inset, maxZ + 1f - inset));
                }
            }
            if (respawningAfterLoad && isShifting)
            {
                shiftingFacelets.Clear();
                for (int i = 0; i < 3; i++)
                {
                    IntVec2 coord = isHorizontalShift ? new IntVec2(i, shiftLineIndex) : new IntVec2(shiftLineIndex, i);
                    shiftingFacelets.Add(Facelets[coord]);
                }
            }
        }

        protected override void OnInteracted(Pawn caster)
        {
            State = RubikCubeState.Activating;
        }

        public override bool DontDrawParent()
        {
            return State == RubikCubeState.Passive && !Find.CameraDriver.CurrentViewRect.ExpandedBy(1).Contains(parent.PositionHeld);
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            if (State != RubikCubeState.Passive)
            {
                if (parent.Map == null || parent.Map != Find.CurrentMap)
                {
                    return;
                }
                DrawGrid();
                if (isShifting)
                {
                    float width = lineWidth * 2;
                    float altitude = AltitudeLayer.MetaOverlays.AltitudeFor();
                    float percent = Mathf.Clamp01((Find.TickManager.TicksGame - tickLastState) / TicksBetweenStates);
                    float angle = percent * Mathf.PI * 0.5f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    float sum = cos + sin;
                    float oldScale = cos / sum;
                    float newScale = sin / sum;
                    IntVec3 mapSize = parent.Map.Size;
                    for (int i = 0; i < shiftingFacelets.Count; i++)
                    {
                        Rect r = shiftingFacelets[i];
                        if (isHorizontalShift)
                        {
                            if (shiftDirection)
                            {
                                if (newScale > 0.005f)
                                {
                                    DrawRectOutline(r.xMin * newScale, r.xMax * newScale, r.yMin, r.yMax, altitude, LineMatYellow, width);
                                }
                                if (oldScale > 0.005f)
                                {
                                    DrawRectOutline(mapSize.x - (mapSize.x - r.xMin) * oldScale, mapSize.x - (mapSize.x - r.xMax) * oldScale, r.yMin, r.yMax, altitude, LineMatYellow, width);
                                }
                            }
                            else
                            {
                                if (newScale > 0.005f)
                                {
                                    DrawRectOutline(mapSize.x - (mapSize.x - r.xMin) * newScale, mapSize.x - (mapSize.x - r.xMax) * newScale, r.yMin, r.yMax, altitude, LineMatYellow, width);
                                }
                                if (oldScale > 0.005f)
                                {
                                    DrawRectOutline(r.xMin * oldScale, r.xMax * oldScale, r.yMin, r.yMax, altitude, LineMatYellow, width);
                                }
                            }
                        }
                        else
                        {
                            if (shiftDirection)
                            {
                                if (newScale > 0.005f)
                                {
                                    DrawRectOutline(r.xMin, r.xMax, r.yMin * newScale, r.yMax * newScale, altitude, LineMatYellow, width);
                                }
                                if (oldScale > 0.005f)
                                {
                                    DrawRectOutline(r.xMin, r.xMax, mapSize.z - (mapSize.z - r.yMin) * oldScale, mapSize.z - (mapSize.z - r.yMax) * oldScale, altitude, LineMatYellow, width);
                                }
                            }
                            else
                            {
                                if (newScale > 0.005f)
                                {
                                    DrawRectOutline(r.xMin, r.xMax, mapSize.z - (mapSize.z - r.yMin) * newScale, mapSize.z - (mapSize.z - r.yMax) * newScale, altitude, LineMatYellow, width);
                                }
                                if (oldScale > 0.005f)
                                {
                                    DrawRectOutline(r.xMin, r.xMax, r.yMin * oldScale, r.yMax * oldScale, altitude, LineMatYellow, width);
                                }
                            }
                        }
                    }
                }
            }
        }

        public void DrawRectOutline(float xMin, float xMax, float zMin, float zMax, float altitude, Material mat, float width = 0.25f)
        {
            Vector3 BottomLeft = new Vector3(xMin, altitude, zMin);
            Vector3 TopLeft = new Vector3(xMin, altitude, zMax);
            Vector3 TopRight = new Vector3(xMax, altitude, zMax);
            Vector3 BottomRight = new Vector3(xMax, altitude, zMin);

            GenDraw.DrawLineBetween(BottomLeft, TopLeft, mat, width);
            GenDraw.DrawLineBetween(TopLeft, TopRight, mat, width);
            GenDraw.DrawLineBetween(TopRight, BottomRight, mat, width);
            GenDraw.DrawLineBetween(BottomRight, BottomLeft, mat, width);
        }

        public override void CompTick()
        {
            base.CompTick();
            if (tickNewState > -1 && Find.TickManager.TicksGame > tickNewState)
            {
                int value = (int)State + 1;
                if (value >= Enum.GetNames<RubikCubeState>().Length)
                {
                    value = 0;
                }
                State = (RubikCubeState)value;
            }
            if (State != RubikCubeState.Passive && parent.Spawned && !parent.IsForbidden(Faction.OfPlayer))
            {
                parent.SetForbidden(true, warnOnFail: false);
            }
            TickShiftingPawns();
        }

        public void TickShiftingPawns()
        {
            if (activeShiftingPawns.NullOrEmpty())
            {
                return;
            }
            Map map = parent.MapHeld;
            int tickCur = Find.TickManager.TicksGame;
            for (int i = activeShiftingPawns.Count - 1; i >= 0; i--)
            {
                ShiftingPawnEntry entry = activeShiftingPawns[i];
                Pawn pawn = entry.pawn;
                if (pawn == null || pawn.Dead || !pawn.Spawned || (map != null && pawn.Map != map))
                {
                    activeShiftingPawns.RemoveAt(i);
                    continue;
                }
                float t = Mathf.Clamp01((float)(tickCur - entry.startTick) / entry.flightTicks);
                float angle = t * Mathf.PI * 0.5f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                t = sin / (cos + sin);
                if (t >= 1f)
                {
                    if (pawn.Position != entry.destCell && entry.destCell.InBounds(pawn.Map))
                    {
                        pawn.Position = entry.destCell;
                        pawn.Notify_Teleported(endCurrentJob: true, resetTweenedPos: false);
                    }
                    pawn.pather?.StopDead();
                    pawn.GetLord()?.CurLordToil?.UpdateAllDuties();
                    pawn.jobs?.EndCurrentJob(Verse.AI.JobCondition.InterruptForced, startNewJob: true);
                    pawn.jobs?.CheckForJobOverride();
                    if (entry.breakRoofOnLanding)
                    {
                        BreakThinRoofAt(pawn.Map, entry.destCell);
                    }
                    if (entry.postLandSlowTicks > 0)
                    {
                        ApplyShiftSlowdown(pawn, entry.postLandSlowTicks, Props.slowdownHediffDef);
                    }
                    activeShiftingPawns.RemoveAt(i);
                }
                else
                {
                    IntVec3 stepCell = new IntVec3(Mathf.RoundToInt(Mathf.Lerp(entry.startCell.x, entry.destCell.x, t)), 0, Mathf.RoundToInt(Mathf.Lerp(entry.startCell.z, entry.destCell.z, t)));
                    if (stepCell != pawn.Position && stepCell.InBounds(pawn.Map))
                    {
                        pawn.Position = stepCell;
                        pawn.Notify_Teleported(endCurrentJob: false, resetTweenedPos: false);
                    }
                }
            }
        }

        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
            if (parent.Map == null || parent.Map != Find.CurrentMap || State != RubikCubeState.Passive)
            {
                return;
            }
            DrawGrid();
        }

        public void DrawGrid()
        {
            float altitude = AltitudeLayer.MetaOverlays.AltitudeFor();
            lineWidth = Mathf.Max(2, Screen.height / 270) * (2f * Find.CameraDriver.RootSize) / Screen.height;
            float width = lineWidth;
            if (State == RubikCubeState.Activating)
            {
                width *= Mathf.Clamp01((Find.TickManager.TicksGame - tickLastState) / TicksBetweenStates) * 2;
            }
            else if (State == RubikCubeState.Deactivating)
            {
                width *= Mathf.Clamp01((tickNewState - Find.TickManager.TicksGame) / TicksBetweenStates) * 2;
            }
            foreach ((IntVec2 pos, Rect rect) in Facelets)
            {
                Material mat = LineMatWhite;
                bool isTargetLine = isHorizontalShift ? (pos.z == shiftLineIndex) : (pos.x == shiftLineIndex);
                if (isTargetLine)
                {
                    if (isShifting)
                    {
                        continue;
                    }
                    else if (State != RubikCubeState.Passive)
                    {
                        mat = LineMatYellow;
                    }
                }
                DrawRectOutline(rect.xMin, rect.xMax, rect.yMin, rect.yMax, altitude, mat, width);
            }
        }

        private void StartPawnShift()
        {
            Map map = parent.MapHeld;
            if (map == null)
            {
                return;
            }
            int totalDuration = tickPerSjifting;
            int halfDuration = Mathf.Max(1, totalDuration / 2);
            int tickCur = Find.TickManager.TicksGame;
            CellRect[] rects = new CellRect[3];
            for (int i = 0; i < 3; i++)
            {
                IntVec2 key = isHorizontalShift ? new IntVec2(i, shiftLineIndex) : new IntVec2(shiftLineIndex, i);
                Rect r = Facelets[key];
                rects[i] = CellRect.FromLimits(Mathf.FloorToInt(r.xMin), Mathf.FloorToInt(r.yMin), Mathf.CeilToInt(r.xMax - 1f), Mathf.CeilToInt(r.yMax - 1f));
            }
            if (!shiftDirection)
            {
                Array.Reverse(rects);
            }
            CellRect middleAndLastBounds = rects[1].Encapsulate(rects[2]);
            CellRect FirstToLastBounds = rects[0].Encapsulate(middleAndLastBounds);
            List<Pawn>[] sectorPawns = [[], [], []];
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn.Dead)
                {
                    continue;
                }
                for (int i = 0; i < 3; i++)
                {
                    CellRect rect = rects[i];
                    if (rect.Contains(pawn.Position))
                    {
                        sectorPawns[i].Add(pawn);
                        break;
                    }
                }
            }
            HashSet<IntVec3> reservedCells = new HashSet<IntVec3>();
            IntVec3 dirStep = isHorizontalShift ? new IntVec3(shiftDirection ? 1 : -1, 0, 0) : new IntVec3(0, 0, shiftDirection ? 1 : -1);
            for (int sectorIdx = 0; sectorIdx < 3; sectorIdx++)
            {
                CellRect srcRect = rects[sectorIdx];
                foreach (Pawn pawn in sectorPawns[sectorIdx])
                {
                    IntVec3 origin = pawn.Position;
                    RoofDef startRoof = origin.GetRoof(map);
                    bool underThickRoof = startRoof != null && startRoof.isThickRoof;
                    bool underThinRoof = startRoof != null && !startRoof.isThickRoof;
                    bool isLongJump = false;
                    IntVec3 targetCell = origin;
                    if (sectorIdx == 0 && !underThickRoof)
                    {
                        if (TryFindInTargetRect(map, origin, srcRect, rects[2], reservedCells, out targetCell))
                        {
                            isLongJump = true;
                        }
                        else if (TryFindInTargetRect(map, origin, srcRect, rects[1], reservedCells, out targetCell))//TryFindClosestToLastOnLine(map, origin, rects[1], dirStep, reservedCells, out targetCell))
                        {
                            isLongJump = true;
                        }
                        else
                        {
                            TrySlideAlongLineUntilObstacle(map, origin, FirstToLastBounds, dirStep, out targetCell);
                        }
                    }
                    else if (sectorIdx == 1)
                    {
                        TrySlideAlongLineUntilObstacle(map, origin, middleAndLastBounds, dirStep, out targetCell);
                    }
                    else
                    {
                        TrySlideAlongLineUntilObstacle(map, origin, FirstToLastBounds, dirStep, out targetCell);
                    }
                    if (targetCell != origin)
                    {
                        reservedCells.Add(targetCell);
                        if (isLongJump && underThinRoof)
                        {
                            BreakThinRoofAt(map, origin);
                        }
                        int flightTicks = isLongJump ? totalDuration : halfDuration;//
                        int postLandSlowTicks = isLongJump ? 0 : (totalDuration - halfDuration);//
                        pawn.stances?.stunner?.StunFor(flightTicks, parent, addBattleLog: false, showMote: false);
                        activeShiftingPawns.Add(new ShiftingPawnEntry
                        {
                            pawn = pawn,
                            startCell = origin,
                            destCell = targetCell,
                            startTick = tickCur,
                            flightTicks = flightTicks,
                            postLandSlowTicks = postLandSlowTicks,
                            breakRoofOnLanding = isLongJump
                        });
                    }
                    else
                    {
                        ApplyShiftSlowdown(pawn, totalDuration, Props.slowdownHediffDef);
                    }
                }
            }
        }

        private bool TrySlideAlongLineUntilObstacle(Map map, IntVec3 origin, CellRect boundsRect, IntVec3 dirStep/*, HashSet<IntVec3> reserved*/, out IntVec3 result)
        {
            IntVec3 best = origin;
            IntVec3 next = origin + dirStep;
            while (boundsRect.Contains(next))
            {
                if (!IsValidLineStepCell(map, next, boundsRect/*, reserved*/))
                {
                    break;
                }
                if (next.Standable(map))
                {
                    best = next;
                }
                next += dirStep;
            }
            result = best;
            return best != origin;
        }

        private bool IsValidLineStepCell(Map map, IntVec3 c, CellRect allowedRect/*, HashSet<IntVec3> reserved*/)
        {
            if (!c.InBounds(map) || !allowedRect.Contains(c))
            {
                return false;
            }
            //if (reserved.Contains(c))
            //{
            //    return false;
            //}
            if (!c.Walkable(map) || c.Fogged(map))
            {
                return false;
            }
            return true;
        }

        private bool IsValidLandingCell(Map map, IntVec3 c, CellRect allowedRect, HashSet<IntVec3> reserved)
        {
            if (!c.InBounds(map) || !allowedRect.Contains(c))
            {
                return false;
            }
            if (reserved.Contains(c))
            {
                return false;
            }
            if (!c.Standable(map) || c.Fogged(map))
            {
                return false;
            }
            RoofDef roof = c.GetRoof(map);
            if (roof != null && roof.isThickRoof)
            {
                return false;
            }
            return true;
        }

        public static void BreakThinRoofAt(Map map, IntVec3 cell)
        {
            RoofDef roof = cell.GetRoof(map);
            if (roof != null && !roof.isThickRoof)
            {
                RoofCollapserImmediate.DropRoofInCells(cell, map);
            }
        }

        private bool TryFindInTargetRect(Map map, IntVec3 origin, CellRect srcRect, CellRect dstRect, HashSet<IntVec3> reserved, out IntVec3 result)
        {
            int relX = Mathf.Clamp(origin.x - srcRect.minX, 0, dstRect.Width - 1);
            int relZ = Mathf.Clamp(origin.z - srcRect.minZ, 0, dstRect.Height - 1);
            IntVec3 ideal = new IntVec3(dstRect.minX + relX, 0, dstRect.minZ + relZ);
            if (IsValidLandingCell(map, ideal, dstRect, reserved))
            {
                result = ideal;
                return true;
            }
            return CellFinder.TryFindRandomCellNear(ideal, map, Mathf.Max(dstRect.Width, dstRect.Height), c => dstRect.Contains(c) && IsValidLandingCell(map, c, dstRect, reserved), out result);
        }

        public static void ApplyShiftSlowdown(Pawn pawn, int durationTicks, HediffDef hediffDef = null)
        {
            if (pawn == null || pawn.Dead || durationTicks <= 0 || hediffDef == null)
            {
                return;
            }
            Hediff hediff = HediffMaker.MakeHediff(hediffDef, pawn);
            HediffComp_Disappears comp = hediff.TryGetComp<HediffComp_Disappears>();
            if (comp != null)
            {
                comp.ticksToDisappear = durationTicks;
            }
            pawn.health.AddHediff(hediff);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
            {
                if (gizmo is Command_Action command_Action)
                {
                    command_Action.hotKey = KeyBindingDefOf.Misc6;
                }
                yield return gizmo;
            }
            Command_Action selectMoveGizmo = new Command_Action
            {
                defaultLabel = "AnomaliesExpected.RubikCube.SelectMove".Translate(TranslateMove(nextMove)),
                defaultDesc = "AnomaliesExpected.RubikCube.SelectMoveDesc".Translate(parent.Label, TranslateMove(nextMove)),
                icon = ContentFinder<Texture2D>.Get("UI/Designators/Tame"),
                action = delegate
                {
                    List<FloatMenuOption> options = new List<FloatMenuOption>();
                    for (int i = 0; i < RubikMoves.Count; i++)
                    {
                        int index = i;
                        options.Add(new FloatMenuOption(TranslateMove(index), () =>
                        {
                            nextMove = index;
                        }));
                    }
                    options.Add(new FloatMenuOption(TranslateMove(-1), () =>
                    {
                        nextMove = -1;
                    }));
                    Find.WindowStack.Add(new FloatMenu(options));
                }
            };
            if (State != RubikCubeState.Passive)
            {
                selectMoveGizmo.Disable("AnomaliesExpected.RubikCube.CannotChangeWhileActive".Translate());
            }
            yield return selectMoveGizmo;
            if (DebugSettings.ShowDevGizmos)
            {
                yield return new Command_Action
                {
                    action = delegate
                    {
                        State = RubikCubeState.Activating;
                    },
                    defaultLabel = "Dev: Shift",
                    defaultDesc = "Force activate shifting"
                };
            }
        }

        public string TranslateMove(int i)
        {
            return $"AnomaliesExpected.RubikCube.Move.{i}".Translate();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref state, "state", RubikCubeState.Passive);
            Scribe_Values.Look(ref curMove, "curMove", 6);
            Scribe_Values.Look(ref nextMove, "nextMove", -1);
            Scribe_Values.Look(ref tickLastState, "tickLastState", -1);
            Scribe_Values.Look(ref tickNewState, "tickNewState", -1);
            Scribe_Values.Look(ref isWasForbidden, "isWasForbidden", false);
            Scribe_Collections.Look(ref activeShiftingPawns, "activeShiftingPawns", LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (activeShiftingPawns == null)
                {
                    activeShiftingPawns = new List<ShiftingPawnEntry>();
                }
                curMove = Mathf.Clamp(6, 0, RubikMoves.Count);
            }
        }
    }
}

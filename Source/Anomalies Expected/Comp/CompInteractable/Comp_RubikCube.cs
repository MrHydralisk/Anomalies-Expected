using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace AnomaliesExpected
{
    [StaticConstructorOnStartup]
    public class Comp_RubikCube : CompInteractable, IActivity
    {
        private static readonly Material LineMatWhite = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.Transparent, Color.white, 4050);
        private static readonly Material LineMatYellow = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.Transparent, Color.yellow, 4051);
        private static readonly Material LineMatRed = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.Transparent, Color.red, 4051);

        public CompActivity ActivityComp => activityComp ??= parent.GetComp<CompActivity>();
        protected CompActivity activityComp;

        public Dictionary<IntVec2, Rect> Facelets = [];
        public List<Rect> shiftingFacelets = [];
        public int curMove = 6;
        public int movesDone = 0;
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
                                int prevMove = nextMove;
                                nextMove = -1;
                                if (prevMove != -2)
                                {
                                    float gain = (Props.activityGainOnInteraction.RandomInRange * 20) / 100f;
                                    ActivityComp.AdjustActivity(gain);
                                }
                                else if (movesDone == 0)
                                {
                                    ActivityComp.SetActivity(0f);
                                    ActivityComp.EnterPassiveState();
                                }
                                break;
                            }
                        case RubikCubeState.Activating:
                            {
                                if (nextMove > -1)
                                {
                                    curMove = nextMove;
                                }
                                else
                                {
                                    var move = RubikMoves.RandomElementByWeight(m => (m.lineIndex == 1 ? 1 : 2) * ((m.isHorizontal == isHorizontalShift && m.lineIndex == shiftLineIndex) ? 1 : 4));
                                    curMove = RubikMoves.IndexOf(move);
                                    if (nextMove == -2)
                                    {
                                        movesDone--;
                                    }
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
                                if (AEMod.Settings.NotifyRubikCube && nextMove == -2)
                                {
                                    Messages.Message("AnomaliesExpected.RubikCube.ShiftStarted".Translate(parent.Label), parent, MessageTypeDefOf.NeutralEvent);
                                }
                                if (Find.CurrentMap == parent.MapHeld)
                                {
                                    Find.CameraDriver.shaker.DoShake(Props.startShakeRange.ClampToRange(Props.startShakeBase * curMapMult));
                                }
                                break;
                            }
                        case RubikCubeState.Deactivating:
                            {
                                tickNewState = tickLastState + Mathf.RoundToInt(Props.tickPerDeactivation * curMapMult);
                                if (Find.CurrentMap == parent.MapHeld)
                                {
                                    Find.CameraDriver.shaker.DoShake(Props.endShakeRange.ClampToRange(Props.endShakeBase * curMapMult));
                                }
                                if (nextMove == -2)
                                {
                                    StudyUnlocks.UnlockStudyNoteManual(1);
                                }
                                else
                                {
                                    StudyUnlocks.UnlockStudyNoteManual(0);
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

        protected CompAEStudyUnlocks StudyUnlocks => studyUnlocksCached ?? (studyUnlocksCached = parent.TryGetComp<CompAEStudyUnlocks>());
        private CompAEStudyUnlocks studyUnlocksCached;

        public override bool HideInteraction => (StudyUnlocks?.NextIndex ?? 1) < 1;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            Facelets.Clear();
            IntVec3 mapSize = parent.MapHeld.Size;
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

        public override AcceptanceReport CanInteract(Pawn activateBy = null, bool checkOptionalItems = true)
        {
            if (State != RubikCubeState.Passive || nextMove == -2)
            {
                return "AnomaliesExpected.RubikCube.CannotChangeWhileActive".Translate();
            }
            return base.CanInteract(activateBy, checkOptionalItems);
        }

        protected override void OnInteracted(Pawn caster)
        {
            movesDone++;
            State = RubikCubeState.Activating;
            if (caster?.needs?.joy != null)
            {
                caster.needs.joy.GainJoy(1, JoyKindDefOfLocal.AE_AnomalousCuriosity);
            }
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
                Map map = parent.MapHeld;
                if (map == null || map != Find.CurrentMap)
                {
                    return;
                }
                DrawGrid();
                if (isShifting)
                {
                    float width = lineWidth * 2f;
                    float altitude = AltitudeLayer.MetaOverlays.AltitudeFor();
                    float percent = Mathf.Clamp01((Find.TickManager.TicksGame - tickLastState) / TicksBetweenStates);
                    float angle = percent * Mathf.PI * 0.5f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    IntVec3 mapSize = map.Size;
                    float axisLen = isHorizontalShift ? mapSize.x : mapSize.z;
                    float halfExpand = 0.5f * axisLen * (cos + sin - 1f);
                    float edgeMin = -halfExpand;
                    float edgeMax = axisLen + halfExpand;
                    for (int i = 0; i < shiftingFacelets.Count; i++)
                    {
                        Rect r = shiftingFacelets[i];
                        if (isHorizontalShift)
                        {
                            if (shiftDirection)
                            {
                                if (sin > 0.005f)
                                {
                                    DrawRectOutline(edgeMin + r.xMin * sin, edgeMin + r.xMax * sin, r.yMin, r.yMax, altitude, LineMatRed, width);
                                }
                                if (cos > 0.005f)
                                {
                                    DrawRectOutline(edgeMax - (mapSize.x - r.xMin) * cos, edgeMax - (mapSize.x - r.xMax) * cos, r.yMin, r.yMax, altitude, LineMatYellow, width);
                                }
                            }
                            else
                            {
                                if (sin > 0.005f)
                                {
                                    DrawRectOutline(edgeMax - (mapSize.x - r.xMin) * sin, edgeMax - (mapSize.x - r.xMax) * sin, r.yMin, r.yMax, altitude, LineMatRed, width);
                                }
                                if (cos > 0.005f)
                                {
                                    DrawRectOutline(edgeMin + r.xMin * cos, edgeMin + r.xMax * cos, r.yMin, r.yMax, altitude, LineMatYellow, width);
                                }
                            }
                        }
                        else
                        {
                            if (shiftDirection)
                            {
                                if (sin > 0.005f)
                                {
                                    DrawRectOutline(r.xMin, r.xMax, edgeMin + r.yMin * sin, edgeMin + r.yMax * sin, altitude, LineMatRed, width);
                                }
                                if (cos > 0.005f)
                                {
                                    DrawRectOutline(r.xMin, r.xMax, edgeMax - (mapSize.z - r.yMin) * cos, edgeMax - (mapSize.z - r.yMax) * cos, altitude, LineMatYellow, width);
                                }
                            }
                            else
                            {
                                if (sin > 0.005f)
                                {
                                    DrawRectOutline(r.xMin, r.xMax, edgeMax - (mapSize.z - r.yMin) * sin, edgeMax - (mapSize.z - r.yMax) * sin, altitude, LineMatRed, width);
                                }
                                if (cos > 0.005f)
                                {
                                    DrawRectOutline(r.xMin, r.xMax, edgeMin + r.yMin * cos, edgeMin + r.yMax * cos, altitude, LineMatYellow, width);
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
                if (State == RubikCubeState.Shifting && nextMove == -2 && movesDone > 0)
                {
                    State = RubikCubeState.Activating;
                }
                else
                {
                    int value = (int)State + 1;
                    if (value >= Enum.GetNames<RubikCubeState>().Length)
                    {
                        value = 0;
                    }
                    State = (RubikCubeState)value;
                }
            }
            if (State == RubikCubeState.Passive && !Find.Selector.IsSelected(parent))
            {
                lineWidth = 0f;
            }
            if ((State != RubikCubeState.Passive || nextMove == -2) && parent.Spawned && !parent.IsForbidden(Faction.OfPlayer))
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
            if (map == null)
            {
                return;
            }
            int tickCur = Find.TickManager.TicksGame;
            float percent = isShifting ? Mathf.Clamp01((float)(tickCur - tickLastState) / TicksBetweenStates) : 1f;
            float angle = percent * Mathf.PI * 0.5f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            float axisMax = isHorizontalShift ? map.Size.x : map.Size.z;
            float half = 0.5f * axisMax * (cos + sin - 1f);
            float edgeMin = -half;
            float edgeMax = axisMax + half;
            float edgeCoord = (percent >= 1f) ? (shiftDirection ? axisMax : 0f) : (shiftDirection ? (edgeMin + sin * axisMax) : (edgeMax - sin * axisMax));
            int edgeTile = Mathf.RoundToInt(edgeCoord);
            float impactAngle = isHorizontalShift ? (shiftDirection ? 90f : 270f) : (shiftDirection ? 0f : 180f);
            for (int i = activeShiftingPawns.Count - 1; i >= 0; i--)
            {
                ShiftingPawnEntry entry = activeShiftingPawns[i];
                Pawn pawn = entry.pawn;
                if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.Map != map)
                {
                    activeShiftingPawns.RemoveAt(i);
                    continue;
                }
                int startCoord = isHorizontalShift ? entry.startCell.x : entry.startCell.z;
                int destCoord = isHorizontalShift ? entry.destCell.x : entry.destCell.z;
                bool isEdgeReachedStart = shiftDirection ? (edgeTile >= startCoord) : (edgeTile <= startCoord);
                if (!isEdgeReachedStart && percent < 1f)
                {
                    continue;
                }
                if (entry.tickCaught < 0)
                {
                    entry.tickCaught = tickCur;
                    int remainingShiftTicks = Mathf.Max(1, tickNewState - tickCur - 1);
                    pawn.stances?.stunner?.StunFor(remainingShiftTicks, parent, addBattleLog: false, showMote: false);
                }
                bool isEdgeReachedDest = (percent >= 1f) || (shiftDirection ? (edgeTile >= destCoord) : (edgeTile <= destCoord));
                if (isEdgeReachedDest)
                {
                    if (pawn.Position != entry.destCell && entry.destCell.InBounds(map))
                    {
                        bool isWallSkip = (entry.destCell - pawn.Position).LengthHorizontalSquared > 2f;
                        pawn.Position = entry.destCell;
                        pawn.Notify_Teleported(endCurrentJob: true, resetTweenedPos: isWallSkip);
                        if (isWallSkip)
                        {
                            FleckMaker.ThrowDustPuff(pawn.Position.ToVector3Shifted(), map, 1f);
                        }
                    }
                    pawn.pather?.StopDead();
                    pawn.GetLord()?.CurLordToil?.UpdateAllDuties();
                    pawn.jobs?.EndCurrentJob(Verse.AI.JobCondition.InterruptForced, startNewJob: true);
                    pawn.jobs?.CheckForJobOverride();
                    float dmgMult = Props.damagePerTileMult * pawn.BodySize;
                    bool isAppliedDmg = false;
                    for (int c = 0; c < entry.pendingCrushDamages.Count; c++)
                    {
                        if (pawn.Dead)
                        {
                            break;
                        }
                        float dmg = entry.pendingCrushDamages[c];
                        if (dmg <= 0)
                        {
                            continue;
                        }
                        DamageInfo damageInfo = new DamageInfo(DamageDefOf.Crush, dmg * dmgMult * (pawn.Downed ? Props.damageDownedMult : 1), angle: impactAngle, instigator: parent);
                        damageInfo.SetBodyRegion(BodyPartHeight.Undefined, BodyPartDepth.Outside);
                        damageInfo.SetAllowDamagePropagation(true, new IntRange(2, 3));
                        pawn.TakeDamage(damageInfo);
                        isAppliedDmg = true;
                    }
                    if (isAppliedDmg)
                    {
                        FleckMaker.ThrowDustPuffThick(pawn.Position.ToVector3Shifted(), map, 1.5f, Color.gray);
                    }
                    if (entry.slowdownSeverity > 0f)
                    {
                        ApplyScaledHediff(pawn, Props.slowdownHediffDef, entry.slowdownSeverity, entry.debuffDuration);
                    }
                    if (entry.instabilitySeverity > 0f)
                    {
                        ApplyScaledHediff(pawn, Props.tunnelingHediffDef, entry.instabilitySeverity, entry.debuffDuration);
                    }
                    activeShiftingPawns.RemoveAt(i);
                }
                else
                {
                    IntVec3 stepCell = isHorizontalShift ? new IntVec3(edgeTile, 0, entry.startCell.z) : new IntVec3(entry.startCell.x, 0, edgeTile);
                    if (stepCell != pawn.Position && stepCell.InBounds(map) && stepCell.GetRegion(map) != null)
                    {
                        bool isWallSkip = (stepCell - pawn.Position).LengthHorizontalSquared > 2f;
                        pawn.Position = stepCell;
                        pawn.Notify_Teleported(endCurrentJob: false, resetTweenedPos: isWallSkip);
                    }
                }
            }
        }

        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
            Map map = parent.MapHeld;
            if (map == null || map != Find.CurrentMap || State != RubikCubeState.Passive)
            {
                return;
            }
            DrawGrid();
        }

        public void DrawGrid()
        {
            float altitude = AltitudeLayer.MetaOverlays.AltitudeFor();
            float width = Mathf.Max(2, Screen.height / 270) * (2f * Find.CameraDriver.RootSize) / Screen.height;
            switch (State)
            {
                case (RubikCubeState.Activating):
                    {
                        width *= Mathf.Clamp01((Find.TickManager.TicksGame - tickLastState) / TicksBetweenStates) * 2;
                        lineWidth = Mathf.Max(lineWidth, width);
                        break;
                    }
                case (RubikCubeState.Shifting):
                    {
                        lineWidth = width * 2f;
                        break;
                    }
                case (RubikCubeState.Deactivating):
                    {
                        float minWidth = Find.Selector.IsSelected(parent) ? width : 0f;
                        width *= Mathf.Clamp01((tickNewState - Find.TickManager.TicksGame) / TicksBetweenStates) * 2f;
                        lineWidth = Mathf.Max(minWidth, Mathf.Min(lineWidth, width));
                        break;
                    }
            }
            foreach ((IntVec2 pos, Rect rect) in Facelets)
            {
                Material mat = LineMatWhite;
                bool isTargetLine = isHorizontalShift ? (pos.z == shiftLineIndex) : (pos.x == shiftLineIndex);
                if (isTargetLine)
                {
                    switch (State)
                    {
                        case (RubikCubeState.Activating):
                            {
                                mat = LineMatYellow;
                                break;
                            }
                        case (RubikCubeState.Shifting):
                            {
                                continue;
                            }
                        case (RubikCubeState.Deactivating):
                            {
                                mat = LineMatRed;
                                break;
                            }
                    }
                }
                DrawRectOutline(rect.xMin, rect.xMax, rect.yMin, rect.yMax, altitude, mat, lineWidth);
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
            CellRect[] shiftingAreas = new CellRect[3];
            for (int i = 0; i < 3; i++)
            {
                IntVec2 coord = isHorizontalShift ? new IntVec2(i, shiftLineIndex) : new IntVec2(shiftLineIndex, i);
                Rect facelet = Facelets[coord];
                shiftingAreas[i] = CellRect.FromLimits(Mathf.FloorToInt(facelet.xMin), Mathf.FloorToInt(facelet.yMin), Mathf.CeilToInt(facelet.xMax - 1f), Mathf.CeilToInt(facelet.yMax - 1f));
            }
            if (!shiftDirection)
            {
                Array.Reverse(shiftingAreas);
            }
            CellRect fullLineBounds = shiftingAreas[0].Encapsulate(shiftingAreas[2]);
            List<Pawn> linePawns = map.mapPawns.AllPawnsSpawned.Where(p => fullLineBounds.Contains(p.Position) && !p.Dead && !activeShiftingPawns.Any(e => e.pawn == p)).ToList();
            linePawns.Sort((a, b) =>
            {
                int coordA = isHorizontalShift ? a.Position.x : a.Position.z;
                int coordB = isHorizontalShift ? b.Position.x : b.Position.z;
                return shiftDirection ? coordB.CompareTo(coordA) : coordA.CompareTo(coordB);
            });
            HashSet<IntVec3> reservedDestCells = new HashSet<IntVec3>();
            IntVec3 dirStep = isHorizontalShift ? new IntVec3(shiftDirection ? 1 : -1, 0, 0) : new IntVec3(0, 0, shiftDirection ? 1 : -1);
            foreach (Pawn pawn in linePawns)
            {
                IntVec3 pos = pawn.Position;
                int sectorIndex = 0;
                for (int i = 0; i < 3; i++)
                {
                    if (shiftingAreas[i].Contains(pos))
                    {
                        sectorIndex = i;
                        break;
                    }
                }
                int debuffDuration = (3 - sectorIndex) * GenDate.TicksPerHour;
                pawn.stances?.stunner?.StunFor(Mathf.Max(1, totalDuration - 1), parent, addBattleLog: false, showMote: false);
                SimulateShiftingLine(map, pos, fullLineBounds, dirStep, reservedDestCells, out IntVec3 destCell, out List<float> crushDamages, out int obstaclesPassed, out int obstaclesSkipped);
                reservedDestCells.Add(destCell);
                float slowdownSeverity = obstaclesPassed * 0.01f;
                float instabilitySeverity = obstaclesSkipped * 0.01f;
                if (destCell != pos)
                {
                    activeShiftingPawns.Add(new ShiftingPawnEntry
                    {
                        pawn = pawn,
                        startCell = pos,
                        destCell = destCell,
                        pendingCrushDamages = crushDamages,
                        debuffDuration = debuffDuration,
                        slowdownSeverity = slowdownSeverity,
                        instabilitySeverity = instabilitySeverity
                    });
                }
            }
        }

        public void SimulateShiftingLine(Map map, IntVec3 startCell, CellRect bounds, IntVec3 dirStep, HashSet<IntVec3> reserved, out IntVec3 destCell, out List<float> crushDamages, out int obstaclesPassed, out int obstaclesSkipped)
        {
            IntVec3 curCell = startCell;
            int passedTiles = 0;
            crushDamages = [];
            obstaclesPassed = 0;
            obstaclesSkipped = 0;
            while (true)
            {
                IntVec3 nextCell = curCell + dirStep;
                if (!nextCell.InBounds(map) || !bounds.Contains(nextCell))
                {
                    if (passedTiles > Props.countTilesOnlyAfter)
                    {
                        float dmg = passedTiles * Props.damageBorderCollisionMult;
                        if (dmg > 0)
                        {
                            crushDamages.Add(dmg);
                        }
                    }
                    break;
                }
                if (reserved.Contains(nextCell))
                {
                    if (passedTiles > Props.countTilesOnlyAfter)
                    {
                        float dmg = passedTiles * Props.damagePawnCollisionMult;
                        if (dmg > 0)
                        {
                            crushDamages.Add(dmg);
                        }
                    }
                    break;
                }
                if (nextCell.Walkable(map) && !nextCell.Fogged(map))
                {
                    if (!nextCell.Standable(map))
                    {
                        obstaclesPassed++;
                    }
                    curCell = nextCell;
                    passedTiles++;
                }
                else if (!nextCell.Walkable(map))
                {
                    if (passedTiles > Props.countTilesOnlyAfter)
                    {
                        float dmg = passedTiles;
                        if (dmg > 0)
                        {
                            crushDamages.Add(dmg);
                        }
                    }
                    passedTiles = 0;
                    int wallThickness = 0;
                    IntVec3 skipCell = nextCell;
                    while (skipCell.InBounds(map) && bounds.Contains(skipCell) && !skipCell.Walkable(map))
                    {
                        wallThickness++;
                        skipCell += dirStep;
                    }
                    if (skipCell.InBounds(map) && bounds.Contains(skipCell) && !skipCell.Fogged(map) && skipCell.Walkable(map) && !reserved.Contains(skipCell))
                    {
                        obstaclesPassed += wallThickness;
                        obstaclesSkipped += wallThickness;
                        if (!skipCell.Standable(map))
                        {
                            obstaclesPassed++;
                        }
                        curCell = skipCell;
                    }
                    else
                    {
                        break;
                    }
                }
                else
                {
                    break;
                }
            }
            destCell = curCell;
        }

        public static void ApplyScaledHediff(Pawn pawn, HediffDef hediffDef, float severity, int durationTicks)
        {
            if (pawn == null || pawn.Dead || hediffDef == null || severity <= 0f || durationTicks <= 0)
            {
                return;
            }
            Hediff hediffCur = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
            if (hediffCur != null)
            {
                hediffCur.Severity += severity;
                HediffComp_Disappears existingComp = hediffCur.TryGetComp<HediffComp_Disappears>();
                if (existingComp != null)
                {
                    existingComp.ticksToDisappear = Mathf.Max(existingComp.ticksToDisappear, durationTicks);
                }
            }
            else
            {
                Hediff hediffNew = HediffMaker.MakeHediff(hediffDef, pawn);
                hediffNew.Severity = severity;
                HediffComp_Disappears comp = hediffNew.TryGetComp<HediffComp_Disappears>();
                if (comp != null)
                {
                    comp.ticksToDisappear = durationTicks;
                }
                pawn.health.AddHediff(hediffNew);
            }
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
            if (StudyUnlocks.isStudyNoteManualUnlocked(0))
            {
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
                if (State != RubikCubeState.Passive || nextMove == -2)
                {
                    selectMoveGizmo.Disable("AnomaliesExpected.RubikCube.CannotChangeWhileActive".Translate());
                }
                yield return selectMoveGizmo;
            }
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

        public void OnActivityActivated()
        {
            nextMove = -2;
            movesDone = Mathf.Max(movesDone, 1);
            tickNewState = Find.TickManager.TicksGame + Props.tickPerActivity.RandomInRange;
            parent.SetForbidden(true, warnOnFail: false);
        }

        public void OnPassive()
        {
        }

        public bool ShouldGoPassive()
        {
            return State == RubikCubeState.Passive && nextMove != -2;
        }

        public bool CanBeSuppressed()
        {
            return false;
        }

        public bool CanActivate()
        {
            return State == RubikCubeState.Passive;
        }

        public string ActivityTooltipExtra()
        {
            return null;
        }

        public override string CompInspectStringExtra()
        {
            List<string> inspectStrings = new List<string>();
            if (StudyUnlocks.isStudyNoteManualUnlocked(1) && movesDone > 0)
            {
                inspectStrings.Add("AnomaliesExpected.RubikCube.InspectString.StoredTension".Translate(movesDone));
            }
            inspectStrings.Add(base.CompInspectStringExtra());
            return String.Join("\n", inspectStrings);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref state, "state", RubikCubeState.Passive);
            Scribe_Values.Look(ref curMove, "curMove", 6);
            Scribe_Values.Look(ref movesDone, "movesDone", 0);
            Scribe_Values.Look(ref nextMove, "nextMove", -1);
            Scribe_Values.Look(ref tickLastState, "tickLastState", -1);
            Scribe_Values.Look(ref tickNewState, "tickNewState", -1);
            Scribe_Values.Look(ref lineWidth, "lineWidth", 0);
            Scribe_Values.Look(ref isWasForbidden, "isWasForbidden", false);
            Scribe_Collections.Look(ref activeShiftingPawns, "activeShiftingPawns", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (activeShiftingPawns == null)
                {
                    activeShiftingPawns = [];
                }
                curMove = Mathf.Clamp(curMove, 0, RubikMoves.Count - 1);
            }
        }
    }
}

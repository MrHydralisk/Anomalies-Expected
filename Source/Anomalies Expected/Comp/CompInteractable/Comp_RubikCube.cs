using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace AnomaliesExpected
{
    [StaticConstructorOnStartup]
    public class Comp_RubikCube : CompInteractable
    {
        private static readonly Material LineMatWhite = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.Transparent, Color.white, 4050);
        private static readonly Material LineMatYellow = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.Transparent, Color.yellow, 4051);

        public Dictionary<IntVec2, Rect> Facelets = [];
        public List<Rect> shiftingFacelets = [];
        public bool isHorizontal = false;
        public int shiftLineIndex = 0;
        public bool shiftDirection = true;

        protected float lineWidth;

        public new CompProperties_RubikCube Props => (CompProperties_RubikCube)props;

        public float tickPerSjifting => Props.tickPerShift * curMapMult;
        public Vector2 mapMult = Vector2.one;
        public float curMapMult => isHorizontal ? mapMult.x : mapMult.y;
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
                                tickNewState = -1;
                                break;
                            }
                        case RubikCubeState.Activating:
                            {
                                isHorizontal = Rand.Bool;
                                shiftLineIndex = Rand.RangeInclusive(0, 2);
                                shiftDirection = Rand.Bool;
                                tickNewState = tickLastState + Props.tickPerActivation;
                                break;
                            }
                        case RubikCubeState.Shifting:
                            {
                                tickNewState = tickLastState + Props.tickPerShift;
                                shiftingFacelets.Clear();
                                for (int i = 0; i < 3; i++)
                                {
                                    IntVec2 coord = isHorizontal ? new IntVec2(i, shiftLineIndex) : new IntVec2(shiftLineIndex, i);
                                    shiftingFacelets.Add(Facelets[coord]);
                                }
                                if (Find.CurrentMap == parent.Map)
                                {
                                    Find.CameraDriver.shaker.DoShake(Props.startShakeRange.ClampToRange(Props.startShakeBase * curMapMult));
                                }
                                break;
                            }
                        case RubikCubeState.Deactivating:
                            {
                                tickNewState = tickLastState + Props.tickPerDeactivation;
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
                    IntVec2 coord = isHorizontal ? new IntVec2(i, shiftLineIndex) : new IntVec2(shiftLineIndex, i);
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

                        if (isHorizontal)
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
                bool isTargetLine = isHorizontal ? (pos.z == shiftLineIndex) : (pos.x == shiftLineIndex);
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

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref state, "state", RubikCubeState.Passive);
            Scribe_Values.Look(ref tickLastState, "tickLastState", -1);
            Scribe_Values.Look(ref tickNewState, "tickNewState", -1);
            Scribe_Values.Look(ref isHorizontal, "isHorizontal", false);
            Scribe_Values.Look(ref shiftLineIndex, "shiftLineIndex", 0);
            Scribe_Values.Look(ref shiftDirection, "shiftDirection", true);
        }
    }
}

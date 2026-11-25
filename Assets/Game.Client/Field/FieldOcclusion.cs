using System.Collections.Generic;
using UnityEngine;

namespace Game.Client.Field
{
    // Which buildings stand between the camera and the protagonist, worked out from the map
    // data: a building hides them if the line of sight to their chest or their feet passes
    // under its roof (two slopes over its footprint, grown by the eaves). Those buildings are
    // drawn see-through. No Unity objects; points are the map's (x, height, z).
    public static class FieldOcclusion
    {
        // How far the roof reaches past the walls.
        public const float Eaves = 0.45f;
        private const float ChestHeight = 1.1f;
        private const float FeetHeight = 0.15f;

        // Fills hiding with the indices (into map.Buildings) of the buildings in the way.
        public static void Hiding(FieldMap map, Vector3 camera, Vector3 protagonist, List<int> hiding)
        {
            hiding.Clear();
            Vector3 chest = protagonist + Vector3.up * ChestHeight;
            Vector3 feet = protagonist + Vector3.up * FeetHeight;
            for (int i = 0; i < map.Buildings.Length; i++)
            {
                FieldBuilding b = map.Buildings[i];
                float ground = FieldRules.HeightAt(map, b.X, b.Z);
                if (Hides(b, ground, camera, chest) || Hides(b, ground, camera, feet))
                    hiding.Add(i);
            }
        }

        // The ridge of a building's roof runs along its front.
        public static bool RidgeAlongX(FieldBuilding b) => b.Door == FieldSide.South || b.Door == FieldSide.North;

        // How high a building stands over a point of its footprint (eaves included): the walls'
        // height at the eaves, rising to the ridge along the middle.
        public static float RoofHeightAt(FieldBuilding b, float x, float z)
        {
            bool alongX = RidgeAlongX(b);
            float across = alongX ? Mathf.Abs(z - b.Z) : Mathf.Abs(x - b.X);
            float span = (alongX ? b.D : b.W) * 0.5f + Eaves;
            return b.WallHeight + b.RoofHeight * Mathf.Clamp01(1f - across / span);
        }

        // Whether the line of sight from a to b dips under the building's roof while over its
        // footprint. The sight line is straight and the roof is two flat slopes, so it is enough
        // to look where the line enters and leaves the footprint and where it crosses the ridge.
        public static bool Hides(FieldBuilding b, float ground, Vector3 from, Vector3 to)
        {
            float xMin = b.X - b.W * 0.5f - Eaves, xMax = b.X + b.W * 0.5f + Eaves;
            float zMin = b.Z - b.D * 0.5f - Eaves, zMax = b.Z + b.D * 0.5f + Eaves;
            float tEnter = 0f, tExit = 1f;
            Vector3 d = to - from;
            if (!Slab(from.x, d.x, xMin, xMax, ref tEnter, ref tExit) || !Slab(from.z, d.z, zMin, zMax, ref tEnter, ref tExit))
                return false;

            bool Under(float t)
            {
                Vector3 p = from + d * t;
                return p.y < ground + RoofHeightAt(b, p.x, p.z) && p.y > ground - 0.5f;
            }
            if (Under(tEnter) || Under(tExit))
                return true;
            bool alongX = RidgeAlongX(b);
            float delta = alongX ? d.z : d.x;
            if (Mathf.Abs(delta) > 1e-7f)
            {
                float tRidge = ((alongX ? b.Z - from.z : b.X - from.x)) / delta;
                if (tRidge > tEnter && tRidge < tExit && Under(tRidge))
                    return true;
            }
            return false;
        }

        private static bool Slab(float origin, float delta, float min, float max, ref float tEnter, ref float tExit)
        {
            if (Mathf.Abs(delta) < 1e-7f)
                return origin >= min && origin <= max;
            float t0 = (min - origin) / delta, t1 = (max - origin) / delta;
            if (t0 > t1)
            {
                float swap = t0; t0 = t1; t1 = swap;
            }
            tEnter = Mathf.Max(tEnter, t0);
            tExit = Mathf.Min(tExit, t1);
            return tEnter <= tExit;
        }

        // Whether the segment a-b passes through the axis-aligned box (slab test).
        public static bool SegmentHitsBox(Vector3 a, Vector3 b, Vector3 min, Vector3 max)
        {
            float tEnter = 0f, tExit = 1f;
            Vector3 d = b - a;
            for (int axis = 0; axis < 3; axis++)
            {
                float origin = a[axis], delta = d[axis];
                if (Mathf.Abs(delta) < 1e-7f)
                {
                    if (origin < min[axis] || origin > max[axis])
                        return false;
                    continue;
                }
                float t0 = (min[axis] - origin) / delta, t1 = (max[axis] - origin) / delta;
                if (t0 > t1)
                {
                    float swap = t0; t0 = t1; t1 = swap;
                }
                tEnter = Mathf.Max(tEnter, t0);
                tExit = Mathf.Min(tExit, t1);
                if (tEnter > tExit)
                    return false;
            }
            return true;
        }

        // Where the camera sits for a protagonist at a place (the map's frame): behind (south),
        // above, following only part of the sideways position.
        public static Vector3 CameraPosition(Vector3 protagonist)
            => new Vector3(protagonist.x * FieldTuning.CameraSideFollow, protagonist.y + FieldTuning.CameraHeight, protagonist.z - FieldTuning.CameraBack);
    }
}

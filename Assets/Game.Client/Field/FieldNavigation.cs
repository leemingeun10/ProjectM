using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Client.Field
{
    // The map's navigation mesh, baked at runtime from the map data alone (no colliders, no
    // scene objects): the floors of the open zones are the walkable ground; buildings, props and
    // the people standing at the stage to play are cut out of it. The mesh is baked with the
    // protagonist's radius, so a point on it is a place their centre can be.
    //
    // A shut zone has no floor here, so no way leads into it and a tap inside it lands on the
    // nearest open ground. The mesh is rebuilt whenever the cleared count changes (a zone opens,
    // a person leaves or appears); the map is small, so that takes a few milliseconds.
    public sealed class FieldNavigation : IFieldGround, IDisposable
    {
        // Not Walkable, one of Unity's built-in areas.
        private const int BlockedArea = 1;
        private const float VoxelSize = 0.1f;
        private const float FloorThickness = 0.2f;
        private const float BlockHeight = 4f;

        private readonly FieldMap map;
        private readonly Matrix4x4 toWorld;
        private readonly Matrix4x4 toLocal;
        private readonly NavMeshPath path = new NavMeshPath();
        private NavMeshData data;
        private NavMeshDataInstance instance;

        public int Cleared { get; private set; } = -1;

        // toWorld: where the map's origin sits in the scene.
        public FieldNavigation(FieldMap map, Matrix4x4 toWorld)
        {
            this.map = map;
            this.toWorld = toWorld;
            toLocal = toWorld.inverse;
        }

        // Bakes the mesh for a cleared count. Does nothing if it already stands for that count.
        public void Build(int cleared)
        {
            if (cleared == Cleared && data != null)
                return;
            Release();
            Cleared = cleared;

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = FieldTuning.BodyRadius;
            settings.agentHeight = 1.8f;
            settings.agentClimb = 0.3f;
            settings.agentSlope = 45f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = VoxelSize;
            settings.minRegionArea = 0.3f;

            var sources = new List<NavMeshBuildSource>();
            foreach (FieldZone zone in map.Zones)
            {
                if (!FieldRules.IsOpen(zone, cleared))
                    continue;
                foreach (FieldRect r in zone.Rects)
                    sources.Add(Floor(r));
            }
            foreach (FieldShape shape in map.StaticShapes())
                AddBlock(sources, shape);
            foreach (FieldTarget target in map.Targets)
            {
                if (FieldRules.Blocks(target, cleared))
                    AddBlock(sources, FieldShape.Circle(target.Position.x, target.Position.y, FieldTuning.ActorRadius, 1.8f));
            }

            data = NavMeshBuilder.BuildNavMeshData(settings, sources, WorldBounds(), Vector3.zero, Quaternion.identity);
            instance = NavMesh.AddNavMeshData(data);
        }

        public void Dispose() => Release();

        private void Release()
        {
            if (instance.valid)
                NavMesh.RemoveNavMeshData(instance);
            instance = default;
            if (data != null)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(data);
                else
                    UnityEngine.Object.DestroyImmediate(data);
                data = null;
            }
        }

        // A thin slab whose top is the floor; sloped floors are tilted about x.
        private NavMeshBuildSource Floor(FieldRect r)
        {
            float rise = r.Y1 - r.Y0;
            float length = Mathf.Sqrt(r.Depth * r.Depth + rise * rise);
            Quaternion tilt = Quaternion.Euler(-Mathf.Atan2(rise, r.Depth) * Mathf.Rad2Deg, 0f, 0f);
            Vector3 top = new Vector3(r.Center.x, (r.Y0 + r.Y1) * 0.5f, r.Center.y);
            Vector3 center = top - tilt * Vector3.up * (FloorThickness * 0.5f);
            return new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(r.Width, FloorThickness, length),
                transform = toWorld * Matrix4x4.TRS(center, tilt, Vector3.one),
                area = 0,
            };
        }

        private void AddBlock(List<NavMeshBuildSource> sources, FieldShape shape)
        {
            if (shape.IsEmpty)
                return;
            float y = FieldRules.HeightAt(map, shape.X, shape.Z) + BlockHeight * 0.5f - 1f;
            var center = new Vector3(shape.X, y, shape.Z);
            if (shape.IsCircle)
            {
                // Two squares, one turned an eighth: close enough to the circle.
                float side = shape.Radius * 1.75f;
                sources.Add(Block(center, new Vector3(side, BlockHeight, side), 0f));
                sources.Add(Block(center, new Vector3(side, BlockHeight, side), 45f));
            }
            else
            {
                sources.Add(Block(center, new Vector3(shape.HalfX * 2f, BlockHeight, shape.HalfZ * 2f), shape.Yaw));
            }
        }

        private NavMeshBuildSource Block(Vector3 center, Vector3 size, float yaw)
        {
            return new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                size = size,
                transform = toWorld * Matrix4x4.TRS(center, Quaternion.Euler(0f, yaw, 0f), Vector3.one),
                area = BlockedArea,
            };
        }

        private Bounds WorldBounds()
        {
            Rect rect = map.Bounds(4f);
            var bounds = new Bounds(toWorld.MultiplyPoint3x4(new Vector3(rect.center.x, 0f, rect.center.y)), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? rect.xMin : rect.xMax, (i & 2) == 0 ? -6f : 12f, (i & 4) == 0 ? rect.yMin : rect.yMax);
                bounds.Encapsulate(toWorld.MultiplyPoint3x4(corner));
            }
            return bounds;
        }

        public Vector3 ToWorld(Vector2 p) => toWorld.MultiplyPoint3x4(new Vector3(p.x, FieldRules.HeightAt(map, p.x, p.y), p.y));

        private Vector2 ToLocal(Vector3 world)
        {
            Vector3 p = toLocal.MultiplyPoint3x4(world);
            return new Vector2(p.x, p.z);
        }

        public bool Nearest(Vector2 point, out Vector2 nearest)
        {
            Vector3 world = ToWorld(point);
            // Near first: a wide search is only needed for taps far off the floor.
            if (NavMesh.SamplePosition(world, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)
                || NavMesh.SamplePosition(world, out hit, 80f, NavMesh.AllAreas))
            {
                nearest = ToLocal(hit.position);
                return true;
            }
            nearest = point;
            return false;
        }

        public bool FindPath(Vector2 from, Vector2 to, List<Vector2> corners)
        {
            corners.Clear();
            if (!NavMesh.CalculatePath(ToWorld(from), ToWorld(to), NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid)
                return false;
            Vector3[] found = path.corners;
            for (int i = 1; i < found.Length; i++)
                corners.Add(ToLocal(found[i]));
            return found.Length > 0;
        }

        public bool Move(Vector2 from, Vector2 to, out Vector2 reached, out Vector2 wallNormal)
        {
            wallNormal = Vector2.zero;
            if (NavMesh.Raycast(ToWorld(from), ToWorld(to), out NavMeshHit hit, NavMesh.AllAreas))
            {
                reached = ToLocal(hit.position);
                Vector3 n = toLocal.MultiplyVector(hit.normal);
                wallNormal = new Vector2(n.x, n.z);
                if (wallNormal.sqrMagnitude > 1e-6f)
                    wallNormal.Normalize();
                return true;
            }
            reached = to;
            return false;
        }
    }
}

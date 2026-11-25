using System.Collections.Generic;
using UnityEngine;

namespace Game.Client.Field
{
    // The floor as the walker needs it: where a step ends, the nearest place one can stand, and
    // a way around what stands between two places. Points are the map's (x, z).
    // FieldNavigation answers these from the navigation mesh.
    public interface IFieldGround
    {
        // Walks a body straight from one point toward another. Returns true if a wall or a prop
        // stopped it short: reached is then where it stopped and wallNormal points away from
        // what stopped it. Otherwise reached = to.
        bool Move(Vector2 from, Vector2 to, out Vector2 reached, out Vector2 wallNormal);

        // The nearest place one can stand. False if the floor has none.
        bool Nearest(Vector2 point, out Vector2 nearest);

        // The corners of the shortest way (the start not included, the end included). False if
        // there is no way at all; a way that only gets close still returns true.
        bool FindPath(Vector2 from, Vector2 to, List<Vector2> corners);
    }

    // How the protagonist walks. Two ways of steering, one floor:
    //  - GoTo (a tap): follows the floor's shortest way around whatever stands between; a place
    //    one cannot stand is replaced by the nearest one can.
    //  - Step with a direction (drag, keys): walks that way and slides along walls.
    // No Unity objects: the position is the map's (x, z); the height comes from the map.
    public sealed class FieldWalker
    {
        // A walk along a path that covers less than this share of its speed for StuckSeconds is given up.
        private const float StuckShare = 0.25f;
        private const float StuckSeconds = 0.5f;

        private readonly IFieldGround ground;
        private readonly List<Vector2> path = new List<Vector2>();
        private int next;
        private float stuckTime;
        private float stuckDistance;

        public float Speed = FieldTuning.MoveSpeed;
        public Vector2 Position { get; private set; }
        // Degrees, clockwise seen from above; 0 = facing north.
        public float Facing { get; private set; }
        // 0 standing .. 1 at full speed, as actually covered in the last step.
        public float Pace { get; private set; }
        public bool HasPath => next < path.Count;
        public Vector2 Destination => path.Count > 0 ? path[path.Count - 1] : Position;
        public IReadOnlyList<Vector2> Path => path;

        public FieldWalker(IFieldGround ground, Vector2 position, float facing = 0f)
        {
            this.ground = ground;
            Position = position;
            Facing = facing;
        }

        // Puts the walker at a place (the nearest one can stand at) and drops its way.
        public void Teleport(Vector2 position, float? facing = null)
        {
            Stop();
            Position = ground.Nearest(position, out Vector2 nearest) ? nearest : position;
            if (facing.HasValue)
                Facing = facing.Value;
        }

        public void Stop()
        {
            path.Clear();
            next = 0;
            stuckTime = 0f;
            stuckDistance = 0f;
        }

        // Sets out for a place. False if there is no way (the walker then stays).
        public bool GoTo(Vector2 destination)
        {
            Stop();
            if (!ground.Nearest(destination, out Vector2 goal))
                return false;
            if (!ground.Nearest(Position, out Vector2 from))
                return false;
            Position = from;
            if (!ground.FindPath(from, goal, path) || path.Count == 0)
            {
                path.Clear();
                return false;
            }
            return true;
        }

        // Turns to face a point without walking.
        public void Face(Vector2 point)
        {
            Vector2 d = point - Position;
            if (d.sqrMagnitude > 1e-6f)
                Facing = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        }

        // One frame. input: the direction asked for by drag or keys (x east, y north; its length
        // up to 1 scales the speed); zero keeps following the way set by GoTo.
        public void Step(float deltaTime, Vector2 input)
        {
            if (deltaTime <= 0f)
            {
                Pace = 0f;
                return;
            }

            Vector2 before = Position;
            float budget = Speed * deltaTime;
            if (input.sqrMagnitude > 1e-4f)
            {
                Stop();
                if (input.sqrMagnitude > 1f)
                    input.Normalize();
                Walk(input * budget);
            }
            else if (HasPath)
            {
                Follow(budget);
            }

            Vector2 moved = Position - before;
            float distance = moved.magnitude;
            Pace = Mathf.Clamp01(distance / (Speed * deltaTime));
            if (distance > 1e-4f)
            {
                float want = Mathf.Atan2(moved.x, moved.y) * Mathf.Rad2Deg;
                Facing = Mathf.MoveTowardsAngle(Facing, want, FieldTuning.TurnSpeed * deltaTime);
            }

            if (HasPath)
            {
                stuckTime += deltaTime;
                stuckDistance += distance;
                if (stuckTime >= StuckSeconds)
                {
                    if (stuckDistance < Speed * stuckTime * StuckShare)
                        Stop();
                    stuckTime = 0f;
                    stuckDistance = 0f;
                }
            }
        }

        // A free step: stopped by a wall, the rest of the step slides along it.
        private void Walk(Vector2 step)
        {
            Vector2 want = Position + step;
            if (!ground.Move(Position, want, out Vector2 reached, out Vector2 normal))
            {
                Position = reached;
                return;
            }

            Vector2 rest = want - reached;
            Vector2 along = rest - Vector2.Dot(rest, normal) * normal;
            if (along.sqrMagnitude > 1e-8f)
                ground.Move(reached, reached + along, out reached, out _);
            Position = reached;
        }

        // Along the way: its corners come from the floor itself, so the legs between them are
        // walked as they are.
        private void Follow(float budget)
        {
            while (budget > 0f && HasPath)
            {
                Vector2 to = path[next] - Position;
                float distance = to.magnitude;
                if (distance <= budget)
                {
                    Position = path[next];
                    budget -= distance;
                    next++;
                }
                else
                {
                    Position += to / distance * budget;
                    budget = 0f;
                }
            }
            if (!HasPath)
                Stop();
        }
    }
}

using System.Collections.Generic;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// One walker's way round whatever stands between it and where it wants to go. It walks straight while it can; when something
    /// is in between it looks for the way round (see <see cref="WalkMap"/>), keeps to it, and looks again now and then, since who it
    /// is after moves too. Without a map, or before one is ready, it walks straight as it always did. Main thread only.
    /// <example><code>
    /// Vector3 next = _way.Toward(map, transform.position, goal, Time.deltaTime, out bool open);
    /// </code></example>
    /// </summary>
    public sealed class WalkWay
    {
        // It looks for a new way no sooner than this after the last time, and not later than that; when there was none, only then. Seconds.
        private const float Soonest = 0.35f, Latest = 1.5f;
        // How far the goal may move before the old way no longer does, metres.
        private const float Moved = 0.5f;
        // How near to a turning it has to come, and how near to the end, metres.
        private const float Reached = 0.2f;
        // Where it leans on something, or whoever it is after does, so much of the way there does not count, metres.
        private const float Leaning = 0.5f;

        private readonly List<(float x, float z)> _turns = new List<(float x, float z)>();
        private int _next, _version;
        private Vector3 _goal;
        private float _age = Latest;
        private bool _there;

        /// <summary>True while it is on a way round something.</summary>
        public bool GoingRound => _next < _turns.Count;

        /// <summary>
        /// Where to walk now to get to <paramref name="to"/>: there itself, or the next turning on the way round.
        /// </summary>
        /// <param name="open">True when nothing stands in between, or when it has come as near as one can.</param>
        /// <returns>A place on the floor; <paramref name="from"/> itself when it has come as near as one can and that is not there.</returns>
        public Vector3 Toward(WalkMap map, Vector3 from, Vector3 to, float dt, out bool open)
        {
            open = true;
            if (map == null || !map.Ready) return to;
            WalkGrid grid = map.Grid;
            _age += dt;
            float leaves = Leans(grid, from), comesTo = Leans(grid, to);
            if (grid.Clear(from.x, from.z, to.x, to.z, leaves, comesTo))
            {
                _turns.Clear();
                _next = 0;
                return to;
            }

            bool moved = new Vector2(to.x - _goal.x, to.z - _goal.z).sqrMagnitude > Moved * Moved;
            if (_age >= Latest || (_age >= Soonest && (_turns.Count == 0 || _version != map.Version || (moved && _there) || Lost(grid, from, leaves))))
            {
                _there = grid.Find(from.x, from.z, to.x, to.z, _turns);
                _next = 0;
                _goal = to;
                _version = map.Version;
                _age = 0f;
            }

            while (_next < _turns.Count)
            {
                (float x, float z) = _turns[_next];
                bool last = _next == _turns.Count - 1;
                float dx = x - from.x, dz = z - from.z;
                bool there = dx * dx + dz * dz < Reached * Reached;
                // On to the next as soon as one can walk to it straight.
                if (!there && (last || !grid.Clear(from.x, from.z, _turns[_next + 1].x, _turns[_next + 1].z, leaves))) break;
                _next++;
            }
            if (_next < _turns.Count)
            {
                open = false;
                return new Vector3(_turns[_next].x, from.y, _turns[_next].z);
            }
            // As near as one can come: the last bit straight, unless there is no way there at all.
            return _there || _turns.Count == 0 ? to : from;
        }

        // Whether it was pushed off its way: it can no longer walk straight to its next turning.
        private bool Lost(WalkGrid grid, Vector3 from, float leaves) =>
            _next < _turns.Count && !grid.Clear(from.x, from.z, _turns[_next].x, _turns[_next].z, leaves);

        private static float Leans(WalkGrid grid, Vector3 at) => grid.IsFree(grid.ColumnOf(at.x), grid.RowOf(at.z)) ? 0f : Leaning;
    }
}

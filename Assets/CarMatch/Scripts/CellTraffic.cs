using System;
using System.Collections.Generic;
using UnityEngine;

namespace CarMatch
{
    // FIFO cell reservations let following cars move together without overtaking at intersections.
    public sealed class CellTraffic
    {
        private readonly Dictionary<Vector2Int, Queue<int>> lanes = new Dictionary<Vector2Int, Queue<int>>();

        public void ReserveRoute(int owner, IEnumerable<Vector2Int> path)
        {
            if (owner <= 0) throw new ArgumentOutOfRangeException(nameof(owner));
            var unique = new HashSet<Vector2Int>();
            foreach (Vector2Int cell in path)
            {
                if (!unique.Add(cell)) continue;
                if (!lanes.TryGetValue(cell, out Queue<int> queue))
                {
                    queue = new Queue<int>();
                    lanes.Add(cell, queue);
                }
                queue.Enqueue(owner);
            }
        }

        public bool CanEnter(int owner, Vector2Int cell)
        {
            return lanes.TryGetValue(cell, out Queue<int> queue) && queue.Peek() == owner;
        }

        public bool Release(int owner, Vector2Int cell)
        {
            if (!CanEnter(owner, cell)) return false;
            Queue<int> queue = lanes[cell];
            queue.Dequeue();
            if (queue.Count == 0) lanes.Remove(cell);
            return true;
        }

        public void Clear() { lanes.Clear(); }
    }
}

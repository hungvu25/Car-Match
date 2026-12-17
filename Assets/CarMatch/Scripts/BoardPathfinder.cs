using System.Collections.Generic;
using UnityEngine;

namespace CarMatch
{
    // Breadth-first search: allows turns, never crosses an occupied cell.
    public static class BoardPathfinder
    {
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.down, Vector2Int.right, Vector2Int.up, Vector2Int.left
        };

        public static List<Vector2Int> FindPath(int width, int height, Vector2Int start,
            HashSet<Vector2Int> occupied, IEnumerable<Vector2Int> exits)
        {
            var targets = new HashSet<Vector2Int>();
            if (!Inside(start, width, height)) return null;
            foreach (Vector2Int exit in exits)
            {
                if (Inside(exit, width, height) &&
                    (exit.x == 0 || exit.y == 0 || exit.x == width - 1 || exit.y == height - 1) &&
                    (!occupied.Contains(exit) || exit == start))
                    targets.Add(exit);
            }

            var frontier = new Queue<Vector2Int>();
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            previous[start] = start;
            frontier.Enqueue(start);

            while (frontier.Count > 0)
            {
                Vector2Int current = frontier.Dequeue();
                if (targets.Contains(current))
                {
                    var path = new List<Vector2Int> { current };
                    while (current != start)
                    {
                        current = previous[current];
                        path.Add(current);
                    }
                    path.Reverse();
                    return path;
                }

                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = current + direction;
                    if (!Inside(next, width, height) || occupied.Contains(next) || previous.ContainsKey(next))
                        continue;
                    previous[next] = current;
                    frontier.Enqueue(next);
                }
            }

            return null;
        }

        private static bool Inside(Vector2Int cell, int width, int height)
        {
            return cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;
        }
    }
}

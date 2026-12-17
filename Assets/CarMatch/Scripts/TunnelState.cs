using System;
using System.Collections.Generic;
using UnityEngine;

namespace CarMatch
{
    // A private queue copy per playthrough. Never consumes the LevelData asset.
    public sealed class TunnelState
    {
        private readonly Queue<CarColor> queue;
        public Vector2Int Cell { get; }
        public Vector2Int SpawnCell { get; }
        public int Remaining => queue.Count;

        public TunnelState(TunnelPlacement data)
        {
            if (Math.Abs(data.cell.x - data.spawnCell.x) + Math.Abs(data.cell.y - data.spawnCell.y) != 1)
                throw new ArgumentException("Tunnel spawn cell must be a cardinal neighbor.");
            Cell = data.cell;
            SpawnCell = data.spawnCell;
            queue = new Queue<CarColor>(data.queuedCars ?? Array.Empty<CarColor>());
        }

        public bool TrySpawn(HashSet<Vector2Int> occupied, out CarPlacement car)
        {
            car = default(CarPlacement);
            if (queue.Count == 0 || occupied.Contains(SpawnCell)) return false;
            occupied.Add(SpawnCell);
            car = new CarPlacement { cell = SpawnCell, color = queue.Dequeue(), hidden = false };
            return true;
        }
    }
}

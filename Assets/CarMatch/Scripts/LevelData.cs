using System;
using UnityEngine;

namespace CarMatch
{
    public enum CarColor
    {
        Red,
        Blue,
        Green,
        Yellow,
        Purple
    }

    [Serializable]
    public struct CarPlacement
    {
        public CarColor color;
        public Vector2Int cell;
        [Tooltip("Hide the color until this car has a clear path to an exit.")]
        public bool hidden;
    }

    [Serializable]
    public struct TunnelPlacement
    {
        [Tooltip("The tunnel itself occupies this cell, even after its queue is empty.")]
        public Vector2Int cell;
        [Tooltip("An adjacent cell where cars emerge. May initially contain another car.")]
        public Vector2Int spawnCell;
        [Tooltip("Fixed car order. Element 0 emerges first; no random colors are generated.")]
        public CarColor[] queuedCars;
    }

    // This asset stores the starting layout, not the changing state of a playthrough.
    [CreateAssetMenu(fileName = "Level01", menuName = "Car Match/Level Data")]
    public sealed class LevelData : ScriptableObject
    {
        [Min(1)] public int order = 1;
        public string title = "Car Match";
        [TextArea] public string instruction = "Collect three cars of the same color.";

        [Header("Board — each prototype car occupies one cell")]
        [Min(1)] public int width = 4;
        [Min(1)] public int height = 4;

        [Tooltip("Cells occupied by cars at the start of the level.")]
        public CarPlacement[] cars = Array.Empty<CarPlacement>();

        [Tooltip("Cells outside the floor plan. No floor, no ship, no travel. Empty keeps legacy rectangular levels.")]
        public Vector2Int[] voidCells = Array.Empty<Vector2Int>();

        [Tooltip("Cells that cars cannot travel through.")]
        public Vector2Int[] blockedCells = Array.Empty<Vector2Int>();

        [Tooltip("Unblocked boundary cells connected to the outside. Configure these explicitly.")]
        public Vector2Int[] exitCells = Array.Empty<Vector2Int>();

        [Header("Car tunnels")]
        public TunnelPlacement[] tunnels = Array.Empty<TunnelPlacement>();
    }
}

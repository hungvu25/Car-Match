using System;
using System.Collections.Generic;

namespace CarMatch
{
    // Game rules only; no rendering or animation. Match before checking capacity.
    public sealed class TrayState
    {
        public const int Capacity = 7;
        private readonly List<CarColor> colors = new List<CarColor>();

        public IReadOnlyList<CarColor> Colors { get; }
        public int Count => colors.Count;
        public bool IsFull => Count >= Capacity;

        public TrayState()
        {
            Colors = colors.AsReadOnly();
        }

        // Returned indices refer to the tray immediately after inserting this car.
        // The model removes the triple now; the view uses the indices to animate it.
        public int[] Add(CarColor color)
        {
            if (IsFull) throw new InvalidOperationException("The tray is already full.");

            colors.Add(color);
            var matches = new List<int>();
            for (int i = 0; i < colors.Count; i++)
                if (colors[i] == color) matches.Add(i);

            if (matches.Count < 3) return Array.Empty<int>();

            int[] removed = matches.GetRange(0, 3).ToArray();
            for (int i = removed.Length - 1; i >= 0; i--) colors.RemoveAt(removed[i]);
            return removed;
        }
    }
}

using System;
using System.Collections.Generic;

namespace CarMatch
{
    public sealed class CarDelivery
    {
        public CarColor Color { get; }
        public bool Arrived { get; internal set; }
        public bool Processed { get; internal set; }

        internal CarDelivery(CarColor color) { Color = color; }
    }

    // Reserve space on selection, but settle in selection order, not travel-time order.
    public sealed class TransitTray
    {
        private readonly TrayState settled = new TrayState();
        private readonly List<CarDelivery> slots = new List<CarDelivery>();
        private CarDelivery[] pendingMatch = Array.Empty<CarDelivery>();
        public IReadOnlyList<CarDelivery> Slots { get; }
        public IReadOnlyList<CarDelivery> PendingMatch => pendingMatch;
        public int Count => settled.Count;
        public int ReservedCount => slots.Count;
        public bool IsFull => settled.IsFull;
        public bool IsEmpty => slots.Count == 0;
        public bool MatchPending => pendingMatch.Length != 0;
        public int PendingCount
        {
            get
            {
                int count = 0;
                foreach (CarDelivery car in slots) if (!car.Processed) count++;
                return count;
            }
        }

        public TransitTray() { Slots = slots.AsReadOnly(); }

        public bool TryReserve(CarColor color, out CarDelivery delivery)
        {
            delivery = null;
            if (slots.Count >= TrayState.Capacity || settled.IsFull) return false;
            delivery = new CarDelivery(color);
            slots.Add(delivery);
            return true;
        }

        public int SlotOf(CarDelivery car) => slots.IndexOf(car);

        public bool MarkArrived(CarDelivery car)
        {
            if (!slots.Contains(car)) return false;
            car.Arrived = true;
            return true;
        }

        public bool TryCommitNext(out CarDelivery car, out int[] matchedIndices)
        {
            car = null;
            matchedIndices = Array.Empty<int>();
            if (MatchPending || settled.IsFull) return false;
            foreach (CarDelivery candidate in slots)
            {
                if (candidate.Processed) continue;
                if (!candidate.Arrived) return false;
                car = candidate;
                break;
            }
            if (car == null) return false;
            car.Processed = true;
            matchedIndices = settled.Add(car.Color);
            if (matchedIndices.Length == 3)
            {
                var processed = new List<CarDelivery>();
                foreach (CarDelivery candidate in slots) if (candidate.Processed) processed.Add(candidate);
                pendingMatch = new[] { processed[matchedIndices[0]], processed[matchedIndices[1]], processed[matchedIndices[2]] };
            }
            return true;
        }

        // Keep the three physical slots reserved until their clearing animation finishes.
        public bool CompleteMatch()
        {
            if (!MatchPending) return false;
            foreach (CarDelivery car in pendingMatch) slots.Remove(car);
            pendingMatch = Array.Empty<CarDelivery>();
            return true;
        }
    }
}

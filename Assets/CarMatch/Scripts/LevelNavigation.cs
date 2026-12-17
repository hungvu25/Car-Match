using System;

namespace CarMatch
{
    // Navigation state only. The Inspector's Levels list defines the sequence.
    public sealed class LevelNavigation
    {
        public int Count { get; }
        public int CurrentIndex { get; private set; }
        public bool HasNext => CurrentIndex >= 0 && CurrentIndex + 1 < Count;

        public LevelNavigation(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            Count = count;
            CurrentIndex = count > 0 ? 0 : -1;
        }

        public bool TrySelect(int index)
        {
            if (index < 0 || index >= Count) return false;
            CurrentIndex = index;
            return true;
        }

        public bool TryAdvance(bool currentLevelWon)
        {
            if (!currentLevelWon || !HasNext) return false;
            CurrentIndex++;
            return true;
        }
    }
}

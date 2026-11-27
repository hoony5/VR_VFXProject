using System;
using System.Collections.Generic;

namespace Salmeun.VFX
{
    [Serializable]
    public sealed class VFXTimeTable
    {
        public VFXTimeTableItem[] todoArray = Array.Empty<VFXTimeTableItem>();
        [NonSerialized] public VFXTimeTableItem Empty = new() { ignoreOn = true };

        private readonly Dictionary<int, VFXTimeTableItem> _eventPlanner = new();
        private int[] _thresholds = Array.Empty<int>();
        private bool _initialized;

        public void Init()
        {
            _eventPlanner.Clear();

            foreach (var item in todoArray ?? Array.Empty<VFXTimeTableItem>())
            {
                if (item is null || item.ignoreOn || item.thresholdSeconds < 0) continue;
                // One step per enabled second. Preserve the first enabled
                // authored entry when a timestamp is duplicated.
                _eventPlanner.TryAdd(item.thresholdSeconds, new VFXTimeTableItem
                {
                    thresholdSeconds = item.thresholdSeconds
                });
            }
            _thresholds = new int[_eventPlanner.Count];
            _eventPlanner.Keys.CopyTo(_thresholds, 0);
            Array.Sort(_thresholds);
            _initialized = true;
        }

        public int DueCount(int elapsedSeconds)
        {
            if (!_initialized) Init();
            var low = 0;
            var high = _thresholds.Length;
            while (low < high)
            {
                var mid = low + (high - low) / 2;
                if (_thresholds[mid] <= elapsedSeconds) low = mid + 1;
                else high = mid;
            }
            return low;
        }

        public bool TryGetValue(int thresholdSeconds, out VFXTimeTableItem @event)
        {
            if (!_initialized) Init();
            var exist = _eventPlanner.TryGetValue(thresholdSeconds, out var value);

            if (!exist || value.ignoreOn)
            {
                @event = Empty;
                return false;
            }

            @event = value;
            return true;
        }
    }
}

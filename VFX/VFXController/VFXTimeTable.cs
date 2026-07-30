using System;
using System.Collections.Generic;

namespace Salmeun.VFX
{
    [Serializable]
    public sealed class VFXTimeTable
    {
        public VFXTimeTableItem[] todoArray = Array.Empty<VFXTimeTableItem>();
        [NonSerialized] public VFXTimeTableItem Empty;

        private readonly Dictionary<int, VFXTimeTableItem> _eventPlanner = new();

        public void Init()
        {
            Empty = new VFXTimeTableItem { ignoreOn = true };
            _eventPlanner.Clear();

            for (var i = 0; i < todoArray.Length; i++)
            {
                var item = todoArray[i];
                if (item is null) continue;
                _eventPlanner.TryAdd(item.thresholdSeconds, item);
            }
        }

        public bool TryGetValue(int thresholdSeconds, out VFXTimeTableItem @event)
        {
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

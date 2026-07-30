using System;
using System.Collections.Generic;
using System.Linq;

namespace Salmeun.VFX
{
    [Serializable]
    public sealed class VFXTimeTable
    {
        public VFXTimeTableItem[] todoArray = Array.Empty<VFXTimeTableItem>();
        [NonSerialized] public VFXTimeTableItem Empty;

        private Dictionary<int, VFXTimeTableItem> _eventPlanner = new();

        public void Init()
        {
            Empty = new VFXTimeTableItem { ignoreOn = true };
            _eventPlanner.Clear();
            _eventPlanner = todoArray.ToDictionary(
                key => key.thresholdSeconds,
                value => value);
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

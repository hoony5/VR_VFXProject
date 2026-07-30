using System;

namespace Salmeun.VFX
{
    [Serializable]
    public sealed record VFXTimeTableItem
    {
        public int thresholdSeconds;
        public bool ignoreOn;
    }
}

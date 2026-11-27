using System;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [System.Serializable]
    public abstract class VFXValueInfo
    {
        public string displayName;
        public virtual string PropertyName => GetExposedPropertyID()?.ToString();

        public abstract VFXPropertyType GetPropertyType();
        public abstract ExposedProperty GetExposedPropertyID();
        public abstract void Reset();
    }

    internal static class VFXValueBounds
    {
        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal static bool TryAdd(float current, float delta, float min, float max, out float next)
        {
            next = current;
            if (!Finite(current) || !Finite(delta) || !Finite(min) || !Finite(max) || min > max)
                return false;
            next = (float)Math.Max(min, Math.Min(max, (double)current + delta));
            return true;
        }

        internal static bool TryAdd(int current, int delta, int min, int max, out int next)
        {
            next = current;
            if (min > max) return false;
            next = (int)Math.Max(min, Math.Min(max, (long)current + delta));
            return true;
        }
    }
}

using UnityEngine;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [System.Serializable]
    public sealed class VFXFloatInfo : VFXValueInfo
    {
        public VFXFloatInfo(ExposedProperty property, float value)
        {
            vfxFloat = new VFXFloat(property, value);
            displayName = property.ToString();
            start = value;
            min = float.MinValue;
            max = float.MaxValue;
        }

        [SerializeField] private VFXFloat vfxFloat;
        [SerializeField] private float start;
        [SerializeField] private float min;
        [SerializeField] private float max;

        public float Value => vfxFloat.value;
        public float MaxValue => max;

        public override VFXPropertyType GetPropertyType() => VFXPropertyType.Float;

        public override ExposedProperty GetExposedPropertyID() => vfxFloat?.exposedProperty;

        public override void Reset() => vfxFloat.value = start;

        public void SaveStartValue(float startValue) => start = startValue;

        public void AddValue(float value) => TryAdd(value);

        internal bool TryAdd(float value)
        {
            if (!VFXValueBounds.TryAdd(vfxFloat.value, value, min, max, out var next)) return false;
            vfxFloat.value = next;
            return true;
        }
    }
}

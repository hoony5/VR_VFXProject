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
        }

        [SerializeField] private VFXFloat vfxFloat;
        [SerializeField] private float start;
        [SerializeField] private float min;
        [SerializeField] private float max;

        public float Value => vfxFloat.value;
        public float MaxValue => max;

        public override VFXPropertyType GetPropertyType() => vfxFloat.propertyType;

        public override ExposedProperty GetExposedPropertyID() => vfxFloat.exposedProperty;

        public override void Reset() => vfxFloat.value = start;

        public void SaveStartValue(float startValue) => start = startValue;

        private bool IsMinValue() => vfxFloat.value <= min;

        private bool IsMaxValue() => vfxFloat.value >= max;

        public void AddValue(float value)
        {
            vfxFloat.value += value;
            if (IsMaxValue())
                vfxFloat.value = max;
            if (IsMinValue())
                vfxFloat.value = min;
        }
    }
}

using UnityEngine;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [System.Serializable]
    public sealed class VFXIntInfo : VFXValueInfo
    {
        public VFXIntInfo(ExposedProperty property, int value)
        {
            vfxInt = new VFXInt(property, value);
        }

        [SerializeField] private VFXInt vfxInt;
        [SerializeField] private int start;
        [SerializeField] private int min;
        [SerializeField] private int max;

        public int Value => vfxInt.value;
        public int MaxValue => max;

        public override VFXPropertyType GetPropertyType() => vfxInt.propertyType;

        public override ExposedProperty GetExposedPropertyID() => vfxInt.exposedProperty;

        public override void Reset() => vfxInt.value = start;

        public void SaveStartValue(int startValue) => start = startValue;

        public void AddValue(int value)
        {
            vfxInt.value += value;
            if (vfxInt.value >= max)
                vfxInt.value = max;
            if (vfxInt.value <= min)
                vfxInt.value = min;
        }
    }
}

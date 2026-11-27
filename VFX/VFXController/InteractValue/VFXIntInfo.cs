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
            displayName = property.ToString();
            start = value;
            min = int.MinValue;
            max = int.MaxValue;
        }

        [SerializeField] private VFXInt vfxInt;
        [SerializeField] private int start;
        [SerializeField] private int min;
        [SerializeField] private int max;

        public int Value => vfxInt.value;
        public int MaxValue => max;

        public override VFXPropertyType GetPropertyType() => VFXPropertyType.Int;

        public override ExposedProperty GetExposedPropertyID() => vfxInt?.exposedProperty;

        public override void Reset() => vfxInt.value = start;

        public void SaveStartValue(int startValue) => start = startValue;

        public void AddValue(int value) => TryAdd(value);

        internal bool TryAdd(int value)
        {
            if (!VFXValueBounds.TryAdd(vfxInt.value, value, min, max, out var next)) return false;
            vfxInt.value = next;
            return true;
        }
    }
}

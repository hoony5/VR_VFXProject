using UnityEngine;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [System.Serializable]
    public sealed class VFXGradientInfo : VFXValueInfo
    {
        public VFXGradientInfo(ExposedProperty property, Gradient value)
        {
            vfxGradient = new VFXGradient(property, value);
            displayName = property.ToString();
            start = value;
            end = value;
        }

        [SerializeField] private VFXGradient vfxGradient;
        [SerializeField] private Gradient start;
        [SerializeField] private Gradient end;

        public Gradient Value => vfxGradient.value;
        internal Gradient EndValue => end;

        public override VFXPropertyType GetPropertyType() => VFXPropertyType.Gradient;

        public override ExposedProperty GetExposedPropertyID() => vfxGradient?.exposedProperty;

        public override void Reset() => vfxGradient.value = start;

        public void SaveStartValue(Gradient startValue) => start = startValue;

        public void ConvertToEnd() => vfxGradient.value = end;
    }
}

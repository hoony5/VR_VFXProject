using UnityEngine;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [System.Serializable]
    public sealed class VFXCurveInfo : VFXValueInfo
    {
        public VFXCurveInfo(ExposedProperty property, AnimationCurve value)
        {
            vfxCurve = new VFXCurve(property, value);
            displayName = property.ToString();
            start = value;
            end = value;
        }

        [SerializeField] private VFXCurve vfxCurve;
        [SerializeField] private AnimationCurve start;
        [SerializeField] private AnimationCurve end;

        public AnimationCurve Value => vfxCurve.value;
        internal AnimationCurve EndValue => end;

        public override VFXPropertyType GetPropertyType() => VFXPropertyType.Curve;

        public override ExposedProperty GetExposedPropertyID() => vfxCurve?.exposedProperty;

        public override void Reset() => vfxCurve.value = start;

        public void SaveStartValue(AnimationCurve startValue) => start = startValue;

        public void ConvertToEnd() => vfxCurve.value = end;
    }
}

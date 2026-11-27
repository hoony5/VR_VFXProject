using UnityEngine;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [System.Serializable]
    public sealed class VFXStringInfo : VFXValueInfo
    {
        public VFXStringInfo(ExposedProperty property)
        {
            vfxString = new VFXString(property);
            displayName = property.ToString();
            start = property;
            end = property;
        }

        [SerializeField] private VFXString vfxString;
        [SerializeField] private ExposedProperty start;
        [SerializeField] private ExposedProperty end;

        public int Value => vfxString?.exposedProperty == null ? 0 : (int)vfxString.exposedProperty;
        public override string PropertyName => vfxString == null ? null :
            !string.IsNullOrWhiteSpace(displayName) ? displayName : vfxString.displayName;

        public void SaveStartValue(string startValue) => start = startValue;

        public override VFXPropertyType GetPropertyType() => VFXPropertyType.String;

        public override ExposedProperty GetExposedPropertyID() => vfxString?.exposedProperty;

        public override void Reset() => vfxString.exposedProperty = start;

        public void ConvertToEnd() => vfxString.exposedProperty = end;

        internal bool TryEventId(VFXStepType step, out int id)
        {
            id = 0;
            var property = step == VFXStepType.Next ? end : vfxString?.exposedProperty;
            if (property == null || string.IsNullOrWhiteSpace(property.ToString())) return false;
            id = property;
            return true;
        }
    }
}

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
        }

        [SerializeField] private VFXString vfxString;
        [SerializeField] private ExposedProperty start;
        [SerializeField] private ExposedProperty end;

        public int Value => vfxString.exposedProperty;

        public void SaveStartValue(string startValue) => start = startValue;

        public override VFXPropertyType GetPropertyType() => vfxString.propertyType;

        public override ExposedProperty GetExposedPropertyID() => vfxString.exposedProperty;

        public override void Reset() => vfxString.exposedProperty = start;

        public void ConvertToEnd() => vfxString.exposedProperty = end;
    }
}

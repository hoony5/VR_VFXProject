using UnityEngine;

namespace Salmeun.VFX
{
    [System.Serializable]
    public sealed class VFXInteractValue
    {
        public string displayName;
        public bool isMainParticle;
        public Transform vfxZone;
        [SerializeReference] public VFXValue vfxValue;
        [SerializeField] public VFXPropertyType propertyType;
        [SerializeField] public float deltaSpeed;
        [SerializeField] public bool isScale;
        [SerializeField] public Axis axis;

        public void ApplyString(VFXTraits traits, VFXStepType stepType)
            => traits.controller.SendString(traits.localVFX, traits.valueInfo, vfxValue.displayName, stepType);

        public void ApplyFloat(VFXTraits traits, float value)
        {
            if (vfxValue is not VFXFloat scenarioItem) return;
            traits.controller.AddFloat(traits.localVFX, traits.valueInfo, vfxValue.displayName,
                value * scenarioItem.value * deltaSpeed);
        }

        public void ApplyInt(VFXTraits traits, int value)
        {
            if (vfxValue is not VFXInt scenarioItem) return;
            var scaled = (double)value * scenarioItem.value * deltaSpeed;
            if (double.IsNaN(scaled) || double.IsInfinity(scaled)) return;
            traits.controller.AddInt(traits.localVFX, traits.valueInfo, vfxValue.displayName,
                (int)System.Math.Max(int.MinValue, System.Math.Min(int.MaxValue, scaled)));
        }

        public void ApplyBool(VFXTraits traits, bool value)
            => traits.controller.SetBool(traits.localVFX, traits.valueInfo, vfxValue.displayName, value);

        public void ApplyGradient(VFXTraits traits, VFXStepType stepType)
            => traits.controller.SetGradientValue(traits.localVFX, traits.valueInfo, vfxValue.displayName, stepType);

        public void ApplyCurve(VFXTraits traits, VFXStepType stepType)
            => traits.controller.SetCurveValue(traits.localVFX, traits.valueInfo, vfxValue.displayName, stepType);

        public void ApplyVector2(VFXTraits traits, Axis axis, Vector2 value)
        {
            if (vfxValue is not VFXVector2 scenarioItem) return;
            traits.controller.AddVector2(traits.localVFX, traits.valueInfo, vfxValue.displayName,
                axis, scenarioItem.value * (value.magnitude * deltaSpeed));
        }

        public void ApplyVector3(VFXTraits traits, Axis axis, Vector3 value)
        {
            if (vfxValue is not VFXVector3 scenarioItem) return;
            traits.controller.AddVector3(traits.localVFX, traits.valueInfo, vfxValue.displayName,
                axis, scenarioItem.value * (value.magnitude * deltaSpeed));
        }

        public void ApplyScale(VFXTraits traits, Axis axis, Vector3 value)
        {
            if (vfxValue is not VFXVector3 scenarioItem) return;
            traits.controller.AddTransformScale(vfxZone, axis,
                scenarioItem.value * (value.magnitude * deltaSpeed));
        }
    }
}

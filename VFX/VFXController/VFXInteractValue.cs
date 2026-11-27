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

        // Display labels are editable; graph binding identity is not.
        public string BindingName => vfxValue == null ? null :
            propertyType == VFXPropertyType.String ? vfxValue.displayName :
            vfxValue.exposedProperty?.ToString();

        public bool HasValidBinding => vfxValue != null &&
            propertyType != VFXPropertyType.None &&
            VFXPropertySchema.KindOfValue(vfxValue) == propertyType &&
            vfxValue.propertyType == propertyType &&
            !string.IsNullOrWhiteSpace(BindingName) &&
            (!isScale || (propertyType == VFXPropertyType.Vector3 && vfxZone != null)) &&
            (propertyType != VFXPropertyType.Vector2 || axis == Axis.X || axis == Axis.Y || axis == Axis.XY) &&
            (uint)axis <= (uint)Axis.XYZ;

        private bool CanApply(VFXTraits traits) => traits != null && traits.controller != null && HasValidBinding;

        public void ApplyString(VFXTraits traits, VFXStepType stepType)
        {
            if (CanApply(traits) && propertyType == VFXPropertyType.String)
                traits.controller.SendString(traits.localVFX, traits.valueInfo, BindingName, stepType);
        }

        public void ApplyFloat(VFXTraits traits, float value)
        {
            if (!CanApply(traits) || vfxValue is not VFXFloat scenarioItem) return;
            traits.controller.AddFloat(traits.localVFX, traits.valueInfo, BindingName,
                value * scenarioItem.value * deltaSpeed);
        }

        public void ApplyInt(VFXTraits traits, int value)
        {
            if (!CanApply(traits) || vfxValue is not VFXInt scenarioItem) return;
            var scaled = (double)value * scenarioItem.value * deltaSpeed;
            if (double.IsNaN(scaled) || double.IsInfinity(scaled)) return;
            traits.controller.AddInt(traits.localVFX, traits.valueInfo, BindingName,
                (int)System.Math.Max(int.MinValue, System.Math.Min(int.MaxValue, scaled)));
        }

        public void ApplyBool(VFXTraits traits, bool value)
        {
            if (CanApply(traits) && propertyType == VFXPropertyType.Bool)
                traits.controller.SetBool(traits.localVFX, traits.valueInfo, BindingName, value);
        }

        public void ApplyGradient(VFXTraits traits, VFXStepType stepType)
        {
            if (CanApply(traits) && propertyType == VFXPropertyType.Gradient)
                traits.controller.SetGradientValue(traits.localVFX, traits.valueInfo, BindingName, stepType);
        }

        public void ApplyCurve(VFXTraits traits, VFXStepType stepType)
        {
            if (CanApply(traits) && propertyType == VFXPropertyType.Curve)
                traits.controller.SetCurveValue(traits.localVFX, traits.valueInfo, BindingName, stepType);
        }

        public void ApplyVector2(VFXTraits traits, Axis axis, Vector2 value)
        {
            if (!CanApply(traits) || vfxValue is not VFXVector2 scenarioItem) return;
            traits.controller.AddVector2(traits.localVFX, traits.valueInfo, BindingName,
                axis, scenarioItem.value * (value.magnitude * deltaSpeed));
        }

        public void ApplyVector3(VFXTraits traits, Axis axis, Vector3 value)
        {
            if (!CanApply(traits) || isScale || vfxValue is not VFXVector3 scenarioItem) return;
            traits.controller.AddVector3(traits.localVFX, traits.valueInfo, BindingName,
                axis, scenarioItem.value * (value.magnitude * deltaSpeed));
        }

        public void ApplyScale(VFXTraits traits, Axis axis, Vector3 value)
        {
            if (!CanApply(traits) || !isScale || vfxValue is not VFXVector3 scenarioItem) return;
            traits.controller.AddTransformScale(vfxZone, axis,
                scenarioItem.value * (value.magnitude * deltaSpeed));
        }

        // Continuous numeric interactions integrate a signed scalar amount.
        // Integer remainder belongs to the caller's runtime, not authored data.
        public bool ApplyContinuous(VFXTraits traits, double amount, ref double remainder)
        {
            if (!CanApply(traits) || double.IsNaN(amount) || double.IsInfinity(amount) ||
                !VFXValueBounds.Finite(deltaSpeed)) return false;
            var scaled = amount * deltaSpeed;
            switch (vfxValue)
            {
                case VFXFloat scalar:
                    return traits.controller.AddFloat(traits.localVFX, traits.valueInfo, BindingName,
                        (float)(scaled * scalar.value));
                case VFXInt integer:
                    if (!VFXRateMath.TryQuantize(scaled * integer.value, remainder, out var whole, out var next))
                        return false;
                    // Validate even a fractional-only sample against the graph.
                    if (!traits.controller.AddInt(traits.localVFX, traits.valueInfo, BindingName, whole)) return false;
                    remainder = next;
                    return true;
                case VFXVector2 vector:
                    return traits.controller.AddVector2(traits.localVFX, traits.valueInfo, BindingName,
                        axis, vector.value * (float)scaled);
                case VFXVector3 vector:
                    if (isScale)
                        return traits.controller.TryAddTransformScale(vfxZone, axis, vector.value * (float)scaled);
                    return traits.controller.AddVector3(traits.localVFX, traits.valueInfo, BindingName,
                        axis, vector.value * (float)scaled);
                default:
                    return false;
            }
        }
    }
}

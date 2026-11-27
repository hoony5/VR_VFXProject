using System;
using System.Collections.Generic;
using UnityEngine;

namespace Salmeun.VFX
{
    [Serializable]
    public sealed class VFXProgressItem
    {
        public string index;
        public Transform area;
        public List<VFXInteractValue> interactValues = new();

        public void ApplyValues(VFXTraits traits)
        {
            if (traits == null || traits.controller == null || interactValues == null) return;
            for (var i = 0; i < interactValues.Count; i++)
            {
                var interactValue = interactValues[i];
                if (interactValue == null || interactValue.vfxValue == null) continue;

                switch (interactValue.propertyType)
                {
                    case VFXPropertyType.Float:
                        if (interactValue.vfxValue is VFXFloat floatValue)
                            interactValue.ApplyFloat(traits, 1f);
                        continue;
                    case VFXPropertyType.Int:
                        if (interactValue.vfxValue is VFXInt intValue)
                            interactValue.ApplyInt(traits, 1);
                        continue;
                    case VFXPropertyType.Bool:
                        if (interactValue.vfxValue is VFXBool boolValue)
                            interactValue.ApplyBool(traits, boolValue.value);
                        continue;
                    case VFXPropertyType.Vector2:
                        if (interactValue.vfxValue is VFXVector2 vector2Value)
                            interactValue.ApplyVector2(traits, interactValue.axis, Vector2.right);
                        continue;
                    case VFXPropertyType.Vector3:
                        if (interactValue.vfxValue is not VFXVector3 vector3Value) continue;
                        if (interactValue.isScale)
                            interactValue.ApplyScale(traits, interactValue.axis, Vector3.right);
                        else
                            interactValue.ApplyVector3(traits, interactValue.axis, Vector3.right);
                        continue;
                    case VFXPropertyType.String:
                        interactValue.ApplyString(traits, VFXStepType.Current);
                        continue;
                    case VFXPropertyType.Curve:
                        interactValue.ApplyCurve(traits, VFXStepType.Current);
                        continue;
                    case VFXPropertyType.Gradient:
                        interactValue.ApplyGradient(traits, VFXStepType.Current);
                        continue;
                    default:
                        continue;
                }
            }
        }
    }
}

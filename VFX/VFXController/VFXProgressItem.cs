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
            for (var i = 0; i < interactValues.Count; i++)
            {
                var interactValue = interactValues[i];

                switch (interactValue.propertyType)
                {
                    case VFXPropertyType.Float:
                        if (interactValue.vfxValue is VFXFloat floatValue)
                            interactValue.ApplyFloat(traits, floatValue.value);
                        continue;
                    case VFXPropertyType.Int:
                        if (interactValue.vfxValue is VFXInt intValue)
                            interactValue.ApplyInt(traits, intValue.value > 0 ? intValue.value : 1);
                        continue;
                    case VFXPropertyType.Bool:
                        if (interactValue.vfxValue is VFXBool boolValue)
                            interactValue.ApplyBool(traits, boolValue.value);
                        continue;
                    case VFXPropertyType.Vector2:
                        if (interactValue.vfxValue is VFXVector2 vector2Value)
                            interactValue.ApplyVector2(traits, interactValue.axis, vector2Value.value);
                        continue;
                    case VFXPropertyType.Vector3:
                        if (interactValue.vfxValue is not VFXVector3 vector3Value) continue;
                        if (interactValue.isScale)
                            interactValue.ApplyScale(traits, interactValue.axis, vector3Value.value);
                        else
                            interactValue.ApplyVector3(traits, interactValue.axis, vector3Value.value);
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

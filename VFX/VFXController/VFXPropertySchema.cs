using System;
using System.Collections.Generic;
using UnityEngine;

namespace Salmeun.VFX
{
    // Shared authoring/runtime type contract. Unsupported graph properties
    // are reported, not fabricated as a None interaction.
    public static class VFXPropertySchema
    {
        public static VFXPropertyType KindOf(Type type)
        {
            if (type == typeof(float)) return VFXPropertyType.Float;
            if (type == typeof(int)) return VFXPropertyType.Int;
            if (type == typeof(bool)) return VFXPropertyType.Bool;
            if (type == typeof(Vector2)) return VFXPropertyType.Vector2;
            if (type == typeof(Vector3)) return VFXPropertyType.Vector3;
            if (type == typeof(AnimationCurve)) return VFXPropertyType.Curve;
            if (type == typeof(Gradient)) return VFXPropertyType.Gradient;
            return VFXPropertyType.None; // string event aliases are authored separately
        }

        public static VFXValueInfo CreateInfo(string name, VFXPropertyType kind) => kind switch
        {
            VFXPropertyType.Float => new VFXFloatInfo(name, 0f),
            VFXPropertyType.Int => new VFXIntInfo(name, 0),
            VFXPropertyType.Bool => new VFXBoolInfo(name, false),
            VFXPropertyType.Vector2 => new VFXVector2Info(name, Vector2.zero),
            VFXPropertyType.Vector3 => new VFXVector3Info(name, Vector3.zero),
            VFXPropertyType.Curve => new VFXCurveInfo(name, null),
            VFXPropertyType.Gradient => new VFXGradientInfo(name, null),
            _ => null
        };

        public static VFXPropertyType KindOfValue(VFXValue value) => value switch
        {
            VFXFloat => VFXPropertyType.Float,
            VFXInt => VFXPropertyType.Int,
            VFXBool => VFXPropertyType.Bool,
            VFXVector2 => VFXPropertyType.Vector2,
            VFXVector3 => VFXPropertyType.Vector3,
            VFXCurve => VFXPropertyType.Curve,
            VFXGradient => VFXPropertyType.Gradient,
            VFXString => VFXPropertyType.String,
            _ => VFXPropertyType.None
        };

        public static VFXInteractValue CreateInteraction(string name, Type type)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var kind = KindOf(type);
            VFXValue value = kind switch
            {
                VFXPropertyType.Float => new VFXFloat(name, 0f),
                VFXPropertyType.Int => new VFXInt(name, 0),
                VFXPropertyType.Bool => new VFXBool(name, false),
                VFXPropertyType.Vector2 => new VFXVector2(name, Vector2.zero),
                VFXPropertyType.Vector3 => new VFXVector3(name, Vector3.zero),
                VFXPropertyType.Curve => new VFXCurve(name, null),
                VFXPropertyType.Gradient => new VFXGradient(name, null),
                _ => null
            };
            return value == null ? null : new VFXInteractValue
            {
                displayName = name, propertyType = kind, vfxValue = value,
                deltaSpeed = 1f, axis = Axis.X
            };
        }

        public static bool TryAppendInteraction(List<VFXInteractValue> items, VFXInteractValue value, out string reason)
        {
            reason = null;
            if (items == null || value == null || !value.HasValidBinding || value.isScale)
            {
                reason = "Select a supported graph property.";
                return false;
            }
            foreach (var item in items)
                if (item != null && !item.isScale &&
                    string.Equals(item.BindingName, value.BindingName, StringComparison.Ordinal))
                {
                    reason = "A binding for '" + value.BindingName + "' already exists. Edit it in place.";
                    return false;
                }
            items.Add(value);
            return true;
        }
    }
}

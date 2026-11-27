using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    public sealed class VFXControllerInitializer
    {
        private readonly List<VFXValueInfo> _tempValueContainer = new();

        public void MigrateVFXPropertiesData(VisualEffect vfx, List<VFXExposedProperty> vfxExposedPropertyList,
            VFXValueContainer valueInfo)
        {
            if (vfx == null || vfx.visualEffectAsset == null || valueInfo == null ||
                vfxExposedPropertyList == null || !valueInfo.MatchesTarget(vfx) || !valueInfo.RebuildIndex()) return;

            vfxExposedPropertyList.Clear();
            _tempValueContainer.Clear();
            vfx.visualEffectAsset.GetExposedProperties(vfxExposedPropertyList);

            if (vfxExposedPropertyList.Count == 0)
            {
                Debug.LogError("There are no VFX Properties");
                return;
            }

            for (var i = 0; i < vfxExposedPropertyList.Count; i++)
            {
                var current = vfxExposedPropertyList[i];
                var vfxValue = CreateValueInfo(current);

                if (vfxValue is null) continue;

                if (valueInfo.TryGetBinding(current.name, out var existing) &&
                    existing.GetPropertyType() == vfxValue.GetPropertyType())
                    vfxValue = existing;
                vfxValue.displayName = current.name;
                _tempValueContainer.Add(vfxValue);
            }
            // Event aliases are authored data, not exposed graph properties.
            foreach (var existing in valueInfo.propertyValues ?? Array.Empty<VFXValueInfo>())
            {
                if (existing is not VFXStringInfo) continue;
                if (!_tempValueContainer.Exists(value => value.PropertyName == existing.PropertyName))
                    _tempValueContainer.Add(existing);
            }
            if (!valueInfo.ReplaceProperties(_tempValueContainer.ToArray()))
                Debug.LogError("Duplicate or invalid VFX property bindings", valueInfo);
        }

        private static VFXValueInfo CreateValueInfo(VFXExposedProperty property)
        {
            ExposedProperty exposedProperty = property.name;

            if (property.type == typeof(int))
                return new VFXIntInfo(exposedProperty, 0);
            if (property.type == typeof(float))
                return new VFXFloatInfo(exposedProperty, 0);
            if (property.type == typeof(string))
                return new VFXStringInfo(exposedProperty);
            if (property.type == typeof(bool))
                return new VFXBoolInfo(exposedProperty, false);
            if (property.type == typeof(Vector2))
                return new VFXVector2Info(exposedProperty, Vector2.zero);
            if (property.type == typeof(Vector3))
                return new VFXVector3Info(exposedProperty, Vector3.zero);
            if (property.type == typeof(AnimationCurve))
                return new VFXCurveInfo(exposedProperty, null);
            if (property.type == typeof(Gradient))
                return new VFXGradientInfo(exposedProperty, null);

            return null;
        }

        public void SaveStartVFXValues(VisualEffect vfx, VFXValueContainer valueInfo)
            => TrySaveStartVFXValues(vfx, valueInfo);

        public bool TrySaveStartVFXValues(VisualEffect vfx, VFXValueContainer valueInfo)
        {
            if (vfx == null || vfx.visualEffectAsset == null || valueInfo == null ||
                !valueInfo.MatchesTarget(vfx) || !valueInfo.RebuildIndex())
                return false;
            var values = valueInfo.propertyValues ?? Array.Empty<VFXValueInfo>();
            foreach (var info in values)
            {
                if (info == null || info is VFXStringInfo) continue;
                if (!HasBinding(vfx, info))
                {
                    Debug.LogError("Missing or incompatible VFX property: " + info.PropertyName, valueInfo);
                    return false;
                }
            }
            if (!valueInfo.TryBindTarget(vfx)) return false;
            foreach (var info in values)
                if (info != null) SetValueByType(vfx, info);
            return true;
        }

        private static bool HasBinding(VisualEffect vfx, VFXValueInfo info)
        {
            var id = (int)info.GetExposedPropertyID();
            return info switch
            {
                VFXFloatInfo => vfx.HasFloat(id),
                VFXIntInfo => vfx.HasInt(id),
                VFXBoolInfo => vfx.HasBool(id),
                VFXVector2Info => vfx.HasVector2(id),
                VFXVector3Info => vfx.HasVector3(id),
                VFXCurveInfo => vfx.HasAnimationCurve(id),
                VFXGradientInfo => vfx.HasGradient(id),
                _ => false
            };
        }

        private static void SetValueByType(VisualEffect vfx, VFXValueInfo value)
        {
            switch (value)
            {
                case VFXFloatInfo floatInfo:
                    floatInfo.SaveStartValue(vfx.GetFloat(floatInfo.GetExposedPropertyID()));
                    break;
                case VFXIntInfo intInfo:
                    intInfo.SaveStartValue(vfx.GetInt(intInfo.GetExposedPropertyID()));
                    break;
                case VFXBoolInfo boolInfo:
                    boolInfo.SaveStartValue(vfx.GetBool(boolInfo.GetExposedPropertyID()));
                    break;
                case VFXVector2Info vector2Info:
                    vector2Info.SaveStartValue(vfx.GetVector2(vector2Info.GetExposedPropertyID()));
                    break;
                case VFXVector3Info vector3Info:
                    vector3Info.SaveStartValue(vfx.GetVector3(vector3Info.GetExposedPropertyID()));
                    break;
                case VFXCurveInfo curveInfo:
                    curveInfo.SaveStartValue(vfx.GetAnimationCurve(curveInfo.GetExposedPropertyID()));
                    break;
                case VFXGradientInfo gradientInfo:
                    gradientInfo.SaveStartValue(vfx.GetGradient(gradientInfo.GetExposedPropertyID()));
                    break;
            }

            value.Reset();
        }
    }
}

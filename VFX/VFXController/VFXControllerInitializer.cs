using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    public sealed class VFXControllerInitializer
    {
        public void MigrateVFXPropertiesData(VisualEffect vfx, List<VFXExposedProperty> vfxExposedPropertyList,
            VFXValueContainer valueInfo)
        {
            if (!TryMigrateVFXPropertiesData(vfx, vfxExposedPropertyList, valueInfo, out var reason))
                Debug.LogWarning(reason, valueInfo);
        }

        public bool TryMigrateVFXPropertiesData(VisualEffect effect, List<VFXExposedProperty> exposed,
            VFXValueContainer container, out string reason)
        {
            if (!TryPlanMigration(effect, exposed, container, out var plan, out reason)) return false;
            if (container.ReplaceProperties(plan)) return true;
            reason = "Invalid or duplicate VFX bindings. Original array retained.";
            return false;
        }

        public static bool TryPlanMigration(VisualEffect effect, List<VFXExposedProperty> exposed,
            VFXValueContainer container, out VFXValueInfo[] plan, out string reason)
        {
            plan = null;
            reason = "Choose a graph and its own value container.";
            if (effect == null || effect.visualEffectAsset == null || exposed == null ||
                container == null || !container.MatchesTarget(effect)) return false;
            exposed.Clear();
            effect.visualEffectAsset.GetExposedProperties(exposed);
            var schema = new Dictionary<string, Type>(StringComparer.Ordinal);
            foreach (var property in exposed)
                if (string.IsNullOrWhiteSpace(property.name) || !schema.TryAdd(property.name, property.type))
                {
                    reason = "Graph exposes an empty or duplicate property name.";
                    return false;
                }
            return TryPlanBindings(schema, container.propertyValues, out plan, out reason);
        }

        // Planning is non-mutating, including managed references and their
        // authored display names, limits, start/end values and event aliases.
        public static bool TryPlanBindings(IReadOnlyDictionary<string, Type> graph,
            VFXValueInfo[] existing, out VFXValueInfo[] plan, out string reason)
        {
            plan = null;
            reason = null;
            if (graph == null) { reason = "No graph schema."; return false; }
            var items = new List<VFXValueInfo>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var value in existing ?? Array.Empty<VFXValueInfo>())
            {
                var name = value?.PropertyName;
                if (string.IsNullOrWhiteSpace(name) || !names.Add(name))
                {
                    reason = "Resolve missing or duplicate existing bindings before migration.";
                    return false;
                }
                if (value is VFXStringInfo)
                {
                    if (graph.ContainsKey(name))
                    {
                        reason = "Event alias '" + name + "' collides with a graph property.";
                        return false;
                    }
                }
                else if (!graph.TryGetValue(name, out var type) ||
                    VFXPropertySchema.KindOf(type) != value.GetPropertyType() ||
                    VFXPropertySchema.KindOf(type) == VFXPropertyType.None)
                {
                    reason = "Existing binding '" + name + "' is removed or type-changed. Resolve it explicitly; nothing was deleted.";
                    return false;
                }
                items.Add(value);
            }
            // Retain old ordering and object identity. New bindings append
            // in stable ordinal order, irrespective of graph enumeration.
            var newNames = new List<string>();
            foreach (var pair in graph)
            {
                if (string.IsNullOrWhiteSpace(pair.Key))
                {
                    reason = "Graph exposes an empty property name.";
                    return false;
                }
                if (!names.Contains(pair.Key) && VFXPropertySchema.KindOf(pair.Value) != VFXPropertyType.None)
                    newNames.Add(pair.Key);
            }
            newNames.Sort(StringComparer.Ordinal);
            foreach (var name in newNames)
                items.Add(VFXPropertySchema.CreateInfo(name, VFXPropertySchema.KindOf(graph[name])));
            plan = items.ToArray();
            return true;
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
            if (!valueInfo.TryBindBaseline(vfx)) return false;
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

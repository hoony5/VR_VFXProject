using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Salmeun.VFX
{
    public sealed class VFXValueContainer : MonoBehaviour
    {
        [SerializeReference] public VFXValueInfo[] propertyValues = Array.Empty<VFXValueInfo>();

        private Dictionary<string, VFXValueInfo> _propertyValueDictionary;

        private void OnEnable()
        {
            _propertyValueDictionary = new Dictionary<string, VFXValueInfo>();
            Init();
        }

        private void Init()
        {
            _propertyValueDictionary = propertyValues is { Length: > 0 }
                ? propertyValues.Where(v => v is not null).ToDictionary(
                    key => key.GetExposedPropertyID().ToString(),
                    value => value)
                : new Dictionary<string, VFXValueInfo>();
        }

        private void OnDisable() => _propertyValueDictionary?.Clear();

        public bool TryGetString(string exposedProperty, out VFXStringInfo value)
            => TryGetCast(exposedProperty, out value);

        public bool TryGetFloat(string exposedProperty, out VFXFloatInfo value)
            => TryGetCast(exposedProperty, out value);

        public bool TryGetInt(string exposedProperty, out VFXIntInfo value)
            => TryGetCast(exposedProperty, out value);

        public bool TryGetVector2(string exposedProperty, out VFXVector2Info value)
            => TryGetCast(exposedProperty, out value);

        public bool TryGetVector3(string exposedProperty, out VFXVector3Info value)
            => TryGetCast(exposedProperty, out value);

        public bool TryGetCurve(string exposedProperty, out VFXCurveInfo value)
            => TryGetCast(exposedProperty, out value);

        public bool TryGetBool(string exposedProperty, out VFXBoolInfo value)
            => TryGetCast(exposedProperty, out value);

        public bool TryGetGradient(string exposedProperty, out VFXGradientInfo value)
            => TryGetCast(exposedProperty, out value);

        private bool TryGetCast<T>(string exposedProperty, out T value) where T : VFXValueInfo
        {
            if (_propertyValueDictionary.TryGetValue(exposedProperty, out var property) && property is T typed)
            {
                value = typed;
                return true;
            }

            value = null;
            return false;
        }
    }
}

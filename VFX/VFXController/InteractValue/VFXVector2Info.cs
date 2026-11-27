using System;
using UnityEngine;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [System.Serializable]
    public sealed class VFXVector2Info : VFXValueInfo
    {
        public VFXVector2Info(ExposedProperty property, Vector2 value)
        {
            vfxVector2 = new VFXVector2(property, value);
            displayName = property.ToString();
            start = value;
            min = Vector2.one * float.MinValue;
            max = Vector2.one * float.MaxValue;
        }

        [SerializeField] private VFXVector2 vfxVector2;
        [SerializeField] private Vector2 start;
        [SerializeField] private Vector2 min;
        [SerializeField] private Vector2 max;

        public Vector2 Value => vfxVector2.value;
        public Vector2 MaxValue => max;

        public override VFXPropertyType GetPropertyType() => VFXPropertyType.Vector2;

        public override ExposedProperty GetExposedPropertyID() => vfxVector2?.exposedProperty;

        public override void Reset() => vfxVector2.value = start;

        public void SaveStartValue(Vector2 startValue) => start = startValue;

        public void AddX(Vector2 value) => TryAdd(Axis.X, value);
        public void AddY(Vector2 value) => TryAdd(Axis.Y, value);
        public void AddXY(Vector2 value) => TryAdd(Axis.XY, value);

        internal bool TryAdd(Axis axis, Vector2 value)
        {
            var next = vfxVector2.value;
            switch (axis)
            {
                case Axis.X:
                    if (!VFXValueBounds.TryAdd(next.x, value.x, min.x, max.x, out next.x)) return false;
                    break;
                case Axis.Y:
                    if (!VFXValueBounds.TryAdd(next.y, value.y, min.y, max.y, out next.y)) return false;
                    break;
                case Axis.XY:
                    if (!VFXValueBounds.TryAdd(next.x, value.x, min.x, max.x, out next.x)) return false;
                    if (!VFXValueBounds.TryAdd(next.y, value.y, min.y, max.y, out next.y)) return false;
                    break;
                default: return false;
            }
            vfxVector2.value = next;
            return true;
        }
    }
}

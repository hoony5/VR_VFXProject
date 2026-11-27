using System.ComponentModel;
using UnityEngine;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [System.Serializable]
    public sealed class VFXVector3Info : VFXValueInfo
    {
        public VFXVector3Info(ExposedProperty property, Vector3 value)
        {
            vfxVector3 = new VFXVector3(property, value);
            displayName = property.ToString();
            start = value;
            min = Vector3.one * float.MinValue;
            max = Vector3.one * float.MaxValue;
        }

        [SerializeField] private VFXVector3 vfxVector3;

        public Vector3 start;
        public Vector3 min;
        public Vector3 max;

        public Vector3 Value => vfxVector3.value;
        public Vector3 MaxValue => max;

        public override VFXPropertyType GetPropertyType() => VFXPropertyType.Vector3;

        public override ExposedProperty GetExposedPropertyID() => vfxVector3?.exposedProperty;

        public override void Reset() => vfxVector3.value = start;

        public void SaveStartValue(Vector3 startValue) => start = startValue;

        public void AddX(Vector3 value) => TryAdd(Axis.X, value);
        public void AddY(Vector3 value) => TryAdd(Axis.Y, value);
        public void AddZ(Vector3 value) => TryAdd(Axis.Z, value);
        public void AddXY(Vector3 value) => TryAdd(Axis.XY, value);
        public void AddXZ(Vector3 value) => TryAdd(Axis.XZ, value);
        public void AddYZ(Vector3 value) => TryAdd(Axis.YZ, value);
        public void AddXYZ(Vector3 value) => TryAdd(Axis.XYZ, value);

        internal bool TryAdd(Axis axis, Vector3 value)
        {
            var next = vfxVector3.value;
            switch (axis)
            {
                case Axis.X:
                    if (!VFXValueBounds.TryAdd(next.x, value.x, min.x, max.x, out next.x)) return false;
                    break;
                case Axis.Y:
                    if (!VFXValueBounds.TryAdd(next.y, value.y, min.y, max.y, out next.y)) return false;
                    break;
                case Axis.Z:
                    if (!VFXValueBounds.TryAdd(next.z, value.z, min.z, max.z, out next.z)) return false;
                    break;
                case Axis.XY:
                    if (!VFXValueBounds.TryAdd(next.x, value.x, min.x, max.x, out next.x)) return false;
                    if (!VFXValueBounds.TryAdd(next.y, value.y, min.y, max.y, out next.y)) return false;
                    break;
                case Axis.XZ:
                    if (!VFXValueBounds.TryAdd(next.x, value.x, min.x, max.x, out next.x)) return false;
                    if (!VFXValueBounds.TryAdd(next.z, value.z, min.z, max.z, out next.z)) return false;
                    break;
                case Axis.YZ:
                    if (!VFXValueBounds.TryAdd(next.y, value.y, min.y, max.y, out next.y)) return false;
                    if (!VFXValueBounds.TryAdd(next.z, value.z, min.z, max.z, out next.z)) return false;
                    break;
                case Axis.XYZ:
                    if (!VFXValueBounds.TryAdd(next.x, value.x, min.x, max.x, out next.x)) return false;
                    if (!VFXValueBounds.TryAdd(next.y, value.y, min.y, max.y, out next.y)) return false;
                    if (!VFXValueBounds.TryAdd(next.z, value.z, min.z, max.z, out next.z)) return false;
                    break;
                default: return false;
            }
            vfxVector3.value = next;
            return true;
        }
    }
}

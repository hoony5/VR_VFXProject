using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

namespace Salmeun.VFX
{
    public sealed class VFXController : MonoBehaviour
    {
        [SerializeField] private VFXModel model;
        [SerializeField] private VFXColliderEvent colliderEvent;
        [SerializeField] private VFXTimer timer;

        [Header("Editor Only, Not Affect Runtime")]
        [SerializeField] private VisualEffect vfx;

        private List<VFXExposedProperty> _vfxExposedPropertyList;
        private VFXControllerInitializer _initializer;

        private void OnEnable()
        {
            _vfxExposedPropertyList = new List<VFXExposedProperty>();
            _initializer = new VFXControllerInitializer();
        }

        public void MigrateVFXPropertiesDatas(VFXValueContainer valueInfo)
        {
            _vfxExposedPropertyList = new List<VFXExposedProperty>();
            _initializer = new VFXControllerInitializer();
            _initializer.MigrateVFXPropertiesData(vfx, _vfxExposedPropertyList, valueInfo);
        }

        public bool IsPlaying() => model.isPlaying;

        public void StartPlay(VFXTraits traits)
        {
            if (traits.localVFX is null) return;
            traits.localVFX.Play();

            if (traits.isMainVFX)
                model.isPlaying = true;

            if (timer)
            {
                timer.onStartVFX?.Invoke(model.GetCurrentTime().Seconds);
                timer.isStart = true;
            }

            _initializer.SaveStartVFXValues(traits.localVFX, traits.valueInfo);
        }

        public void StopPlay(VFXTraits traits)
        {
            if (traits.localVFX is null) return;
            traits.localVFX.Stop();

            if (traits.isMainVFX)
                model.isPlaying = false;

            if (timer)
            {
                timer.onStopVFX?.Invoke(model.GetCurrentTime().Seconds);
                timer.isStart = false;
            }
        }

        public void SendToBrainHitEnter(bool setActive) => model.isHitEnter = setActive;

        public void SendToBrainHitStay(bool setActive) => model.isHitStay = setActive;

        public void SendToBrainHitExit(bool setActive) => model.isHitExit = setActive;

        public TimeSpan GetProgressTime() => model.GetCurrentTime();

        public float GetFloat(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return target.GetFloat(property);
            return valueInfo.TryGetFloat(property, out var result) ? result.Value : 0;
        }

        public int GetInt(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return target.GetInt(property);
            return valueInfo.TryGetInt(property, out var result) ? result.Value : 0;
        }

        public bool GetBool(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return target.GetBool(property);
            return valueInfo.TryGetBool(property, out var result) && result.Value;
        }

        public AnimationCurve GetCurve(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return target.GetAnimationCurve(property);
            return valueInfo.TryGetCurve(property, out var result) ? result.Value : null;
        }

        public Vector2 GetVector2(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return target.GetVector2(property);
            return valueInfo.TryGetVector2(property, out var result) ? result.Value : Vector2.zero;
        }

        public Vector3 GetVector3(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return target.GetVector3(property);
            return valueInfo.TryGetVector3(property, out var result) ? result.Value : Vector3.zero;
        }

        public Gradient GetGradient(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return target.GetGradient(property);
            return valueInfo.TryGetGradient(property, out var result) ? result.Value : null;
        }

        public void SendString(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXStepType stepType)
        {
            if (!valueInfo.TryGetString(property, out var result))
                return;

            switch (stepType)
            {
                case VFXStepType.Manually:
                    break;
                case VFXStepType.Current:
                    target.SendEvent(result.Value);
                    break;
                case VFXStepType.Next:
                    result.ConvertToEnd();
                    target.SendEvent(result.Value);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stepType), stepType, null);
            }
        }

        public void AddTransformScale(Transform transform, Axis axis, Vector3 value)
        {
            transform.localScale += axis switch
            {
                Axis.X => new Vector3(value.x, 0, 0),
                Axis.Y => new Vector3(0, value.y, 0),
                Axis.Z => new Vector3(0, 0, value.z),
                Axis.XY => new Vector3(value.x, value.y, 0),
                Axis.XZ => new Vector3(value.x, 0, value.z),
                Axis.YZ => new Vector3(0, value.y, value.z),
                Axis.XYZ => value,
                _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null)
            };
        }

        public bool AddFloat(VisualEffect target, VFXValueContainer valueInfo, string property, float value)
        {
            if (!valueInfo.TryGetFloat(property, out var result))
                return false;

            result.AddValue(value);
            target.SetFloat(property, result.Value);
            return true;
        }

        public bool AddInt(VisualEffect target, VFXValueContainer valueInfo, string property, int value)
        {
            if (!valueInfo.TryGetInt(property, out var result))
                return false;

            result.AddValue(value);
            target.SetInt(property, result.Value);
            return true;
        }

        public bool SetBool(VisualEffect target, VFXValueContainer valueInfo, string property, bool value)
        {
            if (!valueInfo.TryGetBool(property, out var result))
                return false;

            result.SetValue(value);
            target.SetBool(property, result.Value);
            return true;
        }

        public bool AddVector2(VisualEffect target, VFXValueContainer valueInfo, string property, Axis axis,
            Vector2 value)
        {
            if (!valueInfo.TryGetVector2(property, out var result))
                return false;

            switch (axis)
            {
                case Axis.X:
                    result.AddX(value);
                    break;
                case Axis.Y:
                    result.AddY(value);
                    break;
                case Axis.XY:
                    result.AddXY(value);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(axis), axis, null);
            }

            target.SetVector2(property, result.Value);
            return true;
        }

        public bool AddVector3(VisualEffect target, VFXValueContainer valueInfo, string property, Axis axis,
            Vector3 value)
        {
            if (!valueInfo.TryGetVector3(property, out var result))
                return false;

            switch (axis)
            {
                case Axis.X:
                    result.AddX(value);
                    break;
                case Axis.Y:
                    result.AddY(value);
                    break;
                case Axis.Z:
                    result.AddZ(value);
                    break;
                case Axis.XY:
                    result.AddXY(value);
                    break;
                case Axis.XZ:
                    result.AddXZ(value);
                    break;
                case Axis.YZ:
                    result.AddYZ(value);
                    break;
                case Axis.XYZ:
                    result.AddXYZ(value);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(axis), axis, null);
            }

            target.SetVector3(property, result.Value);
            return true;
        }

        public bool SetCurveValue(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXStepType stepType)
        {
            if (!valueInfo.TryGetCurve(property, out var result))
                return false;

            switch (stepType)
            {
                case VFXStepType.Manually:
                    break;
                case VFXStepType.Current:
                    target.SetAnimationCurve(property, result.Value);
                    break;
                case VFXStepType.Next:
                    result.ConvertToEnd();
                    target.SetAnimationCurve(property, result.Value);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stepType), stepType, null);
            }

            return true;
        }

        public bool SetGradientValue(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXStepType stepType)
        {
            if (!valueInfo.TryGetGradient(property, out var result))
                return false;

            switch (stepType)
            {
                case VFXStepType.Manually:
                    break;
                case VFXStepType.Current:
                    target.SetGradient(property, result.Value);
                    break;
                case VFXStepType.Next:
                    result.ConvertToEnd();
                    target.SetGradient(property, result.Value);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stepType), stepType, null);
            }

            return true;
        }
    }
}

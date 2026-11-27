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

        private readonly List<VFXExposedProperty> _vfxExposedPropertyList = new();
        private readonly VFXControllerInitializer _initializer = new();
        private VFXTraits _mainTraits;
        private readonly HashSet<VFXColliderEvent> _contactHosts = new();

        public void MigrateVFXPropertiesDatas(VFXValueContainer valueInfo)
            => MigrateVFXPropertiesDatas(vfx, valueInfo);

        public void MigrateVFXPropertiesDatas(VisualEffect effect, VFXValueContainer valueInfo)
        {
            _vfxExposedPropertyList.Clear();
            _initializer.MigrateVFXPropertiesData(effect, _vfxExposedPropertyList, valueInfo);
        }

        public bool TryMigrateVFXPropertiesDatas(VisualEffect effect, VFXValueContainer valueInfo, out string reason)
            => _initializer.TryMigrateVFXPropertiesData(effect, _vfxExposedPropertyList, valueInfo, out reason);

        public bool IsPlaying() => model != null && model.isPlaying;

        public void StartPlay(VFXTraits traits)
        {
            if (!isActiveAndEnabled || traits == null || !traits.isActiveAndEnabled ||
                traits.localVFX == null || traits.localVFX.visualEffectAsset == null || model == null) return;
            if (traits.isMainVFX && IsPlaying()) return;
            if (traits.valueInfo != null &&
                !_initializer.TrySaveStartVFXValues(traits.localVFX, traits.valueInfo)) return;
            traits.localVFX.Play();

            if (traits.isMainVFX)
            {
                _mainTraits = traits;
                model.isPlaying = true;
                model.StartTimer();
                if (timer != null)
                {
                    timer.BeginRun(0);
                    timer.onStartVFX?.Invoke(0);
                }
            }
        }

        public void StopPlay(VFXTraits traits)
        {
            if (traits == null) return;
            if (traits.localVFX != null) traits.localVFX.Stop();
            if (_mainTraits == traits) StopMain();
        }

        private void StopMain()
        {
            var elapsed = VFXModel.WholeSeconds(GetProgressTime());
            var wasPlaying = IsPlaying();
            _mainTraits = null;
            if (model != null)
            {
                model.isPlaying = false;
                model.StopTimer();
            }
            if (timer != null)
            {
                timer.EndRun();
                if (wasPlaying) timer.onStopVFX?.Invoke(elapsed);
            }
        }

        private void OnDisable()
        {
            if (_contactHosts.Count != 0)
            {
                _contactHosts.Clear();
                SetContactFlags(false, false, true);
            }
            if (_mainTraits != null && _mainTraits.localVFX != null) _mainTraits.localVFX.Stop();
            StopMain();
        }

        public void SendToBrainHitEnter(bool setActive) { if (model != null) model.isHitEnter = setActive; }

        public void SendToBrainHitStay(bool setActive) { if (model != null) model.isHitStay = setActive; }

        public void SendToBrainHitExit(bool setActive) { if (model != null) model.isHitExit = setActive; }

        private void SetContactFlags(bool enter, bool stay, bool exit)
        {
            SendToBrainHitEnter(enter);
            SendToBrainHitStay(stay);
            SendToBrainHitExit(exit);
        }

        internal void ContactHostEntered(VFXColliderEvent host)
        {
            if (!isActiveAndEnabled || host == null) return;
            var first = _contactHosts.Add(host) && _contactHosts.Count == 1;
            SetContactFlags(first, true, false);
        }

        internal void ContactHostStayed(VFXColliderEvent host) => ContactHostEntered(host);

        internal void ContactHostExited(VFXColliderEvent host)
        {
            if (!_contactHosts.Remove(host)) return;
            SetContactFlags(false, _contactHosts.Count != 0, _contactHosts.Count == 0);
        }

        public TimeSpan GetProgressTime() => model != null ? model.GetCurrentTime() : TimeSpan.Zero;

        private static bool HasTarget(VisualEffect target, string property) =>
            target != null && target.visualEffectAsset != null && !string.IsNullOrWhiteSpace(property);

        public float GetFloat(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return HasTarget(target, property) && target.HasFloat(property) ? target.GetFloat(property) : 0f;
            return valueInfo != null && valueInfo.TryGetFloat(property, out var result) ? result.Value : 0;
        }

        public int GetInt(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return HasTarget(target, property) && target.HasInt(property) ? target.GetInt(property) : 0;
            return valueInfo != null && valueInfo.TryGetInt(property, out var result) ? result.Value : 0;
        }

        public bool GetBool(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return HasTarget(target, property) && target.HasBool(property) ? target.GetBool(property) : false;
            return valueInfo != null && valueInfo.TryGetBool(property, out var result) && result.Value;
        }

        public AnimationCurve GetCurve(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return HasTarget(target, property) && target.HasAnimationCurve(property) ? target.GetAnimationCurve(property) : null;
            return valueInfo != null && valueInfo.TryGetCurve(property, out var result) ? result.Value : null;
        }

        public Vector2 GetVector2(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return HasTarget(target, property) && target.HasVector2(property) ? target.GetVector2(property) : Vector2.zero;
            return valueInfo != null && valueInfo.TryGetVector2(property, out var result) ? result.Value : Vector2.zero;
        }

        public Vector3 GetVector3(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return HasTarget(target, property) && target.HasVector3(property) ? target.GetVector3(property) : Vector3.zero;
            return valueInfo != null && valueInfo.TryGetVector3(property, out var result) ? result.Value : Vector3.zero;
        }

        public Gradient GetGradient(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXValueLoadType loadType)
        {
            if (loadType is VFXValueLoadType.Raw) return HasTarget(target, property) && target.HasGradient(property) ? target.GetGradient(property) : null;
            return valueInfo != null && valueInfo.TryGetGradient(property, out var result) ? result.Value : null;
        }

        public void SendString(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXStepType stepType)
        {
            if (!HasTarget(target, property) || valueInfo == null || !valueInfo.TryGetString(property, out var result) ||
                !valueInfo.TryBindTarget(target))
                return;

            switch (stepType)
            {
                case VFXStepType.Manually:
                    break;
                case VFXStepType.Current:
                    if (result.TryEventId(stepType, out var currentEvent)) target.SendEvent(currentEvent);
                    break;
                case VFXStepType.Next:
                    if (!result.TryEventId(stepType, out var nextEvent)) break;
                    result.ConvertToEnd();
                    target.SendEvent(nextEvent);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stepType), stepType, null);
            }
        }

        public void AddTransformScale(Transform transform, Axis axis, Vector3 value)
            => TryAddTransformScale(transform, axis, value);

        public bool TryAddTransformScale(Transform transform, Axis axis, Vector3 value)
        {
            if (transform == null || (uint)axis > (uint)Axis.XYZ) return false;
            var next = transform.localScale + (axis switch
            {
                Axis.X => new Vector3(value.x, 0, 0),
                Axis.Y => new Vector3(0, value.y, 0),
                Axis.Z => new Vector3(0, 0, value.z),
                Axis.XY => new Vector3(value.x, value.y, 0),
                Axis.XZ => new Vector3(value.x, 0, value.z),
                Axis.YZ => new Vector3(0, value.y, value.z),
                Axis.XYZ => value,
                _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null)
            });
            if (!VFXValueBounds.Finite(next.x) || !VFXValueBounds.Finite(next.y) || !VFXValueBounds.Finite(next.z)) return false;
            transform.localScale = next;
            return true;
        }

        public bool AddFloat(VisualEffect target, VFXValueContainer valueInfo, string property, float value)
        {
            if (!HasTarget(target, property) || valueInfo == null || !valueInfo.TryGetFloat(property, out var result))
                return false;
            var id = (int)result.GetExposedPropertyID();
            if (!target.HasFloat(id) || !valueInfo.TryBindTarget(target)) return false;

            if (!result.TryAdd(value)) return false;
            target.SetFloat(id, result.Value);
            return true;
        }

        public bool AddInt(VisualEffect target, VFXValueContainer valueInfo, string property, int value)
        {
            if (!HasTarget(target, property) || valueInfo == null || !valueInfo.TryGetInt(property, out var result))
                return false;
            var id = (int)result.GetExposedPropertyID();
            if (!target.HasInt(id) || !valueInfo.TryBindTarget(target)) return false;

            if (!result.TryAdd(value)) return false;
            target.SetInt(id, result.Value);
            return true;
        }

        public bool SetBool(VisualEffect target, VFXValueContainer valueInfo, string property, bool value)
        {
            if (!HasTarget(target, property) || valueInfo == null || !valueInfo.TryGetBool(property, out var result))
                return false;
            var id = (int)result.GetExposedPropertyID();
            if (!target.HasBool(id) || !valueInfo.TryBindTarget(target)) return false;

            result.SetValue(value);
            target.SetBool(id, result.Value);
            return true;
        }

        public bool AddVector2(VisualEffect target, VFXValueContainer valueInfo, string property, Axis axis,
            Vector2 value)
        {
            if (!HasTarget(target, property) || valueInfo == null || !valueInfo.TryGetVector2(property, out var result))
                return false;
            var id = (int)result.GetExposedPropertyID();
            if (!target.HasVector2(id) || !valueInfo.TryBindTarget(target)) return false;

            if (!result.TryAdd(axis, value)) return false;

            target.SetVector2(id, result.Value);
            return true;
        }

        public bool AddVector3(VisualEffect target, VFXValueContainer valueInfo, string property, Axis axis,
            Vector3 value)
        {
            if (!HasTarget(target, property) || valueInfo == null || !valueInfo.TryGetVector3(property, out var result))
                return false;
            var id = (int)result.GetExposedPropertyID();
            if (!target.HasVector3(id) || !valueInfo.TryBindTarget(target)) return false;

            if (!result.TryAdd(axis, value)) return false;

            target.SetVector3(id, result.Value);
            return true;
        }

        public bool SetCurveValue(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXStepType stepType)
        {
            if (!HasTarget(target, property) || valueInfo == null || !valueInfo.TryGetCurve(property, out var result))
                return false;
            var id = (int)result.GetExposedPropertyID();
            if (!target.HasAnimationCurve(id) || !valueInfo.TryBindTarget(target)) return false;

            switch (stepType)
            {
                case VFXStepType.Manually:
                    break;
                case VFXStepType.Current:
                    if (result.Value == null) return false;
                    target.SetAnimationCurve(id, result.Value);
                    break;
                case VFXStepType.Next:
                    if (result.EndValue == null) return false;
                    target.SetAnimationCurve(id, result.EndValue);
                    result.ConvertToEnd();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stepType), stepType, null);
            }

            return true;
        }

        public bool SetGradientValue(VisualEffect target, VFXValueContainer valueInfo, string property,
            VFXStepType stepType)
        {
            if (!HasTarget(target, property) || valueInfo == null || !valueInfo.TryGetGradient(property, out var result))
                return false;
            var id = (int)result.GetExposedPropertyID();
            if (!target.HasGradient(id) || !valueInfo.TryBindTarget(target)) return false;

            switch (stepType)
            {
                case VFXStepType.Manually:
                    break;
                case VFXStepType.Current:
                    if (result.Value == null) return false;
                    target.SetGradient(id, result.Value);
                    break;
                case VFXStepType.Next:
                    if (result.EndValue == null) return false;
                    target.SetGradient(id, result.EndValue);
                    result.ConvertToEnd();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stepType), stepType, null);
            }

            return true;
        }
    }
}

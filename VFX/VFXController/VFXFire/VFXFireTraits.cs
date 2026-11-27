using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Salmeun.VFX.Fire
{
    public sealed class VFXFireTraits : VFXTraits
    {
        [SerializeField] private FireType fireType;
        [SerializeField] private FireScaleType scaleType;

        [Space(10)]
        [SerializeField, Range(0, 1.0f)] private float largeFireThreshold = 1f;
        [SerializeField, Range(0, 1.0f)] private float mediumFireThreshold = 0.7f;
        [SerializeField, Range(0, 1.0f)] private float smallFireThreshold = 0.3f;

        [Space(10)]
        [SerializeField, Range(0, 1.0f)] private float hardDifficulty = 0.25f;
        [SerializeField, Range(0, 1.0f)] private float normalDifficulty = 0.6f;
        [SerializeField, Range(0, 1.0f)] private float easyDifficulty = 1f;

        [Space(10)]
        public UnityEvent<float> onInteract;

        [SerializeField] private VFXFloatInfo mainParticleInfo;

        private float _receiveValue;
        private readonly Dictionary<VFXInteractValue, double> _integerRemainders = new();
        private bool _hasContinuousStep;
        private FireScaleType _lastContinuousScale;

        private bool TryResolveMainParticle()
        {
            mainParticleInfo = null;
            if (valueInfo == null || interactValueContainer == null || interactValueContainer.interactItems == null) return false;
            foreach (var item in interactValueContainer.interactItems)
            {
                if (item == null || !item.isMainParticle) continue;
                if (mainParticleInfo != null || !item.HasValidBinding || item.propertyType != VFXPropertyType.Float ||
                    !valueInfo.TryGetFloat(item.BindingName, out var info))
                {
                    mainParticleInfo = null;
                    return false;
                }
                mainParticleInfo = info;
            }
            return true;
        }

        public bool IsValidate(FireType other) => (uint)other <= (uint)FireType.K && other == fireType;

        private bool ValidConfiguration() =>
            (uint)scaleType <= (uint)FireScaleType.Large &&
            VFXValueBounds.Finite(smallFireThreshold) && VFXValueBounds.Finite(mediumFireThreshold) &&
            VFXValueBounds.Finite(largeFireThreshold) && smallFireThreshold >= 0f &&
            smallFireThreshold <= mediumFireThreshold && mediumFireThreshold <= largeFireThreshold &&
            largeFireThreshold <= 1f && ValidDifficulty(easyDifficulty) &&
            ValidDifficulty(normalDifficulty) && ValidDifficulty(hardDifficulty);

        private static bool ValidDifficulty(float value) => VFXValueBounds.Finite(value) && value >= 0f && value <= 1f;

        public override void ResetValue(bool setActive)
        {
            base.ResetValue(setActive);
            // Only the target-wide first/last contact reaches this method.
            _integerRemainders.Clear();
            _hasContinuousStep = false;
        }

        private bool Ready() => !IsReset && isActiveAndEnabled && controller != null &&
            controller.isActiveAndEnabled && localVFX != null && localVFX.visualEffectAsset != null &&
            valueInfo != null && valueInfo.MatchesTarget(localVFX) &&
            interactValueContainer != null && interactValueContainer.interactItems != null &&
            (interactValueContainer.vfx == null || interactValueContainer.vfx == localVFX) &&
            ValidConfiguration() && TryResolveMainParticle() && valueInfo.TryBindTarget(localVFX);

        private float GetDifficulty()
        {
            return scaleType switch
            {
                FireScaleType.None => easyDifficulty,
                FireScaleType.Small => easyDifficulty,
                FireScaleType.Medium => normalDifficulty,
                FireScaleType.Large => hardDifficulty,
                _ => throw new ArgumentOutOfRangeException(nameof(scaleType))
            };
        }

        public override bool IsReceivedFloat(float value)
        {
            if (!VFXValueBounds.Finite(value) || !Ready())
            {
                _receiveValue = 0;
                return false;
            }

            _receiveValue = value;
            CheckFireScaleType();
            UpdateScenarios();
            return true;
        }

        // Explicit continuous path; authored signed coefficients control the
        // direction. Integer fractions are retained over the active contact
        // session. Discrete outputs run once per observed fire-scale change.
        public bool TryReceiveContinuous(double amount)
        {
            if (amount == 0d || double.IsNaN(amount) || double.IsInfinity(amount) || !Ready()) return false;
            CheckFireScaleType();
            var difficulty = GetDifficulty();
            var items = interactValueContainer.interactItems;
            var applied = false;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null || !item.HasValidBinding) continue;
                if (item.propertyType != VFXPropertyType.Float && item.propertyType != VFXPropertyType.Int &&
                    item.propertyType != VFXPropertyType.Vector2 && item.propertyType != VFXPropertyType.Vector3) continue;
                var remainder = 0d;
                if (item.propertyType == VFXPropertyType.Int) _integerRemainders.TryGetValue(item, out remainder);
                if (!item.ApplyContinuous(this, amount * difficulty, ref remainder)) continue;
                if (item.propertyType == VFXPropertyType.Int) _integerRemainders[item] = remainder;
                applied = true;
            }
            CheckFireScaleType();
            if (!_hasContinuousStep || _lastContinuousScale != scaleType)
            {
                var previous = _hasContinuousStep ? CheckVFXStep(_lastContinuousScale) : VFXStepType.Manually;
                var step = CheckVFXStep(scaleType);
                var first = !_hasContinuousStep;
                _hasContinuousStep = true;
                _lastContinuousScale = scaleType;
                for (var i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    if (item == null || !item.HasValidBinding) continue;
                    switch (item.propertyType)
                    {
                        case VFXPropertyType.Bool:
                            item.ApplyBool(this, scaleType is FireScaleType.Medium or FireScaleType.Large);
                            break;
                        case VFXPropertyType.String when first || previous != step:
                            item.ApplyString(this, step);
                            break;
                        case VFXPropertyType.Curve when first || previous != step:
                            item.ApplyCurve(this, step);
                            break;
                        case VFXPropertyType.Gradient when first || previous != step:
                            item.ApplyGradient(this, step);
                            break;
                    }
                }
            }
            // Preserve the old accepted-interaction notification for a
            // valid discrete-only configuration, but not for an empty or
            // entirely invalid binding list.
            if (applied) return true;
            foreach (var item in items)
                if (item != null && item.HasValidBinding &&
                    item.propertyType is VFXPropertyType.Bool or VFXPropertyType.String or VFXPropertyType.Curve or VFXPropertyType.Gradient)
                    return true;
            return false;
        }

        public void TryProxyTraitsRecvFloat(float damage)
        {
            IsReceivedFloat(damage);
        }

        private void CheckFireScaleType()
        {
            if (mainParticleInfo is null) return;

            var particles = mainParticleInfo.Value;
            var max = mainParticleInfo.MaxValue;

            if (max <= 0f || max == float.MaxValue || float.IsInfinity(max) || float.IsNaN(max)) return;
            if (particles >= max * largeFireThreshold)
                scaleType = FireScaleType.Large;
            else if (particles >= max * mediumFireThreshold)
                scaleType = FireScaleType.Medium;
            else if (particles >= max * smallFireThreshold)
                scaleType = FireScaleType.Small;
            else scaleType = FireScaleType.None;
        }

        private VFXStepType CheckVFXStep() => CheckVFXStep(scaleType);

        private static VFXStepType CheckVFXStep(FireScaleType scale)
        {
            return scale switch
            {
                FireScaleType.None => VFXStepType.Manually,
                FireScaleType.Small => VFXStepType.Current,
                FireScaleType.Medium => VFXStepType.Current,
                FireScaleType.Large => VFXStepType.Next,
                _ => throw new ArgumentOutOfRangeException(nameof(scale))
            };
        }

        private void UpdateScenarios()
        {
            var items = interactValueContainer.interactItems;
            for (var i = 0; i < items.Count; i++)
            {
                var result = items[i];
                if (result == null || !result.HasValidBinding) continue;

                switch (result.propertyType)
                {
                    case VFXPropertyType.Float:
                        result.ApplyFloat(this, GetDifficulty() * _receiveValue);
                        continue;
                    case VFXPropertyType.Int:
                        result.ApplyInt(this, (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (double)_receiveValue)));
                        continue;
                    case VFXPropertyType.Bool:
                        var weakFire = scaleType is FireScaleType.Small or FireScaleType.None;
                        result.ApplyBool(this, !weakFire);
                        continue;
                    case VFXPropertyType.Vector2:
                        result.ApplyVector2(this, result.axis,
                            Vector2.one * (GetDifficulty() * _receiveValue));
                        continue;
                    case VFXPropertyType.Vector3:
                        var scaled = Vector3.one * (GetDifficulty() * _receiveValue);
                        if (result.isScale)
                            result.ApplyScale(this, result.axis, scaled);
                        else
                            result.ApplyVector3(this, result.axis, scaled);
                        continue;
                    case VFXPropertyType.String:
                        result.ApplyString(this, CheckVFXStep());
                        continue;
                    case VFXPropertyType.Curve:
                        result.ApplyCurve(this, CheckVFXStep());
                        continue;
                    case VFXPropertyType.Gradient:
                        result.ApplyGradient(this, CheckVFXStep());
                        continue;
                    default:
                        continue;
                }
            }
        }
    }
}

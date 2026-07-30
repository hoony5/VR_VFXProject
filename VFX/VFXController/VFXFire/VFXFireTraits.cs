using System;
using UnityEngine;
using UnityEngine.Events;

#if UNITY_EDITOR
using NaughtyAttributes;
#endif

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

#if UNITY_EDITOR
        [Button]
#endif
        private void SetMainParticle()
        {
            foreach (var item in interactValueContainer.interactItems)
            {
                if (!item.isMainParticle) continue;

                mainParticleInfo = valueInfo.TryGetFloat(item.vfxValue.displayName, out var info)
                    ? info
                    : null;
                break;
            }
        }

        public bool IsValidate(FireType other) => other == fireType;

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
            if (IsReset)
            {
                _receiveValue = 0;
                return false;
            }

            _receiveValue = value;
            CheckFireScaleType();
            UpdateScenarios();
            return true;
        }

        public void TryProxyTraitsRecvFloat(float damage)
        {
            if (IsReset)
            {
                _receiveValue = 0;
                return;
            }

            _receiveValue = damage;
            CheckFireScaleType();
            UpdateScenarios();
        }

        private void CheckFireScaleType()
        {
            if (mainParticleInfo is null) return;

            var particles = controller.GetFloat(localVFX, valueInfo, mainParticleInfo.displayName,
                VFXValueLoadType.Normalize);
            var max = mainParticleInfo.MaxValue;

            if (particles >= max * largeFireThreshold)
                scaleType = FireScaleType.Large;
            else if (particles >= max * mediumFireThreshold)
                scaleType = FireScaleType.Medium;
            else if (particles >= max * smallFireThreshold)
                scaleType = FireScaleType.Small;
        }

        private VFXStepType CheckVFXStep()
        {
            return scaleType switch
            {
                FireScaleType.None => VFXStepType.Manually,
                FireScaleType.Small => VFXStepType.Current,
                FireScaleType.Medium => VFXStepType.Current,
                FireScaleType.Large => VFXStepType.Next,
                _ => throw new ArgumentOutOfRangeException(nameof(scaleType))
            };
        }

        private void UpdateScenarios()
        {
            foreach (var key in interactValueContainer.InteractValueKeys)
            {
                if (!interactValueContainer.TryGetValue(key, out var result)) continue;

                switch (result.propertyType)
                {
                    case VFXPropertyType.Float:
                        result.ApplyFloat(this, GetDifficulty() * _receiveValue);
                        continue;
                    case VFXPropertyType.Int:
                        result.ApplyInt(this, (int)_receiveValue);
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

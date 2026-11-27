using UnityEngine;

namespace Salmeun.VFX.Fire
{
    public enum VFXDamageMode
    {
        PerSample = 0,
        PerSecond = 1
    }

    public sealed class VFXNozzleProxy : VFXInteractor
    {
        public FireType interactibleFireType;
        public float damage;
        [Tooltip("PerSample preserves old authored scenes. PerSecond integrates scaled elapsed time.")]
        public VFXDamageMode damageMode;
        public override bool UsesContinuousRate => damageMode == VFXDamageMode.PerSecond;

        private void Reset() => damageMode = VFXDamageMode.PerSecond;

        public override void ApplyValueTo(VFXTraits traits)
        {
            if ((uint)damageMode > (uint)VFXDamageMode.PerSecond ||
                traits is not VFXFireTraits fireTraits || !fireTraits.IsValidate(interactibleFireType))
                return;

            if (fireTraits.IsReceivedFloat(damage)) fireTraits.onInteract?.Invoke(damage);
        }

        public override void ApplyValueTo(VFXTraits traits, float elapsedSeconds)
        {
            if (damageMode != VFXDamageMode.PerSecond)
            {
                if (damageMode == VFXDamageMode.PerSample) ApplyValueTo(traits);
                return;
            }
            if (traits is not VFXFireTraits fireTraits || !fireTraits.IsValidate(interactibleFireType) ||
                !VFXValueBounds.Finite(damage) || !VFXValueBounds.Finite(elapsedSeconds) || elapsedSeconds <= 0f)
                return;
            var amount = (double)damage * elapsedSeconds;
            if (double.IsNaN(amount) || double.IsInfinity(amount) || System.Math.Abs(amount) > float.MaxValue) return;
            if (fireTraits.TryReceiveContinuous(amount)) fireTraits.onInteract?.Invoke((float)amount);
        }
    }
}

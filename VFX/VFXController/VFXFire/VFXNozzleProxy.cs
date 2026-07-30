namespace Salmeun.VFX.Fire
{
    public sealed class VFXNozzleProxy : VFXInteractor
    {
        public FireType interactibleFireType;
        public float damage;

        public override void ApplyValueTo(VFXTraits traits)
        {
            if (traits is not VFXFireTraits fireTraits || !fireTraits.IsValidate(interactibleFireType))
                return;

            fireTraits.IsReceivedFloat(damage);
            fireTraits.onInteract?.Invoke(damage);
        }
    }
}

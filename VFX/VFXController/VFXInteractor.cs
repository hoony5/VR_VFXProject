using UnityEngine;

namespace Salmeun.VFX
{
    public abstract class VFXInteractor : MonoBehaviour
    {
        public abstract void ApplyValueTo(VFXTraits traits);
        // Existing custom interactors remain discrete/legacy unless opted in.
        public virtual bool UsesContinuousRate => false;
        public virtual void ApplyValueTo(VFXTraits traits, float elapsedSeconds) => ApplyValueTo(traits);
    }
}

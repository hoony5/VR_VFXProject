using UnityEngine;

namespace Salmeun.VFX
{
    public abstract class VFXInteractor : MonoBehaviour
    {
        public abstract void ApplyValueTo(VFXTraits traits);
    }
}

using UnityEngine;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [System.Serializable]
    public abstract class VFXValue
    {
        [SerializeField] public string displayName;
        [SerializeField] public ExposedProperty exposedProperty;
        [SerializeField] public VFXPropertyType propertyType;
    }
}

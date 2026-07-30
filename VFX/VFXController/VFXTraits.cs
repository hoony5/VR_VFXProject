using UnityEngine;
using UnityEngine.VFX;

#if UNITY_EDITOR
using NaughtyAttributes;
#endif

namespace Salmeun.VFX
{
    public abstract class VFXTraits : MonoBehaviour
    {
        public bool isMainVFX;
        public VisualEffect localVFX;
        public VFXValueContainer valueInfo;
        public VFXController controller;
        [SerializeField] protected VFXInteractValueContainer interactValueContainer;

        protected bool IsReset;

        private void Start() => controller.StartPlay(this);

#if UNITY_EDITOR
        [Button("Caching Property's Values : OnStart")]
#endif
        private void CachePropertyValues() => controller.MigrateVFXPropertiesDatas(valueInfo);

#if UNITY_EDITOR
        [Button("Start")]
#endif
        public void StartPlay() => controller.StartPlay(this);

#if UNITY_EDITOR
        [Button("Stop")]
#endif
        public void StopPlay() => controller.StopPlay(this);

        public virtual void ResetValue(bool setActive) => IsReset = setActive;

        public virtual bool IsReceivedFloat(float value) => !IsReset;
    }
}

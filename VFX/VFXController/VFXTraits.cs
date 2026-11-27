using UnityEngine;
using UnityEngine.VFX;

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

        private void Start() => StartPlay();
        private void OnDisable() => StopPlay();

        [ContextMenu("Cache VFX properties")]
        private void CachePropertyValues()
        {
            if (controller != null && localVFX != null && valueInfo != null)
                controller.MigrateVFXPropertiesDatas(localVFX, valueInfo);
        }

        [ContextMenu("Start VFX")]
        public void StartPlay() { if (controller != null) controller.StartPlay(this); }

        [ContextMenu("Stop VFX")]
        public void StopPlay() { if (controller != null) controller.StopPlay(this); }

        public virtual void ResetValue(bool setActive) => IsReset = setActive;

        public virtual bool IsReceivedFloat(float value) => !IsReset;
    }
}

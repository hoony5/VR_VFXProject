using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Salmeun.VFX
{
    public sealed class VFXColliderEvent : MonoBehaviour
    {
        [SerializeField] private VFXController vfxController;

        public UnityEvent<VFXInteractor> triggerEnterEvent;
        public UnityEvent<VFXInteractor> triggerStayEvent;
        public UnityEvent<VFXInteractor> triggerExitEvent;
        public bool sleepOn;
        private readonly HashSet<VFXColliderProxy> _active = new();

        internal void ContactEntered(VFXColliderProxy proxy)
        {
            if (_active.Add(proxy) && _active.Count == 1) RecognizeHitEnter();
            else RecognizeHitStay();
        }

        internal void ContactStayed(VFXColliderProxy proxy)
        {
            if (_active.Add(proxy) && _active.Count == 1) RecognizeHitEnter();
            else RecognizeHitStay();
        }

        internal void ContactExited(VFXColliderProxy proxy)
        {
            if (!_active.Remove(proxy)) return;
            if (_active.Count == 0) RecognizeHitExit();
            else RecognizeHitStay();
        }

        private void OnDisable()
        {
            if (_active.Count == 0) return;
            _active.Clear();
            RecognizeHitExit();
        }

        public void RecognizeHitEnter()
        {
            if (vfxController == null) return;
            vfxController.SendToBrainHitEnter(true);
            vfxController.SendToBrainHitStay(true);
            vfxController.SendToBrainHitExit(false);
        }

        public void RecognizeHitStay()
        {
            if (vfxController == null) return;
            vfxController.SendToBrainHitEnter(false);
            vfxController.SendToBrainHitStay(true);
            vfxController.SendToBrainHitExit(false);
        }

        public void RecognizeHitExit()
        {
            if (vfxController == null) return;
            vfxController.SendToBrainHitEnter(false);
            vfxController.SendToBrainHitStay(false);
            vfxController.SendToBrainHitExit(true);
        }
    }
}

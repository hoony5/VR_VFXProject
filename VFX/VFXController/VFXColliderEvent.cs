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
        private VFXController _contactController;

        private void SyncController()
        {
            if (_contactController == vfxController) return;
            if (_contactController != null) _contactController.ContactHostExited(this);
            _contactController = vfxController;
        }

        internal void ContactEntered(VFXColliderProxy proxy)
        {
            _active.Add(proxy);
            SyncController();
            if (_contactController != null) _contactController.ContactHostEntered(this);
        }

        internal void ContactStayed(VFXColliderProxy proxy)
        {
            _active.Add(proxy);
            SyncController();
            if (_contactController != null) _contactController.ContactHostStayed(this);
        }

        internal void ContactExited(VFXColliderProxy proxy)
        {
            if (!_active.Remove(proxy)) return;
            if (_active.Count == 0)
            {
                if (_contactController != null) _contactController.ContactHostExited(this);
                _contactController = null;
                return;
            }
            SyncController();
            if (_contactController != null) _contactController.ContactHostStayed(this);
        }

        private void OnDisable()
        {
            _active.Clear();
            if (_contactController != null) _contactController.ContactHostExited(this);
            _contactController = null;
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

using System.Collections.Generic;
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
        internal VFXController PlaybackController { get; set; }
        private sealed class Contact
        {
            internal readonly HashSet<VFXColliderProxy> Owners = new();
            internal int LastLegacyFrame = -1;
        }
        private readonly Dictionary<VFXInteractor, Contact> _contacts = new();
        private readonly List<VFXInteractor> _sample = new();
        private bool _sampling;

        private void Start() => StartPlay();
        private void OnDisable() => StopPlay();

        [ContextMenu("Start VFX")]
        public void StartPlay() { if (controller != null) controller.StartPlay(this); }

        [ContextMenu("Stop VFX")]
        public void StopPlay()
        {
            // A serialized controller field can change while playback is
            // active. Teardown must still address the captured owner.
            if (PlaybackController != null) PlaybackController.StopPlay(this);
        }

        public virtual void ResetValue(bool setActive) => IsReset = setActive;

        public virtual bool IsReceivedFloat(float value) => !IsReset;

        internal void AddContact(VFXColliderProxy owner, VFXInteractor interactor)
        {
            if (owner == null || interactor == null) return;
            var first = _contacts.Count == 0;
            if (!_contacts.TryGetValue(interactor, out var contact))
                _contacts.Add(interactor, contact = new Contact());
            contact.Owners.Add(owner);
            if (first) ResetValue(false);
        }

        internal void RemoveContact(VFXColliderProxy owner, VFXInteractor interactor)
        {
            if (ReferenceEquals(interactor, null) || !_contacts.TryGetValue(interactor, out var contact) ||
                !contact.Owners.Remove(owner)) return;
            if (contact.Owners.Count == 0) _contacts.Remove(interactor);
            if (_contacts.Count == 0) ResetValue(true);
        }

        private bool HasLiveOwner(VFXInteractor interactor, Contact contact)
        {
            foreach (var owner in contact.Owners)
                if (owner != null && owner.HasLiveInteractor(this, interactor)) return true;
            return false;
        }

        internal void ApplyLegacySample(VFXInteractor interactor)
        {
            if (!isActiveAndEnabled || interactor == null || !interactor.isActiveAndEnabled ||
                interactor.UsesContinuousRate || !_contacts.TryGetValue(interactor, out var contact) ||
                contact.LastLegacyFrame == Time.frameCount || !HasLiveOwner(interactor, contact)) return;
            contact.LastLegacyFrame = Time.frameCount;
            interactor.ApplyValueTo(this);
        }

        // Rate-driven contacts share one scaled-time integration per target
        // and source per rendered frame, independently of trigger count,
        // fixed-step catch-up and overlapping ray/trigger receivers.
        protected virtual void LateUpdate() => SampleContinuousContacts(Time.deltaTime);

        internal void SampleContinuousContacts(float elapsedSeconds)
        {
            if (_sampling || !isActiveAndEnabled || _contacts.Count == 0 ||
                !VFXValueBounds.Finite(elapsedSeconds) || elapsedSeconds <= 0f) return;
            _sampling = true;
            try
            {
                _sample.AddRange(_contacts.Keys);
                foreach (var interactor in _sample)
                {
                    if (!isActiveAndEnabled) break;
                    if (interactor == null || !interactor.isActiveAndEnabled || !interactor.UsesContinuousRate ||
                        !_contacts.TryGetValue(interactor, out var contact) || !HasLiveOwner(interactor, contact)) continue;
                    interactor.ApplyValueTo(this, elapsedSeconds);
                }
            }
            finally
            {
                _sample.Clear();
                _sampling = false;
            }
        }
    }
}

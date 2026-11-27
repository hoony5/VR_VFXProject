using System.Collections.Generic;
using UnityEngine;

namespace Salmeun.VFX
{
    public sealed class VFXColliderProxy : MonoBehaviour
    {
        private const float StayThrottleInterval = 0.1f;

        [SerializeField] private VFXColliderEvent _colliderEvent;
        [SerializeField] private VFXTraits _traits;
        [SerializeField] private string interactionTag;
        [SerializeField] private BoxCollider interactCollider;
        [SerializeField] private Vector3 sizeOffset;
        [SerializeField] private TriggerReceiveType triggerReceiveType;

        private struct ContactState
        {
            public int Count;
            public int LastFrame;
            public float NextTriggerTime;
        }
        private readonly Dictionary<Component, VFXInteractor> _contacts = new();
        private readonly Dictionary<VFXInteractor, ContactState> _interactors = new();
        private readonly List<Component> _stale = new();
        private VFXTraits _activeTraits;
        private VFXColliderEvent _activeEvent;
        private bool _clearing;

        public int ContactCount => _contacts.Count;
        public int InteractorCount => _interactors.Count;
        private bool CanReceive => !_clearing && isActiveAndEnabled && _colliderEvent != null &&
            _colliderEvent.isActiveAndEnabled && !_colliderEvent.sleepOn &&
            _traits != null && _traits.isActiveAndEnabled;

        internal bool HasLiveInteractor(VFXTraits traits, VFXInteractor interactor)
        {
            if (!CanReceive || _activeTraits != traits || _activeTraits != _traits ||
                _activeEvent != _colliderEvent || interactor == null || !_interactors.ContainsKey(interactor))
                return false;
            // A collider can be disabled after Update but before the shared
            // rate sample. At least one source must still be live.
            foreach (var pair in _contacts)
                if (pair.Value == interactor && pair.Key != null && pair.Key.gameObject.activeInHierarchy &&
                    ((pair.Key is VFXRayCast ray && ray.isActiveAndEnabled && triggerReceiveType == TriggerReceiveType.Raycast) ||
                     (pair.Key is Collider collider && collider.enabled && triggerReceiveType == TriggerReceiveType.NormalTrigger)))
                    return true;
            return false;
        }

        private void ReconcileBinding()
        {
            if (_contacts.Count != 0 && (_activeTraits != _traits || _activeEvent != _colliderEvent))
                ClearContacts();
        }

        private void FixedUpdate()
        {
            if (interactCollider == null || triggerReceiveType == TriggerReceiveType.Ignore) return;
            var size = Vector3.Max(Vector3.zero, transform.localScale + sizeOffset);
            if (interactCollider.size != size) interactCollider.size = size;
        }

        private bool TryResolve(Component source, out VFXInteractor interactor)
        {
            interactor = null;
            if (!CanReceive || source == null || !source.gameObject.activeInHierarchy) return false;
            if (!string.IsNullOrEmpty(interactionTag) && !source.CompareTag(interactionTag)) return false;
            if (source is VFXRayCast ray)
            {
                if (!ray.isActiveAndEnabled || triggerReceiveType != TriggerReceiveType.Raycast) return false;
            }
            else if (source is Collider collider)
            {
                if (!collider.enabled || triggerReceiveType != TriggerReceiveType.NormalTrigger) return false;
            }
            else return false;
            interactor = source.GetComponentInParent<VFXInteractor>();
            return interactor != null && interactor.isActiveAndEnabled;
        }

        private bool Enter(Component source)
        {
            ReconcileBinding();
            if (!TryResolve(source, out var interactor)) return false;
            if (_contacts.TryGetValue(source, out var previous))
            {
                if (previous == interactor) return true;
                Exit(source);
                if (!TryResolve(source, out interactor)) return false;
                if (_contacts.ContainsKey(source)) return _contacts[source] == interactor;
            }
            var first = _contacts.Count == 0;
            if (first) { _activeTraits = _traits; _activeEvent = _colliderEvent; }
            _contacts.Add(source, interactor);
            var known = _interactors.TryGetValue(interactor, out var state);
            if (!known) state = new ContactState { LastFrame = -1 };
            state.Count++;
            _interactors[interactor] = state;
            if (first)
            {
                _activeEvent.ContactEntered(this);
            }
            if (!known && _contacts.ContainsKey(source) && _activeTraits != null)
                _activeTraits.AddContact(this, interactor);
            if (!known && _contacts.ContainsKey(source) && _activeEvent != null)
                _activeEvent.triggerEnterEvent?.Invoke(interactor);
            return HasLiveInteractor(_traits, interactor) && source != null && _contacts.ContainsKey(source);
        }

        private bool Stay(Component source, bool throttle)
        {
            if (!Enter(source)) { Exit(source); return false; }
            if (!_contacts.TryGetValue(source, out var interactor) ||
                !_interactors.TryGetValue(interactor, out var state)) return false;
            if (state.LastFrame == Time.frameCount ||
                (throttle && Time.time < state.NextTriggerTime)) return true;
            state.LastFrame = Time.frameCount;
            if (throttle) state.NextTriggerTime = Time.time + StayThrottleInterval;
            _interactors[interactor] = state;
            _activeEvent.ContactStayed(this);
            _activeTraits.ApplyLegacySample(interactor);
            if (HasLiveInteractor(_traits, interactor) && source != null && _contacts.ContainsKey(source))
                _activeEvent.triggerStayEvent?.Invoke(interactor);
            return HasLiveInteractor(_traits, interactor) && source != null && _contacts.ContainsKey(source);
        }

        private void Exit(Component source)
        {
            // Destroyed Unity objects are still valid managed dictionary keys.
            if (ReferenceEquals(source, null) || !_contacts.TryGetValue(source, out var interactor)) return;
            _contacts.Remove(source);
            var traits = _activeTraits;
            var events = _activeEvent;
            var lastForInteractor = false;
            if (_interactors.TryGetValue(interactor, out var state))
            {
                if (--state.Count == 0)
                {
                    _interactors.Remove(interactor);
                    lastForInteractor = true;
                }
                else _interactors[interactor] = state;
            }
            if (_contacts.Count == 0)
            {
                _activeTraits = null;
                _activeEvent = null;
                if (events != null) events.ContactExited(this);
            }
            if (lastForInteractor && traits != null) traits.RemoveContact(this, interactor);
            if (lastForInteractor && events != null) events.triggerExitEvent?.Invoke(interactor);
        }

        internal bool TryRayEnter(VFXRayCast rayCast) => Enter(rayCast);
        internal bool TryRayStay(VFXRayCast rayCast) => Stay(rayCast, false);
        public void RayEnter(VFXRayCast rayCast) => Enter(rayCast);
        public void RayStay(VFXRayCast rayCast) => Stay(rayCast, false);
        public void RayExit(VFXRayCast rayCast) => Exit(rayCast);

        private void OnTriggerEnter(Collider other) => Enter(other);
        private void OnTriggerStay(Collider other) => Stay(other, true);
        private void OnTriggerExit(Collider other) => Exit(other);

        private void Update()
        {
            ReconcileBinding();
            if (_contacts.Count == 0) return;
            _stale.Clear();
            foreach (var entry in _contacts)
                if (!TryResolve(entry.Key, out var current) || current != entry.Value)
                    _stale.Add(entry.Key);
            // Callbacks can disable this proxy; take the item out before
            // dispatch so nested teardown cannot invalidate enumeration.
            while (_stale.Count > 0)
            {
                var index = _stale.Count - 1;
                var source = _stale[index];
                _stale.RemoveAt(index);
                Exit(source);
            }
        }

        private void OnDisable() => ClearContacts();

        private void ClearContacts()
        {
            if (_clearing) return;
            _clearing = true;
            try
            {
                _stale.Clear();
                foreach (var source in _contacts.Keys) _stale.Add(source);
                while (_stale.Count > 0)
                {
                    var index = _stale.Count - 1;
                    var source = _stale[index];
                    _stale.RemoveAt(index);
                    Exit(source);
                }
            }
            finally { _clearing = false; }
        }
    }
}

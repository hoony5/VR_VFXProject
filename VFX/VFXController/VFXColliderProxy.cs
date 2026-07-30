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

        private VFXInteractor _interactor;
        private float _lastStayTime;

        private void FixedUpdate()
        {
            if (!interactCollider || triggerReceiveType is TriggerReceiveType.Ignore) return;
            interactCollider.size = transform.localScale + sizeOffset;
        }

        public void RayEnter(VFXRayCast rayCast)
        {
            if (_colliderEvent.sleepOn || triggerReceiveType is TriggerReceiveType.Ignore or TriggerReceiveType.NormalTrigger) return;
            if (!rayCast.CompareTag(interactionTag)) return;
            _colliderEvent.RecognizeHitEnter();

            if (_interactor is not null) return;
            if (!rayCast.TryGetComponent(out VFXInteractor interactor)) return;

            _interactor = interactor;
            _colliderEvent.triggerEnterEvent?.Invoke(_interactor);
            _traits.ResetValue(false);
        }

        public void RayStay(VFXRayCast rayCast)
        {
            if (_colliderEvent.sleepOn || triggerReceiveType is TriggerReceiveType.Ignore or TriggerReceiveType.NormalTrigger) return;
            if (!rayCast.CompareTag(interactionTag)) return;
            _colliderEvent.RecognizeHitStay();

            if (!_interactor) return;
            _interactor.ApplyValueTo(_traits);
            _colliderEvent.triggerStayEvent?.Invoke(_interactor);
        }

        public void RayExit(VFXRayCast rayCast)
        {
            if (_colliderEvent.sleepOn || triggerReceiveType is TriggerReceiveType.Ignore or TriggerReceiveType.NormalTrigger) return;
            if (!rayCast.CompareTag(interactionTag)) return;
            _colliderEvent.triggerExitEvent?.Invoke(_interactor);
            _colliderEvent.RecognizeHitExit();

            if (!_interactor) return;

            _traits.ResetValue(true);
            _interactor = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_colliderEvent.sleepOn || triggerReceiveType is TriggerReceiveType.Ignore or TriggerReceiveType.Raycast) return;
            if (!other.CompareTag(interactionTag)) return;
            _colliderEvent.RecognizeHitEnter();

            if (_interactor)
            {
                _colliderEvent.triggerEnterEvent?.Invoke(_interactor);
                return;
            }

            var exist = other.TryGetComponent(out VFXInteractor interactor);
            _traits.ResetValue(!exist);

            if (!exist) return;
            _interactor = interactor;
        }

        private void OnTriggerStay(Collider other)
        {
            if (_colliderEvent.sleepOn || triggerReceiveType is TriggerReceiveType.Ignore or TriggerReceiveType.Raycast) return;
            if (!other.CompareTag(interactionTag)) return;

            if (Time.time < _lastStayTime + StayThrottleInterval) return;
            _lastStayTime = Time.time;

            _colliderEvent.RecognizeHitStay();

            if (!_interactor) return;
            _interactor.ApplyValueTo(_traits);
            _colliderEvent.triggerStayEvent?.Invoke(_interactor);
        }

        private void OnTriggerExit(Collider other)
        {
            if (_colliderEvent.sleepOn || triggerReceiveType is TriggerReceiveType.Ignore or TriggerReceiveType.Raycast) return;
            if (!other.CompareTag(interactionTag)) return;
            _colliderEvent.triggerExitEvent?.Invoke(_interactor);
            _colliderEvent.RecognizeHitExit();

            if (!_interactor) return;

            _traits.ResetValue(true);
            _interactor = null;
        }
    }
}

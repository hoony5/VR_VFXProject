using UnityEngine;

namespace Salmeun.VFX
{
    // A single synchronous ray did not benefit from scheduling a job and
    // immediately completing it. Keep the nearest-hit/occlusion contract.
    public sealed class VFXRayCast : MonoBehaviour
    {
        public bool debugOn;
        public Transform start;
        public float distance = 10f;
        public LayerMask interactionlayer;
        private VFXColliderProxy _receiver;

        private void Update()
        {
            VFXColliderProxy next = null;
            if (start != null && start.gameObject.activeInHierarchy &&
                distance > 0f && !float.IsInfinity(distance) && !float.IsNaN(distance))
            {
                var origin = start.position;
                var direction = start.forward;
                if (debugOn) Debug.DrawRay(origin, direction * distance, Color.red);
                if (Physics.Raycast(origin, direction, out var hit, distance, interactionlayer,
                    QueryTriggerInteraction.UseGlobal) && hit.collider != null)
                    next = hit.collider.GetComponentInParent<VFXColliderProxy>();
            }
            if (_receiver != next || _receiver == null)
                Release();
            if (!isActiveAndEnabled || next == null) return;
            if (_receiver == null)
            {
                if (!next.TryRayEnter(this)) return;
                if (!isActiveAndEnabled || next == null)
                {
                    if (next != null) next.RayExit(this);
                    return;
                }
                _receiver = next;
            }
            if (!_receiver.TryRayStay(this)) Release();
        }

        private void Release()
        {
            var previous = _receiver;
            _receiver = null;
            if (previous != null) previous.RayExit(this);
        }

        private void OnDisable() => Release();
    }
}

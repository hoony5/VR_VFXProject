using UnityEngine;

namespace Salmeun.VFX
{
    public sealed class VFXGizmo : MonoBehaviour
    {
#if UNITY_EDITOR
        public bool turnOn;
        [Space(5)] public bool useScalar;
        [Range(1, 100)] public float scalar;
        [Space(15)] public Color gizmoColor;
        [Space(5), Range(0, 1)] public float sidesAlpha;

        private void OnDrawGizmos()
        {
            if (!turnOn) return;

            var position = transform.position;
            var size = useScalar ? Vector3.one * scalar : transform.localScale;

            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, sidesAlpha);
            Gizmos.DrawCube(position, size);
            Gizmos.color = gizmoColor;
            Gizmos.DrawWireCube(position, size);
        }
#endif
    }
}

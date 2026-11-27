using UnityEngine;
using UnityEngine.VFX;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX
{
    [AddComponentMenu("VFX/Property Binders/Scale Binder")]
    [VFXBinder("Transform/Scale")]
    public sealed class VFXCustomScaleBinder : VFXBinderBase
    {
        public string Property
        {
            get => m_Property?.ToString() ?? string.Empty;
            set
            {
                m_Property = value;
                UpdateSubProperties();
            }
        }

        [VFXPropertyBinding("UnityEditor.VFX.Position", "UnityEngine.Vector3"), SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("m_Parameter")]
        protected ExposedProperty m_Property = "Transform";

        public Transform Target;

        private ExposedProperty _scale;

        protected override void OnEnable()
        {
            base.OnEnable();
            UpdateSubProperties();
        }

        private void OnValidate() => UpdateSubProperties();

        private void UpdateSubProperties() => _scale = m_Property;

        public override bool IsValid(VisualEffect component)
            => Target != null && component != null && _scale != null && component.HasVector3((int)_scale);

        public override void UpdateBinding(VisualEffect component)
        {
            if (IsValid(component)) component.SetVector3((int)_scale, Target.localScale);
        }

        public override string ToString()
            => $"Scale : '{m_Property}' -> {(Target == null ? "(null)" : Target.name)}";
    }
}

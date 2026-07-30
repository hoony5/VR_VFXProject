using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

namespace Salmeun.VFX
{
    public sealed class VFXInteractValueContainer : MonoBehaviour
    {
        public VisualEffect vfx;
        [SerializeField] private VFXProgressScenario vfxProgressScenario;
        [SerializeField] public string scenarioKey;
        [NonSerialized] public bool loadSuccess;

        [SerializeField] public List<VFXInteractValue> interactItems = new();
    }
}

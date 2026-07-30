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

        public string[] InteractValueKeys => _interactValueKeys;
        private string[] _interactValueKeys = Array.Empty<string>();

        [SerializeField] public List<VFXInteractValue> interactItems = new();
        private readonly Dictionary<string, VFXInteractValue> _scenarioItemsDict = new();

        private void OnEnable() => Init();

        private void OnDestroy() => _scenarioItemsDict.Clear();

        private void Init()
        {
            var length = interactItems.Count;
            _interactValueKeys = new string[length];
            _scenarioItemsDict.Clear();

            for (var index = 0; index < length; index++)
            {
                var item = interactItems[index];
                _interactValueKeys[index] = item.displayName;
                _scenarioItemsDict.TryAdd(_interactValueKeys[index], item);
            }
        }

        public bool TryGetValue(string propertyName, out VFXInteractValue item)
            => _scenarioItemsDict.TryGetValue(propertyName, out item);
    }
}

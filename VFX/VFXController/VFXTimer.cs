using UnityEngine;
using UnityEngine.Events;

namespace Salmeun.VFX
{
    public sealed class VFXTimer : MonoBehaviour
    {
        [SerializeField] private VFXController vfxController;
        [SerializeField] private VFXProgressScenario[] _vfxProgressScenarios;
        [SerializeField] private VFXTimeTable _vfxTimeTable = new();
        [SerializeField] private int currentSeconds;

        private int _timeOffset;
        public bool isStart;
        public UnityEvent<int> onStartVFX;
        public UnityEvent<int> onStopVFX;

        private void Update() => ReadScenarios();

        private void ReadScenarios()
        {
            if (isStart)
            {
                isStart = false;
                _timeOffset = vfxController.GetProgressTime().Seconds;
            }

            if (!vfxController.IsPlaying()) return;

            UpdateScenario();
            currentSeconds = vfxController.GetProgressTime().Seconds - _timeOffset;
        }

        private void UpdateScenario()
        {
            if (_vfxProgressScenarios is null) return;

            foreach (var scenario in _vfxProgressScenarios)
            {
                if (!scenario.gameObject.activeInHierarchy) continue;

                if (scenario.currentIndex == scenario.progressItems.Count - 1)
                {
                    scenario.isStart = false;
                    scenario.isEnd = true;
                    return;
                }

                if (!_vfxTimeTable.TryGetValue(currentSeconds, out var @event))
                    return;

                if (currentSeconds < @event.thresholdSeconds) return;

                if (!scenario.isStart)
                {
                    scenario.isStart = true;
                    scenario.isEnd = false;
                }

                scenario.currentIndex++;
            }
        }

        private void OnDisable()
        {
            currentSeconds = 0;
            isStart = false;
        }
    }
}

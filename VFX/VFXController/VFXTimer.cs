using System;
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

        private const int MaxCatchUpPerScenario = 64;
        private int _timeOffset;
        private ulong _runRevision;
        private bool _running;
        public bool isStart;
        public UnityEvent<int> onStartVFX;
        public UnityEvent<int> onStopVFX;
        public int CurrentSeconds => currentSeconds;

        internal void BeginRun(int offset)
        {
            _runRevision++;
            _timeOffset = offset;
            currentSeconds = 0;
            isStart = false;
            _vfxTimeTable ??= new VFXTimeTable();
            _vfxTimeTable.Init();
            foreach (var scenario in _vfxProgressScenarios ?? Array.Empty<VFXProgressScenario>())
                if (scenario != null) scenario.ResetProgress();
            _running = true;
        }

        internal void EndRun()
        {
            _runRevision++;
            _running = false;
            isStart = false;
            foreach (var scenario in _vfxProgressScenarios ?? Array.Empty<VFXProgressScenario>())
                if (scenario != null) scenario.StopProgress();
        }

        private void Update()
        {
            if (vfxController == null || !vfxController.IsPlaying())
            {
                if (_running || isStart) EndRun();
                return;
            }
            var elapsed = VFXModel.WholeSeconds(vfxController.GetProgressTime());
            if (isStart) BeginRun(elapsed);
            if (!_running) return;
            currentSeconds = Math.Max(0, elapsed - _timeOffset);
            var due = _vfxTimeTable.DueCount(currentSeconds);
            var revision = _runRevision;
            foreach (var scenario in _vfxProgressScenarios ?? Array.Empty<VFXProgressScenario>())
            {
                if (scenario == null || !scenario.isActiveAndEnabled) continue;
                for (var i = 0; i < MaxCatchUpPerScenario; i++)
                {
                    if (!_running || revision != _runRevision || !isActiveAndEnabled ||
                        vfxController == null || !vfxController.IsPlaying()) return;
                    if (scenario == null || !scenario.Advance(due)) break;
                }
            }
        }

        private void OnDisable()
        {
            EndRun();
            currentSeconds = 0;
        }
    }
}

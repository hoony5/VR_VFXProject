using System;
using System.Collections.Generic;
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
        private VFXController _runOwner;
        private readonly List<VFXProgressScenario> _runScenarios = new();
        public bool isStart;
        public UnityEvent<int> onStartVFX;
        public UnityEvent<int> onStopVFX;
        public int CurrentSeconds => currentSeconds;

        internal bool BeginRun(VFXController owner, int offset)
        {
            if (!isActiveAndEnabled || owner == null || !owner.isActiveAndEnabled ||
                owner != vfxController || !owner.IsPlaying()) return false;
            EndRun();
            _runRevision++;
            _timeOffset = Math.Max(0, offset);
            currentSeconds = 0;
            isStart = false;
            _vfxTimeTable ??= new VFXTimeTable();
            _vfxTimeTable.Init();
            foreach (var scenario in _vfxProgressScenarios ?? Array.Empty<VFXProgressScenario>())
            {
                if (scenario == null || scenario.vfxTraits == null ||
                    scenario.vfxTraits.controller != owner || _runScenarios.Contains(scenario)) continue;
                _runScenarios.Add(scenario);
                scenario.ResetProgress();
            }
            _runOwner = owner;
            _running = true;
            return true;
        }

        internal void EndRun(VFXController owner)
        {
            if (owner != null && _runOwner == owner) EndRun();
        }

        private void EndRun()
        {
            _runRevision++;
            _running = false;
            _runOwner = null;
            isStart = false;
            foreach (var scenario in _runScenarios)
                if (scenario != null) scenario.StopProgress();
            _runScenarios.Clear();
        }

        private void Update()
        {
            if (vfxController == null || !vfxController.isActiveAndEnabled ||
                !vfxController.IsPlaying() || (_running && _runOwner != vfxController))
            {
                if (_running || isStart) EndRun();
                return;
            }
            var elapsed = VFXModel.WholeSeconds(vfxController.GetProgressTime());
            if (isStart && !BeginRun(vfxController, elapsed)) return;
            AdvanceRun(elapsed);
        }

        // Separate time acquisition from authored step processing. This
        // also allows deterministic consumer fixtures without wall-clock waits.
        internal void AdvanceRun(int elapsed)
        {
            if (!_running || !isActiveAndEnabled || _runOwner == null ||
                !_runOwner.isActiveAndEnabled || _runOwner != vfxController || !_runOwner.IsPlaying()) return;
            currentSeconds = Math.Max(0, Math.Max(0, elapsed) - _timeOffset);
            var due = _vfxTimeTable.DueCount(currentSeconds);
            var revision = _runRevision;
            for (var index = 0; index < _runScenarios.Count; index++)
            {
                var scenario = _runScenarios[index];
                if (scenario == null || !scenario.isActiveAndEnabled) continue;
                for (var i = 0; i < MaxCatchUpPerScenario; i++)
                {
                    if (!_running || revision != _runRevision || !isActiveAndEnabled ||
                        _runOwner == null || !_runOwner.isActiveAndEnabled ||
                        _runOwner != vfxController || !_runOwner.IsPlaying()) return;
                    if (scenario == null || scenario.vfxTraits == null ||
                        scenario.vfxTraits.controller != _runOwner || !scenario.Advance(due)) break;
                }
                // Advance may synchronously stop or replace the run.
                if (revision != _runRevision) return;
            }
        }

        private void OnDisable()
        {
            EndRun();
            currentSeconds = 0;
        }
    }
}

using System;
using UnityEngine;

namespace Salmeun.Coroutine
{
    // DateTime 기반 실시간 대기 — Time.timeScale 영향을 받지 않음
    public sealed class WaitSeconds : CustomYieldInstruction
    {
        private float _seconds;
        private long _endTicks;

        public WaitSeconds(float seconds)
        {
            _seconds = Mathf.Max(seconds, 0.0001f);
            UpdateTimer();
        }

        public WaitSeconds Reuse(float seconds)
        {
            _seconds = Mathf.Max(seconds, 0.0001f);
            UpdateTimer();
            return this;
        }

        public override bool keepWaiting => DateTime.Now.Ticks < _endTicks;

        private void UpdateTimer()
        {
            _endTicks = DateTime.Now.Ticks + (long)(TimeSpan.TicksPerSecond * _seconds);
        }
    }
}

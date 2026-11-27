using System;
using System.Diagnostics;
using UnityEngine;

namespace Salmeun.Coroutine
{
    // Monotonic real-time wait, independent of Time.timeScale and wall-clock changes.
    public sealed class WaitSeconds : CustomYieldInstruction
    {
        private float _seconds;
        private long _startTicks;

        public WaitSeconds(float seconds)
        {
            Reuse(seconds);
        }

        public WaitSeconds Reuse(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            _seconds = Mathf.Max(seconds, 0.0001f);
            _startTicks = Stopwatch.GetTimestamp();
            return this;
        }

        public override bool keepWaiting =>
            (double)(Stopwatch.GetTimestamp() - _startTicks) / Stopwatch.Frequency < _seconds;
    }
}

using System;
using System.Diagnostics;
using UnityEngine;

namespace Salmeun.VFX
{
    public sealed class VFXModel : MonoBehaviour
    {
        public bool isPlaying;

        public bool isHitEnter;
        public bool isHitStay;
        public bool isHitExit;

        private long _startTimestamp;
        private bool _timerRunning;

        public void StartTimer()
        {
            _startTimestamp = Stopwatch.GetTimestamp();
            _timerRunning = true;
        }

        public void StopTimer()
        {
            _startTimestamp = 0;
            _timerRunning = false;
        }

        public TimeSpan GetCurrentTime()
        {
            if (!_timerRunning) return TimeSpan.Zero;
            var elapsed = Stopwatch.GetTimestamp() - _startTimestamp;
            return TimeSpan.FromSeconds((double)elapsed / Stopwatch.Frequency);
        }

        public static int WholeSeconds(TimeSpan time) =>
            (int)Math.Max(0d, Math.Min(int.MaxValue, time.TotalSeconds));
    }
}

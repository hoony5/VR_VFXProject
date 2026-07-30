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

        public void StartTimer()
        {
            _startTimestamp = Stopwatch.GetTimestamp();
        }

        public void StopTimer()
        {
            _startTimestamp = 0;
        }

        public TimeSpan GetCurrentTime()
        {
            if (_startTimestamp == 0) return TimeSpan.Zero;
            var elapsed = Stopwatch.GetTimestamp() - _startTimestamp;
            return TimeSpan.FromSeconds((double)elapsed / Stopwatch.Frequency);
        }
    }
}

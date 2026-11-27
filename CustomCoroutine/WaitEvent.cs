using System;
using UnityEngine;

namespace Salmeun.Coroutine
{
    // 조건부 대기 — predicate를 재사용하면 allocation-free
    public sealed class WaitEvent : CustomYieldInstruction
    {
        private Func<bool> _predicate;
        private bool _stay;
        private bool _useUntil;

        public WaitEvent()
        {
        }

        public WaitEvent(Func<bool> predicate)
        {
            _predicate = predicate ?? throw new ArgumentNullException(nameof(predicate));
            _useUntil = true;
        }

        // 캡처 없는 static/메서드 그룹 predicate를 쓰면 무할당 재사용 가능
        public WaitEvent WaitWhile(Func<bool> predicate)
        {
            _predicate = predicate ?? throw new ArgumentNullException(nameof(predicate));
            _useUntil = false;
            _stay = false;
            return this;
        }

        public WaitEvent WaitUntil(Func<bool> predicate)
        {
            _predicate = predicate ?? throw new ArgumentNullException(nameof(predicate));
            _useUntil = true;
            _stay = false;
            return this;
        }

        public void Reset()
        {
            _stay = false;
            _useUntil = false;
            _predicate = null;
        }

        public override bool keepWaiting
        {
            get
            {
                if (_predicate == null) return false;

                bool conditionMet = _useUntil ? _predicate() : !_predicate();

                if (!conditionMet)
                {
                    _stay = true;
                    return true;
                }

                // 조건 충족 후 1프레임 유지 → 다음 프레임에 해제
                if (_stay)
                {
                    _stay = false;
                    return true;
                }

                return false;
            }
        }
    }
}

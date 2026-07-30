using System.Collections;

namespace Salmeun.Coroutine
{
    internal sealed class CustomCoroutineInternal
    {
        public IEnumerator Routine { get; private set; }
        public CustomCoroutineToken Token { get; private set; }

        // null-yield 프레임 스킵 토글 — 코루틴 인스턴스별 독립 상태
        public bool IsReturnNull { get; set; }

        public void Init(IEnumerator routine, CustomCoroutineToken token)
        {
            Routine = routine;
            Token = token;
            IsReturnNull = false;
        }

        public void Clear()
        {
            Routine = null;
            Token = null;
            IsReturnNull = false;
        }
    }
}

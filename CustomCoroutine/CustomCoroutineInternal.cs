using System.Collections;

namespace Salmeun.Coroutine
{
    internal sealed class CustomCoroutineInternal
    {
        public IEnumerator Routine { get; }
        public CustomCoroutineToken Token { get; private set; }

        // null-yield 프레임 스킵 토글 — 코루틴 인스턴스별 독립 상태
        public bool IsReturnNull { get; set; }

        public CustomCoroutineInternal(IEnumerator routine, CustomCoroutineToken token)
        {
            Routine = routine;
            Token = token;
        }

        public void SetToken(CustomCoroutineToken token)
        {
            Token = token;
        }
    }
}

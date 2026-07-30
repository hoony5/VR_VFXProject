using System.Collections;
using UnityEngine;

namespace Salmeun.Coroutine
{
    public sealed class CustomCoroutineTest : MonoBehaviour
    {
        [SerializeField] private bool keepGoing;

        private readonly CustomCoroutine _coroutine = new();

        [ContextMenu("Test StartCoroutine")]
        private void TestStartCoroutine()
        {
            _coroutine.StartCoroutine(HypeBoy(), new CustomCoroutineToken());
        }

        [ContextMenu("Set Token")]
        private void TestSetToken()
        {
            _coroutine.SetToken(0, new CustomCoroutineToken { KeepGoing = keepGoing });
        }

        private void Update()
        {
            _coroutine.Update();
        }

        private IEnumerator HypeBoy()
        {
            while (true)
            {
                Debug.Log("1");
                yield return Ditto();
                Debug.Log("4");
            }
        }

        private IEnumerator Ditto()
        {
            yield return 1;
            Debug.Log("2");
            yield return null;
            Debug.Log("3");
        }
    }
}

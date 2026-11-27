using System.Collections.Generic;
using UnityEngine;

namespace Salmeun.VFX
{
    public sealed class VFXProgressScenario : MonoBehaviour
    {
        public VFXTraits vfxTraits;
        public int currentIndex = -1;
        public bool isStart;
        public bool isEnd;
        public List<VFXProgressItem> progressItems = new();

        public void Apply(int current)
        {
            if (vfxTraits == null || progressItems == null || current < 0 || current >= progressItems.Count) return;
            progressItems[current]?.ApplyValues(vfxTraits);
        }

        public void ResetProgress()
        {
            currentIndex = -1;
            isStart = false;
            isEnd = false;
        }

        public void StopProgress() => isStart = false;

        // A timetable entry applies exactly one authored item. No additive
        // mutation or SendEvent repeats merely because another frame passed.
        public bool Advance(int dueCount)
        {
            var count = progressItems?.Count ?? 0;
            if (currentIndex < -1 || count == 0 || currentIndex >= count - 1)
            {
                isStart = false;
                isEnd = true;
                return false;
            }
            if (!isActiveAndEnabled || vfxTraits == null || !vfxTraits.isActiveAndEnabled ||
                vfxTraits.controller == null || !vfxTraits.controller.isActiveAndEnabled ||
                currentIndex + 1 >= dueCount) return false;
            currentIndex++;
            isEnd = currentIndex == count - 1;
            isStart = !isEnd;
            Apply(currentIndex);
            return true;
        }
    }
}

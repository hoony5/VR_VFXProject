using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Salmeun.VFX.Fire;
using UnityEngine;
using UnityEngine.Events;
using Object = UnityEngine.Object;

namespace Salmeun.VFX.Tests
{
    public sealed class VFXContractTests
    {
        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        [Test]
        public void ClockUsesTotalSecondsAndSaturates()
        {
            Assert.AreEqual(59, VFXModel.WholeSeconds(TimeSpan.FromSeconds(59.9)));
            Assert.AreEqual(60, VFXModel.WholeSeconds(TimeSpan.FromSeconds(60.9)));
            Assert.AreEqual(125, VFXModel.WholeSeconds(TimeSpan.FromSeconds(125)));
            Assert.AreEqual(0, VFXModel.WholeSeconds(TimeSpan.FromSeconds(-2)));
            Assert.AreEqual(int.MaxValue, VFXModel.WholeSeconds(TimeSpan.MaxValue));
        }

        [Test]
        public void TimetableSortsAndDeduplicatesEnabledSeconds()
        {
            var table = new VFXTimeTable
            {
                todoArray = new[]
                {
                    new VFXTimeTableItem { thresholdSeconds = 120 },
                    new VFXTimeTableItem { thresholdSeconds = 60, ignoreOn = true },
                    new VFXTimeTableItem { thresholdSeconds = 0 },
                    new VFXTimeTableItem { thresholdSeconds = 60 },
                    new VFXTimeTableItem { thresholdSeconds = 60 },
                    new VFXTimeTableItem { thresholdSeconds = -1 },
                    null
                }
            };
            Assert.AreEqual(0, table.DueCount(-1));
            Assert.AreEqual(1, table.DueCount(59));
            Assert.AreEqual(2, table.DueCount(60));
            Assert.AreEqual(3, table.DueCount(125));
            Assert.IsTrue(table.TryGetValue(60, out var item));
            Assert.IsFalse(item.ignoreOn);
            table.todoArray = Array.Empty<VFXTimeTableItem>();
            Assert.AreEqual(3, table.DueCount(125), "active run keeps the authored schedule snapshot");
            table.Init();
            Assert.AreEqual(0, table.DueCount(125));
        }

        [Test]
        public void FinalScenarioItemAppliesOnceAndIndependentScenarioCatchesUp()
        {
            var host = new GameObject("scenario");
            try
            {
                var traits = host.AddComponent<VFXFireTraits>();
                traits.controller = host.AddComponent<VFXController>();
                var first = host.AddComponent<VFXProgressScenario>();
                var second = host.AddComponent<VFXProgressScenario>();
                first.vfxTraits = second.vfxTraits = traits;
                VFXProgressItem Item(float amount) => new()
                {
                    interactValues = new List<VFXInteractValue>
                    {
                        new VFXInteractValue
                        {
                            propertyType = VFXPropertyType.Vector3,
                            vfxValue = new VFXVector3("Scale", new Vector3(amount, 0, 0)),
                            deltaSpeed = 1,
                            axis = Axis.X,
                            isScale = true,
                            vfxZone = host.transform
                        }
                    }
                };
                first.progressItems.Add(Item(2));
                first.progressItems.Add(Item(-1));
                second.progressItems.Add(Item(3));
                first.ResetProgress();
                second.ResetProgress();
                Assert.IsTrue(first.Advance(2));
                Assert.AreEqual(0, first.currentIndex);
                Assert.AreEqual(3f, host.transform.localScale.x);
                Assert.IsTrue(first.Advance(2));
                Assert.AreEqual(2f, host.transform.localScale.x);
                Assert.IsTrue(first.isEnd);
                Assert.IsFalse(first.Advance(2));
                Assert.IsTrue(second.Advance(2));
                Assert.AreEqual(5f, host.transform.localScale.x);
                Assert.IsFalse(second.Advance(3));
                first.ResetProgress();
                Assert.AreEqual(-1, first.currentIndex);
                Assert.IsFalse(first.isEnd);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void TypedIndexRejectsDuplicatesAndRefreshesAfterArrayReplacement()
        {
            var host = new GameObject("values");
            try
            {
                var container = host.AddComponent<VFXValueContainer>();
                var first = new VFXFloatInfo("Power", 2f);
                container.propertyValues = new VFXValueInfo[] { first };
                Assert.IsTrue(container.TryGetFloat("Power", out var found));
                Assert.AreSame(first, found);
                Assert.IsFalse(container.TryGetInt("Power", out _));
                Assert.IsFalse(container.TryGetFloat(null, out _));
                container.propertyValues = new VFXValueInfo[] { first, new VFXIntInfo("Power", 3) };
                Assert.IsFalse(container.RebuildIndex());
                Assert.IsFalse(container.TryGetFloat("Power", out _));
                container.propertyValues = new VFXValueInfo[] { new VFXIntInfo("Power", 3) };
                Assert.IsTrue(container.TryGetInt("Power", out _));
                Assert.IsFalse(container.TryGetFloat("Power", out _));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void ContainerCannotBindTwoLiveEffects()
        {
            var host = new GameObject("values");
            var other = new GameObject("other effect");
            try
            {
                var container = host.AddComponent<VFXValueContainer>();
                var first = host.AddComponent<UnityEngine.VFX.VisualEffect>();
                var second = other.AddComponent<UnityEngine.VFX.VisualEffect>();
                Assert.IsTrue(container.TryBindTarget(first));
                Assert.IsTrue(container.TryBindTarget(first));
                Assert.IsFalse(container.TryBindTarget(second));
                Assert.AreSame(first, container.BoundEffect);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void EventAliasRemainsStableAfterChangingCurrentEvent()
        {
            var host = new GameObject("events");
            try
            {
                var container = host.AddComponent<VFXValueContainer>();
                var info = new VFXStringInfo("start-event");
                info.displayName = "logical-event";
                info.SaveStartValue("actual-start");
                info.Reset();
                container.propertyValues = new VFXValueInfo[] { info };
                Assert.IsTrue(container.TryGetString("logical-event", out var found));
                Assert.AreSame(info, found);
                Assert.IsFalse(container.TryGetString("actual-start", out _));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void NumericBoundsSaturateWithoutOverflow()
        {
            var number = new VFXIntInfo("Count", int.MaxValue - 1);
            number.AddValue(20);
            Assert.AreEqual(int.MaxValue, number.Value);
            number.Reset();
            Assert.AreEqual(int.MaxValue - 1, number.Value);
            var scalar = new VFXFloatInfo("Power", 4);
            scalar.AddValue(float.NaN);
            Assert.AreEqual(4f, scalar.Value);
            scalar.AddValue(float.MaxValue);
            Assert.AreEqual(float.MaxValue, scalar.Value);
        }

        [Test]
        public void SelectedVectorAxesClampIndependently()
        {
            var vector = new VFXVector3Info("Size", new Vector3(2, 3, 4))
            {
                min = Vector3.zero,
                max = new Vector3(5, 5, 5)
            };
            vector.AddXY(new Vector3(10, -1, 99));
            Assert.AreEqual(new Vector3(5, 2, 4), vector.Value);
            vector.AddYZ(new Vector3(99, float.NaN, 1));
            Assert.AreEqual(new Vector3(5, 2, 4), vector.Value, "invalid selected axis rejects the entire change");
        }

        [Test]
        public void TwoRayContactsDoNotResetEachOther_AndExitIsIdempotent()
        {
            var receiver = new GameObject("receiver");
            var sourceA = new GameObject("source A");
            var sourceB = new GameObject("source B");
            try
            {
                var model = receiver.AddComponent<VFXModel>();
                var controller = receiver.AddComponent<VFXController>();
                Set(controller, "model", model);
                var events = receiver.AddComponent<VFXColliderEvent>();
                Set(events, "vfxController", controller);
                var traits = receiver.AddComponent<VFXFireTraits>();
                var proxy = receiver.AddComponent<VFXColliderProxy>();
                Set(proxy, "_colliderEvent", events);
                Set(proxy, "_traits", traits);
                Set(proxy, "triggerReceiveType", TriggerReceiveType.Raycast);
                var a = sourceA.AddComponent<VFXRayCast>();
                var b = sourceB.AddComponent<VFXRayCast>();
                var ia = sourceA.AddComponent<VFXNozzleProxy>();
                var ib = sourceB.AddComponent<VFXNozzleProxy>();
                var entered = new List<VFXInteractor>();
                var exited = new List<VFXInteractor>();
                events.triggerEnterEvent = new UnityEvent<VFXInteractor>();
                events.triggerExitEvent = new UnityEvent<VFXInteractor>();
                events.triggerEnterEvent.AddListener(entered.Add);
                events.triggerExitEvent.AddListener(exited.Add);
                proxy.RayEnter(a);
                proxy.RayEnter(a);
                proxy.RayEnter(b);
                Assert.AreEqual(2, proxy.ContactCount);
                CollectionAssert.AreEqual(new VFXInteractor[] { ia, ib }, entered);
                proxy.RayExit(a);
                proxy.RayExit(a);
                Assert.AreEqual(1, proxy.ContactCount);
                Assert.IsTrue(model.isHitStay);
                Assert.IsFalse(model.isHitExit);
                proxy.RayExit(b);
                Assert.AreEqual(0, proxy.ContactCount);
                Assert.IsTrue(model.isHitExit);
                CollectionAssert.AreEqual(new VFXInteractor[] { ia, ib }, exited);
            }
            finally
            {
                Object.DestroyImmediate(receiver);
                Object.DestroyImmediate(sourceA);
                Object.DestroyImmediate(sourceB);
            }
        }
    }
}

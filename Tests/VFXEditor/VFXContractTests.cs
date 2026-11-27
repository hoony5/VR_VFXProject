using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Salmeun.VFX.Fire;
using UnityEngine;
using UnityEngine.Events;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Salmeun.VFX.Tests
{
    public sealed class VFXContractTests
    {
        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        [Test]
        public void TimerSnapshotsUniqueOwnedScenariosAndKeepsCatchUpBound()
        {
            var host = new GameObject("timer run");
            var foreign = new GameObject("foreign run");
            try
            {
                var model = host.AddComponent<VFXModel>();
                var controller = host.AddComponent<VFXController>();
                Set(controller, "model", model);
                var timer = host.AddComponent<VFXTimer>();
                Set(timer, "vfxController", controller);
                var traits = host.AddComponent<VFXFireTraits>();
                traits.controller = controller;
                var first = host.AddComponent<VFXProgressScenario>();
                first.vfxTraits = traits;
                var late = host.AddComponent<VFXProgressScenario>();
                late.vfxTraits = traits;
                var otherTraits = foreign.AddComponent<VFXFireTraits>();
                otherTraits.controller = foreign.AddComponent<VFXController>();
                var other = foreign.AddComponent<VFXProgressScenario>();
                other.vfxTraits = otherTraits;
                other.currentIndex = 7;
                var table = new VFXTimeTable { todoArray = new VFXTimeTableItem[80] };
                for (var i = 0; i < table.todoArray.Length; i++)
                {
                    table.todoArray[i] = new VFXTimeTableItem { thresholdSeconds = i };
                    first.progressItems.Add(new VFXProgressItem());
                    late.progressItems.Add(new VFXProgressItem());
                }
                Set(timer, "_vfxTimeTable", table);
                Set(timer, "_vfxProgressScenarios", new[] { first, first, other });
                var begin = typeof(VFXTimer).GetMethod("BeginRun", BindingFlags.Instance | BindingFlags.NonPublic);
                var advance = typeof(VFXTimer).GetMethod("AdvanceRun", BindingFlags.Instance | BindingFlags.NonPublic);
                var end = typeof(VFXTimer).GetMethod("EndRun", BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new[] { typeof(VFXController) }, null);
                model.isPlaying = true;
                Assert.IsTrue((bool)begin.Invoke(timer, new object[] { controller, 0 }));
                Assert.AreEqual(7, other.currentIndex, "unowned scenario must not be reset");
                Set(timer, "_vfxProgressScenarios", new[] { late });
                advance.Invoke(timer, new object[] { 120 });
                Assert.AreEqual(63, first.currentIndex, "duplicate entry cannot bypass the catch-up bound");
                Assert.IsTrue(first.isStart);
                Assert.AreEqual(-1, late.currentIndex, "edited array applies only to next run");
                end.Invoke(timer, new object[] { otherTraits.controller });
                Assert.IsTrue(first.isStart, "foreign controller cannot end the owned run");
                end.Invoke(timer, new object[] { controller });
                Assert.IsFalse(first.isStart, "end stops the captured scenario, not the edited array");
                Assert.IsTrue((bool)begin.Invoke(timer, new object[] { controller, 0 }));
                advance.Invoke(timer, new object[] { 120 });
                advance.Invoke(timer, new object[] { 120 });
                Assert.AreEqual(79, late.currentIndex);
                Assert.IsTrue(late.isEnd);
                timer.enabled = false;
                Assert.IsFalse((bool)begin.Invoke(timer, new object[] { controller, 0 }));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(foreign);
            }
        }

        [Test]
        public void PrefabRoundTripRetainsManagedReferencesAndLegacyMode()
        {
            var folderName = "__SalmeunVfxTests_" + Guid.NewGuid().ToString("N");
            var folder = "Assets/" + folderName;
            var path = folder + "/Bindings.prefab";
            var host = new GameObject("serialized binding fixture");
            GameObject instance = null;
            try
            {
                Assert.IsFalse(AssetDatabase.IsValidFolder(folder));
                Assert.IsNotEmpty(AssetDatabase.CreateFolder("Assets", folderName));
                var values = host.AddComponent<VFXValueContainer>();
                var interactions = host.AddComponent<VFXInteractValueContainer>();
                var nozzle = host.AddComponent<VFXNozzleProxy>();
                var effect = host.AddComponent<UnityEngine.VFX.VisualEffect>();
                var traits = host.AddComponent<VFXFireTraits>();
                traits.valueInfo = values;
                traits.localVFX = effect;
                interactions.vfx = effect;
                nozzle.damageMode = VFXDamageMode.PerSample;
                nozzle.damage = 2.5f;
                values.propertyValues = new VFXValueInfo[]
                {
                    new VFXFloatInfo("Power", 3f) { displayName = "Retained label" },
                    new VFXIntInfo("Count", 7),
                    new VFXStringInfo("StartEvent") { displayName = "event-alias" }
                };
                var item = VFXPropertySchema.CreateInteraction("Power", typeof(float));
                ((VFXFloat)item.vfxValue).value = -2f;
                item.deltaSpeed = 0.5f;
                item.displayName = "Custom interaction";
                interactions.interactItems.Add(item);
                Assert.IsNotNull(PrefabUtility.SaveAsPrefabAsset(host, path));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(saved);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(saved);
                var loaded = instance.GetComponent<VFXValueContainer>();
                Assert.IsTrue(loaded.RebuildIndex());
                Assert.IsTrue(loaded.TryGetFloat("Power", out var scalar));
                Assert.AreEqual(3f, scalar.Value);
                Assert.AreEqual("Retained label", scalar.displayName);
                Assert.IsTrue(loaded.TryGetInt("Count", out var integer));
                Assert.AreEqual(7, integer.Value);
                Assert.IsTrue(loaded.TryGetString("event-alias", out _));
                var loadedInteractions = instance.GetComponent<VFXInteractValueContainer>();
                var loadedItem = loadedInteractions.interactItems[0];
                Assert.IsTrue(loadedItem.HasValidBinding);
                Assert.AreEqual("Power", loadedItem.BindingName);
                Assert.AreEqual(-2f, ((VFXFloat)loadedItem.vfxValue).value);
                Assert.AreEqual(0.5f, loadedItem.deltaSpeed);
                Assert.AreEqual("Custom interaction", loadedItem.displayName);
                Assert.AreSame(instance.GetComponent<UnityEngine.VFX.VisualEffect>(), loadedInteractions.vfx);
                Assert.AreSame(loaded, instance.GetComponent<VFXFireTraits>().valueInfo);
                Assert.AreEqual(VFXDamageMode.PerSample, instance.GetComponent<VFXNozzleProxy>().damageMode);
                Assert.AreEqual(2.5f, instance.GetComponent<VFXNozzleProxy>().damage);
            }
            finally
            {
                if (instance != null) Object.DestroyImmediate(instance);
                Object.DestroyImmediate(host);
                if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
            }
        }

        [Test]
        public void UndoRedoRetainsTypedManagedReferenceIdentity()
        {
            var host = new GameObject("undo binding fixture");
            var container = host.AddComponent<VFXValueContainer>();
            try
            {
                container.propertyValues = new VFXValueInfo[] { new VFXFloatInfo("Power", 3f) };
                Undo.IncrementCurrentGroup();
                Undo.RecordObject(container, "Edit VFX binding fixture");
                container.propertyValues[0].displayName = "Edited label";
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.IsTrue(container.RebuildIndex());
                Assert.IsTrue(container.TryGetFloat("Power", out var value));
                Assert.AreEqual("Power", value.displayName);
                Assert.AreEqual(3f, value.Value);
                Undo.PerformRedo();
                Assert.IsTrue(container.RebuildIndex());
                Assert.IsTrue(container.TryGetFloat("Power", out value));
                Assert.AreEqual("Edited label", value.displayName);
                Assert.AreEqual(3f, value.Value);
            }
            finally
            {
                Undo.ClearUndo(container);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void MigrationPlanRetainsReferencesLabelsAndAliases()
        {
            var old = new VFXFloatInfo("Power", 5f) { displayName = "Authored label" };
            var alias = new VFXStringInfo("event-start") { displayName = "event-alias" };
            var existing = new VFXValueInfo[] { old, alias };
            var schema = new Dictionary<string, Type>
            {
                ["Power"] = typeof(float), ["Z"] = typeof(int), ["A"] = typeof(bool),
                ["Unsupported"] = typeof(Texture2D)
            };
            Assert.IsTrue(VFXControllerInitializer.TryPlanBindings(schema, existing, out var plan, out var reason), reason);
            Assert.AreEqual(4, plan.Length);
            Assert.AreSame(old, plan[0]);
            Assert.AreSame(alias, plan[1]);
            Assert.AreEqual("Authored label", old.displayName);
            Assert.AreEqual(5f, old.Value);
            Assert.AreEqual("A", plan[2].PropertyName);
            Assert.AreEqual("Z", plan[3].PropertyName);
            Assert.AreEqual(2, existing.Length);
        }

        [Test]
        public void MigrationBlocksRemovalTypeChangesAliasCollisionsAndDuplicates()
        {
            var old = new VFXFloatInfo("Power", 5f);
            var alias = new VFXStringInfo("event-start") { displayName = "event-alias" };
            var existing = new VFXValueInfo[] { old, alias };
            var schema = new Dictionary<string, Type>();
            Assert.IsFalse(VFXControllerInitializer.TryPlanBindings(schema, existing, out var plan, out _));
            Assert.IsNull(plan);
            schema["Power"] = typeof(int);
            Assert.IsFalse(VFXControllerInitializer.TryPlanBindings(schema, existing, out _, out _));
            schema["Power"] = typeof(float);
            schema["event-alias"] = typeof(bool);
            Assert.IsFalse(VFXControllerInitializer.TryPlanBindings(schema, existing, out _, out _));
            schema.Remove("event-alias");
            Assert.IsFalse(VFXControllerInitializer.TryPlanBindings(schema,
                new VFXValueInfo[] { old, old }, out _, out _));
            Assert.AreEqual(5f, old.Value);
            Assert.AreEqual("event-alias", alias.PropertyName);
        }

        [Test]
        public void AuthoringFactoryRejectsUnsupportedAndDuplicateBindings()
        {
            var items = new List<VFXInteractValue>();
            Assert.IsNull(VFXPropertySchema.CreateInteraction("Color", typeof(Color)));
            Assert.IsNull(VFXPropertySchema.CreateInteraction("Texture", typeof(Texture2D)));
            var item = VFXPropertySchema.CreateInteraction("Power", typeof(float));
            Assert.IsTrue(item.HasValidBinding);
            item.vfxValue.displayName = "Custom display";
            item.displayName = "Another label";
            Assert.AreEqual("Power", item.BindingName);
            Assert.IsTrue(VFXPropertySchema.TryAppendInteraction(items, item, out _));
            Assert.IsFalse(VFXPropertySchema.TryAppendInteraction(items,
                VFXPropertySchema.CreateInteraction("Power", typeof(float)), out _));
            Assert.AreSame(item, items[0]);
            Assert.AreEqual(1, items.Count);
            item.propertyType = VFXPropertyType.Int;
            Assert.IsFalse(item.HasValidBinding);
        }

        [Test]
        public void SerializedManagedReferenceEditsRetainConcreteTypes()
        {
            var host = new GameObject("authored values");
            try
            {
                var container = host.AddComponent<VFXValueContainer>();
                var info = new VFXFloatInfo("Power", 3f) { displayName = "Power label" };
                container.propertyValues = new VFXValueInfo[] { info };
                var serialized = new SerializedObject(container);
                var entry = serialized.FindProperty("propertyValues").GetArrayElementAtIndex(0);
                Assert.IsTrue(entry.managedReferenceValue is VFXFloatInfo);
                entry.FindPropertyRelative("displayName").stringValue = "Edited label";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.IsTrue(container.RebuildIndex());
                Assert.IsTrue(container.TryGetFloat("Power", out var actual));
                Assert.AreEqual("Edited label", actual.displayName);
                Assert.AreEqual(3f, actual.Value);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void FractionalIntegerRateRetainsTotalAcrossSamplingFrequencies(int frequency)
        {
            foreach (var sign in new[] { -1, 1 })
            {
                var remainder = 0d;
                var total = 0;
                for (var i = 0; i < frequency; i++)
                {
                    Assert.IsTrue(VFXRateMath.TryQuantize(sign * 7d / frequency, remainder, out var whole, out var next));
                    total += whole;
                    remainder = next;
                }
                Assert.AreEqual(sign * 7, total);
                Assert.That(remainder, Is.EqualTo(0d).Within(1e-8));
            }
            Assert.IsFalse(VFXRateMath.TryQuantize(double.NaN, 0d, out _, out _));
            Assert.IsTrue(VFXRateMath.TryQuantize(double.MaxValue, 0d, out var saturated, out _));
            Assert.AreEqual(int.MaxValue, saturated);
        }

        [Test]
        public void ContinuousScaleUsesSignedScalarWithoutVectorMagnitudeBias()
        {
            var host = new GameObject("rate scale");
            try
            {
                var traits = host.AddComponent<VFXFireTraits>();
                traits.controller = host.AddComponent<VFXController>();
                var item = new VFXInteractValue
                {
                    propertyType = VFXPropertyType.Vector3,
                    vfxValue = new VFXVector3("Scale", new Vector3(2f, 4f, 8f)),
                    axis = Axis.XY, isScale = true, vfxZone = host.transform, deltaSpeed = 1f
                };
                var remainder = 0d;
                Assert.IsTrue(item.ApplyContinuous(traits, -0.25d, ref remainder));
                Assert.AreEqual(new Vector3(0.5f, 0f, 1f), host.transform.localScale);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void ContactOwnershipSpansSeparateEventHostsAndSamplesRateOnce()
        {
            var target = new GameObject("shared target");
            var source = new GameObject("rate source");
            var other = new GameObject("other source");
            try
            {
                var model = target.AddComponent<VFXModel>();
                var controller = target.AddComponent<VFXController>();
                Set(controller, "model", model);
                var traits = target.AddComponent<RecordingTraits>();
                VFXColliderProxy Proxy(string name)
                {
                    var host = new GameObject(name);
                    host.transform.SetParent(target.transform);
                    var events = host.AddComponent<VFXColliderEvent>();
                    Set(events, "vfxController", controller);
                    var proxy = host.AddComponent<VFXColliderProxy>();
                    Set(proxy, "_colliderEvent", events);
                    Set(proxy, "_traits", traits);
                    Set(proxy, "triggerReceiveType", TriggerReceiveType.Raycast);
                    return proxy;
                }
                var a = Proxy("A");
                var b = Proxy("B");
                var ray = source.AddComponent<VFXRayCast>();
                var interactor = source.AddComponent<RecordingRateInteractor>();
                var otherRay = other.AddComponent<VFXRayCast>();
                var otherInteractor = other.AddComponent<RecordingRateInteractor>();
                var tick = typeof(VFXTraits).GetMethod("SampleContinuousContacts",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                a.RayEnter(ray);
                b.RayEnter(ray);
                b.RayEnter(otherRay);
                a.RayStay(ray);
                b.RayStay(ray);
                tick.Invoke(traits, new object[] { 0.25f });
                Assert.AreEqual(1, interactor.Samples);
                Assert.AreEqual(0.25f, interactor.Elapsed);
                Assert.AreEqual(1, otherInteractor.Samples);
                Assert.IsTrue(traits.IsReceivedFloat(1f));
                a.RayExit(ray);
                Assert.IsTrue(model.isHitStay && !model.isHitExit);
                Assert.IsTrue(traits.IsReceivedFloat(1f));
                b.RayExit(ray);
                tick.Invoke(traits, new object[] { 0.25f });
                Assert.AreEqual(1, interactor.Samples);
                Assert.AreEqual(2, otherInteractor.Samples);
                Assert.IsTrue(traits.IsReceivedFloat(1f));
                b.RayExit(otherRay);
                Assert.IsFalse(traits.IsReceivedFloat(1f));
                Assert.IsTrue(model.isHitExit && !model.isHitStay);
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(other);
            }
        }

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

    public sealed class RecordingTraits : VFXTraits { }

    public sealed class RecordingRateInteractor : VFXInteractor
    {
        public int Samples;
        public float Elapsed;
        public override bool UsesContinuousRate => true;
        public override void ApplyValueTo(VFXTraits traits) => Assert.Fail("Rate contact used the legacy path");
        public override void ApplyValueTo(VFXTraits traits, float elapsedSeconds)
        {
            Samples++;
            Elapsed += elapsedSeconds;
        }
    }
}

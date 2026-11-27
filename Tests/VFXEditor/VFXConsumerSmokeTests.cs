using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Salmeun.VFX.Fire;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.VFX;
using Object = UnityEngine.Object;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Salmeun.VFX.Tests
{
    // Explicit editor action, available only in test-enabled consumers.
    // Nothing is generated on import, domain reload, or test discovery.
    public static class VFXConsumerSmokeSetup
    {
        internal const string Folder = "Assets/SalmeunVfxSmoke";
        internal const string LoopGraph = Folder + "/Loop.vfx";
        internal const string TypedGraph = Folder + "/Typed.vfx";
        private const string PackageName = "com.salmeun.vfx";
        private const string VfxPackage = "com.unity.visualeffectgraph";
        private const string UrpTemplate = "Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRenderPipelineAsset.asset";

        [Serializable]
        private sealed class Receipt
        {
            public string package;
            public string sourceCommit;
            public string version;
        }

        internal static bool IsIsolatedConsumer(out string reason)
        {
            reason = "Use the separate revision-pinned consumer prepared by prepare_consumer_cli.py.";
            var project = Directory.GetParent(Application.dataPath);
            var bundle = project?.Parent;
            if (project == null || bundle == null || project.Name != "project") return false;
            var receiptPath = Path.Combine(bundle.FullName, "preflight.json");
            if (!File.Exists(receiptPath)) return false;
            var receipt = JsonUtility.FromJson<Receipt>(File.ReadAllText(receiptPath));
            var package = PackageInfo.FindForAssembly(typeof(VFXController).Assembly);
            if (receipt == null || receipt.package != PackageName ||
                string.IsNullOrWhiteSpace(receipt.sourceCommit) || package == null ||
                package.name != PackageName || package.version != receipt.version) return false;
            var expected = Path.GetFullPath(Path.Combine(bundle.FullName, "package", PackageName));
            var comparison = Application.platform == RuntimePlatform.WindowsEditor
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!string.Equals(Path.GetFullPath(package.resolvedPath), expected, comparison)) return false;
            reason = null;
            return true;
        }

        private static string GraphTemplatePath()
        {
            var package = PackageInfo.FindForAssetPath("Packages/" + VfxPackage + "/package.json");
            if (package == null || package.name != VfxPackage || package.version != "17.7.0")
                throw new InvalidOperationException("Expected installed VFX Graph 17.7.0.");
            var template = Path.Combine(package.resolvedPath, "Editor", "Templates", "Simple_Loop.vfx");
            if (!File.Exists(template)) throw new FileNotFoundException("Installed Unity loop template missing.", template);
            return template;
        }

        [MenuItem("Tools/Salmeun VFX/Prepare isolated smoke scene")]
        public static void Prepare()
        {
            if (!IsIsolatedConsumer(out var reason)) throw new InvalidOperationException(reason);
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Exit Play Mode and finish compilation before preparing the fixture.");
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var fixtureRoot = Path.Combine(projectRoot, Folder);
            if (Directory.Exists(fixtureRoot) || File.Exists(fixtureRoot) ||
                AssetDatabase.IsValidFolder(Folder) || File.Exists(fixtureRoot + ".meta"))
                throw new InvalidOperationException("Smoke folder already exists; preserve it and use a new consumer.");

            var template = GraphTemplatePath();
            var pipelineSource = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpTemplate);
            if (pipelineSource == null)
                throw new InvalidOperationException("Installed URP default pipeline asset is unavailable.");
            var previousPipeline = GraphicsSettings.defaultRenderPipeline;
            var previousQualityPipeline = QualitySettings.renderPipeline;
            var previousScene = SceneManager.GetActiveScene();
            Scene smoke = default;
            var complete = false;
            try
            {
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", "SalmeunVfxSmoke")))
                    throw new InvalidOperationException("Could not create isolated smoke folder.");

                // The clone keeps the installed URP renderer dependency;
                // the package's own pipeline asset is never modified.
                var pipeline = Object.Instantiate(pipelineSource);
                pipeline.name = "Salmeun VFX Smoke URP";
                AssetDatabase.CreateAsset(pipeline, Folder + "/SmokeURP.asset");
                GraphicsSettings.defaultRenderPipeline = pipeline;
                QualitySettings.renderPipeline = null;

                // Establish the render-pipeline selection before importing
                // VFX Graph assets. Copy only inside this isolated consumer.
                File.Copy(template, Path.Combine(projectRoot, LoopGraph), false);
                File.Copy(template, Path.Combine(projectRoot, TypedGraph), false);
                AssetDatabase.ImportAsset(LoopGraph, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(TypedGraph, ImportAssetOptions.ForceSynchronousImport);
                var graph = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(LoopGraph);
                if (graph == null || AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(TypedGraph) == null)
                    throw new InvalidOperationException("VFX template import failed.");

                smoke = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!SceneManager.SetActiveScene(smoke))
                    throw new InvalidOperationException("Could not activate the isolated smoke scene.");
                var host = new GameObject("VFX playback controller");
                var model = host.AddComponent<VFXModel>();
                var controller = host.AddComponent<VFXController>();
                var timer = host.AddComponent<VFXTimer>();
                Bind(controller, "model", model);
                Bind(controller, "timer", timer);
                Bind(timer, "vfxController", controller);
                CreateEffect(controller, graph, "Main loop", new Vector3(-1.5f, 0f, 0f), true);
                CreateEffect(controller, graph, "Secondary loop", new Vector3(1.5f, 0f, 0f), false);
                var camera = new GameObject("Smoke camera").AddComponent<Camera>();
                camera.transform.position = new Vector3(0f, 2.5f, -7f);
                camera.transform.LookAt(new Vector3(0f, 1f, 0f));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
                if (!EditorSceneManager.SaveScene(smoke, Folder + "/Smoke.unity"))
                    throw new InvalidOperationException("Could not save smoke scene.");
                AssetDatabase.SaveAssets();
                complete = true;
                Debug.Log("SALMEUN_VFX_SMOKE_PREPARED: " + Folder +
                    "/Smoke.unity. Typed.vfx still needs the documented exposed properties.");
            }
            finally
            {
                if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
                if (smoke.IsValid() && smoke.isLoaded) EditorSceneManager.CloseScene(smoke, true);
                if (!complete)
                {
                    GraphicsSettings.defaultRenderPipeline = previousPipeline;
                    QualitySettings.renderPipeline = previousQualityPipeline;
                    // Keep failed generated assets for inspection. Never
                    // delete an existing project or silently replace them.
                }
            }
        }

        private static void CreateEffect(VFXController controller, VisualEffectAsset graph, string name,
            Vector3 position, bool main)
        {
            var host = new GameObject(name);
            host.transform.SetParent(controller.transform, false);
            host.transform.localPosition = position;
            var effect = host.AddComponent<VisualEffect>();
            effect.visualEffectAsset = graph;
            var traits = host.AddComponent<VFXFireTraits>();
            traits.controller = controller;
            traits.localVFX = effect;
            traits.isMainVFX = main;
        }

        private static void Bind(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException("Missing serialized binding: " + field);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    [Category("ConsumerSmoke")]
    public sealed class VFXConsumerSmokeTests
    {
        private static void RequireConsumer()
        {
            if (!VFXConsumerSmokeSetup.IsIsolatedConsumer(out var reason)) Assert.Inconclusive(reason);
        }

        private static VisualEffectAsset RequireGraph(string path)
        {
            RequireConsumer();
            if (GraphicsSettings.currentRenderPipeline == null)
                Assert.Inconclusive("Run the isolated smoke setup and select its URP pipeline.");
            var graph = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(path);
            if (graph == null) Assert.Inconclusive("Prepare the smoke fixture first: " + path);
            return graph;
        }

        private static void Set(object target, string field, object value)
        {
            var info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, field);
            info.SetValue(target, value);
        }

        private static void Invoke(object target, string method)
        {
            var info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, method);
            info.Invoke(target, null);
        }

        [Test]
        public void RealGraphPlaybackRetainsCapturedOwnership()
        {
            var graph = RequireGraph(VFXConsumerSmokeSetup.LoopGraph);
            var host = new GameObject("playback fixture");
            try
            {
                var model = host.AddComponent<VFXModel>();
                var controller = host.AddComponent<VFXController>();
                var timer = host.AddComponent<VFXTimer>();
                Set(controller, "model", model);
                Set(controller, "timer", timer);
                Set(timer, "vfxController", controller);
                timer.onStartVFX = new UnityEvent<int>();
                timer.onStopVFX = new UnityEvent<int>();
                int starts = 0, stops = 0;
                timer.onStartVFX.AddListener(_ => starts++);
                timer.onStopVFX.AddListener(_ => stops++);
                VFXFireTraits Make(string name, bool main)
                {
                    var child = new GameObject(name);
                    child.transform.SetParent(host.transform);
                    var effect = child.AddComponent<VisualEffect>();
                    effect.visualEffectAsset = graph;
                    var traits = child.AddComponent<VFXFireTraits>();
                    traits.controller = controller;
                    traits.localVFX = effect;
                    traits.isMainVFX = main;
                    return traits;
                }
                var main = Make("main", true);
                var secondary = Make("secondary", false);
                var duplicate = host.AddComponent<VFXFireTraits>();
                duplicate.controller = controller;
                duplicate.localVFX = secondary.localVFX;
                main.StartPlay();
                secondary.StartPlay();
                duplicate.StartPlay();
                Assert.AreEqual(2, controller.PlayingEffectCount);
                Assert.IsTrue(controller.OwnsPlayback(main));
                Assert.IsTrue(controller.OwnsPlayback(secondary));
                Assert.IsFalse(controller.OwnsPlayback(duplicate));
                Assert.IsTrue(controller.IsPlaying());
                Assert.AreEqual(1, starts);
                controller.StopPlay(duplicate);
                Assert.AreEqual(2, controller.PlayingEffectCount);
                var captured = main.localVFX;
                main.localVFX = secondary.localVFX;
                main.controller = null;
                main.StopPlay();
                Assert.IsFalse(controller.IsPlaying());
                Assert.AreEqual(1, stops);
                Assert.IsTrue(controller.OwnsPlayback(secondary));
                main.localVFX = captured;
                main.controller = controller;
                main.StartPlay();
                Assert.AreEqual(2, starts);
                // Invoke the same teardown callback explicitly in EditMode.
                // The manual PlayMode gate covers real Unity lifecycle timing.
                Invoke(controller, "OnDisable");
                Assert.AreEqual(0, controller.PlayingEffectCount);
                Assert.IsFalse(controller.IsPlaying());
                Assert.AreEqual(2, stops);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void PhysicsRaySelectsNearestTargetAndExitsAtOcclusion()
        {
            RequireConsumer();
            var host = new GameObject("physics query fixture");
            host.transform.position = new Vector3(1000f, 1000f, 1000f);
            const int layer = 31;
            try
            {
                var source = new GameObject("ray source");
                source.transform.SetParent(host.transform, false);
                var ray = source.AddComponent<VFXRayCast>();
                ray.start = source.transform;
                ray.distance = 12f;
                ray.interactionlayer = 1 << layer;
                var nozzle = source.AddComponent<VFXNozzleProxy>();
                nozzle.damageMode = VFXDamageMode.PerSecond;
                VFXColliderProxy Target(string name, float z, out BoxCollider collider)
                {
                    var target = new GameObject(name);
                    target.transform.SetParent(host.transform, false);
                    target.transform.localPosition = Vector3.forward * z;
                    target.layer = layer;
                    collider = target.AddComponent<BoxCollider>();
                    var model = target.AddComponent<VFXModel>();
                    var controller = target.AddComponent<VFXController>();
                    Set(controller, "model", model);
                    var traits = target.AddComponent<VFXFireTraits>();
                    var events = target.AddComponent<VFXColliderEvent>();
                    Set(events, "vfxController", controller);
                    var proxy = target.AddComponent<VFXColliderProxy>();
                    Set(proxy, "_colliderEvent", events);
                    Set(proxy, "_traits", traits);
                    Set(proxy, "triggerReceiveType", TriggerReceiveType.Raycast);
                    return proxy;
                }
                var near = Target("near", 4f, out var nearCollider);
                var far = Target("far", 8f, out _);
                void Sample()
                {
                    Physics.SyncTransforms();
                    Invoke(ray, "Update");
                }
                Sample();
                Assert.AreEqual(1, near.ContactCount);
                Assert.AreEqual(0, far.ContactCount);
                nearCollider.enabled = false;
                Sample();
                Assert.AreEqual(0, near.ContactCount);
                Assert.AreEqual(1, far.ContactCount);
                var wall = new GameObject("wall");
                wall.transform.SetParent(host.transform, false);
                wall.transform.localPosition = Vector3.forward * 2f;
                wall.layer = layer;
                var blocker = wall.AddComponent<BoxCollider>();
                Sample();
                Assert.AreEqual(0, far.ContactCount, "nearest solid occludes the target");
                blocker.enabled = false;
                Sample();
                Assert.AreEqual(1, far.ContactCount);
                Invoke(ray, "OnDisable");
                Assert.AreEqual(0, far.ContactCount);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Physics.SyncTransforms();
            }
        }

        [Test]
        public void AuthoredTypedGraphMigratesAndWritesActualProperties()
        {
            var graph = RequireGraph(VFXConsumerSmokeSetup.TypedGraph);
            var loop = RequireGraph(VFXConsumerSmokeSetup.LoopGraph);
            var exposed = new List<VFXExposedProperty>();
            graph.GetExposedProperties(exposed);
            var schema = new Dictionary<string, Type>(StringComparer.Ordinal);
            foreach (var property in exposed) schema[property.name] = property.type;
            var required = new Dictionary<string, Type>
            {
                ["Power"] = typeof(float), ["Count"] = typeof(int),
                ["Gate"] = typeof(bool), ["Direction"] = typeof(Vector3)
            };
            foreach (var pair in required)
                if (!schema.TryGetValue(pair.Key, out var type) || type != pair.Value)
                    Assert.Inconclusive("Author and expose the required Typed.vfx property: " + pair.Key + " (" + pair.Value.Name + ")");
            var host = new GameObject("typed graph fixture");
            try
            {
                var effect = host.AddComponent<VisualEffect>();
                effect.visualEffectAsset = graph;
                var controller = host.AddComponent<VFXController>();
                var container = host.AddComponent<VFXValueContainer>();
                var power = new VFXFloatInfo("Power", 0f) { displayName = "Preserved label" };
                container.propertyValues = new VFXValueInfo[] { power };
                Assert.IsTrue(controller.TryMigrateVFXPropertiesDatas(effect, container, out var reason), reason);
                Assert.AreSame(power, container.propertyValues[0]);
                Assert.AreEqual("Preserved label", power.displayName);
                Assert.IsTrue(effect.HasFloat("Power") && effect.HasInt("Count") &&
                    effect.HasBool("Gate") && effect.HasVector3("Direction"));
                effect.SetFloat("Power", 4f);
                effect.SetInt("Count", 7);
                effect.SetBool("Gate", false);
                effect.SetVector3("Direction", new Vector3(2f, 3f, 4f));
                var initializer = new VFXControllerInitializer();
                Assert.IsTrue(initializer.TrySaveStartVFXValues(effect, container));
                Assert.IsTrue(controller.AddFloat(effect, container, "Power", -1f));
                Assert.IsTrue(controller.AddInt(effect, container, "Count", 2));
                Assert.IsTrue(controller.SetBool(effect, container, "Gate", true));
                Assert.IsTrue(controller.AddVector3(effect, container, "Direction", Axis.XZ, new Vector3(1f, 99f, -2f)));
                Assert.AreEqual(3f, effect.GetFloat("Power"));
                Assert.AreEqual(9, effect.GetInt("Count"));
                Assert.IsTrue(effect.GetBool("Gate"));
                Assert.AreEqual(new Vector3(3f, 3f, 2f), effect.GetVector3("Direction"));
                Assert.IsFalse(controller.AddInt(effect, container, "Power", 5));
                var prior = container.propertyValues;
                effect.visualEffectAsset = loop;
                Assert.IsFalse(container.TryBindTarget(effect));
                Assert.IsFalse(controller.TryMigrateVFXPropertiesDatas(effect, container, out _));
                Assert.AreSame(prior, container.propertyValues, "incompatible migration must be non-destructive");
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}

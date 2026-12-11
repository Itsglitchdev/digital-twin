using System;
using System.Linq;
using DigitalTwin.Data;
using DigitalTwin.UI;
using DigitalTwin.Views;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DigitalTwin.Editor
{
    public static class FactoryZoneSetup
    {
        private const string PickLayer = "ZonePick";
        private const string ProxyName = "Zone Click Target";

        [MenuItem("Tools/Digital Twin/Set Up Factory Zones")]
        public static void SetUp()
        {
            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var factory = roots.Single(root => root.name == "factory_").transform;
            var view = roots.SelectMany(root => root.GetComponentsInChildren<ViewController>(true)).Single();
            var dashboard = roots.SelectMany(root => root.GetComponentsInChildren<UIPanelManager>(true)).Single();
            var camera = roots.SelectMany(root => root.GetComponentsInChildren<UnityEngine.Camera>(true))
                .Single(item => item.CompareTag("MainCamera"));
            var zones = AssetDatabase.FindAssets("t:ZoneDefinition", new[] { "Assets/_Project/Zones" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ZoneDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(zone => zone.Id, StringComparer.Ordinal).ToArray();

            if (zones.Length == 0)
                throw new InvalidOperationException("No factory zone definitions were found.");

            var uniqueTargets = new System.Collections.Generic.HashSet<Transform>();
            var groups = zones.Select(zone => zone.TargetNames.Select(name =>
            {
                Transform target = factory.Find(name);
                if (!target || !uniqueTargets.Add(target) || target.GetComponentsInChildren<Renderer>(true).Length == 0)
                    throw new InvalidOperationException($"Missing, duplicate or unrendered zone target {name}.");
                return target;
            }).ToArray()).ToArray();

            int layer = EnsurePickLayer();
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Set Up Factory Zones");
            var pointer = view.GetComponent<ZonePointer>();
            if (!pointer)
                pointer = Undo.AddComponent<ZonePointer>(view.gameObject);

            var pointerFields = new SerializedObject(pointer);
            pointerFields.FindProperty("_views").objectReferenceValue = view;
            pointerFields.FindProperty("_camera").objectReferenceValue = camera;
            pointerFields.FindProperty("_factory").objectReferenceValue = factory;
            pointerFields.FindProperty("_pickLayer").intValue = 1 << layer;
            var entries = pointerFields.FindProperty("_zones");
            entries.arraySize = zones.Length;
            for (int i = 0; i < zones.Length; i++)
            {
                var members = groups[i];
                foreach (var member in members)
                    SetUpTarget(member, zones[i], layer);

                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_zone").objectReferenceValue = zones[i];
                var renderers = members.SelectMany(t => t.GetComponentsInChildren<Renderer>(true)).ToArray();
                var array = entry.FindPropertyRelative("_renderers");
                array.arraySize = renderers.Length;
                for (int j = 0; j < renderers.Length; j++)
                    array.GetArrayElementAtIndex(j).objectReferenceValue = renderers[j];
            }
            pointerFields.ApplyModifiedProperties();

            SetUpDashboardBlocking(dashboard);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undoGroup);
        }

        private static int EnsurePickLayer()
        {
            int layer = LayerMask.NameToLayer(PickLayer);
            if (layer >= 0)
                return layer;

            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            for (int index = 8; index < layers.arraySize; index++)
            {
                var item = layers.GetArrayElementAtIndex(index);
                if (!string.IsNullOrEmpty(item.stringValue))
                    continue;
                item.stringValue = PickLayer;
                settings.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                return index;
            }
            throw new InvalidOperationException("Reserve a user layer named ZonePick before setting up zones.");
        }

        private static void SetUpTarget(Transform target, ZoneDefinition zone, int layer)
        {
            var proxy = target.Find(ProxyName);
            if (!proxy)
            {
                var child = new GameObject(ProxyName);
                Undo.RegisterCreatedObjectUndo(child, "Create zone click target");
                Undo.SetTransformParent(child.transform, target, "Parent zone click target");
                child.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                child.transform.localScale = Vector3.one;
                proxy = child.transform;
            }
            Undo.RecordObject(proxy.gameObject, "Set zone pick layer");
            proxy.gameObject.layer = layer;
            var selectable = proxy.GetComponent<ZoneSelectable>();
            if (!selectable)
                selectable = Undo.AddComponent<ZoneSelectable>(proxy.gameObject);

            var field = new SerializedObject(selectable);
            field.FindProperty("_zone").objectReferenceValue = zone;
            field.ApplyModifiedProperties();

            var collider = proxy.GetComponent<BoxCollider>();
            var bounds = CalculateBounds(target, proxy);
            Undo.RecordObject(collider, "Fit zone box collider");
            collider.center = bounds.center;
            collider.size = Vector3.Max(bounds.size, Vector3.one * 0.01f);
            collider.isTrigger = true;
        }

        private static Bounds CalculateBounds(Transform target, Transform reference)
        {
            var bounds = new Bounds();
            bool initialized = false;
            foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
            {
                var local = renderer.localBounds;
                var matrix = reference.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    var sign = new Vector3(x, y, z);
                    Vector3 point = matrix.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, sign));
                    if (!initialized)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        initialized = true;
                    }
                    else
                        bounds.Encapsulate(point);
                }
            }
            return bounds;
        }

        private static void SetUpDashboardBlocking(UIPanelManager dashboard)
        {
            foreach (var panel in dashboard.GetComponentsInChildren<FactoryDashboardPanel>(true))
            {
                var background = panel.GetComponent<Image>();
                Undo.RecordObject(background, "Block zone picking behind the dashboard");
                background.raycastTarget = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(background);
            }
        }
    }
}

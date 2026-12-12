using DigitalTwin.Cctv;
using UnityEditor;
using UnityEngine;

namespace DigitalTwin.Editor
{
    internal static class CctvPointEditor
    {
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawPoint(CctvPoint point, GizmoType type)
        {
            if (!point.Definition)
                return;

            var definition = point.Definition;
            Pose pose = definition.CameraPose;
            var oldMatrix = Gizmos.matrix;
            var oldColor = Gizmos.color;
            Gizmos.matrix = Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one);
            Gizmos.color = new Color(0.24f, 0.85f, 0.96f);
            Gizmos.DrawFrustum(Vector3.zero, definition.FieldOfView, 4f, 0.15f, 16f / 9f);
            Gizmos.matrix = oldMatrix;
            Gizmos.color = oldColor;
            Handles.Label(pose.position + Vector3.up * 0.25f, definition.DisplayName);
        }

        [MenuItem("CONTEXT/CctvPoint/Preview from this camera", true)]
        private static bool CanPreview(MenuCommand command)
        {
            return command.context is CctvPoint point && point.Definition;
        }

        [MenuItem("CONTEXT/CctvPoint/Preview from this camera")]
        private static void Preview(MenuCommand command)
        {
            var point = (CctvPoint)command.context;
            var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            Pose pose = point.Definition.CameraPose;
            var marker = new GameObject("CCTV preview reference") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                marker.transform.SetPositionAndRotation(pose.position, pose.rotation);
                view.in2DMode = false;
                view.orthographic = false;
                view.cameraSettings.fieldOfView = point.Definition.FieldOfView;
                view.AlignViewToObject(marker.transform);
                view.Focus();
                view.Repaint();
            }
            finally
            {
                Object.DestroyImmediate(marker);
            }
        }
    }
}

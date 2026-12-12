using System;
using UnityEngine;

namespace DigitalTwin.Cctv
{
    public interface ICameraFeedBridge
    {
        void NotifyClick(CctvPointDefinition point);
    }

    public static class CameraFeedBridge
    {
        public const string EventName = "ON_CameraFeed_CLICK";

        public static ICameraFeedBridge Create()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebGLCameraFeedBridge();
#else
            return new EditorCameraFeedBridge();
#endif
        }

        internal static string Serialize(CctvPointDefinition point)
        {
            return JsonUtility.ToJson(new ClickPayload
            {
                cameraId = point.Id,
                cameraName = point.DisplayName,
                zoneId = point.Zone.Id
            });
        }

        [Serializable]
        private struct ClickPayload
        {
            public string cameraId;
            public string cameraName;
            public string zoneId;
        }
    }
}

#if UNITY_EDITOR
using UnityEngine;
#endif

namespace DigitalTwin.Cctv
{
    public sealed class EditorCameraFeedBridge : ICameraFeedBridge
    {
        public void NotifyClick(CctvPointDefinition point)
        {
#if UNITY_EDITOR
            Debug.Log($"{CameraFeedBridge.EventName} {CameraFeedBridge.Serialize(point)}");
#endif
        }
    }
}

using UnityEngine;

namespace DigitalTwin.Cctv
{
    public sealed class EditorCameraFeedBridge : ICameraFeedBridge
    {
        public void NotifyClick(CctvPointDefinition point)
        {
            Debug.Log($"{CameraFeedBridge.EventName} {CameraFeedBridge.Serialize(point)}");
        }
    }
}

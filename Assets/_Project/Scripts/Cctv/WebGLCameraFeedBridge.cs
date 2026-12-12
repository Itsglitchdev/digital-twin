#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace DigitalTwin.Cctv
{
    public sealed class WebGLCameraFeedBridge : ICameraFeedBridge
    {
        [DllImport("__Internal")]
        private static extern void DigitalTwinCameraFeedClick(string json);

        public void NotifyClick(CctvPointDefinition point)
        {
            DigitalTwinCameraFeedClick(CameraFeedBridge.Serialize(point));
        }
    }
}
#endif

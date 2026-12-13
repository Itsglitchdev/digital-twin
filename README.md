# Factory Digital Twin

A Unity 6 walkthrough of a 3D factory. Open the roof, inspect production areas and equipment, and switch to fixed CCTV viewpoints.

## Features

1. **Factory dashboards** show production against target, efficiency, power, alerts, machine status, footfall, occupancy, and indoor sensor readings.
2. **Roof lift** opens the building with a Timeline animation, a smooth camera move, and interior lighting.
3. **Seven selectable zones** highlight on hover and show occupancy, peak hours, hourly footfall, and production metrics.
4. **Eight CCTV viewpoints** provide fixed camera views and notify the host page when a camera is selected in a Web build.
5. **Outdoor weather** shows current Open-Meteo readings for Bengaluru by default and retains the last successful reading if a refresh fails.

## Requirements

- Unity **6000.0.71f1** via Unity Hub
- Universal Render Pipeline (URP), installed automatically from the project package manifest
- **Web Build Support** for that Editor version when building for the browser

## Run in Unity

1. Clone the repository with `git clone https://github.com/Itsglitchdev/digital-twin.git`.
2. In Unity Hub, choose **Add → Add project from disk** and open the cloned folder.
3. Open `Assets/Scenes/SampleScene.unity` and press **Play**.

## Controls

| Control | Action |
| --- | --- |
| **Lift Roof** | Opens the Interior view. |
| **Click a highlighted zone** | Opens its dashboard and moves the camera to the zone. Start from Interior. |
| **Click a CCTV icon** | Opens that viewpoint from Interior or a Zone view. |
| **Back** | Returns from Zone or CCTV to Interior. |
| **Home** | Restores the outside view and closes the roof. |
| **× / Show dashboard** | Collapses or reopens the dashboard. |

## WebGL build

1. Open **File → Build Profiles**, add or select **Web**, and switch to it. Confirm **SampleScene** is enabled in the **Scene List**.
2. In **Edit → Project Settings → Player → Web → Resolution and Presentation**, verify **Web Template** is set to **FactoryFullscreen**.
3. Click **Build And Run** in Build Profiles. For deployment, serve the build folder over HTTP(S) with the headers required by the selected compression format.

Register a listener on the page hosting the Unity player. Each accepted CCTV selection dispatches one `ON_CameraFeed_CLICK` event.

```javascript
window.addEventListener("ON_CameraFeed_CLICK", ({ detail }) => {
  const { cameraId, cameraName, zoneId } = detail;
  console.log(cameraId, cameraName, zoneId);
});
```

`cameraId` is the camera's stable ID, `cameraName` is its display label, and `zoneId` is the ID of its associated zone. When embedded in an iframe, the player also sends the parent a `message` with `{ type: "ON_CameraFeed_CLICK", detail }`. Validate the Unity frame's origin in the parent handler. For cross-origin embeds that suppress the referrer, set `window.digitalTwinCameraFeedParentOrigin` on the build page to the expected parent origin.

## Architecture

| Path | Role |
| --- | --- |
| `Assets/Scenes`, `Assets/Art` | Sample scene and factory model |
| `Assets/_Project/Scripts/{Core,Views,Camera}` | `ViewStateMachine` tracks Home, Interior, Zone, and CCTV. `ViewController` coordinates camera, roof, and lights. |
| `Assets/_Project/Scripts/{Data,UI}` | Dashboard presenters consume `IFactoryDataProvider`. `DummyDataProvider` supplies the simulated readings. |
| `Assets/_Project/Scripts/Weather` | `WeatherService` polls through `IWeatherProvider` and publishes snapshots to the UI. |
| `Assets/_Project/{Zones,CctvPoints,Timelines,UI}` | Zone and viewpoint assets, roof Timeline, and dashboard prefabs |
| `Assets/_Project/Scripts/Cctv`, `Assets/_Project/Plugins/WebGL` | `ICameraFeedBridge` uses an Editor logger or the browser event plugin. |

## Technical decisions and limitations

- Both roof directions sample the same Timeline manually and snap to authored endpoints. A single transition lock serializes navigation.
- Zone picking uses collider layers. CCTV picking checks occlusion, and both ignore pointer input over the dashboard.
- Factory and zone telemetry is simulated. CCTV uses authored 3D viewpoints. This demo has no live factory backend or video streams.
- Weather requires network access. The service refreshes every ten minutes by default and caches the last good reading for the current session.
- The Web canvas follows the viewport aspect ratio. The dashboard layout targets desktop sizes, with no dedicated narrow-screen reflow.

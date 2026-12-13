# Factory Digital Twin

A Unity 6 walkthrough of a 3D factory. Open the roof, inspect production areas and equipment, and switch to fixed CCTV viewpoints. It runs in the Unity Editor and as a WebGL build.

## Implementation Overview

The project separates navigation, data and UI, and connects them through small interfaces and events:

- **Navigation:** a view state machine (Home, Interior, Zone, CCTV) with one transition lock, so the roof, camera and panels can never end up half-transitioned. A failed transition restores the last stable view.
- **Data:** dashboards read from `IFactoryDataProvider`, so the UI does not know where numbers come from. A simulated provider is used today and a real API provider can replace it without UI changes.
- **Weather and web event:** `IWeatherProvider` (Open-Meteo) and `ICameraFeedBridge` (browser event) follow the same pattern.
- **Content as assets:** zones and CCTV viewpoints are ScriptableObjects, so poses, names and capacities are edited in the Inspector.

## Features

- Factory dashboards show production against target, efficiency, power, alerts, machine status, footfall, occupancy, and indoor sensor readings.
- Roof lift opens the building with a Timeline animation, a smooth camera move, and interior lighting.
- Seven selectable zones highlight on hover and show occupancy, peak hours, hourly footfall, and production metrics.
- Eight CCTV viewpoints provide fixed camera views and notify the host page when a camera is selected in a Web build.
- Outdoor weather shows current Open-Meteo readings for Bengaluru by default and retains the last successful reading if a refresh fails.

## Requirements

- Unity 6000.0.71f1 via Unity Hub
- Universal Render Pipeline (URP), installed automatically from the project package manifest
- Web Build Support for that Editor version when building for the browser

## Run in Unity

1. Clone the repository with `git clone https://github.com/Itsglitchdev/digital-twin.git`.
2. In Unity Hub, choose **Add > Add project from disk** and open the cloned folder.
3. Open `Assets/Scenes/SampleScene.unity` and press Play.

## Controls

| Control | Action |
|---|---|
| Lift Roof | Opens the Interior view. |
| Click a highlighted zone | Opens its dashboard and moves the camera to the zone. Start from Interior. |
| Click a CCTV icon | Opens that viewpoint from Interior or a Zone view. |
| Back | Returns from Zone or CCTV to Interior. |
| Home | Restores the outside view and closes the roof. |
| X / Show dashboard | Collapses or reopens the dashboard. |

## WebGL build

1. Open **File > Build Profiles**, add or select **Web**, and switch to it. Confirm `SampleScene` is enabled in the Scene List.
2. In **Edit > Project Settings > Player > Web > Resolution and Presentation**, verify Web Template is set to **FactoryFullscreen**.
3. Click **Build And Run** in Build Profiles. For deployment, serve the build folder over HTTP(S) with the headers required by the selected compression format.
4. Register a listener on the page hosting the Unity player. Each accepted CCTV selection dispatches one `ON_CameraFeed_CLICK` event.

```js
window.addEventListener("ON_CameraFeed_CLICK", ({ detail }) => {
  const { cameraId, cameraName, zoneId } = detail;
  console.log(cameraId, cameraName, zoneId);
});
```

`cameraId` is the camera's stable ID (for example `storage-aisle`), `cameraName` is its display label, and `zoneId` is the ID of its associated zone. When embedded in an iframe, the player also sends the parent a message with `{ type: "ON_CameraFeed_CLICK", detail }`. Validate the Unity frame's origin in the parent handler. For cross-origin embeds that suppress the referrer, set `window.digitalTwinCameraFeedParentOrigin` on the build page to the expected parent origin.

## Architecture

| Path | Role |
|---|---|
| `Assets/Scenes`, `Assets/Art` | Sample scene and factory model |
| `Assets/_Project/Scripts/{Core,Views,Camera}` | `ViewStateMachine` tracks Home, Interior, Zone, and CCTV. `ViewController` coordinates camera, roof, and lights. |
| `Assets/_Project/Scripts/{Data,UI}` | Dashboard presenters consume `IFactoryDataProvider`. `DummyDataProvider` supplies the simulated readings. |
| `Assets/_Project/Scripts/Weather` | `WeatherService` polls through `IWeatherProvider` and publishes snapshots to the UI. |
| `Assets/_Project/{Zones,CctvPoints,Timelines,UI}` | Zone and viewpoint assets, roof Timeline, and dashboard prefabs |
| `Assets/_Project/Scripts/Cctv`, `Assets/_Project/Plugins/WebGL` | `ICameraFeedBridge` uses an Editor logger or the browser event plugin. |

## Technical decisions

- **Manual Timeline evaluation.** Both roof directions sample the same Timeline by setting the director time directly, then snap to the authored endpoints. Forward and reverse behave identically and the roof always lands exactly in place.
- **One transition lock.** Navigation is serialized, so repeated clicks, a fast Home press or a failing UI callback cannot break the state.
- **Interfaces at every boundary.** Data, weather and the web bridge are behind interfaces, so each part can be swapped or tested on its own.
- **Cheap, safe interaction.** Zone picking uses a dedicated collider layer and tints zones with material property blocks instead of copied materials. CCTV picking checks occlusion, so an icon hidden behind a wall cannot take the click. Both ignore pointer input over the dashboard.
- **Defensive setup.** Components validate their Inspector references and log the exact missing field. A missing Zone or CCTV panel blocks that view, and Home keeps working.

## Assumptions and limitations

- No data API was supplied, so footfall, occupancy, machine status, production and sensor values are simulated and labelled **SIMULATED DATA** in the UI. To use real data, implement `IFactoryDataProvider` and use it in place of `DummyDataProvider`.
- Zones were derived from the object names in the supplied model. The model has no dedicated entrance object, so there is no entrance zone.
- CCTV uses authored 3D viewpoints. The page receives the `ON_CameraFeed_CLICK` event, but no video stream is implemented.
- Weather needs network access. The location defaults to Bengaluru and is configurable on the weather service. It refreshes every ten minutes and keeps the last good reading for the current session.
- The Web canvas follows the viewport aspect ratio. The dashboard layout targets desktop sizes (1366x768 and above), with no narrow-screen reflow.
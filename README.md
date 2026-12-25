# Twin Warehouse

A small digital twin built with **Unity 6**, **C#** and **OpenCV**.

A webcam tracks printed markers on real cards. A virtual warehouse in Unity mirrors each card's
position and rotation in real time, and raises an alarm when a box enters a restricted zone.

## Features

- Live webcam feed processed inside Unity
- ArUco marker detection (ID, position, rotation) for 4 objects
- Virtual boxes that follow the real cards, with smoothing to reduce jitter
- Online / lost status for each box
- Danger zone with flashing box, warning banner, beep and timestamped alarm log
- Mirror mode for a camera facing you; turn it off for a top-down camera

## How it works

```
Webcam -> WebCamTexture -> OpenCV Mat -> grayscale -> ArUco detection
       -> map pixels to floor coordinates -> move 3D boxes -> check danger zone
```

All processing runs inside Unity in C#. OpenCV is called through
[OpenCvSharp](https://github.com/shimat/opencvsharp).

| Script | Responsibility |
|---|---|
| `Assets/Scripts/MarkerFinder.cs` | OpenCV only: find markers, generate the printable marker page |
| `Assets/Scripts/CameraView.cs` | Read the camera, run detection, draw the overlay |
| `Assets/Scripts/TwinScene.cs` | Build the 3D scene, move boxes, danger zone and alarms |
| `Assets/Scripts/OpenCvCheck.cs` | Print the OpenCV version to confirm the install |

## Requirements

- Windows 64-bit (the included OpenCV native library is Windows only)
- Unity 6000.7.0f1
- A webcam

## Run it

1. Open the project in Unity Hub.
2. Open `Assets/Scenes/SampleScene`.
3. Print `Markers/markers.png` and cut out the four markers, keeping a white border.
4. Press **Play** and show the markers to the camera.

No scene setup is needed: the scripts create their own objects when Play starts.

## Limitations

- Positions are mapped directly from the camera picture to the floor, with no perspective
  calibration, so they are approximate unless the camera looks straight down.
- A marker must be fully visible to be detected.

## Possible next steps

- Perspective calibration using four reference markers
- Record and replay object movement
- Send the object states over the network (for example MQTT) to other clients

## Third-party

OpenCvSharp and its native OpenCV build are distributed under the Apache 2.0 license.

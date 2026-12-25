using System.Collections.Generic;
using UnityEngine;

// The digital twin: a virtual floor with one box for each marker.
// It reads the markers from CameraView and moves the boxes to match.
public class TwinScene : MonoBehaviour
{
    private const int BoxCount = 4;
    private const float FloorWidth = 16f;    // the camera picture is mapped onto this floor
    private const float FloorDepth = 9f;     // 16:9, the same shape as the picture
    private const float LostAfter = 0.5f;    // seconds without being seen = "lost"

    private static readonly Color[] Colors =
    {
        new Color(0.95f, 0.55f, 0.15f), new Color(0.2f, 0.6f, 0.95f),
        new Color(0.3f, 0.8f, 0.4f), new Color(0.75f, 0.4f, 0.9f)
    };

    // Danger zone on the right side of the floor (x = left/right, z = back/front)
    private const float ZoneMinX = 3.5f, ZoneMaxX = 8f;
    private const float ZoneMinZ = -4.5f, ZoneMaxZ = 4.5f;

    private readonly bool[] inDanger = new bool[BoxCount];
    private readonly List<string> alarmLog = new List<string>();   // like ArrayList<String> in Java
    private AudioSource speaker;
    private AudioClip beep;

    private CameraView cameraView;
    private Camera viewCamera;

    private readonly Transform[] boxes = new Transform[BoxCount];
    private readonly Vector3[] targetPosition = new Vector3[BoxCount];
    private readonly float[] targetAngle = new float[BoxCount];
    private readonly float[] lastSeen = new float[BoxCount];

    [RuntimeInitializeOnLoadMethod]
    private static void Create()
    {
        new GameObject("TwinScene").AddComponent<TwinScene>();
    }

    private void Start()
    {
        cameraView = FindAnyObjectByType<CameraView>();
        SetUpViewCamera();

        // the floor
        Transform floor = MakeCube("Floor", new Color(0.35f, 0.37f, 0.4f));
        floor.position = new Vector3(0, -0.1f, 0);
        floor.localScale = new Vector3(FloorWidth + 1, 0.2f, FloorDepth + 1);

        // the danger zone: a very thin red plate lying on the floor
        Transform zone = MakeCube("Danger Zone", new Color(0.7f, 0.15f, 0.15f));
        zone.position = new Vector3((ZoneMinX + ZoneMaxX) / 2, 0.01f, (ZoneMinZ + ZoneMaxZ) / 2);
        zone.localScale = new Vector3(ZoneMaxX - ZoneMinX, 0.02f, ZoneMaxZ - ZoneMinZ);

        speaker = gameObject.AddComponent<AudioSource>();
        beep = MakeBeep();

        for (int id = 0; id < BoxCount; id++)
        {
            boxes[id] = MakeCube("Box " + id, Colors[id]);
            boxes[id].localScale = Vector3.one * 1.2f;

            // a small white strip so you can see which way the box is facing
            Transform front = MakeCube("Front", Color.white);
            front.SetParent(boxes[id], false);
            front.localPosition = new Vector3(0, 0.52f, 0.35f);
            front.localScale = new Vector3(0.7f, 0.05f, 0.15f);

            targetPosition[id] = new Vector3(-4.5f + id * 3, 0.6f, 0);
            boxes[id].position = targetPosition[id];
            lastSeen[id] = -100;   // never seen yet
        }
    }

    private void SetUpViewCamera()
    {
        viewCamera = Camera.main;
        viewCamera.transform.position = new Vector3(0, 12, -9);
        viewCamera.transform.LookAt(new Vector3(0, 0, -0.5f));
        viewCamera.fieldOfView = 55;
    }

    private static Transform MakeCube(string name, Color color)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.GetComponent<Renderer>().material.color = color;
        return cube.transform;
    }

    private void Update()
    {
        // 1. Read the real world: where is each marker now?
        foreach (var marker in cameraView.Markers)
        {
            if (marker.Id >= BoxCount) continue;

            // picture pixels -> 0..1 -> position on the floor
            float u = marker.Center.X / cameraView.ImageWidth;
            float v = marker.Center.Y / cameraView.ImageHeight;

            targetPosition[marker.Id] =
                new Vector3((u - 0.5f) * FloorWidth, 0.6f, (0.5f - v) * FloorDepth);
            targetAngle[marker.Id] = marker.Angle;
            lastSeen[marker.Id] = Time.time;
        }

        // 2. Update the virtual world. Lerp moves part of the way each frame, which hides shaking.
        float step = 12f * Time.deltaTime;
        for (int id = 0; id < BoxCount; id++)
        {
            boxes[id].position = Vector3.Lerp(boxes[id].position, targetPosition[id], step);
            boxes[id].rotation = Quaternion.Slerp(boxes[id].rotation,
                Quaternion.Euler(0, targetAngle[id], 0), step);
            CheckDanger(id);
            boxes[id].GetComponent<Renderer>().material.color = BoxColor(id);
        }
    }

    private void CheckDanger(int id)
    {
        Vector3 p = targetPosition[id];
        bool inside = p.x >= ZoneMinX && p.x <= ZoneMaxX && p.z >= ZoneMinZ && p.z <= ZoneMaxZ;

        // A lost box keeps its last state, so a flickering marker does not beep again and again
        if (!IsOnline(id)) return;

        // Act only at the moment of entering or leaving, not on every frame
        if (inside == inDanger[id]) return;
        inDanger[id] = inside;

        string time = System.DateTime.Now.ToString("HH:mm:ss");
        alarmLog.Insert(0, $"{time}  Box {id} {(inside ? "ENTERED" : "left")} danger zone");
        if (alarmLog.Count > 6) alarmLog.RemoveAt(alarmLog.Count - 1);

        if (inside) speaker.PlayOneShot(beep);
    }

    private Color BoxColor(int id)
    {
        if (!IsOnline(id)) return Color.gray;
        if (!inDanger[id]) return Colors[id];

        // flash between red and yellow
        return Time.time % 0.5f < 0.25f ? Color.red : Color.yellow;
    }

    // A short 880 Hz tone made in code, so no sound file is needed
    private static AudioClip MakeBeep()
    {
        const int rate = 44100;
        var samples = new float[rate / 5];   // 0.2 seconds
        for (int i = 0; i < samples.Length; i++)
            samples[i] = 0.4f * Mathf.Sin(2 * Mathf.PI * 880 * i / rate);

        AudioClip clip = AudioClip.Create("Beep", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private bool IsOnline(int id)
    {
        return Time.time - lastSeen[id] < LostAfter;
    }

    // The status panel on the right and the name above each box
    private void OnGUI()
    {
        GUI.Box(new Rect(Screen.width - 270, 10, 260, 130), "Box status");

        for (int id = 0; id < BoxCount; id++)
        {
            Vector3 p = boxes[id].position;
            string status = !IsOnline(id) ? "LOST"
                : $"{(inDanger[id] ? "DANGER" : "ONLINE")}   x {p.x:0.0}   z {p.z:0.0}";
            GUI.Label(new Rect(Screen.width - 255, 38 + id * 24, 250, 22), $"Box {id}:  {status}");

            Vector3 onScreen = viewCamera.WorldToScreenPoint(p + Vector3.up);
            GUI.Label(new Rect(onScreen.x - 20, Screen.height - onScreen.y - 10, 60, 22), "Box " + id);
        }

        // alarm history, newest first
        GUI.Box(new Rect(Screen.width - 270, 150, 260, 175), "Alarm log");
        for (int i = 0; i < alarmLog.Count; i++)
            GUI.Label(new Rect(Screen.width - 260, 176 + i * 24, 250, 22), alarmLog[i]);

        // warning banner while any visible box is inside the zone
        for (int id = 0; id < BoxCount; id++)
        {
            if (!inDanger[id] || !IsOnline(id)) continue;

            GUI.color = Color.red;
            GUI.Box(new Rect(Screen.width / 2 - 150, 10, 300, 30), "WARNING: box in danger zone");
            GUI.color = Color.white;
            break;
        }
    }
}

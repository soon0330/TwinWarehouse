using System.IO;
using OpenCvSharp;
using UnityEngine;

// Shows the webcam picture, finds the markers in it and draws them.
// It creates itself when you press Play, so nothing needs to be added to the scene.
public class CameraView : MonoBehaviour
{
    private WebCamTexture webcam;       // live camera image
    private Texture2D screenImage;      // camera image + our drawings
    private MarkerFinder finder;

    // Markers seen in the latest camera frame (the 3D twin will read this later)
    public MarkerFinder.Marker[] Markers { get; private set; } = new MarkerFinder.Marker[0];

    public int ImageWidth { get; private set; } = 1280;
    public int ImageHeight { get; private set; } = 720;

    // true: behaves like a mirror (camera facing you). false: camera looking down at a desk.
    private bool mirror = true;

    [RuntimeInitializeOnLoadMethod]
    private static void Create()
    {
        new GameObject("CameraView").AddComponent<CameraView>();
    }

    private void Start()
    {
        finder = new MarkerFinder();
        SaveMarkerSheet();

        if (WebCamTexture.devices.Length == 0)
        {
            Debug.LogError("No camera found");
            return;
        }

        webcam = new WebCamTexture(WebCamTexture.devices[0].name, 1280, 720, 30);
        webcam.Play();
    }

    // Saves the printable page next to the Assets folder: Twinwarehouse/Markers/markers.png
    private void SaveMarkerSheet()
    {
        string folder = Path.Combine(Application.dataPath, "..", "Markers");
        string file = Path.Combine(folder, "markers.png");
        if (File.Exists(file)) return;

        Directory.CreateDirectory(folder);
        using Mat page = finder.BuildSheet();
        Cv2.ImWrite(file, page);
        Debug.Log("Marker page saved: " + Path.GetFullPath(file));
    }

    // Update() runs once every frame
    private void Update()
    {
        // wait until the camera really delivers a new picture
        if (webcam == null || !webcam.didUpdateThisFrame || webcam.width < 100) return;

        // Unity loses this object if the code is recompiled while playing
        if (finder == null) finder = new MarkerFinder();

        int width = webcam.width;
        int height = webcam.height;
        Color32[] pixels = webcam.GetPixels32();

        // Wrap Unity's pixels as an OpenCV image (4 channels: red, green, blue, alpha)
        using Mat image = Mat.FromPixelData(height, width, MatType.CV_8UC4, pixels);

        // Unity stores pictures bottom-up, OpenCV expects top-down
        Cv2.Flip(image, image, FlipMode.X);

        using var gray = new Mat();
        Cv2.CvtColor(image, gray, ColorConversionCodes.RGBA2GRAY);

        // Detect on the original picture (a mirrored marker cannot be recognised)
        MarkerFinder.Marker[] found = finder.Find(gray);

        if (mirror)
        {
            Cv2.Flip(image, image, FlipMode.Y);   // flip left-right
            foreach (var marker in found) Mirror(marker, width);
        }

        ImageWidth = width;
        ImageHeight = height;
        Markers = found;
        foreach (var marker in Markers) Draw(image, marker);

        // Back to bottom-up and hand the result to Unity
        Cv2.Flip(image, image, FlipMode.X);
        if (screenImage == null)
            screenImage = new Texture2D(width, height, TextureFormat.RGBA32, false);
        screenImage.LoadRawTextureData(image.Data, width * height * 4);
        screenImage.Apply();
    }

    private static void Mirror(MarkerFinder.Marker marker, int width)
    {
        for (int i = 0; i < 4; i++)
            marker.Corners[i] = new Point2f(width - 1 - marker.Corners[i].X, marker.Corners[i].Y);

        marker.Center = new Point2f(width - 1 - marker.Center.X, marker.Center.Y);
        marker.Angle = -marker.Angle;
    }

    private void Draw(Mat image,MarkerFinder.Marker marker)
    {
        var green = new Scalar(0, 255, 0, 255);
        var red = new Scalar(255, 0, 0, 255);

        for (int i = 0; i < 4; i++)
        {
            Point from = ToPoint(marker.Corners[i]);
            Point to = ToPoint(marker.Corners[(i + 1) % 4]);
            Cv2.Line(image, from, to, green, 3);
        }

        Point center = ToPoint(marker.Center);
        Cv2.Circle(image, center, 5, red, -1);
        Cv2.PutText(image, "ID " + marker.Id + "  " + Mathf.RoundToInt(marker.Angle) + " deg",
            new Point(center.X - 60, center.Y - 15), HersheyFonts.HersheySimplex, 0.8, red, 2);
    }

    private static Point ToPoint(Point2f p)
    {
        return new Point((int)p.X, (int)p.Y);
    }

    private void OnGUI()
    {
        if (screenImage == null) return;

        // small camera picture in the bottom-left corner, the 3D twin fills the rest
        float w = Screen.width * 0.3f;
        float h = w * ImageHeight / ImageWidth;
        GUI.DrawTexture(new UnityEngine.Rect(10, Screen.height - h - 10, w, h), screenImage);

        GUI.Label(new UnityEngine.Rect(10, 10, 300, 25), "Markers found: " + Markers.Length);
        mirror = GUI.Toggle(new UnityEngine.Rect(10, 35, 300, 25), mirror, " Mirror (camera facing me)");
    }

    private void OnDestroy()
    {
        if (webcam != null) webcam.Stop();
    }
}

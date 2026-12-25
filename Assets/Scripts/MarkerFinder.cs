using System;
using OpenCvSharp;
using OpenCvSharp.Aruco;

// Pure OpenCV code (nothing from Unity in this file).
public class MarkerFinder
{
    // One marker that was seen in the picture
    public class Marker
    {
        public int Id;
        public Point2f[] Corners;   // top-left, top-right, bottom-right, bottom-left
        public Point2f Center;      // in pixels, (0,0) is the top-left of the picture
        public float Angle;         // in degrees, clockwise
    }

    // 4x4 markers: the simplest pattern, so it is the easiest to detect
    private readonly Dictionary dictionary =
        CvAruco.GetPredefinedDictionary(PredefinedDictionaryType.Dict4X4_50);

    private readonly ArucoDetector detector;

    public MarkerFinder()
    {
        detector = new ArucoDetector(dictionary);
    }

    // Input: a grayscale picture. Output: all markers found in it.
    public Marker[] Find(Mat gray)
    {
        detector.DetectMarkers(gray, out Point2f[][] corners, out int[] ids, out _);

        var markers = new Marker[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            Point2f[] c = corners[i];
            markers[i] = new Marker
            {
                Id = ids[i],
                Corners = c,
                Center = new Point2f(
                    (c[0].X + c[1].X + c[2].X + c[3].X) / 4,
                    (c[0].Y + c[1].Y + c[2].Y + c[3].Y) / 4),
                // direction of the marker's top edge
                Angle = (float)(Math.Atan2(c[1].Y - c[0].Y, c[1].X - c[0].X) * 180 / Math.PI)
            };
        }
        return markers;
    }

    // Makes a white A4 page with markers 0, 1, 2, 3 (each about 5 cm when printed)
    public Mat BuildSheet()
    {
        var page = new Mat(1754, 1240, MatType.CV_8UC1, Scalar.All(255));

        for (int id = 0; id < 4; id++)
        {
            int x = 200 + (id % 2) * 540;
            int y = 250 + (id / 2) * 600;

            using var marker = new Mat();
            dictionary.GenerateImageMarker(id, 300, marker, 1);
            using var spot = new Mat(page, new Rect(x, y, 300, 300));
            marker.CopyTo(spot);

            Cv2.PutText(page, "ID " + id, new Point(x + 100, y + 370),
                HersheyFonts.HersheySimplex, 1.2, Scalar.All(0), 2);
        }
        return page;
    }
}

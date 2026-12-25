using OpenCvSharp;
using UnityEngine;

// A small test: if OpenCV is installed correctly, its version is printed when you press Play.
public static class OpenCvCheck
{
    [RuntimeInitializeOnLoadMethod]
    private static void Check()
    {
        Debug.Log("OpenCV OK, version " + Cv2.GetVersionString());
    }
}

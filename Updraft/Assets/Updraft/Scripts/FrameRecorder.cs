using System.Collections;
using System.IO;
using UnityEngine;

namespace Updraft
{
    // Demo-video capture: `-record <dir> [-recordSeconds 120]` writes every frame as a JPG on a fixed 30 fps game
    // clock, so a slow disk never drops frames (the game just runs slower in real time). Quits when done.
    // Encode: npx remotion ffmpeg -framerate 30 -i <dir>/%05d.jpg -c:v libx264 -crf 16 -pix_fmt yuv420p clip.mp4
    public class FrameRecorder : MonoBehaviour
    {
        const int Fps = 30;
        string _dir;
        int _frames, _max;
        // Flight time of each recorded frame (-1 before take-off, -2 on the results screen), saved as clock.txt.
        public static float Clock = -1;
        readonly System.Text.StringBuilder _clock = new();

        public static void Begin(string dir, float seconds)
        {
            Directory.CreateDirectory(dir);
            var r = new GameObject("FrameRecorder").AddComponent<FrameRecorder>();
            r._dir = dir;
            r._max = Mathf.RoundToInt(seconds * Fps);
            Time.captureFramerate = Fps;
        }

        IEnumerator Start()
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (_frames < _max)
            {
                yield return endOfFrame;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(_dir, $"{_frames++:D5}.jpg"), tex.EncodeToJPG(92));
                _clock.Append(Clock.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
                Destroy(tex);
            }
            File.WriteAllText(Path.Combine(_dir, "clock.txt"), _clock.ToString());
            Debug.Log($"UPDRAFT record: {_frames} frames -> {_dir}");
            Application.Quit();
        }
    }
}

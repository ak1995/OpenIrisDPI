// Synthetic dual-Purkinje check for the OpenIrisDPI plugin (Linux build). See OpenIrisDPICheck.csproj.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using OpenIris;
using OpenIris.ImageGrabbing;

class Program
{
    const int W = 720, H = 540;          // the rig's camera window
    const int Frames = 2000;
    static double P4Amplitude = 40;     // grey levels above the pupil (15) at the P4 peak, before the plugin's blur

    static int Main(string[] args)
    {
        string? debugPng = args.Length > 0 && args[0] != "-" ? args[0] : null;
        P4Amplitude = args.Length > 1 ? double.Parse(args[1]) : 40;

        // 1. Load plugins the way OpenIris does, and find the DPI pipeline by its name.
        EyeTrackerPluginManager.Init(safeMode: false);
        var names = EyeTrackerPluginManager.EyeTrackingPipelineFactory!.ClassesAvaiable.Select(m => m.Name);
        Console.WriteLine("Pipelines: " + string.Join(", ", names));
        var settings = (EyeTrackingPipelineSettings)EyeTrackerPluginManager.EyeTrackingPipelineFactory.GetDefaultSettings("DPI");
        using var pipeline = EyeTrackingPipelineBase.Create("DPI", Eye.Left, settings);
        var calibration = new EyeCalibration(Eye.Left);

        // 2. Synthetic frames: the eye rotates on a smooth path. The pupil moves with the rotation, P1 (bright,
        //    saturated) moves about half as much and P4 (dim, small, inside the pupil) as much, so P4 - P1
        //    changes with rotation, as in a real eye. Truth is known to sub-pixel precision.
        var rng = new Random(1);
        double errPupil = 0, errP1 = 0, errP4 = 0, maxP1 = 0, maxP4 = 0; int found = 0, p4found = 0, misses = 0;
        var times = new double[Frames];
        var sw = new Stopwatch();
        for (int f = 0; f < Frames; f++)
        {
            double t = f / 500.0;
            var rot = new PointF((float)(40 * Math.Sin(2 * Math.PI * 0.7 * t)), (float)(25 * Math.Sin(2 * Math.PI * 0.45 * t + 1)));
            var pupil = new PointF(360 + rot.X, 270 + rot.Y);
            var p1 = new PointF(360 + 0.5f * rot.X + 5, 270 + 0.5f * rot.Y - 45);
            var p4 = new PointF(360 + 1.0f * rot.X - 5, 270 + 1.0f * rot.Y + 35);    // inside the pupil (radius 70), clear of
            // the 80 x 80 px box the plugin blanks around P1 (P1RoiRadius 40), as in a real dDPI layout

            using var img = Draw(pupil, 70, p1, p4, rng);
            var ts = new ImageEyeTimestamp(seconds: t, frameNumber: (ulong)f, frameNumberRaw: (ulong)f);
            using var eye = new ImageEye(img.Copy(), Eye.Left, ts, null);

            sw.Restart();
            var (data, torsion) = pipeline.Process(eye, calibration);
            sw.Stop(); torsion?.Dispose();
            times[f] = sw.Elapsed.TotalMilliseconds;

            var crs = data.CornealReflections;
            var gotP1 = crs != null && crs.Length > 0 ? crs[0].Center : PointF.Empty;
            var gotP4 = crs != null && crs.Length > 3 ? crs[3].Center : PointF.Empty;
            double ep = Dist(data.Pupil.Center, pupil), e1 = Dist(gotP1, p1), e4 = Dist(gotP4, p4);
            if (e1 < 3) { found++; errP1 += e1; errPupil += ep; maxP1 = Math.Max(maxP1, e1); }
            if (e4 < 3) { p4found++; errP4 += e4; maxP4 = Math.Max(maxP4, e4); }
            else if (misses++ < 0) Console.WriteLine($"P4 miss, frame {f}: truth {p4}, found {gotP4}, pupil found {data.Pupil.Center} size {data.Pupil.Size}");

            if (f == 100 && debugPng != null)
            {
                // The plugin's own debug drawing (what the Windows window showed), from its public API.
                // (through reflection: the plugin is only loaded by OpenIris's plugin manager)
                var asm = pipeline.GetType().Assembly;
                dynamic dpi = Activator.CreateInstance(asm.GetType("OpenIris.OpenIrisDPI")!)!;
                var cfgMethod = pipeline.GetType().GetMethod("ConvertSettingsToDPIConfig",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
                dynamic cfg = cfgMethod.Invoke(pipeline, new object[] { eye, settings })!;
                dynamic output = dpi.FindDualPurkinje(eye, cfg);
                using Mat dbg = dpi.DrawFullDebug(output, cfg);
                CvInvoke.Imwrite(debugPng, dbg);
                CvInvoke.Imwrite(debugPng.Replace(".png", "-input.png"), img);
                Console.WriteLine($"frame 100 truth: pupil {pupil}, P1 {p1}, P4 {p4}");
                Console.WriteLine($"frame 100 found: pupil {data.Pupil.Center}, P1 {gotP1}, P4 {gotP4}");
            }
        }

        var sorted = times.Skip(20).OrderBy(x => x).ToArray();   // leave out warm-up
        Console.WriteLine($"P1 found in {found}/{Frames} frames, mean error {errP1 / Math.Max(found, 1):F3} px, max {maxP1:F3} px");
        Console.WriteLine($"P4 found in {p4found}/{Frames} frames, mean error {errP4 / Math.Max(p4found, 1):F3} px, max {maxP4:F3} px");
        Console.WriteLine($"Pupil mean error {errPupil / Math.Max(found, 1):F3} px");
        Console.WriteLine($"Time per frame: median {sorted[sorted.Length / 2]:F2} ms, 99% {sorted[(int)(sorted.Length * 0.99)]:F2} ms, max {sorted[^1]:F2} ms" +
                          $" (500 Hz needs < 2 ms)");
        return found == Frames && p4found == Frames ? 0 : 1;
    }

    static double Dist(PointF a, PointF b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    // A simple infrared eye: grey skin, light sclera, darker iris, black pupil, a saturated P1 and a dim
    // Gaussian P4 (P4Amplitude grey levels over the pupil; P4 is ~100x dimmer than P1), with sensor noise.
    static Image<Gray, byte> Draw(PointF pupil, float pupilR, PointF p1, PointF p4, Random rng)
    {
        var f = new Image<Gray, float>(W, H, new Gray(120));
        CvInvoke.Circle(f, new Point(360, 270), 260, new MCvScalar(190), -1, LineType.AntiAlias);
        CvInvoke.Circle(f, Point.Round(pupil), 150, new MCvScalar(100), -1, LineType.AntiAlias);
        Disc(f, pupil, pupilR, 15);
        Gauss(f, p4, 1.6, P4Amplitude);
        var noise = new Image<Gray, float>(W, H);
        CvInvoke.Randn(noise, new MCvScalar(0), new MCvScalar(3));
        f = f.Add(noise);
        Disc(f, p1, 6f, 255);   // P1 saturates the camera: a flat disc, 12 px across
        var b = f.Convert<Gray, byte>();
        f.Dispose(); noise.Dispose();
        return b;
    }

    // Anti-aliased disc at a sub-pixel position (4x supersampling per pixel near the edge).
    static void Disc(Image<Gray, float> img, PointF c, float r, float value)
    {
        for (int y = (int)(c.Y - r - 2); y <= (int)(c.Y + r + 2); y++)
            for (int x = (int)(c.X - r - 2); x <= (int)(c.X + r + 2); x++)
            {
                int inside = 0;
                for (int sy = 0; sy < 4; sy++) for (int sx = 0; sx < 4; sx++)
                {
                    double dx = x + (sx + 0.5) / 4 - 0.5 - c.X, dy = y + (sy + 0.5) / 4 - 0.5 - c.Y;
                    if (dx * dx + dy * dy <= r * r) inside++;
                }
                if (inside == 0) continue;
                float a = inside / 16f;
                img.Data[y, x, 0] = img.Data[y, x, 0] * (1 - a) + value * a;
            }
    }

    static void Gauss(Image<Gray, float> img, PointF c, double sigma, double amp, bool saturate = false)
    {
        int r = (int)Math.Ceiling(4 * sigma);
        for (int y = (int)c.Y - r; y <= (int)c.Y + r; y++)
            for (int x = (int)c.X - r; x <= (int)c.X + r; x++)
            {
                double dx = x - c.X, dy = y - c.Y;
                double v = amp * Math.Exp(-(dx * dx + dy * dy) / (2 * sigma * sigma));
                img.Data[y, x, 0] = saturate ? (float)Math.Max(img.Data[y, x, 0], Math.Min(255, v)) : img.Data[y, x, 0] + (float)v;
            }
    }
}

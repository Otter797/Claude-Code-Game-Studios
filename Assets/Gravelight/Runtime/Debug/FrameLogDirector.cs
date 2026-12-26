using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Notes how long every frame takes while something else runs, and writes the hitches down as the game closes: how many frames took
    /// longer than a thirtieth, a twentieth and a tenth of a second, how much time was lost to them, and when the worst ones were.
    /// Starts only when asked: <c>--frame-log &lt;file&gt;</c>, together with any tour.
    /// </summary>
    public sealed class FrameLogDirector : MonoBehaviour
    {
        private static readonly double[] Long = { 33.4, 50, 100 };

        private readonly List<(double at, double took)> _frames = new List<(double at, double took)>(1 << 15);
        private string _file;
        private double _last = -1.0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--frame-log");
            if (i < 0 || i + 1 >= args.Length) return;
            var log = new GameObject(nameof(FrameLogDirector)).AddComponent<FrameLogDirector>();
            log._file = args[i + 1];
            DontDestroyOnLoad(log.gameObject);
        }

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (_last >= 0.0) _frames.Add((now, (now - _last) * 1000.0));
            _last = now;
        }

        private void OnApplicationQuit()
        {
            if (_frames.Count == 0) return;
            var inv = CultureInfo.InvariantCulture;
            string counts = string.Join(", ", Long.Select(ms => $"{_frames.Count(f => f.took > ms)} over {ms.ToString("0", inv)} ms"));
            string lost = _frames.Where(f => f.took > Long[0]).Sum(f => f.took - Long[0]).ToString("0", inv);
            string worst = string.Join(", ", _frames.OrderByDescending(f => f.took).Take(12).Select(f => $"{f.took.ToString("0", inv)} ms at {f.at.ToString("0.0", inv)} s"));
            File.AppendAllText(_file, $"{_frames.Count} frames, the first at {(_frames[0].at - _frames[0].took / 1000.0).ToString("0.00", inv)} s: {counts}; {lost} ms lost. Worst: {worst}\n");
        }
    }
}

namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;

    // Follows the listening mode cycle chosen in the AirPods settings.
    // Reading it directly requires an Apple entitlement, but macOS writes it to the system log
    // whenever AirPods connect, and administrators can read that log. The last value is kept
    // by the plugin, so the log history is searched only for what may have been missed.
    internal static class CycleSetting
    {
        private const Int32 KnownBits = 0b1111;
        private const String Predicate =
            "process == \"bluetoothd\" AND subsystem == \"com.apple.bluetooth\" AND eventMessage BEGINSWITH \"setListeningModeConfigs:\"";

        // The shell stops "log" when its input closes, so nothing is left behind if the plugin host dies.
        private const String StreamScript =
            "/usr/bin/log stream --style compact --predicate \"$1\" & P=$!; exec >&-; read _; kill $P";

        private static readonly Regex Line = new(@"setListeningModeConfigs: device [^,]+, 0x([0-9A-Fa-f]+)", RegexOptions.Compiled);
        private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(5);
        private static readonly Object Gate = new();

        private static CancellationTokenSource _stop;
        private static Int32 _mask;
        private static Boolean _live;

        // Raised with the new mask when it changes.
        public static event Action<Int32> Changed;

        // Used until the setting is known.
        public static ListeningMode[] Modes => ToModes(_mask != 0 ? _mask : 0b0110);

        // Bits: 1 = off, 2 = noise cancellation, 4 = transparency, 8 = adaptive.
        public static ListeningMode[] ToModes(Int32 mask) =>
            new[]
            {
                (Bit: 1, Mode: ListeningMode.Off),
                (Bit: 4, Mode: ListeningMode.Transparency),
                (Bit: 8, Mode: ListeningMode.Adaptive),
                (Bit: 2, Mode: ListeningMode.NoiseCancellation),
            }.Where(x => (mask & x.Bit) != 0).Select(x => x.Mode).ToArray();

        public static Int32? Parse(String line)
        {
            var match = Line.Match(line ?? "");
            return match.Success
                && Int32.TryParse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var raw)
                && (raw & KnownBits) != 0
                    ? raw & KnownBits
                    : null;
        }

        public static void Start(Int32 savedMask)
        {
            Stop();
            var stop = new CancellationTokenSource();
            lock (Gate)
            {
                _stop = stop;
                _mask = savedMask & KnownBits;
                _live = false;
            }
            var history = _mask == 0 ? "1d" : "10m";
            Task.Factory.StartNew(() => Follow(stop.Token), TaskCreationOptions.LongRunning);
            Task.Factory.StartNew(() => SearchHistory(history, stop.Token), TaskCreationOptions.LongRunning);
        }

        public static void Stop()
        {
            lock (Gate)
            {
                _stop?.Cancel();
                _stop = null;
            }
        }

        private static void Follow(CancellationToken stop)
        {
            while (!stop.IsCancellationRequested)
            {
                Run(stop, line => Apply(line, true, stop), "/bin/sh", "-c", StreamScript, "sh", Predicate);
                stop.WaitHandle.WaitOne(RetryDelay);
            }
        }

        private static void SearchHistory(String period, CancellationToken stop)
        {
            String last = null;
            Run(stop, line => last = Parse(line).HasValue ? line : last,
                "/usr/bin/nice", "-n", "15", "/usr/bin/log", "show", "--last", period, "--style", "compact", "--predicate", Predicate);
            Apply(last, false, stop);
        }

        private static void Apply(String line, Boolean live, CancellationToken stop)
        {
            if (Parse(line) is not Int32 mask)
            {
                return;
            }
            lock (Gate)
            {
                // History never overrides a value that has just been received.
                if (stop.IsCancellationRequested || (!live && _live))
                {
                    return;
                }
                _live |= live;
                if (mask == _mask)
                {
                    return;
                }
                _mask = mask;
            }
            Changed?.Invoke(mask);
        }

        private static void Run(CancellationToken stop, Action<String> onLine, String file, params String[] args)
        {
            try
            {
                var info = new ProcessStartInfo(file)
                {
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                };
                foreach (var arg in args)
                {
                    info.ArgumentList.Add(arg);
                }
                using var process = Process.Start(info);
                using var registration = stop.Register(() =>
                {
                    try
                    {
                        process.StandardInput.Close();
                        if (file != "/bin/sh")
                        {
                            process.Kill();
                        }
                    }
                    catch (Exception)
                    {
                        // Already finished.
                    }
                });
                String line;
                while ((line = process.StandardOutput.ReadLine()) != null)
                {
                    onLine(line);
                }
                process.StandardInput.Close();
                process.WaitForExit();
            }
            catch (Exception ex)
            {
                if (!stop.IsCancellationRequested)
                {
                    PluginLog.Warning(ex, "Could not read the listening mode cycle from the system log");
                }
            }
        }
    }
}

namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Diagnostics;
    using System.Linq;
    using System.Text.Json;

    public enum ListeningMode : UInt32
    {
        Unknown = 0,
        Off = 1,
        NoiseCancellation = 2,
        Transparency = 3,
        Adaptive = 4,
    }

    // Levels such as "80%", or null when not reported. Main is for models with one battery, such as AirPods Max.
    internal sealed record Battery(String Left, String Right, String Case, String Main)
    {
        public override String ToString() =>
            (this.Left ?? this.Right) == null
                ? this.Main
                : $"L {this.Left ?? "–"} R {this.Right ?? "–"}" + (this.Case == null ? "" : $"{Environment.NewLine}Case {this.Case}");
    }

    // "lstm" (current mode) and "lsms" (supported modes mask) are published in CoreAudio by Apple's
    // Bluetooth driver but are missing from the public SDK. If a macOS update removes them,
    // the listening mode actions stop working.
    internal static class AirPods
    {
        private const String ModeSelector = "lstm";
        private const String SupportSelector = "lsms";
        private const UInt32 TransportBluetooth = 0x626C7565; // blue

        // Replaced in the tests.
        internal static IAudio Audio { get; set; } = new CoreAudio();
        internal static Func<String> BatterySource { get; set; } = RunSystemProfiler;

        // "iaap" marks Apple audio devices, including the ones without listening modes.
        private static Boolean IsAppleAudio(UInt32 id) =>
            Audio.Read(id, "tran", CoreAudio.ScopeGlobal) == TransportBluetooth
            && Audio.Read(id, "iaap", CoreAudio.ScopeGlobal) == 1;

        // Prefers the pair in use as output, in case more than one is connected.
        public static UInt32? FindOutput()
        {
            var found = Audio.Devices().Where(d => IsAppleAudio(d) && Audio.HasOutput(d)).ToArray();
            if (found.Length == 0)
            {
                return null;
            }
            var current = Audio.Read(CoreAudio.SystemObject, "dOut", CoreAudio.ScopeGlobal);
            return current.HasValue && found.Contains(current.Value) ? current.Value : found[0];
        }

        public static Boolean IsConnected() => FindOutput().HasValue;

        public static ListeningMode GetMode()
        {
            var id = FindOutput();
            var raw = id.HasValue ? Audio.Read(id.Value, ModeSelector, CoreAudio.ScopeGlobal) : null;
            return raw is >= 1 and <= 4 ? (ListeningMode)raw.Value : ListeningMode.Unknown;
        }

        // True if the connected AirPods have a mode, among the given ones, to switch to.
        public static Boolean CanSwitchTo(params ListeningMode[] modes) =>
            FindOutput() is UInt32 id && modes.Any(m => m != GetMode() && Supports(id, m));

        public static Boolean SetMode(ListeningMode mode)
        {
            var id = FindOutput();
            return id.HasValue && Supports(id.Value, mode)
                && Audio.Write(id.Value, ModeSelector, CoreAudio.ScopeGlobal, (UInt32)mode);
        }

        // macOS refuses some modes, such as noise cancellation, unless both AirPods are in the ears.
        // "iesb" holds the state of each one: 1 = in ear, 2 = out of ear, 3 = in case.
        public static Boolean IsOneMissingFromEar() =>
            FindOutput() is UInt32 id
            && Audio.ReadPair(id, "iesb", CoreAudio.ScopeGlobal) is var (first, second)
            && (first != 1 || second != 1);

        // Goes to the next of the given modes, or to the first one if the current mode is not among them.
        // Skips the modes that macOS refuses at the moment.
        public static Boolean CycleMode(ListeningMode[] cycle)
        {
            var id = FindOutput();
            if (!id.HasValue)
            {
                return false;
            }
            var modes = cycle.Where(m => Supports(id.Value, m)).ToArray();
            var current = Array.IndexOf(modes, GetMode());
            for (var step = 1; step <= modes.Length; step++)
            {
                var next = (current + step) % modes.Length;
                if (next != current && SetMode(modes[next]))
                {
                    return true;
                }
            }
            return false;
        }

        public static Boolean IsOutput() =>
            FindOutput() is UInt32 id && Audio.Read(CoreAudio.SystemObject, "dOut", CoreAudio.ScopeGlobal) == id;

        public static Boolean UseAsOutput() =>
            FindOutput() is UInt32 id && Audio.Write(CoreAudio.SystemObject, "dOut", CoreAudio.ScopeGlobal, id);

        // The microphone is a separate device: an Apple audio device with input mute.
        private static UInt32? FindMicrophone()
        {
            var mics = Audio.Devices().Where(d =>
                IsAppleAudio(d) && Audio.Has(d, "mute", CoreAudio.ScopeInput)).ToArray();
            if (mics.Length == 0)
            {
                return null;
            }
            var current = Audio.Read(CoreAudio.SystemObject, "dIn ", CoreAudio.ScopeGlobal);
            return current.HasValue && mics.Contains(current.Value) ? current.Value : mics[0];
        }

        public static Boolean? IsMicrophoneMuted()
        {
            var raw = FindMicrophone() is UInt32 id ? Audio.Read(id, "mute", CoreAudio.ScopeInput) : null;
            return raw.HasValue ? raw.Value != 0 : null;
        }

        public static Boolean ToggleMicrophone() =>
            FindMicrophone() is UInt32 id
            && Audio.Read(id, "mute", CoreAudio.ScopeInput) is UInt32 muted
            && Audio.Write(id, "mute", CoreAudio.ScopeInput, muted == 0 ? 1u : 0u);

        // Slow (starts a process): do not call on the UI thread.
        public static Battery ReadBattery() => ParseBattery(BatterySource());

        private static String RunSystemProfiler()
        {
            var info = new ProcessStartInfo("/usr/sbin/system_profiler", "-json SPBluetoothDataType")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
            };
            using var process = Process.Start(info);
            var json = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return json;
        }

        internal static Battery ParseBattery(String json)
        {
            using var doc = JsonDocument.Parse(json);
            foreach (var section in doc.RootElement.GetProperty("SPBluetoothDataType").EnumerateArray())
            {
                if (!section.TryGetProperty("device_connected", out var devices))
                {
                    continue;
                }
                foreach (var device in devices.EnumerateArray().SelectMany(d => d.EnumerateObject()))
                {
                    // Mice and keyboards also report a single level.
                    if (Text(device.Value, "device_vendorID") != "0x004C"
                        || Text(device.Value, "device_minorType") is not ("Headphones" or "Headset"))
                    {
                        continue;
                    }
                    var battery = new Battery(
                        Text(device.Value, "device_batteryLevelLeft"),
                        Text(device.Value, "device_batteryLevelRight"),
                        Text(device.Value, "device_batteryLevelCase"),
                        Text(device.Value, "device_batteryLevelMain"));
                    if ((battery.Left ?? battery.Right ?? battery.Main) != null)
                    {
                        return battery;
                    }
                }
            }
            return null;
        }

        private static String Text(JsonElement e, String name) => e.TryGetProperty(name, out var v) ? v.GetString() : null;

        // "lsms" bits: 1 = noise cancellation, 2 = transparency, 4 = adaptive.
        private static Boolean Supports(UInt32 id, ListeningMode mode)
        {
            var mask = Audio.Read(id, SupportSelector, CoreAudio.ScopeGlobal) ?? 0;
            return mode switch
            {
                ListeningMode.NoiseCancellation => (mask & 1) != 0,
                ListeningMode.Transparency => (mask & 2) != 0,
                ListeningMode.Adaptive => (mask & 4) != 0,
                _ => false,
            };
        }
    }
}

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

    // "lstm" (current mode) and "lsms" (supported modes mask) are published in CoreAudio by Apple's
    // Bluetooth driver but are missing from the public SDK. If a macOS update removes them,
    // everything here behaves as if no AirPods were connected.
    internal static class AirPods
    {
        private const String ModeSelector = "lstm";
        private const String SupportSelector = "lsms";
        private const UInt32 TransportBluetooth = 0x626C7565; // blue

        // Fixed on purpose: the cycle chosen in the macOS AirPods settings (ListeningModeConfigs) is only
        // readable with an Apple entitlement. "lsms" is no substitute: it reports what the hardware
        // supports, not what the user chose.
        private static readonly ListeningMode[] CycleOrder =
        {
            ListeningMode.NoiseCancellation, ListeningMode.Transparency,
        };

        // Prefers the pair in use as output, in case more than one is connected.
        public static UInt32? FindOutput()
        {
            var found = CoreAudio.Devices().Where(d => CoreAudio.Has(d, ModeSelector, CoreAudio.ScopeGlobal)).ToArray();
            if (found.Length == 0)
            {
                return null;
            }
            var current = CoreAudio.Read(CoreAudio.SystemObject, "dOut", CoreAudio.ScopeGlobal);
            return current.HasValue && found.Contains(current.Value) ? current.Value : found[0];
        }

        public static ListeningMode GetMode()
        {
            var id = FindOutput();
            var raw = id.HasValue ? CoreAudio.Read(id.Value, ModeSelector, CoreAudio.ScopeGlobal) : null;
            return raw is >= 1 and <= 4 ? (ListeningMode)raw.Value : ListeningMode.Unknown;
        }

        public static Boolean SetMode(ListeningMode mode)
        {
            var id = FindOutput();
            return id.HasValue && Supports(id.Value, mode)
                && CoreAudio.Write(id.Value, ModeSelector, CoreAudio.ScopeGlobal, (UInt32)mode);
        }

        public static Boolean CycleMode()
        {
            var id = FindOutput();
            if (!id.HasValue)
            {
                return false;
            }
            var modes = CycleOrder.Where(m => Supports(id.Value, m)).ToArray();
            return modes.Length > 0 && SetMode(modes[(Array.IndexOf(modes, GetMode()) + 1) % modes.Length]);
        }

        public static Boolean IsOutput() =>
            FindOutput() is UInt32 id && CoreAudio.Read(CoreAudio.SystemObject, "dOut", CoreAudio.ScopeGlobal) == id;

        public static Boolean UseAsOutput() =>
            FindOutput() is UInt32 id && CoreAudio.Write(CoreAudio.SystemObject, "dOut", CoreAudio.ScopeGlobal, id);

        // The microphone is a separate device: Bluetooth, with input mute and Apple's ear detection.
        private static UInt32? FindMicrophone()
        {
            var mics = CoreAudio.Devices().Where(d =>
                CoreAudio.Read(d, "tran", CoreAudio.ScopeGlobal) == TransportBluetooth
                && CoreAudio.Has(d, "iede", CoreAudio.ScopeGlobal)
                && CoreAudio.Has(d, "mute", CoreAudio.ScopeInput)).ToArray();
            if (mics.Length == 0)
            {
                return null;
            }
            var current = CoreAudio.Read(CoreAudio.SystemObject, "dIn ", CoreAudio.ScopeGlobal);
            return current.HasValue && mics.Contains(current.Value) ? current.Value : mics[0];
        }

        public static Boolean? IsMicrophoneMuted()
        {
            var raw = FindMicrophone() is UInt32 id ? CoreAudio.Read(id, "mute", CoreAudio.ScopeInput) : null;
            return raw.HasValue ? raw.Value != 0 : null;
        }

        public static Boolean ToggleMicrophone() =>
            FindMicrophone() is UInt32 id
            && CoreAudio.Read(id, "mute", CoreAudio.ScopeInput) is UInt32 muted
            && CoreAudio.Write(id, "mute", CoreAudio.ScopeInput, muted == 0 ? 1u : 0u);

        // Slow (starts a process): do not call on the UI thread.
        public static (String Left, String Right, String Case)? ReadBattery()
        {
            var info = new ProcessStartInfo("/usr/sbin/system_profiler", "-json SPBluetoothDataType")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
            };
            using var process = Process.Start(info);
            var json = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            using var doc = JsonDocument.Parse(json);
            foreach (var section in doc.RootElement.GetProperty("SPBluetoothDataType").EnumerateArray())
            {
                if (!section.TryGetProperty("device_connected", out var devices))
                {
                    continue;
                }
                foreach (var device in devices.EnumerateArray().SelectMany(d => d.EnumerateObject()))
                {
                    var left = Text(device.Value, "device_batteryLevelLeft");
                    var right = Text(device.Value, "device_batteryLevelRight");
                    if (Text(device.Value, "device_vendorID") == "0x004C" && (left ?? right) != null)
                    {
                        return (left ?? "–", right ?? "–", Text(device.Value, "device_batteryLevelCase") ?? "–");
                    }
                }
            }
            return null;
        }

        private static String Text(JsonElement e, String name) => e.TryGetProperty(name, out var v) ? v.GetString() : null;

        // "lsms" bits: 1 = noise cancellation, 2 = transparency, 4 = adaptive.
        private static Boolean Supports(UInt32 id, ListeningMode mode)
        {
            var mask = CoreAudio.Read(id, SupportSelector, CoreAudio.ScopeGlobal) ?? 0;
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

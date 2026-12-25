namespace Loupedeck.ListeningModesPlugin.Tests
{
    using Xunit;

    // A simulated Mac. AirPods are two devices, an output and a microphone, as in macOS.
    internal sealed class FakeMac : IAudio
    {
        public const UInt32 Speakers = 10;
        public const UInt32 BuiltInMic = 11;
        public const UInt32 Output = 20;
        public const UInt32 Mic = 21;

        private readonly Dictionary<(UInt32 Id, String Selector, UInt32 Scope), UInt32> _values = new();
        private readonly Dictionary<UInt32, (UInt32, UInt32)> _ears = new();
        private readonly List<UInt32> _devices = new();
        private readonly HashSet<UInt32> _outputs = new();

        public Boolean Broken { get; set; }
        public HashSet<ListeningMode> Refused { get; } = new();
        public List<ListeningMode> ModeWrites { get; } = new();

        public FakeMac()
        {
            this.AddDevice(Speakers, "bltn", isOutput: true);
            this.AddDevice(BuiltInMic, "bltn", isOutput: false);
            this.Set(BuiltInMic, "mute", 0, CoreAudio.ScopeInput);
            this.Set(CoreAudio.SystemObject, "dOut", Speakers);
            this.Set(CoreAudio.SystemObject, "dIn ", BuiltInMic);
        }

        public void AddDevice(UInt32 id, String transport, Boolean isOutput)
        {
            this._devices.Add(id);
            this.Set(id, "tran", CoreAudio.Code(transport));
            if (isOutput)
            {
                this._outputs.Add(id);
            }
        }

        // support: 1 = noise cancellation, 2 = transparency, 4 = adaptive; null = model without listening modes.
        public FakeMac Connect(ListeningMode mode = ListeningMode.Transparency, UInt32? support = 7, UInt32 output = Output, UInt32 mic = Mic)
        {
            this.AddDevice(output, "blue", isOutput: true);
            this.Set(output, "iaap", 1);
            if (support.HasValue)
            {
                this.Set(output, "lstm", (UInt32)mode);
                this.Set(output, "lsms", support.Value);
                this._ears[output] = (1, 1);
            }
            this.AddDevice(mic, "blue", isOutput: false);
            this.Set(mic, "iaap", 1);
            this.Set(mic, "mute", 0, CoreAudio.ScopeInput);
            this.Set(CoreAudio.SystemObject, "dOut", output);
            return this;
        }

        public void Disconnect()
        {
            this._devices.RemoveAll(d => d is Output or Mic);
            this.Set(CoreAudio.SystemObject, "dOut", Speakers);
        }

        // macOS refuses noise cancellation with one AirPod out of the ear.
        public void TakeOneOut()
        {
            this._ears[Output] = (1, 3);
            this.Refused.Add(ListeningMode.NoiseCancellation);
        }

        public void Set(UInt32 id, String selector, UInt32 value, UInt32? scope = null) =>
            this._values[(id, selector, scope ?? CoreAudio.ScopeGlobal)] = value;

        public UInt32 Get(UInt32 id, String selector, UInt32? scope = null) => this._values[(id, selector, scope ?? CoreAudio.ScopeGlobal)];

        public UInt32[] Devices() => this.Broken ? throw new InvalidOperationException("broken") : this._devices.ToArray();

        public Boolean HasOutput(UInt32 id) => this._outputs.Contains(id);

        public Boolean Has(UInt32 id, String selector, UInt32 scope) => this._values.ContainsKey((id, selector, scope));

        public UInt32? Read(UInt32 id, String selector, UInt32 scope) =>
            this._values.TryGetValue((id, selector, scope), out var value) ? value : null;

        public (UInt32 First, UInt32 Second)? ReadPair(UInt32 id, String selector, UInt32 scope) =>
            selector == "iesb" && this._ears.TryGetValue(id, out var ears) ? ears : null;

        public Boolean Write(UInt32 id, String selector, UInt32 scope, UInt32 value)
        {
            if (!this.Has(id, selector, scope))
            {
                return false;
            }
            if (selector == "lstm")
            {
                this.ModeWrites.Add((ListeningMode)value);
                if (this.Refused.Contains((ListeningMode)value))
                {
                    return false;
                }
            }
            this.Set(id, selector, value, scope);
            return true;
        }
    }

    // Starts every test with a simulated Mac without AirPods. Nothing real is read or changed.
    [Collection("Plugin")]
    public abstract class PluginTest : IDisposable
    {
        internal FakeMac Mac { get; } = new();
        internal PluginLogFile Log { get; } = new();
        internal List<String> Notifications { get; } = new();
        internal String BatteryJson { get; set; } = BatteryReport();

        protected PluginTest()
        {
            PluginLog.Init(this.Log);
            PluginResources.Init(typeof(ListeningModesPlugin).Assembly);
            AirPods.Audio = this.Mac;
            AirPods.BatterySource = () => this.BatteryJson;
            Notification.Sender = (title, message) => this.Notifications.Add(message);
            AirPodsMonitor.Refresh();
        }

        public virtual void Dispose()
        {
            AirPodsMonitor.Stop();
            AirPods.Audio = new FakeMac();
            AirPodsMonitor.Refresh();
        }

        internal void Connect(ListeningMode mode = ListeningMode.Transparency, UInt32? support = 7)
        {
            this.Mac.Connect(mode, support);
            AirPodsMonitor.Refresh();
        }

        // The format of `system_profiler -json SPBluetoothDataType`.
        internal static String BatteryReport(params String[] devices) =>
            "{\"SPBluetoothDataType\":[{\"controller_properties\":{}},{\"device_connected\":[" + String.Join(",", devices) + "]}]}";

        internal static String Device(String type, String vendor = "0x004C", String left = null, String right = null, String box = null, String main = null)
        {
            var fields = new Dictionary<String, String>
            {
                ["device_minorType"] = type,
                ["device_vendorID"] = vendor,
                ["device_batteryLevelLeft"] = left,
                ["device_batteryLevelRight"] = right,
                ["device_batteryLevelCase"] = box,
                ["device_batteryLevelMain"] = main,
            };
            return "{\"Device\":{" + String.Join(",", fields.Where(f => f.Value != null).Select(f => $"\"{f.Key}\":\"{f.Value}\"")) + "}}";
        }
    }

    // The plugin state is static, so the tests run one at a time.
    [CollectionDefinition("Plugin", DisableParallelization = true)]
    public class PluginCollection
    {
    }
}

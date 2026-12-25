namespace Loupedeck.ListeningModesPlugin.Tests
{
    using Xunit;
    using Xunit.Abstractions;

    // Talks to the real CoreAudio without changing anything.
    [Collection("Plugin")]
    public class CoreAudioTests
    {
        [Fact]
        public void CodesFollowTheAppleFormat() => Assert.Equal(0x626C7565u, CoreAudio.Code("blue"));

        [MacFact]
        public void ReadsRealDevices()
        {
            var audio = new CoreAudio();
            Assert.All(audio.Devices(), id => Assert.NotNull(audio.Read(id, "tran", CoreAudio.ScopeGlobal)));
        }

        [MacFact]
        public void MissingPropertiesAreNotErrors()
        {
            var audio = new CoreAudio();
            Assert.False(audio.Has(CoreAudio.SystemObject, "zzzz", CoreAudio.ScopeGlobal));
            Assert.Null(audio.Read(CoreAudio.SystemObject, "zzzz", CoreAudio.ScopeGlobal));
            Assert.Null(audio.ReadPair(CoreAudio.SystemObject, "zzzz", CoreAudio.ScopeGlobal));
            Assert.False(audio.Write(CoreAudio.SystemObject, "zzzz", CoreAudio.ScopeGlobal, 0));
        }
    }

    // Changes the mode and the microphone of the connected AirPods, then restores them.
    // Runs only with AIRPODS_TESTS=1. Wear both AirPods and do not use the ring meanwhile.
    [Collection("Plugin")]
    public class RealAirPodsTests : IDisposable
    {
        private readonly ITestOutputHelper _output;

        public RealAirPodsTests(ITestOutputHelper output)
        {
            this._output = output;
            AirPods.Audio = new CoreAudio();
        }

        public void Dispose() => AirPods.Audio = new FakeMac();

        [AirPodsFact]
        public void ModesCanBeSetAndRead()
        {
            Assert.True(AirPods.IsConnected(), "Connect the AirPods to this Mac.");
            var original = AirPods.GetMode();
            Assert.NotEqual(ListeningMode.Unknown, original);
            var oneMissing = AirPods.IsOneMissingFromEar();
            try
            {
                foreach (var mode in new[] { ListeningMode.NoiseCancellation, ListeningMode.Adaptive, ListeningMode.Transparency })
                {
                    var ok = AirPods.SetMode(mode);
                    Thread.Sleep(2500);
                    this._output.WriteLine($"{mode}: accepted={ok}, now={AirPods.GetMode()}, oneMissing={oneMissing}");
                    Assert.True(ok || oneMissing || !AirPods.CanSwitchTo(mode), $"{mode} was refused");
                    if (ok)
                    {
                        Assert.Equal(mode, AirPods.GetMode());
                    }
                }
            }
            finally
            {
                AirPods.SetMode(original);
                Thread.Sleep(2500);
            }
            Assert.Equal(original, AirPods.GetMode());
        }

        [AirPodsFact]
        public void MicrophoneCanBeToggled()
        {
            var original = AirPods.IsMicrophoneMuted();
            Assert.NotNull(original);
            Assert.True(AirPods.ToggleMicrophone());
            Thread.Sleep(500);
            var toggled = AirPods.IsMicrophoneMuted();
            Assert.True(AirPods.ToggleMicrophone());
            Thread.Sleep(500);
            Assert.Equal((!original, original), (toggled, AirPods.IsMicrophoneMuted()));
        }
    }

    public sealed class MacFactAttribute : FactAttribute
    {
        public MacFactAttribute() => this.Skip = OperatingSystem.IsMacOS() ? null : "Needs macOS";
    }

    public sealed class AirPodsFactAttribute : FactAttribute
    {
        public AirPodsFactAttribute() =>
            this.Skip = Environment.GetEnvironmentVariable("AIRPODS_TESTS") == "1" ? null : "Needs real AirPods: run with AIRPODS_TESTS=1";
    }
}

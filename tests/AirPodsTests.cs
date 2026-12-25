namespace Loupedeck.ListeningModesPlugin.Tests
{
    using Xunit;
    using static Loupedeck.ListeningModesPlugin.ListeningMode;

    public class AirPodsTests : PluginTest
    {
        [Fact]
        public void WithoutAirPodsEverythingFailsSafely()
        {
            Assert.False(AirPods.IsConnected());
            Assert.Equal(Unknown, AirPods.GetMode());
            Assert.False(AirPods.SetMode(Transparency));
            Assert.False(AirPods.CycleMode(new[] { NoiseCancellation, Transparency }));
            Assert.False(AirPods.CanSwitchTo(Transparency));
            Assert.False(AirPods.IsOneMissingFromEar());
            Assert.False(AirPods.IsOutput());
            Assert.False(AirPods.UseAsOutput());
            Assert.Null(AirPods.IsMicrophoneMuted());
            Assert.False(AirPods.ToggleMicrophone());
        }

        [Fact]
        public void IgnoresBluetoothHeadphonesFromOtherBrands()
        {
            this.Mac.AddDevice(30, "blue", isOutput: true);
            Assert.False(AirPods.IsConnected());
        }

        [Fact]
        public void PrefersTheAirPodsInUseAsOutput()
        {
            this.Mac.Connect(NoiseCancellation, output: 40, mic: 41);
            this.Mac.Connect(Transparency);
            Assert.Equal(Transparency, AirPods.GetMode());
            this.Mac.Set(CoreAudio.SystemObject, "dOut", 40);
            Assert.Equal(NoiseCancellation, AirPods.GetMode());
        }

        [Fact]
        public void PrefersTheMicrophoneInUse()
        {
            this.Mac.Connect(output: 40, mic: 41);
            this.Mac.Connect();
            this.Mac.Set(CoreAudio.SystemObject, "dIn ", FakeMac.Mic);
            Assert.True(AirPods.ToggleMicrophone());
            Assert.Equal(1u, this.Mac.Get(FakeMac.Mic, "mute", CoreAudio.ScopeInput));
            Assert.Equal(0u, this.Mac.Get(41, "mute", CoreAudio.ScopeInput));
        }

        [Theory]
        [InlineData(1, NoiseCancellation)]
        [InlineData(2, Transparency)]
        [InlineData(4, Adaptive)]
        public void OnlySetsTheModesTheModelHas(UInt32 support, ListeningMode supported)
        {
            this.Connect(Off, support);
            foreach (var mode in new[] { NoiseCancellation, Transparency, Adaptive, Off, Unknown })
            {
                Assert.Equal(mode == supported, AirPods.SetMode(mode));
            }
            Assert.Equal(new[] { supported }, this.Mac.ModeWrites);
        }

        [Theory]
        [InlineData(0u)]
        [InlineData(9u)]
        public void AnUnexpectedModeValueIsUnknown(UInt32 raw)
        {
            this.Connect((ListeningMode)raw);
            Assert.Equal(Unknown, AirPods.GetMode());
        }

        [Fact]
        public void CycleGoesThroughEveryModeInOrder()
        {
            this.Connect(Transparency);
            var cycle = new[] { NoiseCancellation, Adaptive, Transparency };
            foreach (var expected in new[] { NoiseCancellation, Adaptive, Transparency, NoiseCancellation })
            {
                Assert.True(AirPods.CycleMode(cycle));
                Assert.Equal(expected, AirPods.GetMode());
            }
        }

        [Fact]
        public void CycleStartsAtTheFirstModeWhenTheCurrentOneIsNotInIt()
        {
            this.Connect(Adaptive);
            Assert.True(AirPods.CycleMode(new[] { NoiseCancellation, Transparency }));
            Assert.Equal(NoiseCancellation, AirPods.GetMode());
        }

        [Fact]
        public void CycleSkipsModesTheModelDoesNotHave()
        {
            this.Connect(NoiseCancellation, support: 3);
            Assert.True(AirPods.CycleMode(new[] { NoiseCancellation, Adaptive, Transparency }));
            Assert.Equal(Transparency, AirPods.GetMode());
        }

        [Fact]
        public void CycleSkipsModesRefusedByMacOS()
        {
            this.Connect(Transparency);
            this.Mac.TakeOneOut();
            var cycle = new[] { NoiseCancellation, Adaptive, Transparency };
            Assert.True(AirPods.CycleMode(cycle));
            Assert.Equal(Adaptive, AirPods.GetMode());
            Assert.True(AirPods.CycleMode(cycle));
            Assert.Equal(Transparency, AirPods.GetMode());
        }

        [Fact]
        public void CycleFailsWhenTheOnlyOtherModeIsRefused()
        {
            this.Connect(Transparency);
            this.Mac.TakeOneOut();
            Assert.False(AirPods.CycleMode(new[] { NoiseCancellation, Transparency }));
            Assert.Equal(Transparency, AirPods.GetMode());
            Assert.Equal(new[] { NoiseCancellation }, this.Mac.ModeWrites);
        }

        [Fact]
        public void EmptyCycleDoesNothing()
        {
            this.Connect();
            Assert.False(AirPods.CycleMode(Array.Empty<ListeningMode>()));
            Assert.Empty(this.Mac.ModeWrites);
        }

        [Fact]
        public void ModelWithoutListeningModesKeepsTheOtherFeatures()
        {
            this.Connect(support: null);
            Assert.True(AirPods.IsConnected());
            Assert.Equal(Unknown, AirPods.GetMode());
            Assert.False(AirPods.CanSwitchTo(NoiseCancellation, Transparency, Adaptive));
            Assert.False(AirPods.IsOneMissingFromEar());
            Assert.True(AirPods.ToggleMicrophone());
            Assert.True(AirPods.UseAsOutput());
        }

        [Fact]
        public void KnowsWhenAnAirPodIsOutOfTheEar()
        {
            this.Connect();
            Assert.False(AirPods.IsOneMissingFromEar());
            this.Mac.TakeOneOut();
            Assert.True(AirPods.IsOneMissingFromEar());
        }

        [Fact]
        public void ToggleMicrophoneOnlyTouchesTheAirPods()
        {
            this.Connect();
            Assert.True(AirPods.ToggleMicrophone());
            Assert.True(AirPods.IsMicrophoneMuted());
            Assert.True(AirPods.ToggleMicrophone());
            Assert.False(AirPods.IsMicrophoneMuted());
            Assert.Equal(0u, this.Mac.Get(FakeMac.BuiltInMic, "mute", CoreAudio.ScopeInput));
        }

        [Fact]
        public void UseAsOutputSwitchesFromTheSpeakers()
        {
            this.Connect();
            this.Mac.Set(CoreAudio.SystemObject, "dOut", FakeMac.Speakers);
            Assert.False(AirPods.IsOutput());
            Assert.True(AirPods.UseAsOutput());
            Assert.True(AirPods.IsOutput());
        }
    }

    public class BatteryTests : PluginTest
    {
        private static String Read(params String[] devices) =>
            AirPods.ParseBattery(BatteryReport(devices))?.ToString().ReplaceLineEndings("|");

        [Fact]
        public void ReadsEachPart() =>
            Assert.Equal("L 94% R 100%|Case 82%", Read(Device("Headphones", left: "94%", right: "100%", box: "82%")));

        [Fact]
        public void WorksWithoutTheCase() => Assert.Equal("L 50% R 48%", Read(Device("Headphones", left: "50%", right: "48%")));

        [Fact]
        public void WorksWithOnlyOneAirPod() => Assert.Equal("L – R 48%", Read(Device("Headphones", right: "48%")));

        [Fact]
        public void ReadsModelsWithASingleBattery() => Assert.Equal("64%", Read(Device("Headphones", main: "64%")));

        [Fact]
        public void IgnoresMiceKeyboardsAndOtherBrands() =>
            Assert.Null(Read(Device("Mouse", main: "11%"), Device("Keyboard", main: "9%"), Device("Headphones", vendor: "0x05D6", main: "70%")));

        [Fact]
        public void FindsTheAirPodsAfterOtherDevices() =>
            Assert.Equal("64%", Read(Device("Mouse", main: "11%"), Device("Headphones"), Device("Headset", main: "64%")));

        [Fact]
        public void NothingConnected() => Assert.Null(AirPods.ParseBattery("{\"SPBluetoothDataType\":[{\"device_not_connected\":[]}]}"));
    }
}

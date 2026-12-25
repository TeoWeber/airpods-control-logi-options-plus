namespace Loupedeck.ListeningModesPlugin.Tests
{
    using Xunit;
    using static Loupedeck.ListeningModesPlugin.ListeningMode;

    public class ActionTests : PluginTest
    {
        [Theory]
        [InlineData("anc-transparency", NoiseCancellation, Transparency)]
        [InlineData("anc-adaptive", NoiseCancellation, Adaptive)]
        [InlineData("adaptive-transparency", Adaptive, Transparency)]
        [InlineData("all", NoiseCancellation, Adaptive, Transparency)]
        [InlineData(null, NoiseCancellation, Transparency)]
        [InlineData("removed-in-the-future", NoiseCancellation, Transparency)]
        public void EachCycleSwitchesBetweenItsModes(String parameter, params ListeningMode[] modes)
        {
            this.Connect(modes[^1]);
            var action = new CycleModeCommand();
            foreach (var mode in modes)
            {
                action.Click(parameter);
                Assert.Equal(mode, AirPods.GetMode());
            }
            Assert.Empty(this.Notifications);
        }

        [Theory]
        [InlineData(NoiseCancellation, "Mode: ANC", "mode-anc")]
        [InlineData(Transparency, "Mode: Transparency", "mode-transparency")]
        [InlineData(Adaptive, "Mode: Adaptive", "mode-adaptive")]
        [InlineData(Off, "Mode: Off", "mode-off")]
        [InlineData(Unknown, "Switch Listening Mode", "mode-unknown")]
        public void CycleShowsTheCurrentMode(ListeningMode mode, String text, String icon)
        {
            this.Connect(mode);
            var action = new CycleModeCommand();
            Assert.Equal(text, action.Text("all"));
            Assert.Equal(icon, action.Icon("all"));
        }

        [Theory]
        [InlineData("anc", NoiseCancellation)]
        [InlineData("adaptive", Adaptive)]
        [InlineData("transparency", Transparency)]
        public void EachModeActionSetsAndMarksItsMode(String parameter, ListeningMode mode)
        {
            this.Connect(Off);
            var action = new ListeningModeCommand();
            Assert.Equal($"mode-{parameter}", action.Icon(parameter));
            action.Click(parameter);
            Assert.Equal(mode, AirPods.GetMode());
            Assert.Equal($"mode-{parameter}-active", action.Icon(parameter));
            Assert.StartsWith("✓ ", action.Text(parameter));
            Assert.Single(action.Parameters.Keys, p => action.Text(p).StartsWith("✓ "));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("removed-in-the-future")]
        public void UnknownModeActionDoesNothing(String parameter)
        {
            this.Connect();
            var action = new ListeningModeCommand();
            action.Click(parameter);
            Assert.Empty(this.Mac.ModeWrites);
            Assert.Equal("Listening Mode", action.Text(parameter));
            Assert.Equal("mode-unknown", action.Icon(parameter));
        }

        [Fact]
        public void MicrophoneShowsWhatTheClickWillDo()
        {
            this.Connect();
            var action = new MicrophoneCommand();
            Assert.Equal(("Mute Microphone", "mic-on"), (action.Text(), action.Icon()));
            action.Click();
            Assert.Equal(("Unmute Microphone", "mic-muted"), (action.Text(), action.Icon()));
        }

        [Fact]
        public void OutputIsMarkedWhenInUse()
        {
            this.Connect();
            this.Mac.Set(CoreAudio.SystemObject, "dOut", FakeMac.Speakers);
            AirPodsMonitor.Refresh();
            var action = new UseAsOutputCommand();
            Assert.Equal(("Listen on AirPods", "output"), (action.Text(), action.Icon()));
            action.Click();
            Assert.Equal(("✓ Listen on AirPods", "output-active"), (action.Text(), action.Icon()));
        }

        [Fact]
        public void WithoutAirPodsEveryActionSaysSo()
        {
            foreach (var action in new PluginDynamicCommand[]
            {
                new CycleModeCommand(), new ListeningModeCommand(), new MicrophoneCommand(), new UseAsOutputCommand(), new BatteryCommand(),
            })
            {
                foreach (var parameter in action.Parameters.Keys.DefaultIfEmpty(null))
                {
                    Assert.Contains("(not connected)", action.Text(parameter));
                    Assert.Equal("disconnected", action.Icon(parameter));
                }
            }
        }

        [Fact]
        public void ExplainsThatAirPodsAreNotConnected()
        {
            new CycleModeCommand().Click("all");
            Assert.Equal(new[] { "Connect your AirPods to this Mac." }, this.Notifications);
        }

        [Fact]
        public void ExplainsThatBothAirPodsMustBeWorn()
        {
            this.Connect(Transparency);
            this.Mac.TakeOneOut();
            new CycleModeCommand().Click("anc-transparency");
            new ListeningModeCommand().Click("anc");
            Assert.Equal(Enumerable.Repeat("Wear both AirPods to use this mode.", 2), this.Notifications);
        }

        [Fact]
        public void ExplainsThatTheModelDoesNotHaveTheMode()
        {
            this.Connect(support: null);
            new CycleModeCommand().Click("all");
            new ListeningModeCommand().Click("adaptive");
            Assert.Equal(Enumerable.Repeat("These AirPods do not have this mode.", 2), this.Notifications);
        }

        [Fact]
        public void ExplainsAnyOtherRefusal()
        {
            this.Connect(Transparency);
            this.Mac.Refused.Add(Adaptive);
            new ListeningModeCommand().Click("adaptive");
            Assert.Equal(new[] { "This mode is not available right now." }, this.Notifications);
            Assert.Contains(this.Log.Lines, l => l.StartsWith("WARN Adaptive: failed"));
        }

        [Theory]
        [InlineData("100%", "battery-full")]
        [InlineData("71%", "battery-full")]
        [InlineData("70%", "battery-medium")]
        [InlineData("36%", "battery-medium")]
        [InlineData("35%", "battery-low")]
        [InlineData("11%", "battery-low")]
        [InlineData("10%", "battery-empty")]
        [InlineData("?", "battery-full")]
        public void BatteryIconFollowsTheLowestAirPod(String left, String icon)
        {
            this.Connect();
            this.BatteryJson = BatteryReport(Device("Headphones", left: left, right: "100%", box: "5%"));
            var action = new BatteryCommand();
            action.Update();
            Assert.Equal(icon, action.Icon());
            Assert.StartsWith($"L {left} R 100%", action.Text());
        }

        [Fact]
        public void BatteryUnknownWhenNotReported()
        {
            this.Connect();
            var action = new BatteryCommand();
            action.Update();
            Assert.Equal(("Battery unknown", "battery-empty"), (action.Text(), action.Icon()));
        }

        [Fact]
        public void BatteryRecoversFromAFailedReading()
        {
            this.Connect();
            var action = new BatteryCommand();
            this.BatteryJson = "not json";
            action.Update();
            Assert.Contains("ERROR Could not read the battery", this.Log.Lines);
            this.BatteryJson = BatteryReport(Device("Headphones", main: "64%"));
            action.Update();
            Assert.Equal("64%", action.Text());
        }

        [Fact]
        public void BatteryUpdatesOnLoadConnectionAndClick()
        {
            var action = new BatteryCommand();
            action.Load();
            try
            {
                this.BatteryJson = BatteryReport(Device("Headphones", main: "64%"));
                Eventually(() => { this.Mac.Disconnect(); AirPodsMonitor.Refresh(); this.Connect(); return action.Text() == "64%"; });
                this.BatteryJson = BatteryReport(Device("Headphones", main: "20%"));
                Eventually(() => { action.Click(); return action.Text() == "20%"; });
            }
            finally
            {
                action.Unload();
            }
        }

        private static void Eventually(Func<Boolean> condition) =>
            Assert.True(SpinWait.SpinUntil(() => { Thread.Sleep(20); return condition(); }, TimeSpan.FromSeconds(5)));
    }

    public class MonitorTests : PluginTest
    {
        // The icons on the ring must follow changes made elsewhere, such as in the macOS menu.
        [Fact]
        public void LoadedActionsRedrawEveryParameterWhenTheStateChanges()
        {
            this.Connect(Transparency);
            foreach (var action in new PluginDynamicCommand[] { new CycleModeCommand(), new ListeningModeCommand(), new MicrophoneCommand(), new UseAsOutputCommand() })
            {
                action.Load();
                action.Redraws.Clear();
                this.Mac.Set(FakeMac.Output, "lstm", (UInt32)Adaptive);
                AirPodsMonitor.Refresh();
                Assert.All(action.Parameters.Keys.DefaultIfEmpty(null), p => Assert.Contains(p, action.Redraws));

                action.Unload();
                action.Redraws.Clear();
                this.Mac.Set(FakeMac.Output, "lstm", (UInt32)Transparency);
                AirPodsMonitor.Refresh();
                Assert.Empty(action.Redraws);
            }
        }

        [Fact]
        public void NotifiesOnlyWhenSomethingChanged()
        {
            var changes = 0;
            void Count() => changes++;
            AirPodsMonitor.Changed += Count;
            try
            {
                AirPodsMonitor.Refresh();
                Assert.Equal(0, changes);
                this.Connect();
                Assert.Equal(1, changes);
                this.Mac.Set(FakeMac.Mic, "mute", 1, CoreAudio.ScopeInput);
                AirPodsMonitor.Refresh();
                Assert.Equal(2, changes);
                this.Mac.Set(CoreAudio.SystemObject, "dOut", FakeMac.Speakers);
                AirPodsMonitor.Refresh();
                Assert.Equal(3, changes);
                this.Mac.Disconnect();
                AirPodsMonitor.Refresh();
                Assert.Equal(4, changes);
                Assert.False(AirPodsMonitor.Connected);
            }
            finally
            {
                AirPodsMonitor.Changed -= Count;
            }
        }

        [Fact]
        public void AReadingErrorIsLoggedAndDoesNotStopThePlugin()
        {
            this.Mac.Broken = true;
            AirPodsMonitor.Refresh();
            Assert.Contains("ERROR Could not read the AirPods state", this.Log.Lines);
            this.Mac.Broken = false;
            this.Connect();
            Assert.True(AirPodsMonitor.Connected);
        }

        [Fact]
        public void ThePluginWatchesTheAirPodsWhileLoaded()
        {
            var plugin = new ListeningModesPlugin();
            Assert.True(plugin.HasNoApplication && plugin.UsesApplicationApiOnly);
            this.Mac.Connect();
            plugin.Load();
            Assert.True(SpinWait.SpinUntil(() => AirPodsMonitor.Connected, TimeSpan.FromSeconds(5)));
            plugin.Unload();
        }
    }
}

using HDL.Core;
using HDL.UI;
using Xunit;

namespace HDL.Tests
{
    [Collection("Strings")]
    public class PresenterTests
    {
        // DesktopMode is internal, so theory data names it by string.
        private static DesktopMode Parse(string name) => (DesktopMode)System.Enum.Parse(typeof(DesktopMode), name);

        [Theory]
        [InlineData("Tray")]
        [InlineData("Taskbar")]
        [InlineData("None")]
        public void BigPicture_IgnoresDesktopMode(string desktop)
        {
            Strings.Portuguese = false;
            var (kicker, value) = Presenter.Status(Mode.BigPicture, Parse(desktop));
            Assert.Equal("If Windows started now, Hydra would open", kicker);
            Assert.Equal("In Big Picture", value);
        }

        [Theory]
        [InlineData("Tray", "If Windows started now, Hydra would open", "In the tray")]
        [InlineData("Taskbar", "If Windows started now, Hydra would open", "Minimized")]
        [InlineData("None", "If Windows started now, Hydra", "Would not open")]
        public void Desktop_FollowsDesktopMode(string desktop, string kicker, string value)
        {
            Strings.Portuguese = false;
            Assert.Equal((kicker, value), Presenter.Status(Mode.Desktop, Parse(desktop)));
        }

        [Fact]
        public void Status_InPortuguese()
        {
            Strings.Portuguese = true;
            try
            {
                Assert.Equal(("Se o Windows iniciasse agora, o Hydra abriria", "Em Big Picture"), Presenter.Status(Mode.BigPicture, DesktopMode.Tray));
                Assert.Equal(("Se o Windows iniciasse agora, o Hydra abriria", "Na bandeja"), Presenter.Status(Mode.Desktop, DesktopMode.Tray));
                Assert.Equal(("Se o Windows iniciasse agora, o Hydra abriria", "Minimizado"), Presenter.Status(Mode.Desktop, DesktopMode.Taskbar));
                Assert.Equal(("Se o Windows iniciasse agora, o Hydra", "Não abriria"), Presenter.Status(Mode.Desktop, DesktopMode.None));
            }
            finally { Strings.Portuguese = false; }
        }

        [Fact]
        public void DisplayMeta_Connected()
        {
            Strings.Portuguese = false;
            Assert.Equal("HDMI · 2560 × 1440 · connected", Presenter.DisplayMeta("HDMI", 2560, 1440, connected: true));
        }

        [Fact]
        public void DisplayMeta_ConnectedWithoutResolution()
        {
            Strings.Portuguese = false;
            Assert.Equal("HDMI · connected", Presenter.DisplayMeta("HDMI", 0, 0, connected: true));
        }

        [Fact]
        public void DisplayMeta_Disconnected_HidesResolution()
        {
            Strings.Portuguese = false;
            Assert.Equal("DisplayPort · not connected", Presenter.DisplayMeta("DisplayPort", 2560, 1440, connected: false));
        }

        [Fact]
        public void DisplayMeta_TranslatesConnectorAndState()
        {
            Strings.Portuguese = true;
            try
            {
                Assert.Equal("Interno · 1920 × 1080 · conectada", Presenter.DisplayMeta("Internal", 1920, 1080, connected: true));
                Assert.Equal("Outro · desconectada", Presenter.DisplayMeta(null, 0, 0, connected: false));
            }
            finally { Strings.Portuguese = false; }
        }
    }
}

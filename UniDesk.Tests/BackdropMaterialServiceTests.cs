using UniDesk.Helpers;

namespace UniDesk.Tests;

public class BackdropMaterialServiceTests
{
    [Theory]
    [InlineData(10, 0, 19045, false)]
    [InlineData(10, 0, 22000, false)]
    [InlineData(10, 0, 22621, true)]
    [InlineData(10, 0, 26100, true)]
    public void IsSupported_ShouldRequireWindows11Build22621(
        int major,
        int minor,
        int build,
        bool expected)
    {
        Assert.Equal(
            expected,
            BackdropMaterialService.IsSupported(new Version(major, minor, build)));
    }

    [Theory]
    [InlineData(10, 0, 19045, false)]
    [InlineData(10, 0, 22000, true)]
    [InlineData(10, 0, 22621, true)]
    [InlineData(10, 0, 26300, true)]
    public void FrostedGlassHelper_ShouldRequireWindows11RoundedCornerBuild(
        int major,
        int minor,
        int build,
        bool expected)
    {
        Assert.Equal(
            expected,
            FrostedGlassHelper.IsSupported(new Version(major, minor, build)));
    }

    [Fact]
    public void FrostedGlassHelper_Apply_ShouldRoundTripEnableAndDisableCleanly()
    {
        if (!FrostedGlassHelper.IsSupported(Environment.OSVersion.Version))
        {
            return;
        }

        ClockLayoutTests.RunSta(() =>
        {
            var window = new System.Windows.Window
            {
                WindowStyle = System.Windows.WindowStyle.None,
                AllowsTransparency = true,
                Background = System.Windows.Media.Brushes.Transparent,
                ShowInTaskbar = false,
                ShowActivated = false,
                Width = 120,
                Height = 120,
                Left = -2000,
                Top = -2000
            };

            try
            {
                window.Show();
                Assert.True(FrostedGlassHelper.Apply(window, enable: true));
                Assert.True(FrostedGlassHelper.Apply(window, enable: false));
                Assert.True(FrostedGlassHelper.Apply(window, enable: true));
            }
            finally
            {
                window.Close();
            }
        });
    }
}

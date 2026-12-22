using System.IO;
using Clinora.UI.Bootstrap;
using Xunit;

namespace Clinora.UI.Tests;

public sealed class ScreenshotTests
{
    [Fact]
    public void Normal_start_does_not_enter_the_capture_mode()
        => Assert.Null(ScreenshotRunner.RequestedFolder([]));

    [Fact]
    public void The_folder_comes_from_the_command_line()
        => Assert.Equal(
            Path.GetFullPath("resimler"),
            ScreenshotRunner.RequestedFolder(["--capture-screenshots=\"resimler\""]));

    [Theory]
    [InlineData("Host=127.0.0.1;Database=clinora_ekran;Username=clinora", true)]
    [InlineData("Host=127.0.0.1;Database=clinora;Username=clinora", false)]
    [InlineData("Host=127.0.0.1;Username=clinora_ekran", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_the_sample_database_is_accepted(string? connection, bool expected)
        => Assert.Equal(expected, ScreenshotRunner.IsSampleDatabase(connection));
}

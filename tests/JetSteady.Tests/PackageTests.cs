using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace JetSteady.Tests;

/// <summary>Metadata the game and StationeersLaunchPad rely on to load the mod and upload it to the Workshop.</summary>
public class PackageTests
{
    private static readonly string AboutDir = (string)AppContext.GetData("JetSteady.Tests.About")!;
    private static readonly XElement About = XDocument.Load(Path.Combine(AboutDir, "About.xml")).Root!;

    [Fact]
    public void About_matches_the_code()
    {
        Assert.Equal(PluginInfo.ModId, About.Element("ModID")!.Value);
        Assert.Equal(PluginInfo.Name, About.Element("Name")!.Value);
        Assert.Equal(PluginInfo.Version, About.Element("Version")!.Value);
        Assert.Equal("Client", About.Element("ModSide")!.Value);
    }

    [Fact]
    public void Text_fits_the_Workshop_limits()
    {
        Assert.InRange(About.Element("Description")!.Value.Length, 1, 8000);
        Assert.InRange(About.Element("ChangeLog")!.Value.Length, 1, 8000);
        Assert.False(string.IsNullOrWhiteSpace(About.Element("InGameDescription")!.Value));
    }

    /// <summary>thumb.png is uploaded to Steam (1 MiB limit); Preview.png fills a 16:9 box in the game.</summary>
    [Theory]
    [InlineData("thumb.png")]
    [InlineData("Preview.png")]
    public void Images_are_16_by_9_png_files_under_1_MiB(string name)
    {
        byte[] png = File.ReadAllBytes(Path.Combine(AboutDir, name));
        Assert.Equal("\x89PNG", string.Concat(png.Take(4).Select(b => (char)b)));
        Assert.InRange(png.Length, 1, 1024 * 1024);
        int Size(int offset) => (png[offset] << 24) | (png[offset + 1] << 16) | (png[offset + 2] << 8) | png[offset + 3];
        Assert.Equal(16 / 9.0, Size(16) / (double)Size(20), 2);
    }
}

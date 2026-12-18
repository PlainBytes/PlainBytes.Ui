using System.Diagnostics;
using System.IO.Compression;
using System.Xml.Linq;

namespace PlainBytes.Ui.Tests;

/// <summary>Packs the package into a folder of its own and looks inside it.</summary>
public sealed class PackageTests : IDisposable
{
    private readonly string _output = Directory.CreateTempSubdirectory("plainbytes-ui-").FullName;

    [Fact]
    public async Task The_package_has_its_texts_both_frameworks_and_only_avalonia()
    {
        await DotNet("pack", Path.Combine(HardCodedValuesTests.AvaloniaFolder(), "PlainBytes.Ui.Avalonia"), "-o", _output, "-nodeReuse:false");

        using var package = ZipFile.OpenRead(Assert.Single(Directory.GetFiles(_output, "*.nupkg")));
        var files = package.Entries.Select(entry => entry.FullName).ToList();
        string[] expected =
        [
            "README.md",
            "LICENSE",
            "licenses/OFL-Archivo.txt",
            "licenses/OFL-JetBrainsMono.txt",
            "lib/net8.0/PlainBytes.Ui.Avalonia.dll",
            "lib/net10.0/PlainBytes.Ui.Avalonia.dll",
        ];
        Assert.All(expected, file => Assert.Contains(file, files));

        using var nuspec = package.Entries.Single(entry => entry.Name.EndsWith(".nuspec", StringComparison.Ordinal)).Open();
        var groups = XDocument.Load(nuspec).Descendants().Where(element => element.Name.LocalName == "group" && element.Parent!.Name.LocalName == "dependencies")
            .ToDictionary(group => group.Attribute("targetFramework")!.Value, group => group.Elements().Select(dependency => dependency.Attribute("id")!.Value).Order());
        Assert.Equal(["net10.0", "net8.0"], groups.Keys.Order());
        Assert.All(groups.Values, ids => Assert.Equal(["Avalonia", "Avalonia.Themes.Fluent"], ids));
    }

    [Fact]
    public async Task Only_the_package_can_be_packed()
    {
        var projects = Directory.EnumerateFiles(HardCodedValuesTests.AvaloniaFolder(), "*.csproj", SearchOption.AllDirectories);
        var packable = new List<string>();
        foreach (var project in projects)
        {
            var value = await DotNet("msbuild", project, "-getProperty:IsPackable", "-nodeReuse:false");
            if (!value.Trim().Equals("false", StringComparison.OrdinalIgnoreCase)) packable.Add(Path.GetFileNameWithoutExtension(project));
        }

        Assert.Equal(["PlainBytes.Ui.Avalonia"], packable);
    }

    public void Dispose() => Directory.Delete(_output, recursive: true);

    private static async Task<string> DotNet(params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet", arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
        // What the dotnet test around this sets would point the inner one at the wrong MSBuild.
        foreach (var name in start.Environment.Keys.Where(name => name.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)).ToList())
            start.Environment.Remove(name);

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.True(process.ExitCode == 0, $"dotnet {string.Join(' ', arguments)} failed:\n{await output}{await error}");
        return await output;
    }
}

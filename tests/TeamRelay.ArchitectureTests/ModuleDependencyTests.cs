using System.Xml.Linq;

namespace TeamRelay.ArchitectureTests;

public sealed class ModuleDependencyTests
{
    private static readonly string Root = FindSolutionRoot();

    public static IEnumerable<object[]> Modules =>
        Directory.EnumerateDirectories(Path.Combine(Root, "Modules"), "TeamRelay.*")
            .Order(StringComparer.Ordinal)
            .Select(path => new object[] { Path.GetFileName(path) });

    [Theory]
    [MemberData(nameof(Modules))]
    public void Layers_have_only_their_intended_dependencies(string module)
    {
        var domain = Layer(module, "Domain");
        var application = Layer(module, "Application");
        var buildingBlocks = Path.Combine(Root, "BuildingBlocks", "TeamRelay.BuildingBlocks",
            "TeamRelay.BuildingBlocks.csproj");

        Assert.Empty(References(domain));
        Assert.Equal(new[] { buildingBlocks, domain }, References(application));
        Assert.Equal(new[] { application, domain }, References(Layer(module, "Infrastructure")));
        Assert.Equal(new[] { application }, References(Layer(module, "Api")));
    }

    [Fact]
    public void Host_connects_only_api_and_infrastructure()
    {
        var host = Path.Combine(Root, "TeamRelay.Api", "TeamRelay.Api.csproj");
        var expected = Modules
            .SelectMany(module => new[]
            {
                Layer((string)module[0], "Infrastructure"),
                Layer((string)module[0], "Api")
            })
            .Order(StringComparer.Ordinal);

        Assert.Equal(expected, References(host));
    }

    private static string Layer(string module, string layer) =>
        Path.Combine(Root, "Modules", module, layer, $"{module}.{layer}.csproj");

    private static string[] References(string project) =>
        XDocument.Load(project).Descendants("ProjectReference")
            .Select(reference => reference.Attribute("Include")!.Value.Replace('\\', '/'))
            .Select(path => Path.GetFullPath(path, Path.GetDirectoryName(project)!))
            .Order(StringComparer.Ordinal)
            .ToArray();

    private static string FindSolutionRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "TeamRelay.slnx")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException("Cannot locate TeamRelay.slnx.");
    }
}

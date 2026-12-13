using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace Shortify.UnitTests;

public class ArchitectureTests
{
    [Theory]
    [InlineData("API", "BLL")]
    [InlineData("BLL", "DAL")]
    [InlineData("DAL", null)]
    public void Direct_project_references_follow_the_layer_order(string layer, string? dependency)
    {
        var project = $"Shortify.{layer}";
        var file = Path.Combine(SourceDirectory(), project, $"{project}.csproj");
        var references = XDocument.Load(file).Descendants("ProjectReference")
            .Select(element => element.Attribute("Include")!.Value.Replace('\\', '/'))
            .Select(path => Path.GetFileNameWithoutExtension(path));

        if (dependency is null)
            Assert.Empty(references);
        else
            Assert.Equal($"Shortify.{dependency}", Assert.Single(references));
    }

    private static string SourceDirectory([CallerFilePath] string testFile = "") =>
        Path.Combine(Path.GetDirectoryName(testFile)!, "..", "..", "src");
}

using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Eii.Ecopath.Runner.Console.Tests
{
    public class EwERunConsoleDocumentationTests
    {
        [Fact]
        public async Task DocsWithoutRunInfo_WritesConfigurationAndAutomationReference()
        {
            // Act
            ConsoleRunResult result = await ConsoleRunner.RunAsync(["--docs"]);

            // Assert
            result.ExitCode.Should().Be(0, because: $"{result.StdOut}{Environment.NewLine}{result.StdErr}");
            string path = Path.Combine(AppContext.BaseDirectory, "~Documentation", "automation-commands.md");
            File.Exists(path).Should().BeTrue();
            string markdown = File.ReadAllText(path);
            markdown.Should().Contain("## Configuration").And.Contain("`ModelFile`")
                .And.Contain("`EcotracerScenario`").And.Contain("ecosim.effort[$].fill");
        }
    }
}

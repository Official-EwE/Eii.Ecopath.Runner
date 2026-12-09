using System;
using System.Linq;
using System.Text.Json;
using Eii.Ecopath.Runner.Datamodel.RunInstructions;
using Eii.Ecopath.Runner.Services.Automation;
using FluentAssertions;
using Xunit;

namespace Eii.Ecopath.Runner.Services.Tests.Automation.Foundation
{
    public class AutomationDocumentationTests
    {
        [Fact]
        public void GenerateMarkdown_ListsEverySerializedConfigurationPropertyAndItsDefault()
        {
            // Arrange
            using var defaults = JsonSerializer.SerializeToDocument(new EwEConfiguration());

            // Act
            string markdown = AutomationDocumentation.GenerateMarkdown();
            string configuration = markdown.Split("## Configuration")[1].Split("## Automation commands")[0];
            string[] documentedProperties = configuration.Split('\n')
                .Where(line => line.StartsWith("| `", StringComparison.Ordinal))
                .Select(line => line.Split('`')[1])
                .ToArray();

            // Assert
            documentedProperties.Should().BeEquivalentTo(defaults.RootElement.EnumerateObject().Select(property => property.Name));
            foreach (JsonProperty property in defaults.RootElement.EnumerateObject())
            {
                string row = configuration.Split('\n').Single(line => line.StartsWith($"| `{property.Name}` |", StringComparison.Ordinal));
                row.Should().Contain($"`{property.Value.GetRawText()}`");
            }
            configuration.Should().NotContain("`WorkFolder`");
            configuration.Should().Contain("case-sensitive").And.Contain("not used by the runner");
            markdown.Should().Contain("ecosim.effort[$].fill");
        }

        [Fact]
        public void GenerateMarkdown_ConfigurationExampleDeserializesAsRunInstructions()
        {
            // Arrange
            string markdown = AutomationDocumentation.GenerateMarkdown();
            string json = markdown.Split("```json")[1].Split("```")[0];

            // Act
            EwERunInstructions? instructions = JsonSerializer.Deserialize<EwERunInstructions>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            // Assert
            instructions.Should().NotBeNull();
            instructions!.Configuration.ModelFile.Should().Be("AnchovyBay.eiixml");
            instructions.Configuration.ExtDataConfigFile.Should().Be("AnchovyBay_drivers.xml");
            instructions.Configuration.SaveWithHeader.Should().BeTrue();
            instructions.Configuration.EcosimScenario.Should().Be("New Ecosim scenario");
            instructions.Configuration.EcosimTimeseries.Should().Be("1");
            instructions.Configuration.EcospaceScenario.Should().Be("BayOfAnchovies");
            instructions.Configuration.EcotracerScenario.Should().BeEmpty();
            instructions.Configuration.RunYears.Should().Be(50);
        }
    }
}

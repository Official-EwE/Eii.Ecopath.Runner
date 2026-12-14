using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Eii.Ecopath.Runner.Datamodel.RunInstructions;
using Eii.Ecopath.Runner.Datamodel.Utilities;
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
                PropertyInfo modelProperty = typeof(EwEConfiguration).GetProperties().Single(p =>
                    (p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? p.Name) == property.Name);
                DescriptionAttribute? description = modelProperty.GetCustomAttribute<DescriptionAttribute>();
                description.Should().NotBeNull($"{property.Name} needs a description for the generated reference");
                row.Should().Contain(description!.Description);
                if (modelProperty.GetCustomAttribute<JsonConverterAttribute>()?.ConverterType == typeof(JsonStringOrNumberConverter))
                    row.Should().Contain("| string or number |");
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
            JsonSerializer.Serialize(instructions!.Configuration).Should().Be(JsonSerializer.Serialize(new EwEConfiguration()));
        }
    }
}

using System.ComponentModel;
using System.Reflection;
using System.Text;

namespace Eii.Ecopath.Runner.Services.Automation
{
    // --------------------------------------------------------------------
    /// <summary>
    /// Generates a Markdown reference document for run configuration and
    /// automation commands used in a run-info JSON file.
    /// No model file or EwE core instance is required.
    /// </summary>
    // --------------------------------------------------------------------
    public static class AutomationDocumentation
    {
        // --------------------------------------------------------------------
        /// <summary>
        /// Generate a Markdown string documenting all automation commands
        /// reachable from the root node.
        /// </summary>
        // --------------------------------------------------------------------
        public static string GenerateMarkdown()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# EwE Runner \u2014 Automation Commands");
            sb.AppendLine();
            sb.AppendLine("## Configuration");
            sb.AppendLine();
            sb.AppendLine("The top-level `Configuration` object specifies the model and general run settings. For example:");
            sb.AppendLine();
            sb.AppendLine("```json");
            sb.AppendLine("{");
            sb.AppendLine("  \"Configuration\": {");
            sb.AppendLine("    \"ModelFile\": \"AnchovyBay.eiixml\",");
            sb.AppendLine("    \"ExtDataConfigFile\": \"AnchovyBay_drivers.xml\",");
            sb.AppendLine("    \"SaveWithHeader\": true,");
            sb.AppendLine("    \"EcosimScenario\": \"New Ecosim scenario\",");
            sb.AppendLine("    \"EcosimTimeseries\": 1,");
            sb.AppendLine("    \"EcospaceScenario\": \"BayOfAnchovies\",");
            sb.AppendLine("    \"EcotracerScenario\": \"\",");
            sb.AppendLine("    \"RunYears\": 50");
            sb.AppendLine("  }");
            sb.AppendLine("}");
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("| Property | JSON type | Default | Description |");
            sb.AppendLine("|---|---|---|---|");
            sb.AppendLine("| `ModelFile` | string | `\"\"` | Model file to load; a valid file is required. |");
            sb.AppendLine("| `ExtDataConfigFile` | string | `\"\"` | Optional external spatial-temporal data configuration file. |");
            sb.AppendLine("| `SaveWithHeader` | boolean | `false` | Include contextual file headers in saved output. |");
            sb.AppendLine("| `EcosimScenario` | string or integer | `\"\"` | Ecosim scenario name or one-based index. An empty value or non-positive index skips Ecosim and Ecospace. |");
            sb.AppendLine("| `EcosimTimeseries` | string or integer | `\"\"` | Ecosim time series dataset name or one-based index. An empty value or non-positive index loads no dataset. |");
            sb.AppendLine("| `EcospaceScenario` | string or integer | `\"\"` | Ecospace scenario name or one-based index. An empty value or non-positive index skips Ecospace. Ecosim must also run. |");
            sb.AppendLine("| `EcotracerScenario` | string or integer | `\"\"` | Ecotracer scenario name or one-based index. Currently accepted but not used by the runner. |");
            sb.AppendLine("| `RunYears` | integer | `-1` | A positive value overrides the Ecosim and Ecospace run duration in years; otherwise each scenario's configured duration is used. |");
            sb.AppendLine();
            sb.AppendLine("Scenario and dataset names are case-sensitive. Numeric identifiers may also be supplied as strings; `-1` skips the corresponding scenario or dataset. An unrecognized name is reported and treated as unselected.");
            sb.AppendLine("For the console, relative input paths are resolved from the directory containing the run-info JSON file. The output folder is supplied separately with `--output`.");
            sb.AppendLine();
            sb.AppendLine("## Automation commands");
            sb.AppendLine();
            sb.AppendLine("Commands are placed in the `Modifications` dictionary of a `Changes` entry in a run-info JSON file:");
            sb.AppendLine();
            sb.AppendLine("```json");
            sb.AppendLine("{");
            sb.AppendLine("  \"Date\": \"1-1-2025\",");
            sb.AppendLine("  \"Modifications\": {");
            sb.AppendLine("    \"ecosim.effort[$].fill\": [ 0.5 ]");
            sb.AppendLine("  }");
            sb.AppendLine("}");
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("> **`[$]`** = name. Names are not case sensitive.");
            sb.AppendLine();
            sb.AppendLine("## Commands");
            sb.AppendLine();
            AppendNodeDocs(sb, typeof(EwERootNode), "", 3, []);
            return sb.ToString();
        }

        // Walk declared methods on the type AND its base chain up to (but not
        // including) Node, so inherited methods such as FunctionNode.set on
        // ForcingFunctionNode are included. The most-derived declaration wins.
        static IEnumerable<MethodInfo> GetAutomationMethods(Type t)
        {
            var seen = new HashSet<string>();
            Type? cur = t;
            while (cur != null && cur != typeof(Node) && cur != typeof(object))
            {
                foreach (MethodInfo m in cur.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                    if (seen.Add(m.Name))
                        yield return m;
                cur = cur.BaseType;
            }
        }

        static void AppendNodeDocs(StringBuilder sb, Type nodeType, string prefix, int depth, HashSet<string> visited)
        {
            string heading = new string('#', Math.Min(depth, 6));

            foreach (MethodInfo method in GetAutomationMethods(nodeType))
            {
                if (method.GetCustomAttribute<AutomationIgnoreAttribute>() != null) continue;

                ParameterInfo[] parameters = method.GetParameters();

                bool returnsNode = typeof(Node).IsAssignableFrom(method.ReturnType);
                bool hasIntParam = parameters.Length == 1 && parameters[0].ParameterType == typeof(int);
                bool hasStringParam = parameters.Length == 1 && parameters[0].ParameterType == typeof(string);

                string segment = method.Name + (hasIntParam ? "[#]" : hasStringParam ? "[$]" : "");
                string fullPath = string.IsNullOrEmpty(prefix) ? segment : $"{prefix}.{segment}";

                // Cycle guard: same concrete return type at the same path prefix
                string visitKey = $"{method.ReturnType.FullName}@{fullPath}";
                if (!visited.Add(visitKey)) continue;

                string desc = method.GetCustomAttribute<DescriptionAttribute>()?.Description ?? "";

                if (returnsNode)
                {
                    sb.AppendLine($"{heading} `{fullPath}`");
                    if (!string.IsNullOrEmpty(desc))
                        sb.AppendLine($"> {desc}");
                    sb.AppendLine();
                    AppendNodeDocs(sb, method.ReturnType, fullPath, depth + 1, visited);
                }
                else
                {
                    string paramStr = string.Join(", ", parameters.Select(p =>
                        $"`{p.ParameterType.Name}` {p.GetCustomAttribute<DescriptionAttribute>()?.Description ?? p.Name ?? ""}"));
                    sb.Append($"- **`{fullPath}`**");
                    if (!string.IsNullOrEmpty(paramStr)) sb.Append($" = {paramStr}");
                    if (!string.IsNullOrEmpty(desc)) sb.Append($" \u2014 {desc}");
                    sb.AppendLine();
                }
            }
        }
    }
}

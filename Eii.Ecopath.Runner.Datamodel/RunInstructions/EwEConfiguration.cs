using Eii.Ecopath.Runner.Datamodel.Utilities;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Eii.Ecopath.Runner.Datamodel.RunInstructions
{
    // ------------------------------------------------------------------------
    /// <summary>
    /// Container for receiving the various global EwE settings that the user 
    /// would want to configure.
    /// </summary>
    // ------------------------------------------------------------------------
    public class EwEConfiguration
    {
        // --------------------------------------------------------------------
        /// <summary>
        /// The folder where all input resides in. Not serialized via JSON, but
        /// inferred from the location of the JSON file.
        /// </summary>
        // --------------------------------------------------------------------
        [JsonIgnore]
        public string WorkFolder { get; set; } = string.Empty;

        // --------------------------------------------------------------------
        /// <summary>
        /// The name of the model.eiixml file to load.
        /// </summary>
        // --------------------------------------------------------------------
        [Description("Model file to load; a valid file is required.")]
        public string ModelFile { get; set; } = string.Empty;

        // --------------------------------------------------------------------
        /// <summary>
        /// The file to load external spatial temporal data from.
        /// </summary>
        // --------------------------------------------------------------------
        [Description("Optional external spatial-temporal data configuration file.")]
        public string ExtDataConfigFile { get; set; } = string.Empty;

        // --------------------------------------------------------------------
        /// <summary>Flag that controls if saved output will be accompanied by 
        /// an contextual file header.
        /// </summary>
        // --------------------------------------------------------------------
        [Description("Include contextual file headers in saved output.")]
        public bool SaveWithHeader { get; set; } = false;

        // --------------------------------------------------------------------
        /// <summary>
        /// One-based index or the name of the Ecosim scenario to load.
        /// </summary>
        // --------------------------------------------------------------------
        [Description("Ecosim scenario name or one-based index. An empty value or non-positive index skips Ecosim and Ecospace.")]
        [JsonConverter(typeof(JsonStringOrNumberConverter))]
        public string EcosimScenario { get; set; } = string.Empty;

        // --------------------------------------------------------------------
        /// <summary>
        /// One-based index or the name of the Ecosim time series dataset to load.
        /// </summary>
        // --------------------------------------------------------------------
        [Description("Ecosim time series dataset name or one-based index. An empty value or non-positive index loads no dataset.")]
        [JsonConverter(typeof(JsonStringOrNumberConverter))]
        public string EcosimTimeseries { get; set; } = string.Empty;

        // --------------------------------------------------------------------
        /// <summary>
        /// One-based index or the name of the Ecospace scenario to load.
        /// </summary>
        // --------------------------------------------------------------------
        [Description("Ecospace scenario name or one-based index. An empty value or non-positive index skips Ecospace. Ecosim must also run.")]
        [JsonConverter(typeof(JsonStringOrNumberConverter))]
        public string EcospaceScenario { get; set; } = string.Empty;

        // --------------------------------------------------------------------
        /// <summary>
        /// One-based index or the name of the Ecotracer scenario to load.
        /// </summary>
        // --------------------------------------------------------------------
        [Description("Ecotracer scenario name or one-based index. Currently accepted but not used by the runner.")]
        [JsonConverter(typeof(JsonStringOrNumberConverter))]
        public string EcotracerScenario { get; set; } = string.Empty;

        // --------------------------------------------------------------------
        /// <summary>
        /// The number of years to run for. If -1, then the default number of 
        /// years is used.
        /// </summary>
        // --------------------------------------------------------------------
        [Description("A positive value overrides the Ecosim and Ecospace run duration in years; otherwise each scenario's configured duration is used.")]
        public int RunYears { get; set; } = -1;

        // --------------------------------------------------------------------
        /// <summary>
        /// The Ecosampler sample to load, if any. If -1, then no sample is loaded.
        /// </summary>
        // --------------------------------------------------------------------
        [Description("The one-based index of the Ecosampler-generated sample to load. The default is -1, which means no sample is to be loaded.")]
        public int Sample { get; set; } = -1;
    }
}
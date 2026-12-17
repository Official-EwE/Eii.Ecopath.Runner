using Eii.Ecopath.Runner.Datamodel.Automation;
using Eii.Ecopath.Runner.Datamodel.RunInstructions;
using EwECore;
using EwECore.Common;
using EwECore.SpatialData;
using EwEUtils.Utilities;
using Microsoft.Extensions.Logging;

namespace Eii.Ecopath.Runner.Services.Runtime
{
    /// -----------------------------------------------------------------------
    /// <summary>
    /// Central engine to execute an EwE run as dictated by 
    /// a basic <see cref="EwEConfiguration"/> and <see cref="EwERunInstructions"/> 
    /// for the different EwE models.
    /// </summary>
    /// -----------------------------------------------------------------------
    public class EwEEngine
    {
        #region Private vars

        private readonly ICoreService _coreService;
        private readonly ILogger<EwEEngine> _logger;
        private readonly EcopathModifierService _ecopathSvc;
        private readonly EcosimModifierService _ecosimSvc;
        private readonly EcospaceModifierService _ecospaceSvc;

        private EwERunInstructions Instructions = null!;
        private EwEConfiguration EwEConfig = null!;

        #endregion // Private vars

        // --------------------------------------------------------------------
        /// <summary>
        /// Constructor — all dependencies are injected.
        /// </summary>
        // --------------------------------------------------------------------
        public EwEEngine(
            ILogger<EwEEngine> logger,
            ICoreService coreService,
            EcopathModifierService ecopathSvc,
            EcosimModifierService ecosimSvc,
            EcospaceModifierService ecospaceSvc)
        {
            _logger = logger;
            _coreService = coreService;
            _ecopathSvc = ecopathSvc;
            _ecosimSvc = ecosimSvc;
            _ecospaceSvc = ecospaceSvc;
        }

        /// -------------------------------------------------------------------
        /// <summary>
        /// The one and only way to start a run. Give'er.
        /// </summary>
        /// <param name="instructions">The run instructions to execute.</param>
        /// <returns>True if all went well.</returns>
        /// <remarks>
        /// This method will load the requested models of EwE (Path, Sim, SimTS, Space)
        /// and will trigger the different model runs.
        /// </remarks>
        /// -------------------------------------------------------------------
        public bool Run(EwERunInstructions instructions)
        {
            Instructions = instructions;
            EwEConfig = instructions.Configuration;

            Console.WriteLine("==== Confguring environment ====");
            _logger.LogInformation("==== Configuring environment ====");

            if (!ConfigureEnvironment())
                return false;

            Console.WriteLine("OK");
            Console.WriteLine();

            Console.WriteLine("==== Ecopath ====");
            _logger.LogInformation("==== Ecopath ====");

            if (!LoadModel())
                return false;

            if (!RunEcopath())
                return false;

            Console.WriteLine("OK");
            Console.WriteLine();

            cEcopathDataStructures pathdata = _coreService.EcopathDataStructures;
            int iSim = ResolveScenario(EwEConfig.EcosimScenario, pathdata.EcosimScenarioName);
            int iTS = ResolveTimeSeries(EwEConfig.EcosimTimeseries);
            int iSpace = ResolveScenario(EwEConfig.EcospaceScenario, pathdata.EcospaceScenarioName);

            if (iSim <= 0)
                return true;

            Console.WriteLine("==== Ecosim ====");
            _logger.LogInformation("==== Ecosim ====");

            if (!LoadEcosim(iSim, iTS))
                return false;

            if (!RunEcosim())
                return false;

            Console.WriteLine("OK");
            Console.WriteLine();

            if (iSpace <= 0)
                return true;

            Console.WriteLine("==== Ecospace ====");
            _logger.LogInformation("==== Ecospace ====");

            if (!LoadEcospace(iSpace))
                return false;

            if (!RunEcospace())
                return false;

            Console.WriteLine("OK");
            Console.WriteLine();
            return true;
        }

        #region Internal implementation

        private bool ConfigureEnvironment()
        {
            // Set save options
            _coreService.OutputPath = Instructions.OutputFolder;
            _coreService.SaveWithFileHeader = EwEConfig.SaveWithHeader;
            Console.WriteLine("Output folder set to '{0}', write with headers {1}", _coreService.OutputPath, _coreService.SaveWithFileHeader);
            _logger.LogInformation("Output folder set to '{OutputFolder}', write with headers {WithHeader}", _coreService.OutputPath, _coreService.SaveWithFileHeader);

            // Set current directory
            string? workfolder = EwEConfig.WorkFolder;
            try
            {
                if (string.IsNullOrWhiteSpace(workfolder))
                    workfolder = Path.GetDirectoryName(Instructions.RunConfigFile);
                if (!string.IsNullOrWhiteSpace(workfolder))
                    Directory.SetCurrentDirectory(workfolder);
            }
            catch (Exception ex)
            {
                Console.WriteLine("! Error setting working directory to '{0}': {1}", workfolder, ex.Message);
                _logger.LogWarning("Error setting working directory to '{WorkFolder}': {Message}", workfolder, ex.Message);
                return false;
            }
            Console.WriteLine("Working directory set to '{0}'", workfolder);
            _logger.LogInformation("Working directory set to '{WorkFolder}'", workfolder);

            // Plug-ins

            int n = _coreService.PluginManager.LoadPlugins(".", true);
            Console.WriteLine("Loaded {0} plugin(s):", n);
            _logger.LogInformation("Loaded {PluginCount} plugin(s)", n);
            foreach (var pa in _coreService.PluginManager.PluginAssemblies)
                Console.WriteLine("- {0} v{1}", Path.GetFileNameWithoutExtension(pa.Filename), pa.Version);

            return true;
        }

        private bool LoadModel()
        {
            if (!File.Exists(EwEConfig.ModelFile))
            {
                Console.WriteLine("! Failed to locate model file '{0}'", EwEConfig.ModelFile);
                _logger.LogWarning("Failed to locate model file '{ModelFile}'", EwEConfig.ModelFile);
                return false;
            }

            // Load model (before loading spat temp data)
            if (!_coreService.LoadModel(EwEConfig.ModelFile))
            {
                Console.WriteLine("! Failed to load EwE model '{0}'", EwEConfig.ModelFile);
                _logger.LogWarning("Failed to load EwE model '{ModelFile}'", EwEConfig.ModelFile);
                return false;
            }
            Console.WriteLine("Loaded EwE model '{0}'", _coreService.ModelName);
            _logger.LogInformation("Loaded EwE model '{ModelName}'", _coreService.ModelName);

            if (EwEConfig.Sample > 0)
            {
                if (!_coreService.LoadSample(EwEConfig.Sample))
                {
                    Console.WriteLine("! Failed to load Ecosampler sample #{0}", EwEConfig.Sample);
                    _logger.LogWarning("Failed to load Ecosampler sample #{Sample}", EwEConfig.Sample);
                    return false;
                }
                Console.WriteLine("Loaded Ecosampler sample #{0}", EwEConfig.Sample);
                _logger.LogInformation("Loaded Ecosampler sample #{Sample}", EwEConfig.Sample);
            }

            // STDF config file
            if (!string.IsNullOrEmpty(EwEConfig.ExtDataConfigFile))
            {
                cSpatialDataConnectionManager man = _coreService.SpatialDataConnectionManager;
                cSpatialDataSetManager dsm = man.DatasetManager();

                if (dsm.Load(EwEConfig.ExtDataConfigFile, true))
                {
                    Console.WriteLine("Loaded STDF data from '{0}', {1} dataset(s)", EwEConfig.ExtDataConfigFile, dsm.Datasets().Length);
                    _logger.LogInformation("Loaded STDF data from '{ConfigFile}', {DatasetCount} dataset(s)", EwEConfig.ExtDataConfigFile, dsm.Datasets().Length);

                    foreach (ISpatialDataSet ds in dsm.Datasets())
                    {
                        string sType = cTypeUtils.TypeToString(ds.GetType());
                        string sName = ds.CustomName;

                        if (sType.ToLower().Contains("placeholder")) sType = "unresolved";

                        Console.WriteLine("- {0} ({1})", sName, sType);
                        _logger.LogInformation("- {DatasetName} ({DatasetType})", sName, sType);
                    }
                }
                else
                {
                    Console.WriteLine("! Failed to load STDF data from '{0}'", EwEConfig.ExtDataConfigFile);
                    _logger.LogWarning("Failed to load STDF data from '{ConfigFile}'", EwEConfig.ExtDataConfigFile);
                    return false;
                }
            }
            return true;
        }

        private bool RunEcopath()
        {
            EcopathModifier mod = new EcopathModifier(EwEConfig, Instructions.EcopathRun);
            if (!_ecopathSvc.Run(mod))
            {
                Console.WriteLine("! Failed to run Ecopath");
                _logger.LogWarning("Failed to run Ecopath");
                return false;
            }
            return true;
        }

        private bool LoadEcosim(int iSim, int iTS)
        {
            // Get Ecosim scenario to run
            if (iSim > _coreService.nEcosimScenarios)
            {
                Console.WriteLine("! Requested Ecosim scenario #{0} does not exist", iSim);
                _logger.LogWarning("Requested Ecosim scenario #{Scenario} does not exist", iSim);
                return false;
            }

            if (!_coreService.LoadEcosimScenario(iSim))
            {
                Console.WriteLine("! Failed to load Ecosim scenario #{0}", iSim);
                _logger.LogWarning("Failed to load Ecosim scenario #{Scenario}", iSim);
                return false;
            }

            Console.WriteLine("Loaded Ecosim scenario {0}: {1}", iSim, _coreService.GetEcosimScenarioName(iSim));
            _logger.LogInformation("Loaded Ecosim scenario {Scenario}: {Name}", iSim, _coreService.GetEcosimScenarioName(iSim));

            if (iTS > 0)
            {
                // Log this 
                if (!_coreService.LoadTimeSeries(iTS))
                {
                    Console.WriteLine("! Failed to load Ecosim timeseries #{0}", iTS);
                    _logger.LogWarning("Failed to load Ecosim timeseries #{Timeseries}", iTS);
                    return false;
                }
                Console.WriteLine("Loaded Ecosim timeseries {0}: {1}", iTS, _coreService.GetTimeSeriesDatasetName(iTS));
                _logger.LogInformation("Loaded Ecosim timeseries {Timeseries}: {Name}", iTS, _coreService.GetTimeSeriesDatasetName(iTS));
            }
            return true;
        }

        private bool RunEcosim()
        {
            Console.WriteLine("Start Ecosim run");
            _logger.LogInformation("Start Ecosim run");

            if (EwEConfig.RunYears > 0)
            {
                cEcoSimModelParameters parms = _coreService.EcosimModelParameters;
                parms.NumberYears = EwEConfig.RunYears;
                if (_coreService.nEcosimYears != EwEConfig.RunYears)
                {
                    Console.WriteLine("! Failed to set Ecosim run years to {0}", EwEConfig.RunYears);
                    _logger.LogWarning("Failed to set Ecosim run years to {RunYears}", EwEConfig.RunYears);
                    return false;
                }
            }
            Console.WriteLine("Ecosim run years = {0}", _coreService.nEcosimYears);
            _logger.LogInformation("Ecosim run years = {RunYears}", _coreService.nEcosimYears);

            EcosimModifier mod = new EcosimModifier(EwEConfig, Instructions.EcosimRun);
            if (!_ecosimSvc.Run(mod))
            {
                Console.WriteLine("! Failed to run Ecosim");
                _logger.LogWarning("Failed to run Ecosim");
                return false;
            }
            Console.WriteLine("End Ecosim run");
            _logger.LogInformation("End Ecosim run");
            return true;
        }

        private bool LoadEcospace(int iSpace)
        {

            // Fail if the requested Ecospace scenario is not defined
            if (iSpace > _coreService.nEcospaceScenarios)
            {
                Console.WriteLine("! Requested Ecospace scenario #{0} does not exist", iSpace);
                _logger.LogWarning("Requested Ecospace scenario #{Scenario} does not exist", iSpace);
                return false;
            }

            if (!_coreService.LoadEcospaceScenario(iSpace))
            {
                Console.WriteLine("! Failed to load Ecospace scenario #{0}", iSpace);
                _logger.LogWarning("Failed to load Ecospace scenario #{Scenario}", iSpace);
                return false;
            }
            Console.WriteLine("Loaded Ecospace scenario {0}: {1}", iSpace, _coreService.GetEcospaceScenarioName(iSpace));
            _logger.LogInformation("Loaded Ecospace scenario {Scenario}: {Name}", iSpace, _coreService.GetEcospaceScenarioName(iSpace));

            return true;
        }

        private bool RunEcospace()
        {
            Console.WriteLine("Start Ecospace run");
            _logger.LogInformation("Start Ecospace run");

            if (EwEConfig.RunYears > 0 & _coreService.nEcospaceYears != EwEConfig.RunYears)
            {
                cEcospaceModelParameters parms = _coreService.EcospaceModelParameters;
                parms.TotalTime = EwEConfig.RunYears;
                if (_coreService.nEcospaceYears != EwEConfig.RunYears)
                {
                    Console.WriteLine("! Failed to set Ecospace run years to {0}", EwEConfig.RunYears);
                    _logger.LogWarning("Failed to set Ecospace run years to {RunYears}", EwEConfig.RunYears);
                    return false;
                }
            }
            Console.WriteLine("Ecospace run years = {0}", _coreService.nEcospaceYears);
            _logger.LogInformation("Ecospace run years = {RunYears}", _coreService.nEcospaceYears);

            EcospaceModifier mod = new EcospaceModifier(EwEConfig, Instructions.EcospaceRun);
            if (!_ecospaceSvc.Run(mod))
            {
                Console.WriteLine("! Failed to run Ecospace");
                _logger.LogWarning("Failed to run Ecospace");
                return false;
            }
            Console.WriteLine("End Ecospace run");
            _logger.LogInformation("End Ecospace run");

            return true;
        }

        #endregion // Internal implementation

        /// <summary>
        /// 
        /// </summary>
        /// <param name="identifier"></param>
        /// <param name="names"></param>
        /// <returns>-1 if the scenario cannot be resolved</returns>
        private int ResolveScenario(string identifier, string[] names)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                return -1;

            for (int i = 1; i < names.Length; i++)
            {
                if (string.CompareOrdinal(names[i], identifier) == 0)
                    return i;
            }

            if (int.TryParse(identifier, out int iScenario))
                return iScenario;

            Console.WriteLine("! Failed to resolve scenario identifier '{0}'", identifier);
            _logger.LogWarning("Failed to resolve scenario identifier '{Identifier}'", identifier);
            return -1;
        }

        private int ResolveTimeSeries(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                return -1;

            for (int i = 1; i < _coreService.nEcosimTimeSeriesDatasets; i++)
            {
                if (string.CompareOrdinal(_coreService.GetTimeSeriesDatasetName(i), identifier) == 0)
                    return i;
            }

            if (int.TryParse(identifier, out int iDataset))
                return iDataset;

            Console.WriteLine("! Failed to resolve dataset identifier '{0}'", identifier);
            _logger.LogWarning("Failed to resolve dataset identifier '{Identifier}'", identifier);
            return -1;
        }
    }

}


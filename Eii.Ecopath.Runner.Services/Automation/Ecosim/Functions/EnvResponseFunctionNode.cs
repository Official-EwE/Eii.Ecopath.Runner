using Eii.Ecopath.Runner.Services.Runtime;
using EwECore;
using Microsoft.Extensions.Logging;
using System.ComponentModel;

namespace Eii.Ecopath.Runner.Services.Automation
{
    public class EnvResponseFunctionNode : FunctionNode
    {
        public EnvResponseFunctionNode(ICoreService coreService, cEnviroResponseFunction shapeData, ILogger logger)
            : base(coreService, shapeData, logger)
        {
        }

        protected cEnviroResponseFunction RespFn => (cEnviroResponseFunction)Shape;

        /// -------------------------------------------------------------------
        /// <summary>
        /// Set whether this function is considered in the habitat foraging capacity 
        /// calculations.
        /// </summary>
        /// <returns></returns>
        /// -------------------------------------------------------------------
        [Description("Enable or disable habitat foraging capacity calculations for this response function")]
        public bool iscapacityenabled => ((IEnviroInputData)RespFn).IsCapacityEnabled;
    }
}

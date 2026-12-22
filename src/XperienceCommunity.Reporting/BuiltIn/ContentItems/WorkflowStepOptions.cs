using CMS.ContentWorkflowEngine;
using CMS.DataEngine;

using Kentico.Xperience.Admin.Base;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Lists the workflow steps for the Workflow steps setting.</summary>
/// <param name="steps">Reads workflow steps.</param>
/// <param name="workflows">Reads workflows.</param>
internal sealed class WorkflowStepOptions(IInfoProvider<ContentWorkflowStepInfo> steps, IInfoProvider<ContentWorkflowInfo> workflows) : CodeNameOptions<ContentWorkflowStepInfo>(steps)
{
    /// <summary>Gives a step's name with its workflow's, because steps of different workflows can share a name. Reads the database.</summary>
    /// <param name="item">The step.</param>
    /// <returns>The name.</returns>
    protected override string DisplayName(ContentWorkflowStepInfo item) =>
        $"{item.ContentWorkflowStepDisplayName} ({workflows.Get(item.ContentWorkflowStepWorkflowID)?.ContentWorkflowDisplayName})";
}

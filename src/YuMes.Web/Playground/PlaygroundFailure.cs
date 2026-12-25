using YuMes.Agentic.Core;

namespace YuMes.Web.Playground;

internal sealed record PlaygroundFailure(string Error, string Stage, string Reference)
{
    public static PlaygroundFailure Create(
        Exception exception,
        Guid agentId,
        string reference,
        bool isDevelopment,
        ILogger logger)
    {
        var stage = (exception.Data["YuMes.ExecutionStage"] as string) switch
        {
            "ToolResolution" => "ToolResolution",
            "ModelSetup" => "ModelSetup",
            "AgentSetup" => "AgentSetup",
            "AgentExecution" => "AgentExecution",
            "ResourceCleanup" => "ResourceCleanup",
            _ => "Application"
        };
        var error = exception is AgentExecutionAbortedException
            ? "Agent execution was stopped by an execution policy."
            : stage switch
        {
            "ToolResolution" => "Tool resolution failed. Check tool availability and MCP connectivity.",
            "ModelSetup" => "Model setup failed. Check model configuration.",
            "AgentSetup" => "Agent setup failed. Check agent and middleware configuration.",
            "AgentExecution" => "Agent execution failed. Check model access and tool execution logs.",
            "ResourceCleanup" => "Execution resource cleanup failed.",
            _ => "Execution failed. Check application logs."
        };

        if (isDevelopment)
        {
            logger.LogError(
                exception,
                "Playground failed at {Stage} for agent {AgentId}. Reference: {Reference}",
                stage,
                agentId,
                reference);
        }
        else
        {
            logger.LogError(
                "Playground failed at {Stage} for agent {AgentId}. Exception type: {ExceptionType}. Reference: {Reference}",
                stage,
                agentId,
                exception.GetType().FullName,
                reference);
        }

        return new($"{error} Reference: {reference}", stage, reference);
    }
}

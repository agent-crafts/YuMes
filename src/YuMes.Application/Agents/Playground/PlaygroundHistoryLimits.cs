namespace YuMes.Application.Agents.Playground;

/// <summary>Limits for the conversation history sent to the runtime, shared by every caller that builds it.</summary>
public static class PlaygroundHistoryLimits
{
    public const int MaxPromptLength = 12000;
    public const int MaxTurns = 20;
    public const int MaxUserLength = 12000;
    public const int MaxAssistantLength = 64000;
    public const long MaxTotalLength = 128000;
}

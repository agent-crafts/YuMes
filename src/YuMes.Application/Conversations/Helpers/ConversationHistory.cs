using YuMes.Agentic.Core;
using YuMes.Application.Agents.Playground;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Application.Conversations.Helpers;

internal static class ConversationHistory
{
    // Enough stored messages to always yield the most recent MaxTurns complete turns: two messages per turn, plus
    // one spare in case the window starts on a reply whose question falls outside it.
    internal const int ExecutionWindow = PlaygroundHistoryLimits.MaxTurns * 2 + 2;

    // Messages returned when a conversation is opened for display. Older messages stay stored but are not sent.
    internal const int DisplayWindow = 200;

    // Persisted messages are the authoritative history and are never altered here. The runtime receives only the most
    // recent complete turns that fit the Playground limits; older turns stay stored but are not sent.
    internal static IReadOnlyList<AgentConversationTurn> SelectRecentTurns(IEnumerable<ConversationMessage> messages)
    {
        var turns = PairCompleteTurns(messages.OrderBy(m => m.Sequence).ToList());
        var selected = new List<AgentConversationTurn>();
        long totalLength = 0;

        for (var index = turns.Count - 1; index >= 0 && selected.Count < PlaygroundHistoryLimits.MaxTurns; index--)
        {
            totalLength += turns[index].User.Length + turns[index].Assistant.Length;

            // Stop at the first turn that does not fit so the selection stays contiguous.
            if (totalLength > PlaygroundHistoryLimits.MaxTotalLength)
            {
                break;
            }

            selected.Add(turns[index]);
        }

        selected.Reverse();

        return selected;
    }

    // A complete turn is a user message immediately followed by an assistant message. Unpaired messages, such as a
    // trailing user message whose reply failed, are skipped to keep role integrity.
    private static List<AgentConversationTurn> PairCompleteTurns(IReadOnlyList<ConversationMessage> messages)
    {
        var turns = new List<AgentConversationTurn>();

        for (var index = 0; index < messages.Count; index++)
        {
            var isTurn = messages[index].Role == ConversationMessageRole.User
                && index + 1 < messages.Count
                && messages[index + 1].Role == ConversationMessageRole.Assistant;

            if (!isTurn)
            {
                continue;
            }

            turns.Add(new AgentConversationTurn(messages[index].Content, messages[index + 1].Content));
            index++;
        }

        return turns;
    }
}

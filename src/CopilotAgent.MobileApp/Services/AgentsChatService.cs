using System.Runtime.CompilerServices;
using Microsoft.Agents.CopilotStudio.Client;

namespace CopilotAgent.MobileApp.Services;

public interface IAgentsChatService
{
    IAsyncEnumerable<string> StartConversationAsync(CancellationToken ct = default);
    IAsyncEnumerable<string> AskQuestionAsync(string question, CancellationToken ct = default);
}

/// <summary>
/// Wrapper sobre CopilotClient del Agents SDK.
/// Usa IAsyncEnumerable (streaming) en lugar de polling.
/// </summary>
public sealed class AgentsChatService(CopilotClient copilotClient) : IAgentsChatService
{
    public async IAsyncEnumerable<string> StartConversationAsync(
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var activity in copilotClient
            .StartConversationAsync(emitStartConversationEvent: true, cancellationToken: ct))
        {
            if (activity.Type == "message" && !string.IsNullOrEmpty(activity.Text))
                yield return activity.Text;
        }
    }

    public async IAsyncEnumerable<string> AskQuestionAsync(string question,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var activity in copilotClient
            .AskQuestionAsync(question, cancellationToken: ct))
        {
            if (activity.Type == "message" && !string.IsNullOrEmpty(activity.Text))
                yield return activity.Text;
        }
    }
}

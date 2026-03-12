namespace CopilotAgent.MobileApp.Models;

public sealed class ChatMessage
{
    public required string Text { get; init; }
    public required bool IsFromUser { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.Now;
}

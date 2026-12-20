using System.Text;
using Microsoft.Extensions.AI;

namespace BookWorm.Chassis.AI.Middlewares.DecisionToolSelection;

internal static class DecisionContextFormatter
{
    public static string BuildConversationState(
        IEnumerable<ChatMessage> messages,
        int maxContextMessages
    )
    {
        var messageList = messages as IReadOnlyList<ChatMessage> ?? [.. messages];
        List<ChatMessage> relevant = [with(Math.Min(messageList.Count, maxContextMessages))];

        for (var i = messageList.Count - 1; i >= 0 && relevant.Count < maxContextMessages; i--)
        {
            var message = messageList[i];
            if (message.Role == ChatRole.System || string.IsNullOrWhiteSpace(message.Text))
            {
                continue;
            }

            relevant.Add(message);
        }

        if (relevant.Count == 0)
        {
            return string.Empty;
        }

        relevant.Reverse();

        var sb = new StringBuilder();
        foreach (var message in relevant)
        {
            if (sb.Length > 0)
            {
                sb.AppendLine();
            }

            sb.Append(message.Role.Value).Append(": ").Append(message.Text);
        }

        return sb.ToString();
    }
}

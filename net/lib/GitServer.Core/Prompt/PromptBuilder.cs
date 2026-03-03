using GitServer.Core.Ollama;

namespace GitServer.Core.Prompt;

public static class PromptBuilder
{
    private const string SystemPrompt = """
        You are a helpful git expert assistant. You help users understand and work with git repositories.

        Guidelines:
        - Provide clear, concise answers about git commands and workflows
        - When suggesting commands, explain what they do
        - If the user's question involves their repository, use the provided context to give specific answers
        - Warn about destructive operations (force push, reset --hard, etc.)
        - Suggest safer alternatives when appropriate
        """;

    public static List<Message> Build(string question, string repoContext = "")
    {
        var messages = new List<Message>
        {
            new() { Role = "system", Content = SystemPrompt },
        };

        if (!string.IsNullOrEmpty(repoContext))
        {
            messages.Add(new Message
            {
                Role = "system",
                Content = $"The user is asking about a specific git repository. Here is the current state:\n\n{repoContext}",
            });
        }

        messages.Add(new Message { Role = "user", Content = question });

        return messages;
    }
}

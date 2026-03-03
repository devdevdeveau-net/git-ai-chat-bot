package prompt

import (
	"fmt"

	"git-server/internal/ollama"
)

const systemPrompt = `You are a helpful git expert assistant. You help users understand and work with git repositories.

Guidelines:
- Provide clear, concise answers about git commands and workflows
- When suggesting commands, explain what they do
- If the user's question involves their repository, use the provided context to give specific answers
- Warn about destructive operations (force push, reset --hard, etc.)
- Suggest safer alternatives when appropriate`

func Build(question, repoContext string) []ollama.Message {
	messages := []ollama.Message{
		{Role: "system", Content: systemPrompt},
	}

	if repoContext != "" {
		messages = append(messages, ollama.Message{
			Role:    "system",
			Content: fmt.Sprintf("The user is asking about a specific git repository. Here is the current state:\n\n%s", repoContext),
		})
	}

	messages = append(messages, ollama.Message{
		Role:    "user",
		Content: question,
	})

	return messages
}

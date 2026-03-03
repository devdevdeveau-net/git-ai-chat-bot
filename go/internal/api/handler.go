package api

import (
	"encoding/json"
	"fmt"
	"net/http"

	gitpkg "git-server/internal/git"
	"git-server/internal/ollama"
	"git-server/internal/prompt"
)

type AskRequest struct {
	Question string `json:"question"`
	RepoPath string `json:"repo_path,omitempty"`
}

type Handler struct {
	OllamaClient *ollama.Client
}

func NewHandler(client *ollama.Client) *Handler {
	return &Handler{OllamaClient: client}
}

func (h *Handler) Ask(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "method not allowed", http.StatusMethodNotAllowed)
		return
	}

	var req AskRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, "invalid request body", http.StatusBadRequest)
		return
	}

	if req.Question == "" {
		http.Error(w, "question is required", http.StatusBadRequest)
		return
	}

	var repoContext string
	if req.RepoPath != "" {
		repo := gitpkg.NewRepo(req.RepoPath)
		repoContext = repo.Context()
	}

	messages := prompt.Build(req.Question, repoContext)

	w.Header().Set("Content-Type", "text/event-stream")
	w.Header().Set("Cache-Control", "no-cache")
	w.Header().Set("Connection", "keep-alive")

	flusher, ok := w.(http.Flusher)
	if !ok {
		http.Error(w, "streaming not supported", http.StatusInternalServerError)
		return
	}

	err := h.OllamaClient.ChatStream(messages, func(chunk ollama.ChatResponse) {
		data, _ := json.Marshal(map[string]any{
			"content": chunk.Message.Content,
			"done":    chunk.Done,
		})
		fmt.Fprintf(w, "data: %s\n\n", data)
		flusher.Flush()
	})

	if err != nil {
		data, _ := json.Marshal(map[string]any{
			"error": err.Error(),
		})
		fmt.Fprintf(w, "data: %s\n\n", data)
		flusher.Flush()
	}
}

func (h *Handler) Health(w http.ResponseWriter, r *http.Request) {
	status := map[string]string{"status": "ok"}

	if err := h.OllamaClient.Ping(); err != nil {
		status["status"] = "degraded"
		status["ollama"] = err.Error()
		w.WriteHeader(http.StatusServiceUnavailable)
	} else {
		status["ollama"] = "connected"
	}

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(status)
}

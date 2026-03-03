package api

import (
	"net/http"

	"git-server/internal/ollama"
)

func NewRouter(client *ollama.Client) http.Handler {
	h := NewHandler(client)
	mux := http.NewServeMux()
	mux.HandleFunc("/ask", h.Ask)
	mux.HandleFunc("/health", h.Health)
	return mux
}

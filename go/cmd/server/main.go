package main

import (
	"fmt"
	"log"
	"net/http"
	"os"

	"git-server/internal/api"
	"git-server/internal/ollama"
)

func main() {
	addr := envOr("ADDR", ":8080")
	ollamaURL := envOr("OLLAMA_URL", "http://localhost:11434")
	model := envOr("MODEL", "llama3.2")

	client := ollama.NewClient(ollamaURL, model)
	router := api.NewRouter(client)

	fmt.Printf("Starting git-server on %s (ollama=%s, model=%s)\n", addr, ollamaURL, model)
	if err := http.ListenAndServe(addr, router); err != nil {
		log.Fatal(err)
	}
}

func envOr(key, fallback string) string {
	if v := os.Getenv(key); v != "" {
		return v
	}
	return fallback
}

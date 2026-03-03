package main

import (
	"fmt"
	"net/http"
	"os"
	"path/filepath"

	"git-server/internal/api"
	gitpkg "git-server/internal/git"
	"git-server/internal/ollama"
	"git-server/internal/prompt"

	"github.com/spf13/cobra"
)

var (
	ollamaURL string
	model     string
)

func main() {
	root := &cobra.Command{
		Use:   "git-ask",
		Short: "Local Ollama-powered git assistant",
	}

	root.PersistentFlags().StringVar(&ollamaURL, "ollama-url", envOr("OLLAMA_URL", "http://localhost:11434"), "Ollama API base URL")
	root.PersistentFlags().StringVar(&model, "model", envOr("MODEL", "llama3.2"), "Ollama model to use")

	root.AddCommand(serveCmd(), askCmd())

	if err := root.Execute(); err != nil {
		os.Exit(1)
	}
}

func serveCmd() *cobra.Command {
	var addr string
	cmd := &cobra.Command{
		Use:   "serve",
		Short: "Start the REST API server",
		RunE: func(cmd *cobra.Command, args []string) error {
			client := ollama.NewClient(ollamaURL, model)
			router := api.NewRouter(client)
			fmt.Printf("Starting git-server on %s (ollama=%s, model=%s)\n", addr, ollamaURL, model)
			return http.ListenAndServe(addr, router)
		},
	}
	cmd.Flags().StringVar(&addr, "addr", envOr("ADDR", ":8080"), "Listen address")
	return cmd
}

func askCmd() *cobra.Command {
	var repoPath string
	cmd := &cobra.Command{
		Use:   "ask [question]",
		Short: "Ask a git question",
		Args:  cobra.MinimumNArgs(1),
		RunE: func(cmd *cobra.Command, args []string) error {
			question := args[0]
			client := ollama.NewClient(ollamaURL, model)

			var repoContext string
			if repoPath != "" {
				absPath, err := filepath.Abs(repoPath)
				if err != nil {
					return fmt.Errorf("resolve repo path: %w", err)
				}
				repo := gitpkg.NewRepo(absPath)
				if repo.IsRepo() {
					repoContext = repo.Context()
				} else {
					fmt.Fprintf(os.Stderr, "Warning: %s is not a git repository\n", absPath)
				}
			}

			messages := prompt.Build(question, repoContext)

			err := client.ChatStream(messages, func(chunk ollama.ChatResponse) {
				fmt.Print(chunk.Message.Content)
			})
			if err != nil {
				return err
			}
			fmt.Println() // trailing newline after streamed output
			return nil
		},
	}
	cmd.Flags().StringVar(&repoPath, "repo", "", "Path to git repository for context")
	return cmd
}

func envOr(key, fallback string) string {
	if v := os.Getenv(key); v != "" {
		return v
	}
	return fallback
}

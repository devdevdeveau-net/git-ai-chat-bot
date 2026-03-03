package git

import (
	"fmt"
	"os/exec"
	"strings"
)

type Repo struct {
	Path string
}

func NewRepo(path string) *Repo {
	return &Repo{Path: path}
}

func (r *Repo) run(args ...string) (string, error) {
	cmd := exec.Command("git", append([]string{"-C", r.Path}, args...)...)
	out, err := cmd.CombinedOutput()
	if err != nil {
		return "", fmt.Errorf("git %s: %s", strings.Join(args, " "), strings.TrimSpace(string(out)))
	}
	return strings.TrimSpace(string(out)), nil
}

func (r *Repo) IsRepo() bool {
	_, err := r.run("rev-parse", "--is-inside-work-tree")
	return err == nil
}

func (r *Repo) Status() (string, error) {
	return r.run("status", "--short")
}

func (r *Repo) Log(n int) (string, error) {
	return r.run("log", fmt.Sprintf("-%d", n), "--oneline", "--decorate")
}

func (r *Repo) Diff() (string, error) {
	return r.run("diff", "--stat")
}

func (r *Repo) DiffStaged() (string, error) {
	return r.run("diff", "--staged", "--stat")
}

func (r *Repo) Branches() (string, error) {
	return r.run("branch", "-a")
}

func (r *Repo) CurrentBranch() (string, error) {
	return r.run("branch", "--show-current")
}

func (r *Repo) Remotes() (string, error) {
	return r.run("remote", "-v")
}

func (r *Repo) Context() string {
	if !r.IsRepo() {
		return ""
	}

	var b strings.Builder
	b.WriteString("## Git Repository Context\n\n")

	if branch, err := r.CurrentBranch(); err == nil && branch != "" {
		fmt.Fprintf(&b, "**Current branch:** %s\n\n", branch)
	}

	if status, err := r.Status(); err == nil && status != "" {
		fmt.Fprintf(&b, "**Status:**\n```\n%s\n```\n\n", status)
	}

	if log, err := r.Log(10); err == nil && log != "" {
		fmt.Fprintf(&b, "**Recent commits:**\n```\n%s\n```\n\n", log)
	}

	if diff, err := r.Diff(); err == nil && diff != "" {
		fmt.Fprintf(&b, "**Unstaged changes:**\n```\n%s\n```\n\n", diff)
	}

	if staged, err := r.DiffStaged(); err == nil && staged != "" {
		fmt.Fprintf(&b, "**Staged changes:**\n```\n%s\n```\n\n", staged)
	}

	if branches, err := r.Branches(); err == nil && branches != "" {
		fmt.Fprintf(&b, "**Branches:**\n```\n%s\n```\n\n", branches)
	}

	if remotes, err := r.Remotes(); err == nil && remotes != "" {
		fmt.Fprintf(&b, "**Remotes:**\n```\n%s\n```\n\n", remotes)
	}

	return b.String()
}

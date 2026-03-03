using System.Diagnostics;
using System.Text;

namespace GitServer.Core.Git;

public class GitRepo
{
    public string Path { get; }

    public GitRepo(string path)
    {
        Path = path;
    }

    private async Task<(string Output, bool Success)> RunAsync(params string[] args)
    {
        var allArgs = new[] { "-C", Path }.Concat(args);
        var psi = new ProcessStartInfo
        {
            FileName = "git",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var arg in allArgs)
            psi.ArgumentList.Add(arg);

        using var proc = Process.Start(psi);
        if (proc is null)
            return ("", false);

        var stdout = await proc.StandardOutput.ReadToEndAsync();
        var stderr = await proc.StandardError.ReadToEndAsync();
        await proc.WaitForExitAsync();

        if (proc.ExitCode != 0)
            return ((stdout + stderr).Trim(), false);

        return (stdout.Trim(), true);
    }

    public async Task<bool> IsRepoAsync()
    {
        var (_, ok) = await RunAsync("rev-parse", "--is-inside-work-tree");
        return ok;
    }

    public async Task<string?> StatusAsync()
    {
        var (output, ok) = await RunAsync("status", "--short");
        return ok ? output : null;
    }

    public async Task<string?> LogAsync(int n)
    {
        var (output, ok) = await RunAsync("log", $"-{n}", "--oneline", "--decorate");
        return ok ? output : null;
    }

    public async Task<string?> DiffAsync()
    {
        var (output, ok) = await RunAsync("diff", "--stat");
        return ok ? output : null;
    }

    public async Task<string?> DiffStagedAsync()
    {
        var (output, ok) = await RunAsync("diff", "--staged", "--stat");
        return ok ? output : null;
    }

    public async Task<string?> BranchesAsync()
    {
        var (output, ok) = await RunAsync("branch", "-a");
        return ok ? output : null;
    }

    public async Task<string?> CurrentBranchAsync()
    {
        var (output, ok) = await RunAsync("branch", "--show-current");
        return ok ? output : null;
    }

    public async Task<string?> RemotesAsync()
    {
        var (output, ok) = await RunAsync("remote", "-v");
        return ok ? output : null;
    }

    public async Task<string> ContextAsync()
    {
        if (!await IsRepoAsync())
            return "";

        var sb = new StringBuilder();
        sb.AppendLine("## Git Repository Context\n");

        var branch = await CurrentBranchAsync();
        if (!string.IsNullOrEmpty(branch))
            sb.AppendLine($"**Current branch:** {branch}\n");

        var status = await StatusAsync();
        if (!string.IsNullOrEmpty(status))
            sb.AppendLine($"**Status:**\n```\n{status}\n```\n");

        var log = await LogAsync(10);
        if (!string.IsNullOrEmpty(log))
            sb.AppendLine($"**Recent commits:**\n```\n{log}\n```\n");

        var diff = await DiffAsync();
        if (!string.IsNullOrEmpty(diff))
            sb.AppendLine($"**Unstaged changes:**\n```\n{diff}\n```\n");

        var staged = await DiffStagedAsync();
        if (!string.IsNullOrEmpty(staged))
            sb.AppendLine($"**Staged changes:**\n```\n{staged}\n```\n");

        var branches = await BranchesAsync();
        if (!string.IsNullOrEmpty(branches))
            sb.AppendLine($"**Branches:**\n```\n{branches}\n```\n");

        var remotes = await RemotesAsync();
        if (!string.IsNullOrEmpty(remotes))
            sb.AppendLine($"**Remotes:**\n```\n{remotes}\n```\n");

        return sb.ToString();
    }
}

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using LineKnowledgeManager.Models;

namespace LineKnowledgeManager.Services;

public sealed class WorkspaceStore
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public string WorkspaceDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HJPLUS",
        "LineKnowledgeManager");

    public string WorkspaceFilePath => Path.Combine(WorkspaceDirectory, "workspace.json");

    public async Task<WorkspaceState> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(WorkspaceFilePath))
        {
            return CreateDefaultState();
        }

        await using var stream = File.OpenRead(WorkspaceFilePath);
        var state = await JsonSerializer.DeserializeAsync<WorkspaceState>(stream, _jsonOptions, cancellationToken);
        return state ?? CreateDefaultState();
    }

    public async Task SaveAsync(WorkspaceState state, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(WorkspaceDirectory);
        state.LastSavedAt = DateTime.Now;
        var tempPath = WorkspaceFilePath + ".tmp";

        await _saveLock.WaitAsync(cancellationToken);
        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, state, _jsonOptions, cancellationToken);
            }

            File.Move(tempPath, WorkspaceFilePath, overwrite: true);
        }
        finally
        {
            _saveLock.Release();
        }
    }

    private static WorkspaceState CreateDefaultState()
    {
        var state = new WorkspaceState();
        state.Ai.AnySearchScriptPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".codex",
            "skills",
            "anysearch",
            "scripts",
            "anysearch_cli.js");
        return state;
    }
}

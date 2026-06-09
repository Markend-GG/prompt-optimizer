using PromptOptimizer.Windows.Models;

namespace PromptOptimizer.Windows.Services;

public sealed class OptimizationLogStore
{
    private const int Limit = 200;

    public Task<List<OptimizationLogEntry>> LoadAsync() =>
        JsonFileStore.LoadAsync(AppPaths.LogsFile, new List<OptimizationLogEntry>());

    public async Task AppendAsync(OptimizationLogEntry entry)
    {
        var logs = await LoadAsync();
        logs.Insert(0, entry);
        if (logs.Count > Limit)
        {
            logs = logs.Take(Limit).ToList();
        }

        await JsonFileStore.SaveAsync(AppPaths.LogsFile, logs);
    }

    public Task ClearAsync() => JsonFileStore.SaveAsync(AppPaths.LogsFile, new List<OptimizationLogEntry>());
}

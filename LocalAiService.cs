using LLama;
using LLama.Common;
using LLama.Sampling;
using System.Net.Http;

namespace LecusUtility.Services;

public sealed class LocalAiService : IDisposable
{
    private const string ModelName = "Qwen2.5-3B-Instruct-Q4_K_M.gguf";
    private const string ModelUrl = "https://huggingface.co/bartowski/Qwen2.5-3B-Instruct-GGUF/resolve/main/Qwen2.5-3B-Instruct-Q4_K_M.gguf";
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly SemaphoreSlim inferenceGate = new(1, 1);
    private readonly List<(string Role, string Text)> history = new();
    private StatelessExecutor? executor;
    private LLamaWeights? weights;
    public string ModelPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LecusUtility", "models", ModelName);
    public bool IsLoaded => executor is not null;

    public async Task<string> EnsureModelAsync(IProgress<double>? progress = null, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ModelPath)!);
        if (File.Exists(ModelPath) && new FileInfo(ModelPath).Length > 500_000_000) return ModelPath;
        using var http = new HttpClient { Timeout = TimeSpan.FromHours(2) };
        using var response = await http.GetAsync(ModelUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        long total = response.Content.Headers.ContentLength ?? -1;
        await using var input = await response.Content.ReadAsStreamAsync(ct);
        await using var output = new FileStream(ModelPath + ".download", FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024, true);
        byte[] buffer = new byte[1024 * 1024]; long readTotal = 0; int read;
        while ((read = await input.ReadAsync(buffer, ct)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), ct); readTotal += read;
            if (total > 0) progress?.Report((double)readTotal / total);
        }
        await output.FlushAsync(ct); output.Close();
        File.Move(ModelPath + ".download", ModelPath, true);
        return ModelPath;
    }

    public async Task LoadAsync(IProgress<double>? progress = null, CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (executor is not null) return;
            var path = await EnsureModelAsync(progress, ct);
            var parameters = new ModelParams(path) { ContextSize = 4096, GpuLayerCount = 0, Threads = Math.Max(2, Environment.ProcessorCount - 1) };
            await Task.Run(() => { weights = LLamaWeights.LoadFromFile(parameters); executor = new StatelessExecutor(weights, parameters) { ApplyTemplate = true, SystemMessage = "Ты LECUS AI, локальный помощник Windows. Отвечай по-русски, ясно и кратко. Не утверждай, что изменил систему. Не предлагай опасные команды." }; }, ct);
        }
        finally { gate.Release(); }
    }

    public async Task<string> AskAsync(string prompt, CancellationToken ct = default)
    {
        if (executor is null) await LoadAsync(null, ct);
        if (executor is null) return "Не удалось загрузить локальную модель.";
        await inferenceGate.WaitAsync(ct);
        try
        {
            var inference = new InferenceParams { MaxTokens = 420, SamplingPipeline = new DefaultSamplingPipeline { Temperature = 0.65f } };
            string transcript = string.Join("\n", history.TakeLast(10).Select(x => x.Role + ": " + x.Text));
            string fullPrompt = string.IsNullOrWhiteSpace(transcript) ? prompt : transcript + "\nПользователь: " + prompt;
            var result = new System.Text.StringBuilder();
            await foreach (var token in executor!.InferAsync(fullPrompt, inference, ct)) result.Append(token);
            string answer = result.ToString().Trim();
            history.Add(("Пользователь", prompt)); history.Add(("LECUS AI", answer));
            return answer;
        }
        finally { inferenceGate.Release(); }
    }

    public void Dispose() { executor = null; weights?.Dispose(); weights = null; gate.Dispose(); inferenceGate.Dispose(); }
}

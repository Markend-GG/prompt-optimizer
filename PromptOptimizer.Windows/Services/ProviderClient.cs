using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PromptOptimizer.Windows.Models;

namespace PromptOptimizer.Windows.Services;

public sealed class ProviderClient
{
    private readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(120)
    };

    public async Task<string> OptimizeAsync(AppSettings settings, string apiKey, string prompt, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("缺少 API Key。");
        }

        var endpoint = ResolveEndpoint(settings.ActiveBaseUrl, settings.ActiveProvider);
        return settings.ActiveProvider == ProviderKind.Anthropic
            ? await SendAnthropicAsync(endpoint, settings, apiKey, prompt, cancellationToken)
            : await SendOpenAICompatibleAsync(endpoint, settings, apiKey, prompt, cancellationToken);
    }

    private async Task<string> SendOpenAICompatibleAsync(Uri endpoint, AppSettings settings, string apiKey, string prompt, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent(new
        {
            model = settings.OpenAIModel,
            temperature = settings.Temperature,
            max_tokens = settings.MaxTokens,
            messages = new[]
            {
                new { role = "user", content = prompt }
            }
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, body, endpoint);

        using var document = JsonDocument.Parse(body);
        if (document.RootElement.TryGetProperty("choices", out var choices) &&
            choices.ValueKind == JsonValueKind.Array &&
            choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("message", out var message) &&
            message.TryGetProperty("content", out var content))
        {
            var text = content.GetString()?.Trim();
            if (!string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
        }

        throw new InvalidOperationException("AI 响应无法解析或为空。");
    }

    private async Task<string> SendAnthropicAsync(Uri endpoint, AppSettings settings, string apiKey, string prompt, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Add("x-api-key", apiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");
        request.Content = JsonContent(new
        {
            model = settings.AnthropicModel,
            temperature = settings.Temperature,
            max_tokens = settings.MaxTokens,
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = prompt
                }
            }
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, body, endpoint);

        using var document = JsonDocument.Parse(body);
        if (document.RootElement.TryGetProperty("content", out var content) &&
            content.ValueKind == JsonValueKind.Array)
        {
            var parts = new List<string>();
            foreach (var item in content.EnumerateArray())
            {
                if (item.TryGetProperty("type", out var type) &&
                    type.GetString() == "text" &&
                    item.TryGetProperty("text", out var text))
                {
                    var value = text.GetString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        parts.Add(value);
                    }
                }
            }

            var result = string.Join(Environment.NewLine, parts).Trim();
            if (!string.IsNullOrWhiteSpace(result))
            {
                return result;
            }
        }

        throw new InvalidOperationException("AI 响应无法解析或为空。");
    }

    private static Uri ResolveEndpoint(string baseUrl, ProviderKind providerKind)
    {
        if (string.IsNullOrWhiteSpace(baseUrl) || !Uri.TryCreate(baseUrl.Trim(), UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException($"Base URL 无效：{baseUrl}");
        }

        var endpointSuffix = providerKind == ProviderKind.Anthropic ? "messages" : "chat/completions";
        var path = uri.AbsolutePath.Trim('/');
        if (path.EndsWith(endpointSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return uri;
        }

        var builder = new UriBuilder(uri)
        {
            Path = string.IsNullOrWhiteSpace(path)
                ? endpointSuffix
                : $"{path.TrimEnd('/')}/{endpointSuffix}"
        };
        return builder.Uri;
    }

    private static StringContent JsonContent(object value) =>
        new(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");

    private static void EnsureSuccess(HttpResponseMessage response, string body, Uri endpoint)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = TryExtractErrorMessage(body, response.StatusCode);
        throw new InvalidOperationException($"AI 请求失败（{(int)response.StatusCode}）：{message}\n请求地址：{endpoint}");
    }

    private static string TryExtractErrorMessage(string body, System.Net.HttpStatusCode statusCode)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return statusCode == System.Net.HttpStatusCode.NotFound
                ? "响应为空。404 通常表示请求路径不正确，请检查 Provider 和 Base URL。"
                : "响应为空。";
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("error", out var error))
            {
                if (error.ValueKind == JsonValueKind.Object &&
                    error.TryGetProperty("message", out var message))
                {
                    return message.GetString() ?? body;
                }

                if (error.ValueKind == JsonValueKind.String)
                {
                    return error.GetString() ?? body;
                }
            }
        }
        catch (JsonException)
        {
        }

        return body.Length > 500 ? body[..500] : body;
    }
}

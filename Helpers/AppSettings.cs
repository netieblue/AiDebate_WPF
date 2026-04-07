namespace AiDebate.Helpers;

public class AppSettings
{
    public string OpenAiApiKey  { get; init; } = string.Empty;
    public string GeminiApiKey  { get; init; } = string.Empty;
    public string AnthropicKey  { get; init; } = string.Empty;
    public string OpenAiModel   { get; init; } = "gpt-4o";
    public string GeminiModel   { get; init; } = "gemini-1.5-pro";
    public string ClaudeModel   { get; init; } = "claude-opus-4-5";
}

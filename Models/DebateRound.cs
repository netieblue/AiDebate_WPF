namespace AiDebate.Models;

public class DebateRound
{
    public int     RoundNumber     { get; init; }
    public string  ChatGptResponse { get; set; } = string.Empty;
    public string  GeminiResponse  { get; set; } = string.Empty;
    public string? ChatGptError    { get; set; }   // null = 성공, 값 있으면 오류 메시지
    public string? GeminiError     { get; set; }
    public bool    IsComplete      { get; set; } = false;
}

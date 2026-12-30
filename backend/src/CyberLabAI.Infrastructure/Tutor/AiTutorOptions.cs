namespace CyberLabAI.Infrastructure.Tutor;

/// <summary>
/// Optional external OpenAI-compatible LLM configuration for the AI Cybersecurity Tutor.
/// When ApiKey is empty, CyberLab AI automatically uses its built-in context-aware
/// deterministic Cybersecurity Mentor engine backed by live SQL Server learner context.
/// </summary>
public sealed class AiTutorOptions
{
    public const string SectionName = "AiTutor";

    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "cyberlab-mentor-v1";
}

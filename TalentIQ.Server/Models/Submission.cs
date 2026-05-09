using TalentIQ.Server.Models.Enums;

namespace TalentIQ.Server.Models;

public class Submission
{
	public Guid Id { get; set; } = Guid.NewGuid();

	public Guid InterviewId { get; set; }
	public Interview Interview { get; set; } = null!;

	public string Language { get; set; } = "csharp";
	public string Code { get; set; } = string.Empty;
	public string? Output { get; set; }
	public string? ErrorMessage { get; set; }

	public SubmissionStatus Status { get; set; } = SubmissionStatus.Pending;
	public int Score { get; set; } = 0;

	public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
	public int ExecutionTimeMs { get; set; } = 0;
}
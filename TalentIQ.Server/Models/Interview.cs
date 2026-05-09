using TalentIQ.Server.Models.Enums;

namespace TalentIQ.Server.Models;

public class Interview
{
	public Guid Id { get; set; } = Guid.NewGuid();

	public string InterviewerId { get; set; } = string.Empty;
	public ApplicationUser Interviewer { get; set; } = null!;

	public string CandidateId { get; set; } = string.Empty;
	public ApplicationUser Candidate { get; set; } = null!;

	public string Title { get; set; } = string.Empty;
	public string? Description { get; set; }
	public InterviewStatus Status { get; set; } = InterviewStatus.Scheduled;

	public DateTime ScheduledAt { get; set; }
	public DateTime? EndedAt { get; set; }
	public string? Notes { get; set; }

	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	// Navigation
	public Room? Room { get; set; }
	public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}
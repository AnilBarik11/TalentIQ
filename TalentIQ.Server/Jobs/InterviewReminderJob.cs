using TalentIQ.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace TalentIQ.Server.Jobs;

public class InterviewReminderJob
{
	private readonly ApplicationDbContext _db;
	private readonly ILogger<InterviewReminderJob> _logger;

	public InterviewReminderJob(ApplicationDbContext db, ILogger<InterviewReminderJob> logger)
	{
		_db = db;
		_logger = logger;
	}

	public async Task SendReminderAsync(Guid interviewId)
	{
		var interview = await _db.Interviews
			.Include(i => i.Interviewer)
			.Include(i => i.Candidate)
			.Include(i => i.Room)
			.FirstOrDefaultAsync(i => i.Id == interviewId);

		if (interview is null)
		{
			_logger.LogWarning("Reminder job: interview {Id} not found.", interviewId);
			return;
		}

		// Replace with real email/notification service in production
		_logger.LogInformation(
			"REMINDER: Interview '{Title}' starts at {Time}. " +
			"Interviewer: {Interviewer}, Candidate: {Candidate}, Room: {Room}",
			interview.Title,
			interview.ScheduledAt.ToString("yyyy-MM-dd HH:mm UTC"),
			interview.Interviewer.Email,
			interview.Candidate.Email,
			interview.Room?.RoomCode ?? "N/A");
	}
}
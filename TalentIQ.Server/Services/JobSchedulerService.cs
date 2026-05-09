using Hangfire;
using TalentIQ.Server.Jobs;
using TalentIQ.Server.Models;

namespace TalentIQ.Server.Services;

public class JobSchedulerService
{
	// Call this right after creating an interview
	public void ScheduleInterviewJobs(Interview interview)
	{
		// Reminder fires 1 hour before scheduled start
		var reminderTime = interview.ScheduledAt.AddHours(-1);
		var delay = reminderTime - DateTime.UtcNow;

		if (delay > TimeSpan.Zero)
		{
			BackgroundJob.Schedule<InterviewReminderJob>(
				job => job.SendReminderAsync(interview.Id),
				delay);
		}

		// Auto-close fires 2 hours after scheduled start
		var closeDelay = interview.ScheduledAt.AddHours(2) - DateTime.UtcNow;

		if (closeDelay > TimeSpan.Zero)
		{
			BackgroundJob.Schedule<RoomCleanupJob>(
				job => job.CloseRoomAsync(interview.Id),
				closeDelay);
		}
	}
}
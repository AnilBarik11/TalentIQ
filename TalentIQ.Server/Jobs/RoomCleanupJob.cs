using TalentIQ.Server.Data;
using TalentIQ.Server.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace TalentIQ.Server.Jobs;

public class RoomCleanupJob
{
	private readonly ApplicationDbContext _db;
	private readonly ILogger<RoomCleanupJob> _logger;

	public RoomCleanupJob(ApplicationDbContext db, ILogger<RoomCleanupJob> logger)
	{
		_db = db;
		_logger = logger;
	}

	public async Task CloseRoomAsync(Guid interviewId)
	{
		var interview = await _db.Interviews
			.Include(i => i.Room)
			.FirstOrDefaultAsync(i => i.Id == interviewId);

		if (interview is null) return;

		if (interview.Status == InterviewStatus.InProgress ||
			interview.Status == InterviewStatus.Scheduled)
		{
			interview.Status = InterviewStatus.Completed;
			interview.EndedAt = DateTime.UtcNow;
		}

		if (interview.Room is not null)
		{
			interview.Room.IsLocked = true;
			interview.Room.ExpiresAt = DateTime.UtcNow;
		}

		await _db.SaveChangesAsync();

		_logger.LogInformation(
			"Room cleanup: interview {Id} closed and room locked.", interviewId);
	}
}
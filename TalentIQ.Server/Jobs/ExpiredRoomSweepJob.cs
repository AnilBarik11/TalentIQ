using TalentIQ.Server.Data;
using TalentIQ.Server.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace TalentIQ.Server.Jobs;

public class ExpiredRoomSweepJob
{
	private readonly ApplicationDbContext _db;
	private readonly ILogger<ExpiredRoomSweepJob> _logger;

	public ExpiredRoomSweepJob(ApplicationDbContext db, ILogger<ExpiredRoomSweepJob> logger)
	{
		_db = db;
		_logger = logger;
	}

	// Runs every hour via recurring job
	public async Task SweepAsync()
	{
		var expiredRooms = await _db.Rooms
			.Include(r => r.Interview)
			.Where(r => r.ExpiresAt < DateTime.UtcNow && !r.IsLocked)
			.ToListAsync();

		foreach (var room in expiredRooms)
		{
			room.IsLocked = true;

			if (room.Interview.Status == InterviewStatus.Scheduled ||
				room.Interview.Status == InterviewStatus.InProgress)
			{
				room.Interview.Status = InterviewStatus.Completed;
				room.Interview.EndedAt = DateTime.UtcNow;
			}
		}

		if (expiredRooms.Count > 0)
		{
			await _db.SaveChangesAsync();
			_logger.LogInformation(
				"Sweep: locked {Count} expired rooms.", expiredRooms.Count);
		}
	}
}
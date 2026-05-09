using Microsoft.EntityFrameworkCore;
using TalentIQ.Server.Data;
using TalentIQ.Server.Models;
using TalentIQ.Server.Models.Enums;

namespace TalentIQ.Server.Services;

public class InterviewService
{
	private readonly ApplicationDbContext _db;
	private readonly JobSchedulerService _jobScheduler;

	public InterviewService(
		ApplicationDbContext db,
		JobSchedulerService jobScheduler)
	{
		_db = db;
		_jobScheduler = jobScheduler;
	}

	// Create a new interview + auto-generate its room
	public async Task<Interview> CreateAsync(
		string interviewerId,
		string candidateId,
		string title,
		DateTime scheduledAt,
		string? description = null)
	{
		var interview = new Interview
		{
			InterviewerId = interviewerId,
			CandidateId = candidateId,
			Title = title,
			Description = description,
			ScheduledAt = scheduledAt,
			Status = InterviewStatus.Scheduled
		};

		var room = new Room
		{
			Interview = interview,
			ExpiresAt = DateTime.SpecifyKind(
			scheduledAt.AddHours(2), DateTimeKind.Utc)
		};

		interview.Room = room;

		_db.Interviews.Add(interview);
		await _db.SaveChangesAsync();

		_jobScheduler.ScheduleInterviewJobs(interview);

		return interview;
	}

	// Get all interviews for a user (as interviewer or candidate)
	public async Task<List<Interview>> GetForUserAsync(string userId)
	{
		return await _db.Interviews
			.Include(i => i.Interviewer)
			.Include(i => i.Candidate)
			.Include(i => i.Room)
			.Where(i => i.InterviewerId == userId || i.CandidateId == userId)
			.OrderByDescending(i => i.ScheduledAt)
			.ToListAsync();
	}

	// Get single interview by ID
	public async Task<Interview?> GetByIdAsync(Guid id)
	{
		return await _db.Interviews
			.Include(i => i.Interviewer)
			.Include(i => i.Candidate)
			.Include(i => i.Room)
			.Include(i => i.Submissions)
			.FirstOrDefaultAsync(i => i.Id == id);
	}

	// Update status
	public async Task UpdateStatusAsync(Guid id, InterviewStatus status)
	{
		var interview = await _db.Interviews.FindAsync(id);
		if (interview is null) return;

		interview.Status = status;
		if (status == InterviewStatus.Completed || status == InterviewStatus.Cancelled)
			interview.EndedAt = DateTime.UtcNow;

		await _db.SaveChangesAsync();
	}

	// Add a code submission
	public async Task<Submission> AddSubmissionAsync(
		Guid interviewId,
		string language,
		string code,
		string? output,
		SubmissionStatus status,
		int score = 0,
		int executionTimeMs = 0)
	{
		var submission = new Submission
		{
			InterviewId = interviewId,
			Language = language,
			Code = code,
			Output = output,
			Status = status,
			Score = score,
			ExecutionTimeMs = executionTimeMs
		};

		_db.Submissions.Add(submission);
		await _db.SaveChangesAsync();

		return submission;
	}

	// Get all submissions for an interview
	public async Task<List<Submission>> GetSubmissionsAsync(Guid interviewId)
	{
		return await _db.Submissions
			.Where(s => s.InterviewId == interviewId)
			.OrderByDescending(s => s.SubmittedAt)
			.ToListAsync();
	}
}
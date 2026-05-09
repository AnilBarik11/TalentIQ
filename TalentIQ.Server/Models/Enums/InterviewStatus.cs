namespace TalentIQ.Server.Models.Enums;

public enum InterviewStatus
{
	Scheduled,
	InProgress,
	Completed,
	Cancelled
}

public enum SubmissionStatus
{
	Pending,
	Accepted,
	WrongAnswer,
	RuntimeError,
	TimeLimitExceeded
}
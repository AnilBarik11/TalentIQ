namespace TalentIQ.Server.Models;

public class Room
{
	public Guid Id { get; set; } = Guid.NewGuid();

	public Guid InterviewId { get; set; }
	public Interview Interview { get; set; } = null!;

	public string RoomCode { get; set; } = Guid.NewGuid().ToString("N")[..8].ToUpper();
	public string? StreamCallId { get; set; }    // GetStream call ID (Phase 3)

	public bool IsLocked { get; set; } = false;
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(2);
}
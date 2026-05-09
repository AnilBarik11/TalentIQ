namespace TalentIQ.Server.Services;

public class ExecutionResult
{
	public bool IsSuccess { get; set; }
	public string Output { get; set; } = string.Empty;
	public string? ErrorMessage { get; set; }
	public string StatusLabel { get; set; } = string.Empty;
	public int ExecutionTimeMs { get; set; }
	public int MemoryKb { get; set; }

	public static ExecutionResult Fail(string reason) => new()
	{
		IsSuccess = false,
		Output = reason,
		ErrorMessage = reason,
		StatusLabel = "Error"
	};
}
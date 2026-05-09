using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TalentIQ.Server.Models.Enums;

namespace TalentIQ.Server.Services;

public class CodeExecutionService
{
	private readonly HttpClient _http;
	private readonly IConfiguration _config;
	private readonly InterviewService _interviewService;

	private static readonly Dictionary<string, (string lang, string file)>
		Languages = new()
		{
			["csharp"] = ("csharp", "main.cs"),
			["javascript"] = ("javascript", "main.js"),
			["python"] = ("python", "main.py"),
			["java"] = ("java", "Main.java"),
			["cpp"] = ("cpp", "main.cpp"),
			["typescript"] = ("typescript", "main.ts"),
			["go"] = ("go", "main.go"),
			["rust"] = ("rust", "main.rs"),
		};

	public static IReadOnlyList<string> SupportedLanguages =>
		Languages.Keys.ToList();

	public CodeExecutionService(
		HttpClient http,
		IConfiguration config,
		InterviewService interviewService)
	{
		_http             = http;
		_config           = config;
		_interviewService = interviewService;
		_http.BaseAddress = new Uri("https://glot.io/api/run/");

		// ── Add Glot API token ────────────────────────────
		var apiKey = _config["CodeExecution:ApiKey"];
		if (!string.IsNullOrEmpty(apiKey))
		{
			_http.DefaultRequestHeaders.Authorization =
				new System.Net.Http.Headers.AuthenticationHeaderValue(
					"Token", apiKey);
		}
	}

	public async Task<ExecutionResult> ExecuteAsync(
		string code,
		string language,
		string? stdin = null,
		string? expectedOutput = null)
	{
		if (!Languages.TryGetValue(language.ToLower(), out var langInfo))
			return ExecutionResult.Fail($"Unsupported language: {language}");

		var request = new GlotRequest
		{
			Files = new List<GlotFile>
			{
				new GlotFile
				{
					Name    = langInfo.file,
					Content = code
				}
			},
			Stdin = stdin ?? string.Empty
		};

		try
		{
			var json = JsonSerializer.Serialize(request);
			var content = new StringContent(
				json, Encoding.UTF8, "application/json");

			// Glot endpoint: /api/run/{language}/latest
			var response = await _http.PostAsync(
				$"{langInfo.lang}/latest", content);

			var body = await response.Content.ReadAsStringAsync();

			if (!response.IsSuccessStatusCode)
				return ExecutionResult.Fail(
					$"Glot error {response.StatusCode}: {body}");

			var result = JsonSerializer.Deserialize<GlotResponse>(body);
			if (result is null)
				return ExecutionResult.Fail("Failed to parse response.");

			var output = result.Stdout ?? string.Empty;
			var stderr = result.Stderr ?? string.Empty;
			var hasError = !string.IsNullOrEmpty(stderr) ||
						   !string.IsNullOrEmpty(result.Error);

			var isSuccess = !hasError;

			if (!string.IsNullOrEmpty(expectedOutput))
				isSuccess = output.Trim() == expectedOutput.Trim();

			return new ExecutionResult
			{
				IsSuccess = isSuccess,
				Output = hasError
									? stderr
									: output.Trim(),
				ErrorMessage = hasError ? stderr : null,
				StatusLabel = isSuccess
									? "Accepted"
									: hasError
										? "Runtime Error"
										: "Wrong Answer",
				ExecutionTimeMs = 0,
				MemoryKb = 0
			};
		}
		catch (Exception ex)
		{
			return ExecutionResult.Fail($"Execution error: {ex.Message}");
		}
	}

	public async Task<ExecutionResult> ExecuteAndSaveAsync(
		Guid interviewId,
		string code,
		string language,
		string? stdin = null,
		string? expectedOutput = null)
	{
		var result = await ExecuteAsync(
			code, language, stdin, expectedOutput);

		var status = result.IsSuccess
			? SubmissionStatus.Accepted
			: result.StatusLabel.Contains("Runtime")
				? SubmissionStatus.RuntimeError
				: result.StatusLabel.Contains("Time")
					? SubmissionStatus.TimeLimitExceeded
					: SubmissionStatus.WrongAnswer;

		await _interviewService.AddSubmissionAsync(
			interviewId,
			language,
			code,
			result.Output,
			status,
			score: result.IsSuccess ? 100 : 0,
			executionTimeMs: result.ExecutionTimeMs);

		return result;
	}

	// ── Glot models ──────────────────────────────────────

	private class GlotRequest
	{
		[JsonPropertyName("files")]
		public List<GlotFile> Files { get; set; } = new();

		[JsonPropertyName("stdin")]
		public string Stdin { get; set; } = string.Empty;
	}

	private class GlotFile
	{
		[JsonPropertyName("name")]
		public string Name { get; set; } = string.Empty;

		[JsonPropertyName("content")]
		public string Content { get; set; } = string.Empty;
	}

	private class GlotResponse
	{
		[JsonPropertyName("stdout")]
		public string? Stdout { get; set; }

		[JsonPropertyName("stderr")]
		public string? Stderr { get; set; }

		[JsonPropertyName("error")]
		public string? Error { get; set; }
	}
}
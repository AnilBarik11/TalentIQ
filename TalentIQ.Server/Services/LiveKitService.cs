using Livekit.Server.Sdk.Dotnet;
namespace TalentIQ.Server.Services;

public class LiveKitService
{
	private readonly IConfiguration _config;

	public LiveKitService(IConfiguration config)
	{
		_config = config;
	}

	// Generate a participant token for a room
	public string GenerateToken(string roomName, string userId, string userName, bool isInterviewer)
	{
		var grants = new VideoGrants
		{
			RoomJoin = true,
			Room = roomName,
			CanPublish = true,
			CanSubscribe = true
		};

		var token = new AccessToken(
			_config["LiveKit:ApiKey"]!,
			_config["LiveKit:ApiSecret"]!)
			.WithIdentity(userId)
			.WithName(userName)
			.WithTtl(TimeSpan.FromHours(2))
			.WithGrants(grants);

		return token.ToJwt();
	}

	// Room name is just the interview ID — simple and unique
	public string GetRoomName(string interviewId) => $"talentiq-{interviewId}";
}
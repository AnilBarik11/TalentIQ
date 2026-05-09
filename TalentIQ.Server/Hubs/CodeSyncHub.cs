using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace TalentIQ.Server.Hubs;

[Authorize]
public class CodeSyncHub : Hub
{
	// Interviewer or candidate joins their room group
	public async Task JoinRoom(string roomCode)
	{
		await Groups.AddToGroupAsync(Context.ConnectionId, roomCode);
		await Clients.Group(roomCode).SendAsync("UserJoined", Context.UserIdentifier);
	}

	// Broadcast code changes to everyone else in the room
	public async Task SendCodeChange(string roomCode, string code, string language)
	{
		await Clients.OthersInGroup(roomCode)
			.SendAsync("ReceiveCodeChange", code, language);
	}

	// Broadcast language selection change
	public async Task SendLanguageChange(string roomCode, string language)
	{
		await Clients.OthersInGroup(roomCode)
			.SendAsync("ReceiveLanguageChange", language);
	}

	public async Task LeaveRoom(string roomCode)
	{
		await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomCode);
		await Clients.Group(roomCode).SendAsync("UserLeft", Context.UserIdentifier);
	}

	public override async Task OnDisconnectedAsync(Exception? exception)
	{
		await base.OnDisconnectedAsync(exception);
	}
}
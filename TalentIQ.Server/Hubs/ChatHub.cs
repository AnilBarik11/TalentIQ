using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace TalentIQ.Server.Hubs;

public class ChatHub : Hub
{
	// ── ADD: track connected users per room ──
	private static readonly Dictionary<string, HashSet<string>> _roomUsers = new();

	public override async Task OnConnectedAsync()
	{
		// Allow connection — room access is already
		// controlled by RoomAccessMiddleware
		await base.OnConnectedAsync();
	}

	public async Task JoinRoom(string roomCode)
	{
		await Groups.AddToGroupAsync(Context.ConnectionId, roomCode);

		if (!_roomUsers.ContainsKey(roomCode))
			_roomUsers[roomCode] = new HashSet<string>();

		_roomUsers[roomCode].Add(Context.ConnectionId);

		await Clients.Group(roomCode).SendAsync("UserJoined", new
		{
			ConnectionId = Context.ConnectionId,
			UserCount = _roomUsers[roomCode].Count,
			Timestamp = DateTime.UtcNow.ToString("HH:mm")
		});
	}


	public async Task SendMessage(string roomCode, string message)
	{
		var payload = new
		{
			Sender = Context.User?.Identity?.Name ?? Context.UserIdentifier,
			Message = message,
			Timestamp = DateTime.UtcNow.ToString("HH:mm")
		};

		await Clients.Group(roomCode).SendAsync("ReceiveMessage", payload);
	}

	public async Task LeaveRoom(string roomCode)
	{
		await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomCode);

		// ── ADD: cleanup tracking ──
		if (_roomUsers.ContainsKey(roomCode))
			_roomUsers[roomCode].Remove(Context.ConnectionId);
	}

	// ── ADD: handle unexpected disconnects ──
	public override async Task OnDisconnectedAsync(Exception? exception)
	{
		foreach (var room in _roomUsers)
		{
			if (room.Value.Contains(Context.ConnectionId))
			{
				room.Value.Remove(Context.ConnectionId);
				await Clients.Group(room.Key).SendAsync("UserLeft", new
				{
					Timestamp = DateTime.UtcNow.ToString("HH:mm")
				});
			}
		}
		await base.OnDisconnectedAsync(exception);
	}
}
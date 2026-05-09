using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TalentIQ.Server.Services;

namespace TalentIQ.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoomController : ControllerBase
{
	private readonly RoomTokenService _roomTokenSvc;
	private readonly LiveKitService _liveKitSvc;

	public RoomController(RoomTokenService roomTokenSvc, LiveKitService liveKitSvc)
	{
		_roomTokenSvc = roomTokenSvc;
		_liveKitSvc = liveKitSvc;
	}

	// GET api/room/{roomCode}/token
	// Returns a signed room token + LiveKit token
	[HttpGet("{roomCode}/token")]
	public async Task<IActionResult> GetRoomToken(string roomCode)
	{
		var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
		var userName = User.Identity?.Name ?? userId;

		var isAuthorized = await _roomTokenSvc.IsAuthorizedAsync(userId, roomCode);
		if (!isAuthorized)
			return Forbid();

		var roomToken = _roomTokenSvc.GenerateRoomToken(userId, roomCode);
		var liveKitToken = _liveKitSvc.GenerateToken(
			_liveKitSvc.GetRoomName(roomCode), userId, userName, isInterviewer: false);

		var room = await _roomTokenSvc.GetRoomAsync(roomCode);

		return Ok(new
		{
			roomToken,
			liveKitToken,
			roomCode,
			expiresAt = room?.ExpiresAt,
			isLocked = room?.IsLocked
		});
	}

	// POST api/room/{roomCode}/lock
	[HttpPost("{roomCode}/lock")]
	public async Task<IActionResult> LockRoom(string roomCode)
	{
		var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
		var isAuthorized = await _roomTokenSvc.IsAuthorizedAsync(userId, roomCode);
		if (!isAuthorized) return Forbid();

		await _roomTokenSvc.LockRoomAsync(roomCode);
		return Ok(new { message = "Room locked." });
	}
}
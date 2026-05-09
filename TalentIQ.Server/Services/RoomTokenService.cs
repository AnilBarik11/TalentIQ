using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TalentIQ.Server.Data;
using TalentIQ.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace TalentIQ.Server.Services;

public class RoomTokenService
{
	private readonly IConfiguration _config;
	private readonly ApplicationDbContext _db;

	public RoomTokenService(IConfiguration config, ApplicationDbContext db)
	{
		_config = config;
		_db = db;
	}

	// Generate a short-lived room access token
	public string GenerateRoomToken(string userId, string roomCode)
	{
		var key = new SymmetricSecurityKey(
			Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

		var claims = new[]
		{
			new Claim(ClaimTypes.NameIdentifier, userId),
			new Claim("room_code", roomCode),
			new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
		};

		var token = new JwtSecurityToken(
			issuer: _config["Jwt:Issuer"],
			audience: _config["Jwt:Audience"],
			claims: claims,
			expires: DateTime.UtcNow.AddHours(2),
			signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
		);

		return new JwtSecurityTokenHandler().WriteToken(token);
	}

	// Validate user is allowed in the room
	public async Task<bool> IsAuthorizedAsync(string userId, string roomCode)
	{
		var room = await _db.Rooms
			.Include(r => r.Interview)
			.FirstOrDefaultAsync(r => r.RoomCode == roomCode);

		if (room is null) return false;
		if (room.ExpiresAt < DateTime.UtcNow) return false;
		if (room.IsLocked) return false;

		var interview = room.Interview;
		return interview.InterviewerId == userId || interview.CandidateId == userId;
	}

	// Lock a room (call when both users have joined)
	public async Task LockRoomAsync(string roomCode)
	{
		var room = await _db.Rooms.FirstOrDefaultAsync(r => r.RoomCode == roomCode);
		if (room is null) return;

		room.IsLocked = true;
		await _db.SaveChangesAsync();
	}

	// Get room by code
	public async Task<Room?> GetRoomAsync(string roomCode)
	{
		return await _db.Rooms
	.Include(r => r.Interview)
		.ThenInclude(i => i.Interviewer)
	.Include(r => r.Interview)
		.ThenInclude(i => i.Candidate)
	.AsSplitQuery() // 👈 Prevents massive join issues and avoids reader conflicts
	.FirstOrDefaultAsync(r => r.RoomCode == roomCode);
	}
}
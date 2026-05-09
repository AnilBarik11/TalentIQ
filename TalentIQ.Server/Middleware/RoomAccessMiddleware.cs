using System.Security.Claims;
using TalentIQ.Server.Services;

namespace TalentIQ.Server.Middleware;

public class RoomAccessMiddleware
{
	private readonly RequestDelegate _next;

	public RoomAccessMiddleware(RequestDelegate next)
	{
		_next = next;
	}

	public async Task InvokeAsync(HttpContext context, RoomTokenService roomTokenSvc)
	{
		var path = context.Request.Path.Value ?? string.Empty;

		// Only guard /room/* routes
		if (!path.StartsWith("/room/", StringComparison.OrdinalIgnoreCase))
		{
			await _next(context);
			return;
		}

		// Extract room code from path: /room/{code}
		var roomCode = path.Split('/').ElementAtOrDefault(2);
		if (string.IsNullOrEmpty(roomCode))
		{
			await _next(context);
			return;
		}

		// ── Let Blazor/SignalR requests through always ──
		// Blazor reconnects, _blazor, _framework requests must never be blocked
		if (path.Contains("_blazor") ||
			path.Contains("_framework") ||
			path.Contains(".js") ||
			path.Contains(".css"))
		{
			await _next(context);
			return;
		}

		// ── Get authenticated user ──────────────────────
		var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

		// If no userId — let Blazor handle it
		// InterviewRoom.razor has its own OnInitializedAsync guard
		if (string.IsNullOrEmpty(userId))
		{
			await _next(context);
			return;
		}

		// ── Check room exists and user is authorized ────
		try
		{
			var room = await roomTokenSvc.GetRoomAsync(roomCode);

			// Room doesn't exist — let Blazor show the error
			if (room is null)
			{
				await _next(context);
				return;
			}

			// Room expired
			if (room.ExpiresAt < DateTime.UtcNow)
			{
				context.Response.Redirect("/dashboard?error=room_expired");
				return;
			}

			// Room locked and user is not a participant
			var isAuthorized = await roomTokenSvc.IsAuthorizedAsync(userId, roomCode);
			if (!isAuthorized)
			{
				context.Response.Redirect("/dashboard?error=room_access_denied");
				return;
			}
		}
		catch
		{
			// Any DB error — let Blazor handle it gracefully
			await _next(context);
			return;
		}

		await _next(context);
	}
}
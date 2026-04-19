using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace TimeFlow.Web.Hubs;

[Authorize(Roles = "Admin,Manager")]
public class AttendanceHub : Hub
{
}

public record AttendanceEvent(
    string Type,
    string FullName,
    string Initials,
    string? Department,
    string Time,
    string Status,
    bool IsLate
);

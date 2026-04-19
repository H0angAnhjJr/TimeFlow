using TimeFlow.Core.Enums;

namespace TimeFlow.Api.Models;

public record LeaveCreateRequest(LeaveType Type, DateTime StartDate, DateTime EndDate, string? Reason);

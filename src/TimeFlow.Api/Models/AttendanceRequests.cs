using TimeFlow.Core.Enums;

namespace TimeFlow.Api.Models;

public record CheckInRequest(int ShiftId, CheckMethod Method, string? Location, double? Latitude, double? Longitude);

public record CheckOutRequest(int ShiftId, CheckMethod Method, string? Location);

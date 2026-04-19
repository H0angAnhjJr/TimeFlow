using TimeFlow.Core.Enums;

namespace TimeFlow.Core.Entities;

public class Attendance
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public int? ShiftId { get; set; }
    public Shift? Shift { get; set; }

    public DateTime Date { get; set; }

    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }

    public CheckMethod CheckInMethod { get; set; }
    public CheckMethod? CheckOutMethod { get; set; }

    public string? CheckInLocation { get; set; }
    public string? CheckOutLocation { get; set; }

    public double? CheckInLatitude { get; set; }
    public double? CheckInLongitude { get; set; }

    public AttendanceStatus Status { get; set; } = AttendanceStatus.OnTime;

    public double WorkedHours { get; set; }

    public string? Notes { get; set; }

    public DateTime? ReminderSentAt { get; set; }
}

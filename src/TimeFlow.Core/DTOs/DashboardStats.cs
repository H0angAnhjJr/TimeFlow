namespace TimeFlow.Core.DTOs;

public class DashboardStats
{
    public int TotalEmployees { get; set; }
    public int PresentToday { get; set; }
    public int LateToday { get; set; }
    public int AbsentToday { get; set; }
    public int PendingLeaves { get; set; }
    public List<RecentAttendance> RecentCheckIns { get; set; } = new();
}

public class RecentAttendance
{
    public string FullName { get; set; } = string.Empty;
    public string? Department { get; set; }
    public DateTime? CheckInTime { get; set; }
    public string Status { get; set; } = string.Empty;
}

namespace TimeFlow.Core.DTOs;

public class PayrollResult
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Department { get; set; }

    public int Year { get; set; }
    public int Month { get; set; }

    public decimal BaseSalary { get; set; }
    public int StandardWorkingDays { get; set; }
    public int WorkedDays { get; set; }

    public double WorkedHours { get; set; }
    public double OvertimeHours { get; set; }
    public int TotalLateMinutes { get; set; }

    public decimal HourlyRate { get; set; }
    public decimal OvertimePay { get; set; }
    public decimal LatePenalty { get; set; }
    public decimal LeaveDeduction { get; set; }

    public decimal TotalSalary { get; set; }
}

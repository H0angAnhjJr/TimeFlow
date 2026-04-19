using Microsoft.EntityFrameworkCore;
using TimeFlow.Core;
using TimeFlow.Core.DTOs;
using TimeFlow.Core.Enums;

namespace TimeFlow.Data.Services;

public class PayrollService
{
    private readonly AppDbContext _db;

    public const int StandardDailyHours = 8;
    public const decimal OvertimeMultiplier = 1.5m;
    public const decimal LatePenaltyPerMinute = 2_000m;
    public const decimal UnpaidLeaveDeductionPerDay = 1m;

    public PayrollService(AppDbContext db) => _db = db;

    public async Task<List<PayrollResult>> CalculateMonthAsync(int year, int month, int? employeeId = null)
    {
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var standardWorkingDays = WorkingDaysIn(monthStart, monthEnd);

        var employees = await _db.Employees
            .Include(e => e.Department)
            .Where(e => e.IsActive && (employeeId == null || e.Id == employeeId))
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync();

        var attendances = await _db.Attendances
            .Where(a => a.Date >= monthStart && a.Date <= monthEnd)
            .ToListAsync();

        var leaves = await _db.LeaveRequests
            .Where(l => l.Status == LeaveStatus.Approved
                && l.StartDate <= monthEnd
                && l.EndDate >= monthStart)
            .ToListAsync();

        var results = new List<PayrollResult>();
        foreach (var emp in employees)
        {
            var empAtt = attendances.Where(a => a.EmployeeId == emp.Id).ToList();
            var empLeaves = leaves.Where(l => l.EmployeeId == emp.Id).ToList();

            var byDate = empAtt.GroupBy(a => a.Date.Date)
                .Select(g => new { Date = g.Key, Hours = g.Sum(x => x.WorkedHours) })
                .ToList();

            var workedDays = byDate.Count(g => g.Hours > 0);
            double workedHours = byDate.Sum(g => g.Hours);
            double overtimeHours = byDate.Sum(g => Math.Max(0, g.Hours - StandardDailyHours));
            var totalLateMinutes = empAtt
                .Where(a => a.Status == AttendanceStatus.Late && a.CheckInTime.HasValue && a.ShiftId.HasValue)
                .Sum(a => CalculateLateMinutes(a, monthStart));

            var unpaidLeaveDays = empLeaves
                .Where(l => l.Type == LeaveType.Unpaid)
                .Sum(l => CountLeaveDaysInMonth(l.StartDate, l.EndDate, monthStart, monthEnd));

            var hourlyRate = standardWorkingDays > 0
                ? emp.BaseSalary / (standardWorkingDays * StandardDailyHours)
                : 0m;
            var dailyRate = standardWorkingDays > 0 ? emp.BaseSalary / standardWorkingDays : 0m;
            var overtimePay = (decimal)overtimeHours * hourlyRate * OvertimeMultiplier;
            var latePenalty = totalLateMinutes * LatePenaltyPerMinute;
            var leaveDeduction = unpaidLeaveDays * dailyRate * UnpaidLeaveDeductionPerDay;
            var totalSalary = emp.BaseSalary + overtimePay - latePenalty - leaveDeduction;

            results.Add(new PayrollResult
            {
                EmployeeId = emp.Id,
                EmployeeCode = emp.EmployeeCode,
                FullName = emp.FullName,
                Department = emp.Department?.Name,
                Year = year,
                Month = month,
                BaseSalary = emp.BaseSalary,
                StandardWorkingDays = standardWorkingDays,
                WorkedDays = workedDays,
                WorkedHours = Math.Round(workedHours, 2),
                OvertimeHours = Math.Round(overtimeHours, 2),
                TotalLateMinutes = totalLateMinutes,
                HourlyRate = Math.Round(hourlyRate, 0),
                OvertimePay = Math.Round(overtimePay, 0),
                LatePenalty = Math.Round(latePenalty, 0),
                LeaveDeduction = Math.Round(leaveDeduction, 0),
                TotalSalary = Math.Round(totalSalary, 0)
            });
        }
        return results;
    }

    private int CalculateLateMinutes(Core.Entities.Attendance a, DateTime monthStart)
    {
        var shift = _db.Shifts.AsNoTracking().FirstOrDefault(s => s.Id == a.ShiftId!.Value);
        if (shift == null || a.CheckInTime == null) return 0;
        var checkInVn = VietnamTime.ToVn(a.CheckInTime.Value);
        var expectedStart = a.Date.Date.Add(shift.StartTime).AddMinutes(shift.LateToleranceMinutes);
        var diff = (int)Math.Round((checkInVn - expectedStart).TotalMinutes);
        return Math.Max(0, diff);
    }

    private static int CountLeaveDaysInMonth(DateTime start, DateTime end, DateTime monthStart, DateTime monthEnd)
    {
        var s = start < monthStart ? monthStart : start;
        var e = end > monthEnd ? monthEnd : end;
        return Math.Max(0, (e.Date - s.Date).Days + 1);
    }

    private static int WorkingDaysIn(DateTime start, DateTime end)
    {
        var count = 0;
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday) count++;
        }
        return count;
    }
}

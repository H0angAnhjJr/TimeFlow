using Microsoft.EntityFrameworkCore;
using TimeFlow.Core;
using TimeFlow.Core.DTOs;
using TimeFlow.Core.Entities;
using TimeFlow.Core.Enums;

namespace TimeFlow.Data.Services;

public class AttendanceService
{
    private readonly AppDbContext _db;

    public AttendanceService(AppDbContext db) => _db = db;

    public async Task<List<Shift>> GetAvailableShiftsAsync(int employeeId)
    {
        var today = VietnamTime.Today;
        var employee = await _db.Employees.FindAsync(employeeId);
        var doneShiftIds = await _db.Attendances
            .Where(a => a.EmployeeId == employeeId && a.Date == today)
            .Select(a => a.ShiftId ?? 0)
            .ToListAsync();

        var query = _db.Shifts.AsNoTracking().Where(s => s.IsActive);
        if (employee?.ShiftId != null)
            query = query.Where(s => s.Id == employee.ShiftId);

        var all = await query.OrderBy(s => s.StartTime).ToListAsync();
        return all.Where(s => !doneShiftIds.Contains(s.Id)).ToList();
    }

    public async Task<Attendance> CheckInAsync(int employeeId, int shiftId, CheckMethod method, string? location = null, double? lat = null, double? lng = null)
    {
        var today = VietnamTime.Today;
        var existing = await _db.Attendances.FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today && a.ShiftId == shiftId);
        if (existing != null) return existing;

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId)
            ?? throw new InvalidOperationException("Không tìm thấy nhân viên");
        var shift = await _db.Shifts.FirstOrDefaultAsync(s => s.Id == shiftId)
            ?? throw new InvalidOperationException("Không tìm thấy ca làm việc");

        var nowUtc = DateTime.UtcNow;
        var nowVn = VietnamTime.Now;

        const int earlyAllowedMinutes = 60;
        var shiftStart = today.Add(shift.StartTime);
        var shiftEnd = today.Add(shift.EndTime);
        if (shiftEnd <= shiftStart) shiftEnd = shiftEnd.AddDays(1);
        var earliestAllowed = shiftStart.AddMinutes(-earlyAllowedMinutes);
        var lateThreshold = shiftStart.AddMinutes(shift.LateToleranceMinutes);

        AttendanceStatus status;
        if (nowVn < earliestAllowed || nowVn > shiftEnd)
            status = AttendanceStatus.OutsideShift;
        else if (nowVn > lateThreshold)
            status = AttendanceStatus.Late;
        else
            status = AttendanceStatus.OnTime;

        var record = new Attendance
        {
            EmployeeId = employeeId,
            ShiftId = shiftId,
            Date = today,
            CheckInTime = nowUtc,
            CheckInMethod = method,
            CheckInLocation = location,
            CheckInLatitude = lat,
            CheckInLongitude = lng,
            Status = status
        };

        _db.Attendances.Add(record);
        await _db.SaveChangesAsync();
        return record;
    }

    public async Task<Attendance?> CheckOutAsync(int employeeId, int shiftId, CheckMethod method, string? location = null)
    {
        var today = VietnamTime.Today;
        var record = await _db.Attendances.FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today && a.ShiftId == shiftId);
        if (record == null || record.CheckOutTime != null) return record;

        var nowUtc = DateTime.UtcNow;
        record.CheckOutTime = nowUtc;
        record.CheckOutMethod = method;
        record.CheckOutLocation = location;

        if (record.CheckInTime.HasValue)
        {
            record.WorkedHours = Math.Round((nowUtc - record.CheckInTime.Value).TotalHours, 2);
        }

        await _db.SaveChangesAsync();
        return record;
    }

    public async Task<List<Attendance>> GetTodayAsync(int employeeId)
    {
        var today = VietnamTime.Today;
        return await _db.Attendances.AsNoTracking()
            .Include(a => a.Shift)
            .Where(a => a.EmployeeId == employeeId && a.Date == today)
            .OrderBy(a => a.Shift!.StartTime)
            .ToListAsync();
    }

    public async Task<List<Attendance>> GetHistoryAsync(int employeeId, int days = 30)
    {
        var from = VietnamTime.Today.AddDays(-days);
        return await _db.Attendances.AsNoTracking()
            .Include(a => a.Shift)
            .Where(a => a.EmployeeId == employeeId && a.Date >= from)
            .OrderByDescending(a => a.Date)
            .ThenBy(a => a.Shift!.StartTime)
            .ToListAsync();
    }

    public async Task<int> MarkAbsentForYesterdayAsync()
    {
        var yesterday = VietnamTime.Today.AddDays(-1);
        var employees = await _db.Employees
            .Where(e => e.IsActive && e.HireDate.Date <= yesterday)
            .ToListAsync();
        var shifts = await _db.Shifts.Where(s => s.IsActive).ToListAsync();
        var existing = await _db.Attendances
            .Where(a => a.Date == yesterday)
            .Select(a => new { a.EmployeeId, a.ShiftId })
            .ToListAsync();

        var added = 0;
        foreach (var emp in employees)
        {
            var requiredShifts = emp.ShiftId.HasValue
                ? shifts.Where(s => s.Id == emp.ShiftId.Value)
                : shifts;

            foreach (var shift in requiredShifts)
            {
                if (existing.Any(x => x.EmployeeId == emp.Id && x.ShiftId == shift.Id)) continue;
                _db.Attendances.Add(new Attendance
                {
                    EmployeeId = emp.Id,
                    ShiftId = shift.Id,
                    Date = yesterday,
                    Status = AttendanceStatus.Absent
                });
                added++;
            }
        }
        if (added > 0) await _db.SaveChangesAsync();
        return added;
    }

    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        var today = VietnamTime.Today;
        var totalEmployees = await _db.Employees.CountAsync(e => e.IsActive);
        var todayRecords = await _db.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .Include(a => a.Shift)
            .Where(a => a.Date == today)
            .ToListAsync();

        var distinctPresent = todayRecords.Where(a => a.CheckInTime != null).Select(a => a.EmployeeId).Distinct().Count();

        return new DashboardStats
        {
            TotalEmployees = totalEmployees,
            PresentToday = distinctPresent,
            LateToday = todayRecords.Count(a => a.Status == AttendanceStatus.Late),
            AbsentToday = Math.Max(0, totalEmployees - distinctPresent),
            PendingLeaves = await _db.LeaveRequests.CountAsync(l => l.Status == LeaveStatus.Pending),
            RecentCheckIns = todayRecords
                .Where(a => a.CheckInTime != null)
                .OrderByDescending(a => a.CheckInTime)
                .Take(8)
                .Select(a => new RecentAttendance
                {
                    FullName = $"{a.Employee.FullName} · {a.Shift?.Name ?? "?"}",
                    Department = a.Employee.Department?.Name,
                    CheckInTime = a.CheckInTime,
                    Status = a.Status switch
                    {
                        AttendanceStatus.OnTime => "Đúng giờ",
                        AttendanceStatus.Late => "Đi muộn",
                        AttendanceStatus.EarlyLeave => "Về sớm",
                        AttendanceStatus.OnLeave => "Nghỉ phép",
                        AttendanceStatus.OutsideShift => "Ngoài ca",
                        _ => "Vắng mặt"
                    }
                })
                .ToList()
        };
    }
}

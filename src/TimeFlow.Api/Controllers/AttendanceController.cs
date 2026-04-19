using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TimeFlow.Api.Models;
using TimeFlow.Core.Interfaces;
using TimeFlow.Data;
using TimeFlow.Data.Services;

namespace TimeFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AttendanceService _service;

    public AttendanceController(AppDbContext db, AttendanceService service)
    {
        _db = db;
        _service = service;
    }

    private async Task<int?> GetEmployeeIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return null;
        return await _db.Employees.Where(e => e.UserId == userId).Select(e => (int?)e.Id).FirstOrDefaultAsync();
    }

    [HttpGet("today")]
    public async Task<IActionResult> Today()
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return NotFound();
        var list = await _service.GetTodayAsync(empId.Value);
        return Ok(list.Select(a => new
        {
            a.Id,
            a.Date,
            a.CheckInTime,
            a.CheckOutTime,
            a.Status,
            a.WorkedHours,
            a.ShiftId,
            ShiftName = a.Shift != null ? a.Shift.Name : null,
            ShiftStart = a.Shift != null ? a.Shift.StartTime.ToString() : null,
            ShiftEnd = a.Shift != null ? a.Shift.EndTime.ToString() : null
        }));
    }

    [HttpGet("available-shifts")]
    public async Task<IActionResult> AvailableShifts()
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return NotFound();
        var shifts = await _service.GetAvailableShiftsAsync(empId.Value);
        return Ok(shifts.Select(s => new
        {
            s.Id,
            s.Name,
            StartTime = s.StartTime.ToString(),
            EndTime = s.EndTime.ToString()
        }));
    }

    [HttpPost("check-in")]
    public async Task<IActionResult> CheckIn([FromBody] CheckInRequest request, [FromServices] IAuditService audit)
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return NotFound();
        var record = await _service.CheckInAsync(empId.Value, request.ShiftId, request.Method, request.Location, request.Latitude, request.Longitude);
        await audit.LogAsync("ApiCheckIn", "Attendance", record.Id.ToString(), $"shift={request.ShiftId} {request.Location}");
        return Ok(record);
    }

    [HttpPost("check-out")]
    public async Task<IActionResult> CheckOut([FromBody] CheckOutRequest request, [FromServices] IAuditService audit)
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return NotFound();
        var record = await _service.CheckOutAsync(empId.Value, request.ShiftId, request.Method, request.Location);
        if (record == null) return NotFound();
        await audit.LogAsync("ApiCheckOut", "Attendance", record.Id.ToString());
        return Ok(record);
    }

    [HttpGet("history")]
    public async Task<IActionResult> History([FromQuery] int days = 30)
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return NotFound();
        var list = await _service.GetHistoryAsync(empId.Value, days);
        return Ok(list.Select(a => new
        {
            a.Id,
            a.Date,
            a.CheckInTime,
            a.CheckOutTime,
            a.Status,
            a.WorkedHours,
            a.ShiftId,
            ShiftName = a.Shift != null ? a.Shift.Name : null
        }));
    }

    [HttpGet("dashboard")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Dashboard()
    {
        return Ok(await _service.GetDashboardStatsAsync());
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return NotFound();
        var emp = await _db.Employees
            .Include(e => e.Department)
            .Include(e => e.Shift)
            .Where(e => e.Id == empId.Value)
            .Select(e => new
            {
                e.Id,
                e.FullName,
                e.EmployeeCode,
                e.Position,
                e.HireDate,
                Department = e.Department != null ? e.Department.Name : null,
                Shift = e.Shift != null ? new { e.Shift.Name, StartTime = e.Shift.StartTime.ToString(), EndTime = e.Shift.EndTime.ToString() } : null
            })
            .FirstOrDefaultAsync();
        return Ok(emp);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return NotFound();
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var monthRecords = await _db.Attendances
            .Where(a => a.EmployeeId == empId.Value && a.Date >= monthStart)
            .ToListAsync();
        var pendingLeaves = await _db.LeaveRequests
            .CountAsync(l => l.EmployeeId == empId.Value && l.Status == TimeFlow.Core.Enums.LeaveStatus.Pending);
        return Ok(new
        {
            MonthDays = monthRecords.Count(a => a.CheckInTime != null),
            MonthHours = Math.Round(monthRecords.Sum(a => a.WorkedHours), 1),
            PendingLeaves = pendingLeaves
        });
    }
}

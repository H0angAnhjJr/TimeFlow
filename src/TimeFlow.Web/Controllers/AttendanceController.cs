using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TimeFlow.Core;
using TimeFlow.Core.Enums;
using TimeFlow.Core.Interfaces;
using TimeFlow.Data;
using TimeFlow.Data.Services;
using TimeFlow.Web.Hubs;

namespace TimeFlow.Web.Controllers;

[Authorize]
public class AttendanceController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AttendanceService _attendance;
    private readonly IAuditService _audit;
    private readonly IHubContext<AttendanceHub> _hub;

    public AttendanceController(AppDbContext db, UserManager<ApplicationUser> userManager, AttendanceService attendance, IAuditService audit, IHubContext<AttendanceHub> hub)
    {
        _db = db;
        _userManager = userManager;
        _attendance = attendance;
        _audit = audit;
        _hub = hub;
    }

    private async Task<int?> GetEmployeeIdAsync()
    {
        var userId = _userManager.GetUserId(User);
        return await _db.Employees.Where(e => e.UserId == userId).Select(e => (int?)e.Id).FirstOrDefaultAsync();
    }

    private static string Initials(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "?";
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var s = string.Join("", parts.Select(p => p[0])).ToUpper();
        return s.Length > 2 ? s[^2..] : s;
    }

    private async Task BroadcastAsync(string type, int empId, int shiftId, DateTime? utcTime, AttendanceStatus status)
    {
        var employee = await _db.Employees
            .Include(e => e.Department)
            .FirstAsync(e => e.Id == empId);
        var shift = await _db.Shifts.FirstOrDefaultAsync(s => s.Id == shiftId);
        var label = status switch
        {
            AttendanceStatus.OnTime => "Đúng giờ",
            AttendanceStatus.Late => "Đi muộn",
            AttendanceStatus.EarlyLeave => "Về sớm",
            AttendanceStatus.OutsideShift => "Ngoài ca",
            _ => "Đã ghi nhận"
        };
        var time = utcTime.HasValue ? VietnamTime.ToVn(utcTime.Value).ToString("HH:mm") : "--:--";
        var name = $"{employee.FullName} · {shift?.Name ?? "?"}";
        var evt = new AttendanceEvent(type, name, Initials(employee.FullName),
            employee.Department?.Name, time, label, status == AttendanceStatus.Late);
        await _hub.Clients.All.SendAsync("attendanceChanged", evt);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return RedirectToAction("Index", "Home");

        ViewBag.Today = await _attendance.GetTodayAsync(empId.Value);
        ViewBag.AvailableShifts = await _attendance.GetAvailableShiftsAsync(empId.Value);
        ViewBag.Employee = await _db.Employees.Include(e => e.Shift).FirstAsync(e => e.Id == empId);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> CheckIn(int shiftId, string? location = null, double? lat = null, double? lng = null)
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return RedirectToAction("Index", "Home");

        var record = await _attendance.CheckInAsync(empId.Value, shiftId, CheckMethod.Web, location, lat, lng);
        await _audit.LogAsync("CheckIn", "Attendance", record.Id.ToString(), $"shift={shiftId}");
        await BroadcastAsync("checkin", empId.Value, shiftId, record.CheckInTime, record.Status);
        TempData["Message"] = "Đã chấm công vào thành công!";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> CheckOut(int shiftId, string? location = null)
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return RedirectToAction("Index", "Home");

        var record = await _attendance.CheckOutAsync(empId.Value, shiftId, CheckMethod.Web, location);
        if (record != null)
        {
            await _audit.LogAsync("CheckOut", "Attendance", record.Id.ToString());
            await BroadcastAsync("checkout", empId.Value, shiftId, record.CheckOutTime, record.Status);
        }
        TempData["Message"] = "Đã chấm công ra thành công!";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public async Task<IActionResult> History()
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return RedirectToAction("Index", "Home");

        ViewBag.History = await _attendance.GetHistoryAsync(empId.Value, 60);
        return View();
    }
}

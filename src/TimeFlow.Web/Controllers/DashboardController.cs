using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeFlow.Data;
using TimeFlow.Data.Services;

namespace TimeFlow.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AttendanceService _attendance;

    public DashboardController(AppDbContext db, UserManager<ApplicationUser> userManager, AttendanceService attendance)
    {
        _db = db;
        _userManager = userManager;
        _attendance = attendance;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var employee = await _db.Employees
            .Include(e => e.Department)
            .Include(e => e.Shift)
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (employee == null)
            return RedirectToAction("Index", "Home");

        var todayList = await _attendance.GetTodayAsync(employee.Id);
        var availableShifts = await _attendance.GetAvailableShiftsAsync(employee.Id);
        var history = await _attendance.GetHistoryAsync(employee.Id, 7);

        ViewBag.Employee = employee;
        ViewBag.TodayList = todayList;
        ViewBag.AvailableShifts = availableShifts;
        ViewBag.History = history;
        ViewBag.MonthWorkedDays = await _db.Attendances
            .Where(a => a.EmployeeId == employee.Id && a.Date.Month == DateTime.UtcNow.Month && a.Date.Year == DateTime.UtcNow.Year && a.CheckInTime != null)
            .CountAsync();
        ViewBag.MonthWorkedHours = await _db.Attendances
            .Where(a => a.EmployeeId == employee.Id && a.Date.Month == DateTime.UtcNow.Month && a.Date.Year == DateTime.UtcNow.Year)
            .SumAsync(a => a.WorkedHours);
        ViewBag.PendingLeaves = await _db.LeaveRequests
            .CountAsync(l => l.EmployeeId == employee.Id && l.Status == Core.Enums.LeaveStatus.Pending);

        return View();
    }
}

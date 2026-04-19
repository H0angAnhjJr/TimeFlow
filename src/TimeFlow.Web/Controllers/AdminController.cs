using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeFlow.Core;
using TimeFlow.Core.Enums;
using TimeFlow.Core.Interfaces;
using TimeFlow.Data;
using TimeFlow.Data.Services;

namespace TimeFlow.Web.Controllers;

[Authorize(Roles = "Admin,Manager")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly AttendanceService _attendance;
    private readonly ExcelExportService _excel;
    private readonly IAuditService _audit;

    public AdminController(AppDbContext db, AttendanceService attendance, ExcelExportService excel, IAuditService audit)
    {
        _db = db;
        _attendance = attendance;
        _excel = excel;
        _audit = audit;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Stats = await _attendance.GetDashboardStatsAsync();

        var last7Start = VietnamTime.Today.AddDays(-6);
        var recent = await _db.Attendances
            .Where(a => a.Date >= last7Start && a.Date <= VietnamTime.Today)
            .GroupBy(a => a.Date)
            .Select(g => new
            {
                Date = g.Key,
                OnTime = g.Count(x => x.Status == AttendanceStatus.OnTime),
                Late = g.Count(x => x.Status == AttendanceStatus.Late),
                Absent = g.Count(x => x.Status == AttendanceStatus.Absent)
            })
            .ToListAsync();

        var labels = new List<string>();
        var onTimeSeries = new List<int>();
        var lateSeries = new List<int>();
        var absentSeries = new List<int>();
        for (int i = 0; i < 7; i++)
        {
            var d = last7Start.AddDays(i);
            labels.Add(d.ToString("dd/MM"));
            var row = recent.FirstOrDefault(r => r.Date == d);
            onTimeSeries.Add(row?.OnTime ?? 0);
            lateSeries.Add(row?.Late ?? 0);
            absentSeries.Add(row?.Absent ?? 0);
        }
        ViewBag.ChartLabels = labels;
        ViewBag.ChartOnTime = onTimeSeries;
        ViewBag.ChartLate = lateSeries;
        ViewBag.ChartAbsent = absentSeries;
        return View();
    }

    public async Task<IActionResult> Employees()
    {
        var employees = await _db.Employees
            .Include(e => e.Department)
            .Include(e => e.Shift)
            .OrderBy(e => e.FullName)
            .ToListAsync();
        return View(employees);
    }

    public async Task<IActionResult> Reports(DateTime? from = null, DateTime? to = null)
    {
        from ??= VietnamTime.Today.AddDays(-30);
        to ??= VietnamTime.Today;

        var records = await _db.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .Include(a => a.Shift)
            .Where(a => a.Date >= from.Value.Date && a.Date <= to.Value.Date)
            .OrderByDescending(a => a.Date)
            .ToListAsync();

        ViewBag.From = from.Value;
        ViewBag.To = to.Value;
        ViewBag.TotalRecords = records.Count;
        ViewBag.LateCount = records.Count(r => r.Status == AttendanceStatus.Late);
        ViewBag.TotalHours = records.Sum(r => r.WorkedHours);

        var daySpan = (to.Value.Date - from.Value.Date).Days + 1;
        var dayLabels = new List<string>();
        var dayHours = new List<double>();
        var dayLate = new List<int>();
        for (int i = 0; i < daySpan; i++)
        {
            var d = from.Value.Date.AddDays(i);
            dayLabels.Add(d.ToString("dd/MM"));
            var dayRecords = records.Where(r => r.Date == d).ToList();
            dayHours.Add(Math.Round(dayRecords.Sum(r => r.WorkedHours), 1));
            dayLate.Add(dayRecords.Count(r => r.Status == AttendanceStatus.Late));
        }
        ViewBag.ChartLabels = dayLabels;
        ViewBag.ChartHours = dayHours;
        ViewBag.ChartLate = dayLate;
        return View(records);
    }

    [HttpGet]
    public async Task<IActionResult> ExportAttendance(DateTime? from = null, DateTime? to = null)
    {
        from ??= VietnamTime.Today.AddDays(-30);
        to ??= VietnamTime.Today;

        var bytes = await _excel.ExportAttendanceReportAsync(from.Value, to.Value);
        await _audit.LogAsync("ExportAttendance", "Report", $"{from:yyyy-MM-dd}_{to:yyyy-MM-dd}");
        var filename = $"cham-cong-{from:yyyyMMdd}-{to:yyyyMMdd}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", filename);
    }

    [HttpGet]
    public async Task<IActionResult> ExportEmployees()
    {
        var bytes = await _excel.ExportEmployeeListAsync();
        await _audit.LogAsync("ExportEmployees", "Report");
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"nhan-vien-{VietnamTime.Today:yyyyMMdd}.xlsx");
    }

    public async Task<IActionResult> Leaves()
    {
        var leaves = await _db.LeaveRequests
            .Include(l => l.Employee)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
        return View(leaves);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveLeave(int id, bool approve)
    {
        var leave = await _db.LeaveRequests.FindAsync(id);
        if (leave == null) return NotFound();
        leave.Status = approve ? LeaveStatus.Approved : LeaveStatus.Rejected;
        leave.ReviewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _audit.LogAsync(approve ? "ApproveLeave" : "RejectLeave", "LeaveRequest", id.ToString());
        return RedirectToAction(nameof(Leaves));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AuditLogs()
    {
        var logs = await _audit.GetRecentAsync(200);
        return View(logs);
    }

    public async Task<IActionResult> Payroll(int? year = null, int? month = null, [FromServices] PayrollService? payroll = null)
    {
        if (payroll == null) return NotFound();
        var now = VietnamTime.Now;
        year ??= now.Year;
        month ??= now.Month;
        var results = await payroll.CalculateMonthAsync(year.Value, month.Value);
        ViewBag.Year = year.Value;
        ViewBag.Month = month.Value;
        return View(results);
    }
}

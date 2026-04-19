using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeFlow.Core.Entities;
using TimeFlow.Data;
using TimeFlow.Web.ViewModels;

namespace TimeFlow.Web.Controllers;

[Authorize]
public class LeaveController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public LeaveController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == userId);
        if (emp == null) return RedirectToAction("Index", "Home");

        ViewBag.Requests = await _db.LeaveRequests
            .Where(l => l.EmployeeId == emp.Id)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
        return View(new LeaveRequestViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LeaveRequestViewModel model)
    {
        var userId = _userManager.GetUserId(User);
        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == userId);
        if (emp == null) return RedirectToAction("Index", "Home");

        if (model.EndDate < model.StartDate)
            ModelState.AddModelError(nameof(model.EndDate), "Ngày kết thúc phải sau ngày bắt đầu.");

        if (!ModelState.IsValid)
        {
            ViewBag.Requests = await _db.LeaveRequests
                .Where(l => l.EmployeeId == emp.Id)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();
            return View("Index", model);
        }

        _db.LeaveRequests.Add(new LeaveRequest
        {
            EmployeeId = emp.Id,
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            Type = model.Type,
            Reason = model.Reason
        });
        await _db.SaveChangesAsync();

        TempData["Message"] = "Đã gửi đơn nghỉ phép thành công!";
        return RedirectToAction(nameof(Index));
    }
}

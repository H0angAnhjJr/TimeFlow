using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeFlow.Api.Models;
using TimeFlow.Core.Entities;
using TimeFlow.Core.Enums;
using TimeFlow.Core.Interfaces;
using TimeFlow.Data;

namespace TimeFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeaveController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;

    public LeaveController(AppDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    private async Task<int?> GetEmployeeIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return null;
        return await _db.Employees.Where(e => e.UserId == userId).Select(e => (int?)e.Id).FirstOrDefaultAsync();
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return Ok(Array.Empty<object>());

        var raw = await _db.LeaveRequests
            .Where(l => l.EmployeeId == empId.Value)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
        var items = raw.Select(l => new
        {
            l.Id,
            l.Type,
            l.StartDate,
            l.EndDate,
            l.Reason,
            l.Status,
            l.CreatedAt,
            Days = (l.EndDate - l.StartDate).Days + 1
        });
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] LeaveCreateRequest req)
    {
        var empId = await GetEmployeeIdAsync();
        if (empId == null) return BadRequest(new { message = "Tài khoản chưa gắn nhân viên" });

        if (req.EndDate < req.StartDate)
            return BadRequest(new { message = "Ngày kết thúc phải sau ngày bắt đầu" });

        var entry = new LeaveRequest
        {
            EmployeeId = empId.Value,
            Type = req.Type,
            StartDate = req.StartDate.Date,
            EndDate = req.EndDate.Date,
            Reason = req.Reason ?? string.Empty,
            Status = LeaveStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        _db.LeaveRequests.Add(entry);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("ApiCreateLeave", "LeaveRequest", entry.Id.ToString());
        return Ok(new { entry.Id });
    }
}

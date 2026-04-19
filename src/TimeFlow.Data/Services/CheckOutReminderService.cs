using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TimeFlow.Core;
using TimeFlow.Core.Interfaces;

namespace TimeFlow.Data.Services;

public class CheckOutReminderService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<CheckOutReminderService> _logger;

    private static readonly TimeSpan ReminderAfter = TimeSpan.FromHours(18);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(15);

    public CheckOutReminderService(IServiceProvider services, ILogger<CheckOutReminderService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOnceAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CheckOutReminder iteration failed");
            }
            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task ProcessOnceAsync(CancellationToken ct)
    {
        var nowVn = VietnamTime.Now;
        if (nowVn.TimeOfDay < ReminderAfter) return;

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailService>();
        var today = VietnamTime.Today;

        var openAttendances = await db.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .Include(a => a.Shift)
            .Where(a => a.Date == today && a.CheckInTime != null && a.CheckOutTime == null && a.ReminderSentAt == null)
            .ToListAsync(ct);

        if (openAttendances.Count == 0) return;

        var userIds = openAttendances.Select(a => a.Employee.UserId).Distinct().ToList();
        var users = await db.Users
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Email, u.FullName })
            .ToListAsync(ct);
        var userMap = users.ToDictionary(u => u.Id, u => u);

        foreach (var a in openAttendances)
        {
            if (!userMap.TryGetValue(a.Employee.UserId, out var u) || string.IsNullOrEmpty(u.Email)) continue;

            var checkInVn = VietnamTime.ToVn(a.CheckInTime!.Value).ToString("HH:mm");
            var subject = $"Nhắc nhở chấm công ra · {a.Shift?.Name}";
            var html = $@"
                <p>Xin chào <b>{u.FullName ?? u.Email}</b>,</p>
                <p>Bạn đang trong ca làm <b>{a.Shift?.Name ?? "?"}</b> đã check-in lúc <b>{checkInVn}</b> nhưng chưa chấm công ra.</p>
                <p>Vui lòng chấm công ra trong app TimeFlow để hệ thống ghi nhận đúng giờ làm.</p>
                <p style=""color:#6B7280;font-size:12px;margin-top:16px"">Email tự động gửi từ TimeFlow lúc {nowVn:HH:mm dd/MM/yyyy}.</p>";

            try
            {
                await email.SendAsync(u.Email, subject, html);
                a.ReminderSentAt = DateTime.UtcNow;
                _logger.LogInformation("Reminder sent to {Email} for attendance #{Id}", u.Email, a.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send reminder to {Email}", u.Email);
            }
        }

        await db.SaveChangesAsync(ct);
    }
}

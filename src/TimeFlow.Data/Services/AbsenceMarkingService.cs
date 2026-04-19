using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TimeFlow.Core;

namespace TimeFlow.Data.Services;

public class AbsenceMarkingService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AbsenceMarkingService> _logger;

    public AbsenceMarkingService(IServiceScopeFactory scopeFactory, ILogger<AbsenceMarkingService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(DelayUntilNext2Am(), stoppingToken);
                using var scope = _scopeFactory.CreateScope();
                var attendance = scope.ServiceProvider.GetRequiredService<AttendanceService>();
                var count = await attendance.MarkAbsentForYesterdayAsync();
                if (count > 0)
                    _logger.LogInformation("Marked {Count} employees absent for {Date}", count, VietnamTime.Today.AddDays(-1));
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AbsenceMarkingService failed");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }

    private static TimeSpan DelayUntilNext2Am()
    {
        var now = VietnamTime.Now;
        var next = now.Date.AddDays(1).AddHours(2);
        return next - now;
    }
}

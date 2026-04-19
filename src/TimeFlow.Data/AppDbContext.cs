using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TimeFlow.Core.Entities;

namespace TimeFlow.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Employee>(e =>
        {
            e.HasIndex(x => x.EmployeeCode).IsUnique();
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne<ApplicationUser>()
                .WithOne(u => u.Employee!)
                .HasForeignKey<Employee>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Attendance>(e =>
        {
            e.HasIndex(x => new { x.EmployeeId, x.Date, x.ShiftId }).IsUnique();
            e.HasOne(x => x.Shift).WithMany().HasForeignKey(x => x.ShiftId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.UserId);
        });

        builder.Entity<RefreshToken>(e =>
        {
            e.HasIndex(x => x.Token).IsUnique();
            e.HasIndex(x => x.UserId);
        });

        builder.Entity<Department>().HasData(
            new Department { Id = 1, Name = "Kỹ thuật", Description = "Phòng phát triển phần mềm", CreatedAt = new DateTime(2026, 1, 1) },
            new Department { Id = 2, Name = "Nhân sự", Description = "Phòng nhân sự", CreatedAt = new DateTime(2026, 1, 1) },
            new Department { Id = 3, Name = "Kinh doanh", Description = "Phòng kinh doanh", CreatedAt = new DateTime(2026, 1, 1) }
        );

        builder.Entity<Shift>().HasData(
            new Shift { Id = 1, Name = "Ca sáng", StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(12, 0, 0), LateToleranceMinutes = 10, IsActive = true, CreatedAt = new DateTime(2026, 1, 1) },
            new Shift { Id = 2, Name = "Ca chiều", StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(17, 0, 0), LateToleranceMinutes = 10, IsActive = true, CreatedAt = new DateTime(2026, 1, 1) }
        );
    }
}

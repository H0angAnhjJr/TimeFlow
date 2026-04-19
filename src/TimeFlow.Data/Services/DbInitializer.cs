using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TimeFlow.Core.Entities;

namespace TimeFlow.Data.Services;

public static class DbInitializer
{
    public const string RoleAdmin = "Admin";
    public const string RoleManager = "Manager";
    public const string RoleEmployee = "Employee";

    private record SeedUser(
        string Email,
        string Password,
        string Role,
        string FullName,
        string EmployeeCode,
        string Position,
        int DepartmentId,
        int? ShiftId,
        DateTime HireDate,
        decimal BaseSalary
    );

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var userMgr = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleMgr = services.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.EnsureCreatedAsync();

        foreach (var role in new[] { RoleAdmin, RoleManager, RoleEmployee })
        {
            if (!await roleMgr.RoleExistsAsync(role))
                await roleMgr.CreateAsync(new IdentityRole(role));
        }

        var seedList = new[]
        {
            new SeedUser("admin@timeflow.vn", "Admin@123", RoleAdmin,
                "Lương Việt Hoàng", "EMP001", "Giám đốc", 1, null, new DateTime(2026, 1, 1), 50_000_000m),

            new SeedUser("nhanvien@timeflow.vn", "User@123", RoleEmployee,
                "Nguyễn Văn An", "EMP002", "Lập trình viên", 1, null, new DateTime(2026, 2, 1), 18_000_000m),

            new SeedUser("manager.hr@timeflow.vn", "Manager@123", RoleManager,
                "Trần Thị Bích", "EMP003", "Trưởng phòng Nhân sự", 2, null, new DateTime(2026, 1, 15), 25_000_000m),

            new SeedUser("manager.sale@timeflow.vn", "Manager@123", RoleManager,
                "Phạm Quốc Việt", "EMP004", "Trưởng phòng Kinh doanh", 3, null, new DateTime(2026, 1, 20), 28_000_000m),

            new SeedUser("nhanvien2@timeflow.vn", "User@123", RoleEmployee,
                "Lê Thị Hương", "EMP005", "Chuyên viên Nhân sự", 2, null, new DateTime(2026, 3, 1), 14_000_000m),

            new SeedUser("nhanvien3@timeflow.vn", "User@123", RoleEmployee,
                "Đỗ Minh Tuấn", "EMP006", "Nhân viên Kinh doanh part-time sáng", 3, 1, new DateTime(2026, 3, 5), 8_000_000m),

            new SeedUser("nhanvien4@timeflow.vn", "User@123", RoleEmployee,
                "Hoàng Thu Trang", "EMP007", "Nhân viên Kinh doanh part-time chiều", 3, 2, new DateTime(2026, 3, 10), 8_000_000m),

            new SeedUser("nhanvien5@timeflow.vn", "User@123", RoleEmployee,
                "Vũ Đức Anh", "EMP008", "Kỹ thuật viên hệ thống", 1, null, new DateTime(2026, 3, 15), 16_000_000m),
        };

        foreach (var seed in seedList)
        {
            await EnsureUserAsync(db, userMgr, seed);
        }
    }

    private static async Task EnsureUserAsync(AppDbContext db, UserManager<ApplicationUser> userMgr, SeedUser seed)
    {
        if (await userMgr.FindByEmailAsync(seed.Email) != null) return;

        var user = new ApplicationUser
        {
            UserName = seed.Email,
            Email = seed.Email,
            EmailConfirmed = true,
            FullName = seed.FullName
        };
        var result = await userMgr.CreateAsync(user, seed.Password);
        if (!result.Succeeded) return;

        await userMgr.AddToRoleAsync(user, seed.Role);
        db.Employees.Add(new Employee
        {
            UserId = user.Id,
            EmployeeCode = seed.EmployeeCode,
            FullName = seed.FullName,
            Position = seed.Position,
            DepartmentId = seed.DepartmentId,
            ShiftId = seed.ShiftId,
            HireDate = seed.HireDate,
            BaseSalary = seed.BaseSalary,
            IsActive = true
        });
        await db.SaveChangesAsync();
    }
}

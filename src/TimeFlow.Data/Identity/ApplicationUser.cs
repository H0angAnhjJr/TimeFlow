using Microsoft.AspNetCore.Identity;
using TimeFlow.Core.Entities;

namespace TimeFlow.Data;

public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }
    public Employee? Employee { get; set; }
}

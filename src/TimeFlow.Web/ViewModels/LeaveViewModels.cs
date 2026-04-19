using System.ComponentModel.DataAnnotations;
using TimeFlow.Core.Enums;

namespace TimeFlow.Web.ViewModels;

public class LeaveRequestViewModel
{
    [Required, Display(Name = "Từ ngày"), DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required, Display(Name = "Đến ngày"), DataType(DataType.Date)]
    public DateTime EndDate { get; set; } = DateTime.Today;

    [Required, Display(Name = "Loại nghỉ")]
    public LeaveType Type { get; set; } = LeaveType.Annual;

    [Required(ErrorMessage = "Vui lòng nhập lý do")]
    [StringLength(500), Display(Name = "Lý do")]
    public string Reason { get; set; } = string.Empty;
}

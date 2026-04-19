using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using TimeFlow.Core;
using TimeFlow.Core.Enums;

namespace TimeFlow.Data.Services;

public class ExcelExportService
{
    private readonly AppDbContext _db;

    public ExcelExportService(AppDbContext db) => _db = db;

    public async Task<byte[]> ExportAttendanceReportAsync(DateTime from, DateTime to)
    {
        var records = await _db.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .Where(a => a.Date >= from.Date && a.Date <= to.Date)
            .OrderBy(a => a.Date).ThenBy(a => a.Employee.FullName)
            .ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Chấm công");

        var headers = new[] { "Ngày", "Mã NV", "Họ tên", "Phòng ban", "Giờ vào", "Giờ ra", "Tổng giờ", "Trạng thái" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#6C3FF5");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        int row = 2;
        foreach (var a in records)
        {
            ws.Cell(row, 1).Value = a.Date.ToString("dd/MM/yyyy");
            ws.Cell(row, 2).Value = a.Employee.EmployeeCode;
            ws.Cell(row, 3).Value = a.Employee.FullName;
            ws.Cell(row, 4).Value = a.Employee.Department?.Name ?? "-";
            ws.Cell(row, 5).Value = a.CheckInTime.HasValue ? VietnamTime.ToVn(a.CheckInTime.Value).ToString("HH:mm") : "-";
            ws.Cell(row, 6).Value = a.CheckOutTime.HasValue ? VietnamTime.ToVn(a.CheckOutTime.Value).ToString("HH:mm") : "-";
            ws.Cell(row, 7).Value = a.WorkedHours;
            ws.Cell(row, 8).Value = a.Status switch
            {
                AttendanceStatus.OnTime => "Đúng giờ",
                AttendanceStatus.Late => "Đi muộn",
                AttendanceStatus.EarlyLeave => "Về sớm",
                AttendanceStatus.OnLeave => "Nghỉ phép",
                AttendanceStatus.OutsideShift => "Ngoài ca",
                _ => "Vắng mặt"
            };
            row++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
        ws.RangeUsed()?.SetAutoFilter();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportEmployeeListAsync()
    {
        var employees = await _db.Employees
            .Include(e => e.Department)
            .Include(e => e.Shift)
            .OrderBy(e => e.FullName)
            .ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Nhân viên");

        var headers = new[] { "Mã NV", "Họ tên", "Chức vụ", "Phòng ban", "Ca làm việc", "Ngày vào", "Trạng thái" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#6C3FF5");
            cell.Style.Font.FontColor = XLColor.White;
        }

        int row = 2;
        foreach (var e in employees)
        {
            ws.Cell(row, 1).Value = e.EmployeeCode;
            ws.Cell(row, 2).Value = e.FullName;
            ws.Cell(row, 3).Value = e.Position ?? "-";
            ws.Cell(row, 4).Value = e.Department?.Name ?? "-";
            ws.Cell(row, 5).Value = e.Shift?.Name ?? "-";
            ws.Cell(row, 6).Value = e.HireDate.ToString("dd/MM/yyyy");
            ws.Cell(row, 7).Value = e.IsActive ? "Đang làm" : "Đã nghỉ";
            row++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}

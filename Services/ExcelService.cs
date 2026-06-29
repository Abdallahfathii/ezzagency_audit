using ClosedXML.Excel;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.ViewModels;
using Microsoft.Win32;

namespace EzzAgencyPOS.Services;

public static class ExcelService
{
    private static string? SaveDialog(string defaultName)
    {
        var dialog = new SaveFileDialog
        {
            FileName = defaultName,
            DefaultExt = ".xlsx",
            Filter = "Excel Files|*.xlsx"
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public static void ExportClients(IEnumerable<ClientDisplay> clients)
    {
        var path = SaveDialog($"العملاء_{DateTime.Now:yyyyMMdd_HHmmss}");
        if (path == null) return;
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("العملاء");
        ws.Cell(1, 1).Value = "الاسم";
        ws.Cell(1, 2).Value = "الشركة";
        ws.Cell(1, 3).Value = "الهاتف";
        ws.Cell(1, 4).Value = "البريد";
        ws.Cell(1, 5).Value = "المستحق";
        ws.Cell(1, 6).Value = "المدفوع";
        ws.Cell(1, 7).Value = "المتبقي";
        var header = ws.Row(1);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        int r = 2;
        foreach (var c in clients)
        {
            ws.Cell(r, 1).Value = c.Name;
            ws.Cell(r, 2).Value = c.CompanyName ?? "";
            ws.Cell(r, 3).Value = c.Phone ?? "";
            ws.Cell(r, 4).Value = c.Email ?? "";
            ws.Cell(r, 5).Value = c.TotalDue;
            ws.Cell(r, 6).Value = c.TotalPaid;
            ws.Cell(r, 7).Value = c.Remaining;
            r++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }

    public static void ExportSuppliers(IEnumerable<SupplierDisplay> suppliers)
    {
        var path = SaveDialog($"الموردين_{DateTime.Now:yyyyMMdd_HHmmss}");
        if (path == null) return;
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("الموردين");
        ws.Cell(1, 1).Value = "الاسم";
        ws.Cell(1, 2).Value = "الهاتف";
        ws.Cell(1, 3).Value = "المستحق";
        ws.Cell(1, 4).Value = "المدفوع";
        ws.Cell(1, 5).Value = "المتبقي";
        var header = ws.Row(1);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        int r = 2;
        foreach (var s in suppliers)
        {
            ws.Cell(r, 1).Value = s.Name;
            ws.Cell(r, 2).Value = s.Phone ?? "";
            ws.Cell(r, 3).Value = s.TotalDue;
            ws.Cell(r, 4).Value = s.TotalPaid;
            ws.Cell(r, 5).Value = s.RemainingBalance;
            r++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }

    public static void ExportInvoices(IEnumerable<Invoice> invoices)
    {
        var path = SaveDialog($"الفواتير_{DateTime.Now:yyyyMMdd_HHmmss}");
        if (path == null) return;
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("الفواتير");
        ws.Cell(1, 1).Value = "رقم الفاتورة";
        ws.Cell(1, 2).Value = "العميل";
        ws.Cell(1, 3).Value = "الإجمالي";
        ws.Cell(1, 4).Value = "المدفوع";
        ws.Cell(1, 5).Value = "المتبقي";
        ws.Cell(1, 6).Value = "طريقة الدفع";
        ws.Cell(1, 7).Value = "التاريخ";
        var header = ws.Row(1);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        int r = 2;
        foreach (var inv in invoices)
        {
            ws.Cell(r, 1).Value = inv.InvoiceNumber;
            ws.Cell(r, 2).Value = inv.Client?.Name ?? "";
            ws.Cell(r, 3).Value = inv.Total;
            ws.Cell(r, 4).Value = inv.PaidAmount;
            ws.Cell(r, 5).Value = inv.RemainingAmount;
            ws.Cell(r, 6).Value = inv.PaymentMethod ?? "";
            ws.Cell(r, 7).Value = inv.CreatedAt.ToString("yyyy/MM/dd");
            r++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }

    public static void ExportPurchaseOrders(IEnumerable<PurchaseOrder> orders)
    {
        var path = SaveDialog($"المشتريات_{DateTime.Now:yyyyMMdd_HHmmss}");
        if (path == null) return;
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("المشتريات");
        ws.Cell(1, 1).Value = "رقم الفاتورة";
        ws.Cell(1, 2).Value = "المورد";
        ws.Cell(1, 3).Value = "الإجمالي";
        ws.Cell(1, 4).Value = "المدفوع";
        ws.Cell(1, 5).Value = "المتبقي";
        ws.Cell(1, 6).Value = "الحالة";
        ws.Cell(1, 7).Value = "التاريخ";
        var header = ws.Row(1);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        int r = 2;
        foreach (var o in orders)
        {
            ws.Cell(r, 1).Value = o.OrderNumber;
            ws.Cell(r, 2).Value = o.Supplier?.Name ?? "";
            ws.Cell(r, 3).Value = o.Total;
            ws.Cell(r, 4).Value = o.PaidAmount;
            ws.Cell(r, 5).Value = o.RemainingAmount;
            ws.Cell(r, 6).Value = o.StatusText;
            ws.Cell(r, 7).Value = o.CreatedAt.ToString("yyyy/MM/dd");
            r++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }

    public static void ExportReports(IEnumerable<Invoice> invoices, double totalSales, double totalProfits, int invoiceCount)
    {
        var path = SaveDialog($"التقارير_{DateTime.Now:yyyyMMdd_HHmmss}");
        if (path == null) return;
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("التقارير");
        ws.Cell(1, 1).Value = "الملخص";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = "إجمالي المبيعات";
        ws.Cell(2, 2).Value = totalSales;
        ws.Cell(3, 1).Value = "إجمالي الأرباح";
        ws.Cell(3, 2).Value = totalProfits;
        ws.Cell(4, 1).Value = "عدد الفواتير";
        ws.Cell(4, 2).Value = invoiceCount;

        ws.Cell(6, 1).Value = "تفاصيل الفواتير";
        ws.Cell(6, 1).Style.Font.Bold = true;
        ws.Cell(6, 1).Style.Font.FontSize = 14;
        ws.Cell(7, 1).Value = "رقم الفاتورة";
        ws.Cell(7, 2).Value = "العميل";
        ws.Cell(7, 3).Value = "الإجمالي";
        ws.Cell(7, 4).Value = "المدفوع";
        ws.Cell(7, 5).Value = "التاريخ";
        var header = ws.Row(7);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        int r = 8;
        foreach (var inv in invoices)
        {
            ws.Cell(r, 1).Value = inv.InvoiceNumber;
            ws.Cell(r, 2).Value = inv.Client?.Name ?? "";
            ws.Cell(r, 3).Value = inv.Total;
            ws.Cell(r, 4).Value = inv.PaidAmount;
            ws.Cell(r, 5).Value = inv.CreatedAt.ToString("yyyy/MM/dd");
            r++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }
}

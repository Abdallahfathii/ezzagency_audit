using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Models;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SkiaSharp;

namespace EzzAgencyPOS.Services;

public class PrintService
{
    private static byte[]? _watermarkCache;
    private static string? _watermarkPath;

    private static byte[]? GetWatermarkBytes(string imagePath, float opacity = 0.05f)
    {
        if (string.IsNullOrEmpty(imagePath) || !System.IO.File.Exists(imagePath))
            return null;

        if (_watermarkPath == imagePath && _watermarkCache != null)
            return _watermarkCache;

        try
        {
            using var input = SKBitmap.Decode(imagePath);
            if (input == null) return null;
            using var output = new SKBitmap(input.Width, input.Height);
            for (int x = 0; x < input.Width; x++)
                for (int y = 0; y < input.Height; y++)
                {
                    var pixel = input.GetPixel(x, y);
                    output.SetPixel(x, y, new SKColor(pixel.Red, pixel.Green, pixel.Blue, (byte)(pixel.Alpha * opacity)));
                }
            using var data = output.Encode(SKEncodedImageFormat.Png, 100);
            _watermarkCache = data.ToArray();
            _watermarkPath = imagePath;
            return _watermarkCache;
        }
        catch
        {
            return null;
        }
    }

    private Invoice? LoadInvoice(int invoiceId)
    {
        using var db = new AppDbContext();
        return db.Invoices
            .Include(i => i.Client)
            .Include(i => i.InvoiceItems)
                .ThenInclude(ii => ii.Product)
            .FirstOrDefault(i => i.Id == invoiceId);
    }

    private Document BuildDocument(Invoice invoice)
    {
        if (invoice.IsCurtainInvoice)
            return BuildCurtainDocument(invoice);
        return BuildStandardDocument(invoice);
    }

    private Document BuildCurtainDocument(Invoice invoice)
    {
        var agencyName = "VELORA";
        var agencyAddress = "قسم الستائر";
        var agencyPhone = new AgencyService().GetSetting("Phone", "");
        var brandColor = Colors.Green.Darken3;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginTop(1, Unit.Centimetre);
                page.MarginBottom(1, Unit.Centimetre);
                page.MarginLeft(1.5f, Unit.Centimetre);
                page.MarginRight(1.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                page.Header().Column(col =>
                {
                    col.Item().Height(60).Row(row =>
                    {
                        row.RelativeItem();
                        row.ConstantItem(200).Column(c =>
                        {
                            c.Item().PaddingTop(4).AlignRight().Text(agencyName).FontSize(20).Bold().FontColor(brandColor);
                            c.Item().PaddingTop(2).AlignRight().Text(agencyAddress).FontSize(11).FontColor(Colors.Grey.Darken1);
                            if (!string.IsNullOrEmpty(agencyPhone))
                                c.Item().PaddingTop(1).AlignRight().Text(agencyPhone).FontSize(11).FontColor(Colors.Grey.Darken1);
                        });
                    });
                    col.Item().LineHorizontal(2).LineColor(brandColor);
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Item().PaddingBottom(12).Border(1).BorderColor(brandColor).Padding(10).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignRight().Text("فاتورة ستائر").FontSize(14).Bold().FontColor(brandColor);
                            c.Item().PaddingTop(4).AlignRight().Text($"رقم الفاتورة: {invoice.InvoiceNumber}").FontSize(11);
                            c.Item().PaddingTop(3).AlignRight().Text($"التاريخ: {invoice.CreatedAt:yyyy/MM/dd HH:mm}").FontSize(11);
                        });
                        if (invoice.Client != null)
                        {
                            row.RelativeItem().AlignRight().Column(c =>
                            {
                                c.Item().AlignRight().Text($"اسم العميل: {invoice.Client.Name}").FontSize(11).Bold();
                                if (!string.IsNullOrEmpty(invoice.Client.Phone))
                                    c.Item().PaddingTop(4).AlignRight().Text($"التلفون: {invoice.Client.Phone}").FontSize(11).FontColor(Colors.Grey.Darken1);
                            });
                        }
                    });

                    var items = invoice.InvoiceItems ?? Enumerable.Empty<InvoiceItem>();
                    col.Item().PaddingBottom(12).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);
                            c.RelativeColumn(3);
                            c.RelativeColumn(2);
                            c.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(brandColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("المنتج").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                            header.Cell().Background(brandColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("الأبعاد").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                            header.Cell().Background(brandColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("السعر").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                            header.Cell().Background(brandColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("الإجمالي").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                        });

                        foreach (var item in items)
                        {
                            table.Cell().Padding(6).AlignCenter().Text(item.Product?.Name ?? "").FontSize(11).Bold();

                            table.Cell().Padding(6).AlignCenter().Text(
                                $"{(item.Height ?? 0):N2}×{(item.Width ?? 0):N2} | {(item.TotalSquareMeters ?? 0):N2} م²").FontSize(10);

                            table.Cell().Padding(6).AlignCenter().Text($"{(item.PricePerMeter ?? 0):N2}").FontSize(11);
                            table.Cell().Padding(6).AlignCenter().Text($"{(item.Total):N2}").FontSize(11).Bold();
                        }
                    });

                    var subTotal = invoice.Subtotal;
                    var servicePrice = invoice.ServicePrice;
                    var total = invoice.Total;
                    var paid = invoice.PaidAmount;
                    var remaining = invoice.RemainingAmount;

                    col.Item().PaddingBottom(12).AlignRight().Width(300).Column(totalCol =>
                    {
                        totalCol.Item().Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("المجموع الفرعي:").FontSize(12).Bold();
                            r.ConstantItem(80).AlignRight().Text($"{subTotal:N2} ج").FontSize(12).Bold();
                        });
                        if (servicePrice > 0)
                        {
                            totalCol.Item().PaddingTop(4).Row(r =>
                            {
                                r.RelativeItem().AlignRight().Text("سعر الخدمة:").FontSize(12).Bold();
                                r.ConstantItem(80).AlignRight().Text($"{servicePrice:N2} ج").FontSize(12).Bold().FontColor(brandColor);
                            });
                        }
                        totalCol.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(brandColor);
                        totalCol.Item().PaddingTop(6).Background(brandColor).Padding(8).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("الإجمالي النهائي:").FontSize(14).Bold().FontColor(Colors.White);
                            r.ConstantItem(90).AlignRight().Text($"{total:N2} ج").FontSize(14).Bold().FontColor(Colors.White);
                        });
                        totalCol.Item().PaddingTop(6).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("المدفوع:").FontSize(11);
                            r.ConstantItem(80).AlignRight().Text($"{paid:N2} ج").FontSize(11);
                        });
                        if (remaining > 0)
                        {
                            totalCol.Item().PaddingTop(4).Row(r =>
                            {
                                r.RelativeItem().AlignRight().Text("الباقي:").FontSize(11).FontColor(Colors.Red.Darken2);
                                r.ConstantItem(80).AlignRight().Text($"{remaining:N2} ج").FontSize(11).FontColor(Colors.Red.Darken2);
                            });
                        }
                    });
                });

                page.Footer().Element(e =>
                {
                    e.Column(col =>
                    {
                        col.Item().LineHorizontal(1).LineColor(brandColor);
                        col.Item().PaddingTop(3).Row(row =>
                        {
                            row.RelativeItem().AlignRight().Text(text =>
                            {
                                text.Span("صفحة ");
                                text.CurrentPageNumber();
                                text.Span(" من ");
                                text.TotalPages();
                            });
                            row.RelativeItem().Text("شكراً لتعاملكم مع VELORA")
                                .AlignCenter().FontSize(9).FontColor(Colors.Grey.Darken1).Italic();
                        });
                    });
                });
            });
        });
    }

    private Document BuildStandardDocument(Invoice invoice)
    {
        var agencyName = new AgencyService().GetSetting("AgencyName", "Ezz Agency");
        var logoPath = ThemeManager.AgencyLogoPath;
        var brandColor = Color.FromHex("#F67619");
        var invoiceTitle = invoice.IsMedalInvoice ? "فاتورة ميداليات" : "فاتورة مبيعات";

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginTop(1, Unit.Centimetre);
                page.MarginBottom(1, Unit.Centimetre);
                page.MarginLeft(1.5f, Unit.Centimetre);
                page.MarginRight(1.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                if (!string.IsNullOrEmpty(logoPath))
                {
                    var wm = GetWatermarkBytes(logoPath);
                    if (wm != null)
                    {
                        page.Background()
                            .AlignCenter().AlignMiddle()
                            .Width(400).Height(400)
                            .Image(wm).FitArea();
                    }
                }

                page.Header().Column(col =>
                {
                    col.Item().Height(80).Row(row =>
                    {
                        row.ConstantItem(160).Column(c =>
                        {
                            if (!string.IsNullOrEmpty(logoPath) && System.IO.File.Exists(logoPath))
                                c.Item().MaxHeight(45).Image(logoPath).FitArea();
                            c.Item().PaddingTop(4).Text("وكالة عز").FontSize(14).Bold().FontColor(brandColor);
                        });
                        row.RelativeItem();
                    });
                    col.Item().LineHorizontal(2).LineColor(brandColor);
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Item().PaddingBottom(12).Border(1).BorderColor(brandColor).Padding(10).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignRight().Text(invoiceTitle).FontSize(14).Bold().FontColor(brandColor);
                            c.Item().PaddingTop(4).AlignRight().Text($"رقم الفاتورة: {invoice.InvoiceNumber}").FontSize(11);
                            c.Item().PaddingTop(3).AlignRight().Text($"التاريخ: {invoice.CreatedAt:yyyy/MM/dd HH:mm}").FontSize(11);
                        });
                        if (invoice.Client != null)
                        {
                            row.RelativeItem().AlignRight().Column(c =>
                            {
                                c.Item().AlignRight().Text($"اسم العميل: {invoice.Client.Name}").FontSize(11).Bold();
                                if (!string.IsNullOrEmpty(invoice.Client.Phone))
                                    c.Item().PaddingTop(4).AlignRight().Text($"التلفون: {invoice.Client.Phone}").FontSize(11).FontColor(Colors.Grey.Darken1);
                            });
                        }
                    });

                    col.Item().PaddingBottom(12).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(4);
                            c.RelativeColumn(1);
                            c.RelativeColumn(1);
                            c.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(brandColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("المنتج").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                            header.Cell().Background(brandColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("الكمية").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                            header.Cell().Background(brandColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("السعر").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                            header.Cell().Background(brandColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("الإجمالي").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                        });

                        foreach (var item in invoice.InvoiceItems)
                        {
                            table.Cell().Padding(6).AlignRight().Text(item.Product?.Name ?? "").FontSize(11);
                            table.Cell().Padding(6).AlignCenter().Text(item.Quantity.ToString()).FontSize(11);
                            table.Cell().Padding(6).AlignCenter().Text($"{item.UnitPrice:N2}").FontSize(11);
                            table.Cell().Padding(6).AlignCenter().Text($"{item.Total:N2}").FontSize(11).Bold();
                        }
                    });

                    col.Item().PaddingBottom(12).AlignRight().Width(300).Column(total =>
                    {
                        total.Item().Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("المجموع الفرعي:").FontSize(12).Bold();
                            r.ConstantItem(80).AlignRight().Text($"{invoice.Subtotal:N2} ج").FontSize(12).Bold();
                        });
                        if (invoice.Discount > 0)
                        {
                            total.Item().PaddingTop(4).Row(r =>
                            {
                                r.RelativeItem().AlignRight().Text("الخصم:").FontSize(11).FontColor(Colors.Red.Darken2);
                                r.ConstantItem(80).AlignRight().Text($"-{invoice.Discount:N2} ج").FontSize(11).FontColor(Colors.Red.Darken2);
                            });
                        }
                        total.Item().PaddingTop(4).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("سعر الخدمة:").FontSize(12).Bold();
                            r.ConstantItem(80).AlignRight().Text($"{invoice.ServicePrice:N2} ج").FontSize(12).Bold().FontColor(brandColor);
                        });
                        total.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(brandColor);
                        total.Item().PaddingTop(6).Background(brandColor).Padding(8).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("الإجمالي النهائي:").FontSize(14).Bold().FontColor(Colors.White);
                            r.ConstantItem(90).AlignRight().Text($"{invoice.Total:N2} ج").FontSize(14).Bold().FontColor(Colors.White);
                        });
                        total.Item().PaddingTop(6).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("المدفوع:").FontSize(11);
                            r.ConstantItem(80).AlignRight().Text($"{invoice.PaidAmount:N2} ج").FontSize(11);
                        });
                        if (invoice.RemainingAmount > 0)
                        {
                            total.Item().PaddingTop(4).Row(r =>
                            {
                                r.RelativeItem().AlignRight().Text("الباقي:").FontSize(11).FontColor(Colors.Red.Darken2);
                                r.ConstantItem(80).AlignRight().Text($"{invoice.RemainingAmount:N2} ج").FontSize(11).FontColor(Colors.Red.Darken2);
                            });
                        }
                    });
                });

                page.Footer().Element(e =>
                {
                    e.Column(col =>
                    {
                        col.Item().LineHorizontal(1).LineColor(brandColor);
                        col.Item().PaddingTop(3).Row(row =>
                        {
                            row.RelativeItem().AlignRight().Text(text =>
                            {
                                text.Span("صفحة ");
                                text.CurrentPageNumber();
                                text.Span(" من ");
                                text.TotalPages();
                            });
                            row.RelativeItem().Text("شكراً لتعاملكم مع Ezz Agency")
                                .AlignCenter().FontSize(9).FontColor(Colors.Grey.Darken1).Italic();
                        });
                    });
                });
            });
        });
    }

    public string GenerateInvoicePdf(int invoiceId)
    {
        try
        {
            QuestPDF.Settings.License = LicenseType.Community;
            var invoice = LoadInvoice(invoiceId);
            if (invoice == null)
            {
                System.Windows.MessageBox.Show("لم يتم العثور على الفاتورة", "خطأ");
                return string.Empty;
            }

            var pdfDir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "EzzAgencyPOS", "PDFs");
            System.IO.Directory.CreateDirectory(pdfDir);

            var safeName = SanitizeFileName(invoice.InvoiceNumber);
            var filePath = System.IO.Path.Combine(pdfDir, $"Invoice_{safeName}.pdf");

            var doc = BuildDocument(invoice);
            doc.GeneratePdf(filePath);

            if (!System.IO.File.Exists(filePath))
            {
                System.Windows.MessageBox.Show($"فشل إنشاء ملف PDF - لم يتم إنشاء الملف في المسار:\n{filePath}", "خطأ");
                return string.Empty;
            }

            return filePath;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في إنشاء PDF:\n{ex.GetType().Name}: {ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            return string.Empty;
        }
    }

    private static string SanitizeFileName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "invoice";
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var safe = string.Join("_", name.Split(invalid));
        safe = System.Text.RegularExpressions.Regex.Replace(safe, @"[^\w\-]", "_");
        return safe.Length > 60 ? safe[..60] : safe;
    }

    public void PrintInvoice(int invoiceId)
    {
        var filePath = GenerateInvoicePdf(invoiceId);
        if (string.IsNullOrEmpty(filePath)) return;

        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true
        });
    }

    public void OpenPdfFolder()
    {
        var pdfDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "EzzAgencyPOS", "PDFs");
        System.IO.Directory.CreateDirectory(pdfDir);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = pdfDir,
            UseShellExecute = true
        });
    }

    private ScreenContract? LoadScreenContract(int contractId)
    {
        using var db = new AppDbContext();
        return db.ScreenContracts
            .Include(c => c.RefundPayments)
            .FirstOrDefault(c => c.Id == contractId);
    }

    private Document BuildScreenContractDocument(ScreenContract contract)
    {
        var agencyName = new AgencyService().GetSetting("AgencyName", "Ezz Agency");
        var agencyPhone = new AgencyService().GetSetting("Phone", "");
        var logoPath = ThemeManager.AgencyLogoPath;
        var brandColor = Color.FromHex("#F67619");
        var navyColor = Color.FromHex("#0F2F57");

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginTop(1, Unit.Centimetre);
                page.MarginBottom(1, Unit.Centimetre);
                page.MarginLeft(1.5f, Unit.Centimetre);
                page.MarginRight(1.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                if (!string.IsNullOrEmpty(logoPath))
                {
                    var wm = GetWatermarkBytes(logoPath);
                    if (wm != null)
                    {
                        page.Background()
                            .AlignCenter().AlignMiddle()
                            .Width(400).Height(400)
                            .Image(wm).FitArea();
                    }
                }

                page.Header().Column(col =>
                {
                    col.Item().Height(80).Row(row =>
                    {
                        row.ConstantItem(160).Column(c =>
                        {
                            if (!string.IsNullOrEmpty(logoPath) && System.IO.File.Exists(logoPath))
                                c.Item().MaxHeight(45).Image(logoPath).FitArea();
                            c.Item().PaddingTop(4).Text("وكالة عز").FontSize(14).Bold().FontColor(brandColor);
                        });
                        row.RelativeItem();
                    });
                    col.Item().LineHorizontal(2).LineColor(brandColor);
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Item().PaddingBottom(10).AlignRight().Text("عقد إعلان شاشات").FontSize(16).Bold().FontColor(navyColor);

                    col.Item().PaddingBottom(12).Border(1).BorderColor(brandColor).Padding(10).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            var adName = !string.IsNullOrWhiteSpace(contract.AdName) ? contract.AdName : contract.CompanyName;
                            c.Item().PaddingBottom(2).AlignLeft().Text("اسم الإعلان:").FontSize(10).Bold();
                            c.Item().PaddingBottom(8).AlignLeft().Text(adName).FontSize(11).Bold();
                            c.Item().PaddingBottom(2).AlignLeft().Text("اسم الشركة:").FontSize(10).Bold();
                            c.Item().PaddingBottom(8).AlignLeft().Text(contract.CompanyName).FontSize(11);
                            if (!string.IsNullOrWhiteSpace(contract.PhoneNumber))
                            {
                                c.Item().PaddingBottom(2).AlignLeft().Text("رقم الهاتف:").FontSize(10).Bold();
                                c.Item().PaddingBottom(0).AlignLeft().Text(contract.PhoneNumber).FontSize(11);
                            }
                        });
                        row.ConstantItem(30);
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().PaddingBottom(2).AlignRight().Text("مدة التعاقد:").FontSize(10).Bold();
                            c.Item().PaddingBottom(8).AlignRight().Text(contract.DurationDisplay).FontSize(11).Bold();
                            c.Item().PaddingBottom(2).AlignRight().Text("تاريخ العقد:").FontSize(10).Bold();
                            c.Item().PaddingBottom(0).AlignRight().Text($"{contract.CreatedAt:yyyy/MM/dd}").FontSize(11).Bold();
                        });
                    });

                    col.Item().PaddingBottom(12).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(2);
                            c.RelativeColumn(1);
                            c.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(navyColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("البيان").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                            header.Cell().Background(navyColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("المبلغ").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                            header.Cell().Background(navyColor).PaddingVertical(6).PaddingHorizontal(4)
                                .Text("التاريخ").FontSize(11).FontColor(Colors.White).Bold().AlignCenter();
                        });

                        table.Cell().Padding(6).AlignRight().Text("الدفعة الأولى").FontSize(11);
                        table.Cell().Padding(6).AlignCenter().Text($"{contract.FirstPayment:N2}").FontSize(11);
                        table.Cell().Padding(6).AlignCenter().Text($"{contract.CreatedAt:yyyy/MM/dd}").FontSize(11);

                        if (contract.RefundPayments != null)
                        {
                            foreach (var refund in contract.RefundPayments.OrderBy(r => r.PaymentDate))
                            {
                                table.Cell().Padding(6).AlignRight().Text($"دفعة{(string.IsNullOrEmpty(refund.Notes) ? "" : $" - {refund.Notes}")}").FontSize(11);
                                table.Cell().Padding(6).AlignCenter().Text($"{refund.Amount:N2}").FontSize(11);
                                table.Cell().Padding(6).AlignCenter().Text($"{refund.PaymentDate:yyyy/MM/dd}").FontSize(11);
                            }
                        }

                        table.Cell().Padding(6).AlignRight().Text("إجمالي المدفوع").FontSize(11).Bold().FontColor(Colors.Green.Darken2);
                        table.Cell().Padding(6).AlignCenter().Text($"{contract.TotalPaid:N2}").FontSize(11).Bold().FontColor(Colors.Green.Darken2);
                        table.Cell().Padding(6).Text("").FontSize(11);

                        table.Cell().Padding(6).AlignRight().Text("المتبقي").FontSize(11).Bold().FontColor(Colors.Red.Darken2);
                        table.Cell().Padding(6).AlignCenter().Text($"{contract.RemainingBalance:N2}").FontSize(11).Bold().FontColor(Colors.Red.Darken2);
                        table.Cell().Padding(6).Text("").FontSize(11);
                    });

                    col.Item().PaddingBottom(12).AlignRight().Width(300).Column(total =>
                    {
                        total.Item().PaddingVertical(2).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("قيمة العقد:").FontSize(11).Bold();
                            r.ConstantItem(90).AlignRight().Text($"{contract.ContractTotal:N2} ج.م").FontSize(11).Bold();
                        });
                        total.Item().PaddingVertical(2).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("المدفوع:").FontSize(11).Bold().FontColor(Colors.Green.Darken2);
                            r.ConstantItem(90).AlignRight().Text($"{contract.TotalPaid:N2} ج.م").FontSize(11).Bold().FontColor(Colors.Green.Darken2);
                        });
                        total.Item().PaddingVertical(2).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("المتبقي:").FontSize(11).Bold().FontColor(Colors.Red.Darken2);
                            r.ConstantItem(90).AlignRight().Text($"{contract.RemainingBalance:N2} ج.م").FontSize(11).Bold().FontColor(Colors.Red.Darken2);
                        });
                    });
                });

                page.Footer().Element(e =>
                {
                    e.Column(col =>
                    {
                        col.Item().LineHorizontal(1).LineColor(brandColor);
                        col.Item().PaddingTop(3).Row(row =>
                        {
                            row.RelativeItem().AlignRight().Text(text =>
                            {
                                text.Span("صفحة ");
                                text.CurrentPageNumber();
                                text.Span(" من ");
                                text.TotalPages();
                            });
                            row.RelativeItem().Text("Ezz Agency - شكراً لتعاملكم معنا")
                                .AlignCenter().FontSize(9).FontColor(Colors.Grey.Darken1).Italic();
                        });
                    });
                });
            });
        });
    }

    public string GenerateScreenContractPdf(int contractId)
    {
        try
        {
            QuestPDF.Settings.License = LicenseType.Community;
            var contract = LoadScreenContract(contractId);
            if (contract == null) return string.Empty;

            var pdfDir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "EzzAgencyPOS", "PDFs");
            System.IO.Directory.CreateDirectory(pdfDir);

            var filePath = System.IO.Path.Combine(pdfDir, $"Contract_{contract.Id}.pdf");

            var doc = BuildScreenContractDocument(contract);
            doc.GeneratePdf(filePath);

            if (!System.IO.File.Exists(filePath))
            {
                System.Windows.MessageBox.Show($"فشل إنشاء ملف PDF - لم يتم إنشاء الملف في المسار:\n{filePath}", "خطأ");
                return string.Empty;
            }

            return filePath;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في إنشاء PDF:\n{ex.GetType().Name}: {ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            return string.Empty;
        }
    }

    public void PrintScreenContract(int contractId)
    {
        var filePath = GenerateScreenContractPdf(contractId);
        if (string.IsNullOrEmpty(filePath)) return;

        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true
        });
    }
}

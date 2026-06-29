using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.Services;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class ClientDisplay
{
    public Client Client { get; }
    public int Id => Client.Id;
    public string Name => Client.Name;
    public string? CompanyName => Client.CompanyName;
    public string? Phone => Client.Phone;
    public string? Email => Client.Email;
    public double TotalDue => Client.Invoices?.Sum(i => i.Total) ?? 0;
    public double TotalPaid => Client.Payments?.Sum(p => p.Amount) ?? 0;
    public double Remaining => TotalDue - TotalPaid;
    public ClientDisplay(Client client) => Client = client;
}

public partial class ClientsViewModel : BaseViewModel
{
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private Client? _selectedClient;
    [ObservableProperty] private Client? _editClient;
    [ObservableProperty] private bool _isEditDialogOpen;

    public bool IsAdmin => CurrentUser.IsAdmin;
    public ObservableCollection<ClientDisplay> Clients { get; } = new();

    public ClientsViewModel()
    {
        PageTitle = "العملاء";
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            IQueryable<Client> query = db.Clients
                .Include(c => c.Invoices)
                .Include(c => c.Payments);
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var st = SearchText.Trim();
                query = query.Where(c =>
                    c.Name.Contains(st) ||
                    (c.Phone != null && c.Phone.Contains(st)) ||
                    c.Id.ToString().Contains(st));
            }
            var list = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
            Clients.Clear();
            foreach (var c in list)
                Clients.Add(new ClientDisplay(c));
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل العملاء:\n{ex.Message}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    partial void OnSearchTextChanged(string value) => _ = LoadDataAsync();

    [RelayCommand]
    private void OpenAddDialog()
    {
        EditClient = new Client();
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private void OpenEditDialog(ClientDisplay? display)
    {
        if (display?.Client == null) return;
        var client = display.Client;
        EditClient = new Client
        {
            Id = client.Id,
            Name = client.Name,
            CompanyName = client.CompanyName,
            Phone = client.Phone,
            Email = client.Email,
            Address = client.Address,
            Notes = client.Notes
        };
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private async Task SaveClient()
    {
        if (EditClient == null || string.IsNullOrWhiteSpace(EditClient.Name)) return;
        try
        {
            using var db = new AppDbContext();
            if (EditClient.Id == 0)
            {
                EditClient.CreatedAt = DateTime.Now;
                db.Clients.Add(EditClient);
            }
            else
            {
                var existing = await db.Clients.FindAsync(EditClient.Id);
                if (existing != null)
                {
                    existing.Name = EditClient.Name;
                    existing.CompanyName = EditClient.CompanyName;
                    existing.Phone = EditClient.Phone;
                    existing.Email = EditClient.Email;
                    existing.Address = EditClient.Address;
                    existing.Notes = EditClient.Notes;
                }
            }
            await db.SaveChangesAsync();
            IsEditDialogOpen = false;
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حفظ العميل:\n{ex.Message}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditDialogOpen = false;
    }

    [RelayCommand]
    private async Task DeleteClient(ClientDisplay? display)
    {
        if (display?.Client == null) return;
        if (!CurrentUser.IsAdmin)
        {
            System.Windows.MessageBox.Show("غير مصرح لك بحذف العملاء. هذه الميزة متاحة فقط للمدير.", "رفض الوصول", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        try
        {
            using var db = new AppDbContext();
            var hasInvoices = await db.Invoices.AnyAsync(i => i.ClientId == display.Client.Id);
            if (hasInvoices)
            {
                System.Windows.MessageBox.Show("لا يمكن حذف عميل لديه فواتير");
                return;
            }
            var existing = await db.Clients.FindAsync(display.Client.Id);
            if (existing != null)
            {
                db.Clients.Remove(existing);
                await db.SaveChangesAsync();
                await LoadDataAsync();
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حذف العميل:\n{ex.Message}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CollectPayment(ClientDisplay? display)
    {
        if (display?.Client == null) return;
        var window = new Views.PaymentCollectionWindow(display.Client);
        var mainWin = System.Windows.Application.Current.MainWindow;
        if (mainWin != null && mainWin != window)
            window.Owner = mainWin;
        if (window.ShowDialog() == true)
            _ = LoadDataAsync();
    }

    [RelayCommand]
    private void SendWhatsAppToClient(ClientDisplay? display)
    {
        if (display == null || string.IsNullOrWhiteSpace(display.Phone)) return;
        var msg = Uri.EscapeDataString($"مرحباً {display.Name}،");
        var url = $"https://wa.me/{display.Phone}?text={msg}";
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    [RelayCommand]
    private void ExportClientsToExcel()
    {
        try { ExcelService.ExportClients(Clients); }
        catch (Exception ex) { System.Windows.MessageBox.Show($"خطأ في تصدير Excel:\n{ex.Message}", "خطأ"); }
    }
}
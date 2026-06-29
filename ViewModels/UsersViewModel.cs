using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Models;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class UsersViewModel : BaseViewModel
{
    [ObservableProperty] private User? _editUser;
    [ObservableProperty] private bool _isEditDialogOpen;
    [ObservableProperty] private string _newPassword = string.Empty;

    public ObservableCollection<User> Users { get; } = new();

    public UsersViewModel()
    {
        PageTitle = "المستخدمين";
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            Users.Clear();
            foreach (var u in await db.Users.ToListAsync())
                Users.Add(u);
        }
        catch { }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void OpenAddDialog()
    {
        EditUser = new User { IsActive = true };
        NewPassword = string.Empty;
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private void OpenEditDialog(User? user)
    {
        if (user == null) return;
        EditUser = new User
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Role = user.Role,
            Phone = user.Phone,
            IsActive = user.IsActive
        };
        NewPassword = string.Empty;
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private async Task SaveUser()
    {
        if (EditUser == null || string.IsNullOrWhiteSpace(EditUser.Username) || string.IsNullOrWhiteSpace(EditUser.FullName)) return;
        try
        {
            using var db = new AppDbContext();
            if (EditUser.Id == 0)
            {
                if (string.IsNullOrWhiteSpace(NewPassword)) return;
                EditUser.Password = AppDbContext.HashPassword(NewPassword);
                EditUser.CreatedAt = DateTime.Now;
                db.Users.Add(EditUser);
            }
            else
            {
                var existing = await db.Users.FindAsync(EditUser.Id);
                if (existing != null)
                {
                    existing.Username = EditUser.Username;
                    existing.FullName = EditUser.FullName;
                    existing.Role = EditUser.Role;
                    existing.Phone = EditUser.Phone;
                    existing.IsActive = EditUser.IsActive;
                    if (!string.IsNullOrWhiteSpace(NewPassword))
                        existing.Password = AppDbContext.HashPassword(NewPassword);
                }
            }
            await db.SaveChangesAsync();
            IsEditDialogOpen = false;
            await LoadDataAsync();
        }
        catch { }
    }

    [RelayCommand]
    private void CancelEdit() => IsEditDialogOpen = false;

    [RelayCommand]
    private async Task ToggleActive(User? user)
    {
        if (user == null) return;
        try
        {
            using var db = new AppDbContext();
            var existing = await db.Users.FindAsync(user.Id);
            if (existing != null)
            {
                existing.IsActive = !existing.IsActive;
                await db.SaveChangesAsync();
                await LoadDataAsync();
            }
        }
        catch { }
    }
}

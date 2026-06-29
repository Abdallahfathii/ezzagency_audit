using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Models;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class CategoriesViewModel : BaseViewModel
{
    [ObservableProperty] private Category? _selectedCategory;
    [ObservableProperty] private bool _isEditCategoryDialogOpen;
    [ObservableProperty] private int _editCategoryId;
    [ObservableProperty] private string _editCategoryName = string.Empty;
    [ObservableProperty] private bool _isDeleteConfirmOpen;
    [ObservableProperty] private Category? _categoryToDelete;

    public bool IsAdmin => CurrentUser.IsAdmin;
    public ObservableCollection<Category> Categories { get; } = new();

    public string EditCategoryDialogTitle => EditCategoryId == 0 ? "إضافة تصنيف جديد" : "تعديل التصنيف";

    public CategoriesViewModel()
    {
        PageTitle = "التصنيفات";
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            Categories.Clear();
            foreach (var c in await db.Categories.Include(c => c.Products).ToListAsync())
                Categories.Add(c);
        }
        catch { }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void OpenAddCategoryDialog()
    {
        EditCategoryId = 0;
        EditCategoryName = string.Empty;
        OnPropertyChanged(nameof(EditCategoryDialogTitle));
        IsEditCategoryDialogOpen = true;
    }

    [RelayCommand]
    private void OpenEditCategoryDialog(Category? category)
    {
        if (category == null) return;
        EditCategoryId = category.Id;
        EditCategoryName = category.Name;
        OnPropertyChanged(nameof(EditCategoryDialogTitle));
        IsEditCategoryDialogOpen = true;
    }

    [RelayCommand]
    private async Task SaveCategory()
    {
        if (string.IsNullOrWhiteSpace(EditCategoryName)) return;
        try
        {
            using var db = new AppDbContext();
            if (EditCategoryId == 0)
            {
                db.Categories.Add(new Category { Name = EditCategoryName });
            }
            else
            {
                var existing = await db.Categories.FindAsync(EditCategoryId);
                if (existing != null)
                    existing.Name = EditCategoryName;
            }
            await db.SaveChangesAsync();
            IsEditCategoryDialogOpen = false;
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            System.Windows.MessageBox.Show($"خطأ في حفظ التصنيف:\n{msg}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelEditCategory()
    {
        IsEditCategoryDialogOpen = false;
    }

    [RelayCommand]
    private void DeleteCategory(Category? category)
    {
        if (category == null) return;
        CategoryToDelete = category;
        IsDeleteConfirmOpen = true;
    }

    [RelayCommand]
    private async Task ConfirmDeleteCategory()
    {
        if (CategoryToDelete == null) return;
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var products = await db.Products.Where(p => p.CategoryId == CategoryToDelete.Id).ToListAsync();
            db.Products.RemoveRange(products);
            var existing = await db.Categories.FindAsync(CategoryToDelete.Id);
            if (existing != null)
                db.Categories.Remove(existing);
            await db.SaveChangesAsync();
            IsDeleteConfirmOpen = false;
            CategoryToDelete = null;
            await LoadDataAsync();
        }
        catch { }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void CancelDeleteCategory()
    {
        IsDeleteConfirmOpen = false;
        CategoryToDelete = null;
    }
}

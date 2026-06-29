using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace EzzAgencyPOS.ViewModels;

public partial class ProductsViewModel : BaseViewModel
{
    public event Action<string>? NavigateToRequested;

    [RelayCommand]
    private void NavigateToCategories()
    {
        NavigateToRequested?.Invoke("Categories");
    }
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private Product? _selectedProduct;
    [ObservableProperty] private Product? _editProduct;
    [ObservableProperty] private bool _isEditDialogOpen;
    [ObservableProperty] private bool _isDeleteConfirmOpen;
    [ObservableProperty] private Product? _productToDelete;

    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<Category> Categories { get; } = new();

    public bool IsAdmin => CurrentUser.IsAdmin;
    public string EditDialogTitle => EditProduct?.Id == 0 ? "إضافة منتج جديد" : "تعديل المنتج";
    public bool IsAddMode => EditProduct?.Id == 0;

    public ProductsViewModel()
    {
        PageTitle = "المنتجات";
        _ = LoadProductsAsync();
    }

    [RelayCommand]
    private async Task LoadProductsAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var catCount = await db.Categories.CountAsync();
            var prodCount = await db.Products.CountAsync();

            System.Windows.Application.Current.Dispatcher.Invoke(() => Categories.Clear());
            foreach (var c in await db.Categories.ToListAsync())
                System.Windows.Application.Current.Dispatcher.Invoke(() => Categories.Add(c));

            await RefreshProductsAsync();
        }
        catch (Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg += $"\n← {inner.Message}"; inner = inner.InnerException; }
            System.Windows.MessageBox.Show($"خطأ في تحميل المنتجات:\n{msg}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    partial void OnSearchTextChanged(string value) => _ = RefreshProductsAsync();

    private async Task RefreshProductsAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var total = await db.Products.CountAsync();
            var query = db.Products.Include(p => p.Category).AsQueryable();
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var st = SearchText.Trim();
                query = query.Where(p =>
                    p.Name.Contains(st) ||
                    (p.Description != null && p.Description.Contains(st)) ||
                    (p.Category != null && p.Category.Name.Contains(st)));
            }
            var list = await query.ToListAsync();

            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                Products.Clear();
                foreach (var p in list)
                    Products.Add(p);
            });
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحديث المنتجات:\n{ex.Message}\n{ex.InnerException?.Message}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void OpenAddDialog()
    {
        EditProduct = new Product { IsActive = true, SellPrice = 0, CostPrice = 0 };
        OnPropertyChanged(nameof(EditDialogTitle));
        OnPropertyChanged(nameof(IsAddMode));
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private void OpenEditDialog(Product? product)
    {
        if (product == null) return;
        EditProduct = new Product
        {
            Id = product.Id,
            Name = product.Name,
            CategoryId = product.CategoryId,
            Quantity = product.Quantity,
            ImagePath = product.ImagePath
        };
        OnPropertyChanged(nameof(EditDialogTitle));
        OnPropertyChanged(nameof(IsAddMode));
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private async Task SaveProductAsync()
    {
        if (EditProduct == null || string.IsNullOrWhiteSpace(EditProduct.Name)) return;
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            if (EditProduct.Id == 0)
            {
                EditProduct.CreatedAt = DateTime.Now;
                db.Products.Add(EditProduct);
                await db.SaveChangesAsync();

                if (!string.IsNullOrEmpty(EditProduct.ImagePath))
                {
                    var ext = System.IO.Path.GetExtension(EditProduct.ImagePath);
                    var destDir = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "EzzAgencyPOS", "ProductImages");
                    var destFile = System.IO.Path.Combine(destDir, $"{EditProduct.Id}{ext}");
                    try
                    {
                        if (System.IO.File.Exists(EditProduct.ImagePath))
                            System.IO.File.Copy(EditProduct.ImagePath, destFile, true);
                        EditProduct.ImagePath = destFile;
                        db.Products.Update(EditProduct);
                        await db.SaveChangesAsync();
                    }
                    catch { }
                }
            }
            else
            {
                var existing = await db.Products.FindAsync(EditProduct.Id);
                if (existing != null)
                {
                    existing.Name = EditProduct.Name;
                    existing.CategoryId = EditProduct.CategoryId;
                    existing.Quantity = EditProduct.Quantity;
                    existing.ImagePath = EditProduct.ImagePath;
                }
                await db.SaveChangesAsync();
            }
            IsEditDialogOpen = false;
            await RefreshProductsAsync();
        }
        catch (Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg += $"\n\n← {inner.Message}"; inner = inner.InnerException; }
            System.Windows.MessageBox.Show($"خطأ في حفظ المنتج:\n{msg}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditDialogOpen = false;
    }

    [RelayCommand]
    private void DeleteProduct(Product? product)
    {
        if (product == null) return;
        ProductToDelete = product;
        IsDeleteConfirmOpen = true;
    }

    [RelayCommand]
    private async Task ConfirmDeleteAsync()
    {
        if (ProductToDelete == null) return;
        if (!CurrentUser.IsAdmin)
        {
            System.Windows.MessageBox.Show("غير مصرح لك بحذف المنتجات. هذه الميزة متاحة فقط للمدير.", "رفض الوصول", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var p = await db.Products.FindAsync(ProductToDelete.Id);
            if (p != null)
            {
                db.Products.Remove(p);
                await db.SaveChangesAsync();
            }
            IsDeleteConfirmOpen = false;
            ProductToDelete = null;
            await RefreshProductsAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حذف المنتج:\n{ex.Message}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void CancelDelete()
    {
        IsDeleteConfirmOpen = false;
        ProductToDelete = null;
    }

    [RelayCommand]
    private void UploadImage(Product? product)
    {
        if (product == null) return;
        var dialog = new OpenFileDialog
        {
            Filter = "صور|*.jpg;*.jpeg;*.png;*.webp",
            Title = "اختر صورة المنتج"
        };
        if (dialog.ShowDialog() == true)
        {
            var destDir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "EzzAgencyPOS", "ProductImages");
            System.IO.Directory.CreateDirectory(destDir);
            var tempId = product.Id == 0 ? DateTime.Now.Ticks : product.Id;
            var ext = System.IO.Path.GetExtension(dialog.FileName);
            var destFile = System.IO.Path.Combine(destDir, $"{tempId}{ext}");
            try
            {
                System.IO.File.Copy(dialog.FileName, destFile, true);
            }
            catch { return; }

            product.ImagePath = destFile;
            if (product.Id != 0)
                _ = SaveImagePathAsync(product.Id, destFile);
        }
    }

    private async Task SaveImagePathAsync(int productId, string path)
    {
        try
        {
            using var db = new AppDbContext();
            var p = await db.Products.FindAsync(productId);
            if (p != null)
            {
                p.ImagePath = path;
                await db.SaveChangesAsync();
            }
        }
        catch
        {
        }
    }
}

using AdminApp.Api;
using AdminApp.Forms;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Pages;

/// <summary>
/// UC05 - Quản lý danh mục sản phẩm (chỉ Admin). ĐÂY LÀ TRANG MẪU: các trang khác
/// (máy/khay, cảnh báo, tiếp hàng...) làm theo cùng khuôn: thanh nút + DataGridView + LoadAsync.
/// </summary>
public sealed class ProductsPage : PageBase
{
    private readonly IApiClient _api;
    private readonly DataGridView _grid = new();
    private readonly BindingSource _binding = new();

    public ProductsPage(IApiClient api)
    {
        _api = api;

        var btnRefresh = new Button { Text = "Làm mới", AutoSize = true };
        var btnAdd = new Button { Text = "Thêm", AutoSize = true };
        var btnEdit = new Button { Text = "Sửa", AutoSize = true };
        var btnToggle = new Button { Text = "Ngừng / Mở bán", AutoSize = true };

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        toolbar.Controls.AddRange(new Control[] { btnRefresh, btnAdd, btnEdit, btnToggle });

        ConfigureGrid();

        // Thêm control Fill trước, Top sau (thứ tự dock của WinForms).
        Controls.Add(_grid);
        Controls.Add(toolbar);

        btnRefresh.Click += async (_, _) => await UiHelper.RunAsync(this, LoadAsync);
        btnAdd.Click += async (_, _) => await UiHelper.RunAsync(this, AddAsync);
        btnEdit.Click += async (_, _) => await UiHelper.RunAsync(this, EditAsync);
        btnToggle.Click += async (_, _) => await UiHelper.RunAsync(this, ToggleAsync);
        _grid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await UiHelper.RunAsync(this, EditAsync); };
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoGenerateColumns = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.DataSource = _binding;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Product.Id), HeaderText = "ID", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Product.Name), HeaderText = "Tên sản phẩm", FillWeight = 34 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Product.VolumeMl), HeaderText = "Dung tích (ml)", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(Product.Price), HeaderText = "Giá (VNĐ)", FillWeight = 14,
            DefaultCellStyle = { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = nameof(Product.IsActive), HeaderText = "Đang bán", FillWeight = 12, MinimumWidth = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(Product.CreatedAt), HeaderText = "Ngày tạo", FillWeight = 20,
            DefaultCellStyle = { Format = "dd/MM/yyyy HH:mm" }
        });
    }

    public override async Task LoadAsync()
    {
        var products = await _api.GetProductsAsync();
        _binding.DataSource = new System.ComponentModel.BindingList<Product>(products);
    }

    private Product? Selected => _binding.Current as Product;

    private async Task AddAsync()
    {
        using var form = new ProductEditForm(_api, null);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await LoadAsync();
    }

    private async Task EditAsync()
    {
        if (Selected is not { } p)
        {
            MessageBox.Show(FindForm(), "Hãy chọn một sản phẩm.", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var form = new ProductEditForm(_api, p);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await LoadAsync();
    }

    private async Task ToggleAsync()
    {
        if (Selected is not { } p)
        {
            MessageBox.Show(FindForm(), "Hãy chọn một sản phẩm.", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var action = p.IsActive ? "ngừng bán" : "mở bán lại";
        var ask = MessageBox.Show(FindForm(), $"Bạn muốn {action} \"{p.Name}\"?", "Xác nhận",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (ask != DialogResult.Yes) return;

        await _api.SetProductActiveAsync(p.Id, !p.IsActive);
        await LoadAsync();
    }
}

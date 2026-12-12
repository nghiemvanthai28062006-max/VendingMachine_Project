using AdminApp.Api;

namespace AdminApp.Infrastructure;

/// <summary>Các hàm dùng chung cho Form: hiện lỗi, tô đỏ ô theo "details" của VALIDATION_ERROR.</summary>
public static class UiHelper
{
    /// <summary>Hiện hộp thoại lỗi. ApiException đã mang sẵn message tiếng Việt từ Server.</summary>
    public static void ShowError(IWin32Window? owner, Exception ex)
    {
        var text = ex is ApiException api ? api.Message : "Có lỗi không mong muốn: " + ex.Message;
        MessageBox.Show(owner, text, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    /// <summary>Chạy một thao tác bất đồng bộ, lỗi thì hiện hộp thoại (dùng trong event handler async void).</summary>
    public static async Task RunAsync(IWin32Window? owner, Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex) { ShowError(owner, ex); }
    }

    /// <summary>
    /// Tô đỏ từng ô theo ex.Details (File 02, mục 4). Trả về dòng thông báo chung để hiện ở nhãn lỗi.
    /// <paramref name="fieldMap"/> ánh xạ tên trường JSON (vd "price") sang control; không phân biệt hoa thường.
    /// </summary>
    public static string ApplyFieldErrors(ErrorProvider provider, IReadOnlyDictionary<string, Control> fieldMap, ApiException ex)
    {
        var general = new List<string>();
        var lookup = new Dictionary<string, Control>(fieldMap, StringComparer.OrdinalIgnoreCase);

        foreach (var d in ex.Details)
        {
            if (lookup.TryGetValue(d.Field, out var control))
                provider.SetError(control, d.Message);
            else
                general.Add(d.Message);
        }

        if (general.Count > 0) return string.Join("\n", general);
        return ex.Message;
    }

    public static void ClearFieldErrors(ErrorProvider provider, IEnumerable<Control> controls)
    {
        foreach (var c in controls) provider.SetError(c, string.Empty);
    }

    /// <summary>
    /// Xử lý lỗi khi bấm Lưu trong hộp thoại: VALIDATION_ERROR thì tô đỏ từng ô,
    /// trùng mã (DUPLICATE_CODE) thì tô đỏ ô "code", lỗi khác thì hiện ở nhãn lỗi.
    /// </summary>
    public static void ShowSaveError(Exception ex, ErrorProvider provider, IReadOnlyDictionary<string, Control> fieldMap, Label errorLabel)
    {
        if (ex is ApiException api)
        {
            if (api.IsValidation)
            {
                errorLabel.Text = ApplyFieldErrors(provider, fieldMap, api);
            }
            else
            {
                errorLabel.Text = api.Message;
                if (api.Code == ErrorCodes.DuplicateCode && fieldMap.TryGetValue("code", out var codeBox))
                    provider.SetError(codeBox, api.Message);
            }
        }
        else
        {
            errorLabel.Text = "Có lỗi không mong muốn: " + ex.Message;
        }
    }

    /// <summary>Thêm một dòng "nhãn + ô nhập" vào TableLayoutPanel 2 cột.</summary>
    public static void AddRow(TableLayoutPanel layout, int row, string label, Control input)
    {
        layout.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        layout.Controls.Add(input, 1, row);
    }

    /// <summary>Cấu hình chuẩn cho lưới chỉ đọc: chọn nguyên dòng, tự dãn cột, không tự sinh cột.</summary>
    public static void StyleGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoGenerateColumns = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = SystemColors.Window;
    }

    /// <summary>Thêm một cột chữ gắn với thuộc tính của DTO (DataPropertyName).</summary>
    public static void AddTextColumn(DataGridView grid, string property, string header, float weight,
        string? format = null, bool alignRight = false)
    {
        var column = new DataGridViewTextBoxColumn
        {
            DataPropertyName = property,
            HeaderText = header,
            FillWeight = weight,
            MinimumWidth = 60
        };
        if (format != null) column.DefaultCellStyle.Format = format;
        if (alignRight) column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.Columns.Add(column);
    }
}

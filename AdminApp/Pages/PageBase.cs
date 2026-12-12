namespace AdminApp.Pages;

/// <summary>
/// Lớp cha của mọi màn hình nội dung trong MainForm. MainForm tạo trang, thêm vào khung nội dung
/// rồi gọi LoadAsync() để tải dữ liệu. Mỗi mốc thêm một lớp con (xem ProductsPage làm mẫu).
/// </summary>
public abstract class PageBase : UserControl
{
    public virtual Task LoadAsync() => Task.CompletedTask;
}

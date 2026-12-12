namespace AdminApp.Pages;

/// <summary>Trang giữ chỗ cho màn hình chưa làm. Khi làm xong màn hình thật thì thay trong MainForm.</summary>
public sealed class PlaceholderPage : PageBase
{
    public PlaceholderPage(string title, string todo)
    {
        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            Font = new Font("Segoe UI", 11F),
            Text = title + "\n\nChưa làm. Cần làm:\n" + todo
        });
    }
}

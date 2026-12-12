using AdminApp.Api;
using AdminApp.Forms;
using Microsoft.Extensions.Configuration;

namespace AdminApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        IConfiguration config;
        try
        {
            // File 02, mục 10.2: WinForms phải tự dựng cấu hình.
            config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile("appsettings.Local.json", optional: true)
                .Build();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Không đọc được appsettings.json.\n" +
                "Kiểm tra: Properties -> Copy to Output Directory = Copy if newer.\n\n" + ex.Message,
                "Lỗi cấu hình", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var baseUrl = config["Api:BaseUrl"] ?? "http://localhost:5000/api";
        var useFake = bool.TryParse(config["Api:UseFake"], out var f) && f;

        IApiClient api = useFake ? new FakeApiClient() : new ApiClient(baseUrl);

        // Vòng lặp: đăng nhập -> màn hình chính -> (đăng xuất) -> đăng nhập lại.
        while (true)
        {
            using (var login = new LoginForm(api))
            {
                if (login.ShowDialog() != DialogResult.OK) break;
            }

            using var main = new MainForm(api);
            Application.Run(main);
            if (!main.LoggedOut) break;
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Windows;
using TodoAppWPF.BackgroundServices;
using TodoAppWPF.Services;

namespace TodoAppWPF
{
    public partial class App : Application
    {
        public static IHost AppHost { get; private set; } = null!;

        protected override async void OnStartup(StartupEventArgs e)
        {
            AppHost = Host.CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                    services.AddSingleton<TodoSync>();
                    services.AddSingleton<TodoService>();
                    services.AddSingleton<CategoryService>();
                    services.AddSingleton<AuthService>();
                    services.AddSingleton<TrayIconService>();
                    services.AddHostedService<NotificationBackgroundService>();
                    services.AddSingleton<MainWindow>();
                })
                .Build();

            using (var db = new AppDbContext())
            {
                db.Database.Migrate();
            }

            LanguageService.LoadSavedLanguage();

            await AppHost.StartAsync();

            ShowLoginWindow();

            base.OnStartup(e);
        }

        private void ShowLoginWindow()
        {
            var loginWindow = new LoginWindow();
            loginWindow.LoginSucceeded += (s, args) =>
            {
                var mainWindow = AppHost.Services.GetRequiredService<MainWindow>();
                mainWindow.Show();
                loginWindow.Close();
            };
            loginWindow.Show();
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            await AppHost.StopAsync();
            AppHost.Dispose();
            base.OnExit(e);
        }
    }
}
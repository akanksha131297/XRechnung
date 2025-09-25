using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using XRechnung.Core.Configuration;
using XRechnung.Core.Interfaces;
using XRechnung.Services;
using XRechnung.ViewModels;

namespace XRechnung
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private IHost? _host;

        protected override async void OnStartup(StartupEventArgs e)
        {
            // Configure dependency injection
            _host = Host.CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                    // Configuration
                    services.AddSingleton(new ValidationConfiguration());

                    // Services
                    services.AddTransient<IXmlValidator, XmlValidator>();
                    services.AddSingleton<ISchematronValidator, SchematronValidator>();
                    services.AddTransient<IValidationService, ValidationService>();

                    // ViewModels
                    services.AddTransient<MainWindowViewModel>();

                    // Windows
                    services.AddTransient<MainWindow>();
                })
                .Build();

            await _host.StartAsync();

            // Create and show main window
            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            mainWindow.Show();

            base.OnStartup(e);
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            if (_host != null)
            {
                await _host.StopAsync();
                _host.Dispose();
            }

            base.OnExit(e);
        }
    }
}

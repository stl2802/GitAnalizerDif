using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GitAnalyzer.ViewModels;
using GitAnalyzer.Views;

namespace GitAnalyzer
{
    /// <summary>
    /// Точка входа Avalonia приложения.
    /// </summary>
    public partial class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                var mainVm = new MainViewModel();
                desktop.MainWindow = new MainWindow
                {
                    DataContext = mainVm
                };
                mainVm.Init();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
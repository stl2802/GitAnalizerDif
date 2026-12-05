using Avalonia;

namespace GitAnalyzer
{
    /// <summary>
    /// Точка входа для десктопного приложения.
    /// </summary>
    internal static class Program
    {
        public static void Main(string[] args)
        {
            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
        }
    }
}
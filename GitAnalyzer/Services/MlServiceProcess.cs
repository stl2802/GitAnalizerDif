using System.ComponentModel;
using System.Diagnostics;

namespace GitAnalyzer.Services
{
    public sealed class MlServiceProcess : IDisposable
    {
        private const string Host = "127.0.0.1";
        private const string Port = "8765";
        public const string BaseUrl = "http://" + Host + ":" + Port;
        private Process? _process;

        public async Task MonitorAsync(MlClient client, Action<string> updateStatus, CancellationToken cancellationToken)
        {
            try
            {
                var available = await client.IsAvailableAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                string? launchError = available ? null : Start();
                long startedAt = Stopwatch.GetTimestamp();
                while (true)
                {
                    if (available)
                        updateStatus("ML сервис: доступен");
                    else if (launchError != null)
                        updateStatus(launchError);
                    else if (_process?.HasExited == true)
                        updateStatus($"ML сервис завершился (код {_process.ExitCode}). Проверьте зависимости Python по README.");
                    else if (_process != null && Stopwatch.GetElapsedTime(startedAt) < TimeSpan.FromSeconds(20))
                        updateStatus("ML сервис: запускается…");
                    else
                        updateStatus("ML сервис: недоступен. Проверьте запуск по README.");

                    await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                    available = await client.IsAvailableAsync(cancellationToken);
                    cancellationToken.ThrowIfCancellationRequested();
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
        }

        private string? Start()
        {
            var directory = FindServiceDirectory();
            if (directory == null)
                return "ML сервис: папка ml_service не найдена. См. README.";

            var venvPython = OperatingSystem.IsWindows()
                ? Path.Combine(directory, ".venv", "Scripts", "python.exe")
                : Path.Combine(directory, ".venv", "bin", "python");
            var startInfo = new ProcessStartInfo
            {
                FileName = File.Exists(venvPython) ? venvPython : OperatingSystem.IsWindows() ? "python.exe" : "python3",
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                ArgumentList = { "-m", "uvicorn", "main:app", "--host", Host, "--port", Port }
            };

            try
            {
                _process = Process.Start(startInfo);
                return _process == null ? "ML сервис: не удалось запустить Python. См. README." : null;
            }
            catch (Win32Exception ex)
            {
                Console.WriteLine($"Ошибка запуска ML-сервиса: {ex.Message}");
                return "ML сервис: не удалось запустить Python. Проверьте установку по README.";
            }
        }

        private static string? FindServiceDirectory()
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                var candidate = Path.Combine(directory.FullName, "ml_service");
                if (File.Exists(Path.Combine(candidate, "main.py")))
                    return candidate;
            }
            return null;
        }

        public void Dispose()
        {
            if (_process == null) return;
            using var process = _process;
            _process = null;
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // Процесс успел завершиться между проверкой и остановкой.
            }
            catch (Win32Exception ex)
            {
                Console.WriteLine($"Ошибка остановки ML-сервиса: {ex.Message}");
            }
        }
    }
}

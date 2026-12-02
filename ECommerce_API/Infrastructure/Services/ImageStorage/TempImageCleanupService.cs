using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ECommerce_API.Infrastructure.Services.ImageStorage
{
    /// <summary>
    /// Background service tự động quét và xóa các file ảnh tạm trong folder tmp cũ quá 24h.
    /// Giúp ngăn ngừa việc rò rỉ dung lượng đĩa do các lần upload dở dang của admin.
    /// </summary>
    public class TempImageCleanupService : BackgroundService
    {
        private readonly ILogger<TempImageCleanupService> _logger;
        private readonly ImageStorageOptions _options;
        private readonly TimeSpan _checkInterval = TimeSpan.FromHours(6); // Chạy 6 tiếng 1 lần
        private readonly TimeSpan _maxFileAge = TimeSpan.FromHours(24);   // Xóa file > 24 tiếng

        public TempImageCleanupService(
            ILogger<TempImageCleanupService> logger,
            IOptions<ImageStorageOptions> options)
        {
            _logger = logger;
            _options = options.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("TempImageCleanupService starting...");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    CleanupTempFiles();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred during temp image cleanup.");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }
        }

        private void CleanupTempFiles()
        {
            var tmpDir = Path.Combine(_options.RootPath, "tmp");
            if (!Directory.Exists(tmpDir)) return;

            var threshold = DateTime.UtcNow.Subtract(_maxFileAge);
            var files = Directory.GetFiles(tmpDir);
            int deletedCount = 0;

            foreach (var file in files)
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.CreationTimeUtc < threshold)
                {
                    try
                    {
                        fileInfo.Delete();
                        deletedCount++;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not delete temp file: {FileName}", fileInfo.Name);
                    }
                }
            }

            if (deletedCount > 0)
            {
                _logger.LogInformation("Cleaned up {Count} expired temp images from tmp directory.", deletedCount);
            }
        }
    }
}

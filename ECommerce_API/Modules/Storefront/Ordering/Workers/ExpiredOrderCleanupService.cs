using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ECommerce_API.Modules.Ordering.Features.Orders.Admin;

namespace ECommerce_API.Modules.Ordering.Workers
{
    /// <summary>
    /// Background Service (Worker) chạy ngầm để dọn dẹp các đơn hàng quá hạn thanh toán.
    /// Giúp giải phóng số lượng tồn kho đã bị "giữ" (QuantityReserved) để khách khác có thể mua.
    /// </summary>
    public class ExpiredOrderCleanupService : BackgroundService
    {
        private readonly ILogger<ExpiredOrderCleanupService> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        
        // Cấu hình chu kỳ chạy của service (ở đây là 1 giờ chạy 1 lần)
        private readonly TimeSpan _checkInterval = TimeSpan.FromHours(1);

        public ExpiredOrderCleanupService(
            ILogger<ExpiredOrderCleanupService> logger, 
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ExpiredOrderCleanupService is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Phải tạo scope mới vì BackgroundService là Singleton, 
                    // trong khi MediatR và DB Context thường là Scoped.
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
                        
                        _logger.LogInformation("ExpiredOrderCleanupService đang kiểm tra đơn hàng quá hạn...");
                        
                        // Gọi logic hủy đơn và nhả tồn kho đã được định nghĩa sẵn
                        int expiredOrdersCount = await mediator.Send(new ExpireAwaitingPaymentOrders.Command(), stoppingToken);
                        
                        if (expiredOrdersCount > 0)
                        {
                            _logger.LogInformation("ExpiredOrderCleanupService: Đã tự động hủy {Count} đơn hàng quá hạn và hoàn lại tồn kho.", expiredOrdersCount);
                        }
                        else
                        {
                            _logger.LogInformation("ExpiredOrderCleanupService: Không có đơn hàng nào cần xử lý hủy.");
                        }
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Lỗi xảy ra trong quá trình quét đơn hàng quá hạn của ExpiredOrderCleanupService.");
                }

                try
                {
                    // Chờ đến chu kỳ tiếp theo
                    await Task.Delay(_checkInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            _logger.LogInformation("ExpiredOrderCleanupService has stopped.");
        }
    }
}


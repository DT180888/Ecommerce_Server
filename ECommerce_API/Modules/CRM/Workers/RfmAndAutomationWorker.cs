using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ECommerce_Application.Common.Interfaces;
using ECommerce_API.Modules.Crm.Features.Rfm;
using ECommerce_API.Modules.Crm.Features.Automation;

namespace ECommerce_API.Modules.Crm.Workers
{
    public class RfmAndAutomationWorker : BackgroundService
    {
        private readonly ILogger<RfmAndAutomationWorker> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeSpan _checkInterval = TimeSpan.FromHours(12); // Runs every 12 hours

        public RfmAndAutomationWorker(
            ILogger<RfmAndAutomationWorker> logger,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("RfmAndAutomationWorker is starting.");

            // Wait 5 minutes after startup to allow other critical subsystems to initialize
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
                    var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

                    _logger.LogInformation("RfmAndAutomationWorker: Recalculating RFM scores...");
                    var rfmCount = await RfmCalculationEngine.RecalculateAllAsync(db, stoppingToken);
                    _logger.LogInformation("RfmAndAutomationWorker: Recalculated RFM for {Count} customers.", rfmCount);

                    _logger.LogInformation("RfmAndAutomationWorker: Running Marketing Automation Triggers...");
                    var triggersSent = await AutomationExecutionEngine.RunAllTriggersAsync(db, emailSender, stoppingToken);
                    _logger.LogInformation("RfmAndAutomationWorker: Sent {Count} automated marketing messages.", triggersSent);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Error occurred in RfmAndAutomationWorker.");
                }

                try
                {
                    await Task.Delay(_checkInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            _logger.LogInformation("RfmAndAutomationWorker has stopped.");
        }
    }
}


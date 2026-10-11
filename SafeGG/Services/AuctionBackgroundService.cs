using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SafeGG.Services
{
    /// <summary>
    /// 서버가 실행 중인 동안 경매 시작 / 종료 / 정산 상태를
    /// 일정 주기로 자동 확인합니다.
    /// </summary>
    public class AuctionBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AuctionBackgroundService> _logger;

        public AuctionBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<AuctionBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }


        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            /*
             * 서버 시작 직후 한 번 처리하고
             * 이후 30초마다 경매 상태를 확인한다.
             */
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope =
                        _scopeFactory.CreateScope();


                    var lifecycleService =
                        scope.ServiceProvider
                            .GetRequiredService<AuctionLifecycleService>();


                    await lifecycleService.SyncAllAsync(
                        stoppingToken
                    );
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "경매 자동 상태 처리 중 오류가 발생했습니다."
                    );
                }


                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(30),
                        stoppingToken
                    );
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}

using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Infrastructure.Persistence;

namespace NetShopifyLite.Api.Services;

public sealed class CartExpiryService(IServiceScopeFactory scopeFactory, ILogger<CartExpiryService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var expired = await db.Carts
                .Where(c => c.ExpiresAt <= DateTimeOffset.UtcNow)
                .ToListAsync(stoppingToken);

            foreach (var cart in expired)
            {
                cart.SoftDelete();
            }

            if (expired.Count > 0)
            {
                await db.SaveChangesAsync(stoppingToken);
                logger.LogInformation("Expired {CartCount} carts", expired.Count);
            }
        }
    }
}

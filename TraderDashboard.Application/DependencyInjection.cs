using Microsoft.Extensions.DependencyInjection;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Application.Services;

namespace TraderDashboard.Application;

public static class DependencyInjection {
  public static IServiceCollection AddApplication(this IServiceCollection services) {
    services.AddSingleton<ICollectorContext, CollectorContext>();

    services.AddSingleton<ITradeCollectorService, TradeCollectorService>();

    services.AddHostedService<InitializationHostedService>();

    return services;
  }
}
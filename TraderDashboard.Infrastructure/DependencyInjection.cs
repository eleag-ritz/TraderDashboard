using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Application.Interfaces.Caches;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Coinbase;
using TraderDashboard.Infrastructure.Coinbase.Mappers;
using TraderDashboard.Infrastructure.Coinbase.Messages;
using TraderDashboard.Infrastructure.Configuration;
using TraderDashboard.Infrastructure.Interfaces;
using TraderDashboard.Infrastructure.Persistence;
using TraderDashboard.Infrastructure.Repositories;

namespace TraderDashboard.Infrastructure;


public static class DependencyInjection {
  public static IServiceCollection AddInfrastructure(
    this IServiceCollection services,
    IConfiguration configuration
  ) {

    // SECTIONS
    services.AddOptions<DatabaseOptions>()
      .Bind(configuration.GetSection(DatabaseOptions.SectionName))
      .Validate(opts => !string.IsNullOrWhiteSpace(opts.ConnectionString),
      "Database connection string is required.")
      .ValidateOnStart();

    services.Configure<BatchProcessorOptions>(
      configuration.GetSection(BatchProcessorOptions.SectionName));

    services.Configure<CoinbaseFeedOptions>(
      configuration.GetSection(CoinbaseFeedOptions.SectionName));

    // DATABASE
    services.AddSingleton(sp => {
      var opts = sp.GetRequiredService<IOptions<DatabaseOptions>>();

      return new NpgsqlDataSourceBuilder(opts.Value.ConnectionString).Build();
    });

    services.AddSingleton<IDbConnectionFactory, NpgsqlConnectionFactory>();


    // COINBASE
    services.AddSingleton<IMessageMapper<CoinbaseTradeMessage, TradeBatch>, CoinbaseTradeMapper>();
    services.AddSingleton<IMessageMapper<CoinbaseOrderBookMessage, OrderBookUpdateBatch>, CoinbaseOrderBookMapper>();
    
    services.AddSingleton<IExchangeConnection, CoinbaseConnection>();
    services.AddSingleton<IExchangeParser, CoinbaseParser>();
    services.AddSingleton<IExchangeFeed, CoinbaseFeedConsumer>();


    // BATCH PROCESSOR (TRADES)
    services.AddSingleton<BatchProcessor<TradeRow>>(sp => {
      var repository = sp.GetRequiredService<ITradeRepository>();
      var logger = sp.GetRequiredService<ILogger<BatchProcessor<TradeRow>>>();

      var opts = sp.GetRequiredService<IOptions<BatchProcessorOptions>>();

      return new (
        repository.InsertBatchAsync,
        opts,
        logger
      );
    });

    services.AddSingleton<IBatchSink<TradeRow>>(sp => 
      sp.GetRequiredService<BatchProcessor<TradeRow>>());

    services.AddHostedService(sp => sp.GetRequiredService<BatchProcessor<TradeRow>>());


    // REPOSITORIES
    services.AddSingleton<ITradeRepository, TradeRepository>();
    services.AddSingleton<IInstrumentRepository, InstrumentRepository>();

    services.AddSingleton<ICollectorRepository, CollectorRepository>();
    services.AddSingleton<IExchangeRepository, ExchangeRepository>();

    services.AddSingleton<IExchangeCache, ExchangeCache>();
    services.AddSingleton<IInstrumentCache, InstrumentCache>();

    return services;
  }
}

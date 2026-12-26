namespace TraderDashboard.Application.Delegates; 

public delegate Task MessageHandler<T>(T message, CancellationToken ct);

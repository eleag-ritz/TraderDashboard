namespace TraderDashboard.Domain.ValueObjects; 

public sealed record InstrumentKey {

  public Exchange Exchange { get; }
  public Symbol Symbol { get; set; }

  public InstrumentKey(
    Exchange exchange,
    Symbol symbol
  ) {
    Exchange = exchange;
    Symbol = symbol;
  }

}

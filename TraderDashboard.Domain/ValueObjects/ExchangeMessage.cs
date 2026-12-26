namespace TraderDashboard.Domain.ValueObjects;

public abstract record ExchangeMessage {

  public SequenceMark Sequence { get; set; }
};

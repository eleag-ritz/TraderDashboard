namespace TraderDashboard.Infrastructure.Interfaces; 


public interface IMessageMapper<in TMessage, out TResult> {
  TResult Map(TMessage message);
}

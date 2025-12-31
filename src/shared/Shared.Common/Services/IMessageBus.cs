namespace Shared.Common.Services;

public interface IMessageBus
{
    Task PublishAsync<T>(string queueName, T message, string correlationId = "");
    Task SubscribeAsync<T>(string queueName, Func<T, string, Task> handler);
}


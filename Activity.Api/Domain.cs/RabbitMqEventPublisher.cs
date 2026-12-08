using System.Collections.Concurrent;
using System.Text.Json;
using RabbitMQ.Client;

namespace Activity.Api.Domain;

// Interface gør koden løst koblet, så vi kan mocke RabbitMQ med Moq i vores unit tests
public interface IInactivityEventPublisher
{
    Task PublishMemberInactiveAsync(Guid memberId, DateTime lastActivityUtc, int inactiveDays);
}

// Sender "MedlemBlevInaktiv"-beskeder til RabbitMQ (Producer)
public class RabbitMqEventPublisher(IConfiguration config) : IInactivityEventPublisher
{
    // Husker hvilke (medlem, sidste aktivitet) der allerede er sendt event for
    private readonly ConcurrentDictionary<(Guid, DateTime), bool> _sent = new();

    public async Task PublishMemberInactiveAsync(Guid memberId, DateTime lastActivityUtc, int inactiveDays)
    {
        // Sikrer at MedlemBlevInaktiv kun sendes én gang pr. inaktiv periode (rapport s. 27)
        if (!_sent.TryAdd((memberId, lastActivityUtc), true))
            return;

        try
        {
            var host = config["RabbitMq:Host"] ?? "localhost";
            var factory = new ConnectionFactory { HostName = host };

            await using var connection = await factory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(
                queue: "medlem-blev-inaktiv",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);

            // Sender kun vores eget domæne: memberId, lastActivityUtc og inactiveDays (rapport s. 28)
            var body = JsonSerializer.SerializeToUtf8Bytes(new { memberId, lastActivityUtc, inactiveDays });

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: "medlem-blev-inaktiv",
                body: body);
        }
        catch
        {
            // Hvis RabbitMQ ikke kører lokalt, fjerner vi markeringen og lader ikke API'et crashe
            _sent.TryRemove((memberId, lastActivityUtc), out _);
        }
    }
}
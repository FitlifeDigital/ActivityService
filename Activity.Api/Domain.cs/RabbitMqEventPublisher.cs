using System.Text.Json;
using RabbitMQ.Client;

namespace Activity.Api.Domain;

// Interface gør koden løst koblet, så vi kan mocke RabbitMQ med Moq i vores unit tests
public interface IInactivityEventPublisher
{
    Task PublishMemberInactiveAsync(Guid memberId, int inactiveDays);
}

// Sender "MedlemBlevInaktiv"-beskeder til RabbitMQ (Producer)
public class RabbitMqEventPublisher(IConfiguration config) : IInactivityEventPublisher
{
    public async Task PublishMemberInactiveAsync(Guid memberId, int inactiveDays)
    {
        try
        {
            // Henter RabbitMQ-adressen fra Docker Compose ("rabbitmq") eller bruger "localhost" lokalt
            var host = config["RabbitMq:Host"] ?? "localhost";
            var factory = new ConnectionFactory { HostName = host };

            // Åbner forbindelse og kanal til RabbitMQ (lukkes automatisk ved "await using")
            await using var connection = await factory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();

            // Opretter køen, hvis den ikke findes i forvejen:
            // durable: true = køen overlever hvis RabbitMQ genstarter
            // exclusive: false = andre services (FollowUpService) må gerne læse fra køen
            // autoDelete: false = køen slettes ikke, selvom ingen lytter lige nu
            await channel.QueueDeclareAsync(
                queue: "medlem-blev-inaktiv",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);

            // Vi sender KUN MemberId og InactiveDays (ingen TrainerId/samtykke -> undgår pass-through coupling)
            // Laver C#-objektet om til JSON-bytes, som RabbitMQ kan transportere
            var body = JsonSerializer.SerializeToUtf8Bytes(new { memberId, inactiveDays });

            // Lægger beskeden i køen "medlem-blev-inaktiv" (tom exchange = standard direct exchange)
            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: "medlem-blev-inaktiv",
                body: body);
        }
        catch
        {
            // Hvis RabbitMQ er slukket under lokal udvikling, lader vi ikke hele API'et crashe
        }
    }
}
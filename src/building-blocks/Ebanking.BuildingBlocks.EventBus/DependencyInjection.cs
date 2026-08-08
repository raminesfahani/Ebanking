using Ebanking.BuildingBlocks.EventBus.Abstractions;
using Ebanking.BuildingBlocks.EventBus.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ebanking.BuildingBlocks.EventBus;

public static class DependencyInjection
{
    public static IServiceCollection AddKafkaEventBus(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<KafkaOptions>(configuration.GetSection(KafkaOptions.SectionName));
        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();
        services.AddHostedService<KafkaConsumerHostedService>();
        return services;
    }

    public static IServiceCollection AddKafkaSubscription<TEvent>(this IServiceCollection services, string topic)
        where TEvent : class, SharedKernel.Abstractions.IIntegrationEvent
    {
        services.AddSingleton(new KafkaSubscription(topic, typeof(TEvent).Name, typeof(TEvent)));
        return services;
    }
}

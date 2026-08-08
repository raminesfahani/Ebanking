$ErrorActionPreference = 'Stop'
$Root = "C:\Users\ASEMAN PC\OneDrive\Desktop\Ebanking"

function Write-File($Path, $Content) {
  $dir = Split-Path $Path -Parent
  if (!(Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
  Set-Content -Path $Path -Value $Content -Encoding UTF8
}

# ========== SharedKernel ==========
Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Primitives\Entity.cs" @'
namespace Ebanking.SharedKernel.Primitives;

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; protected set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; protected set; }

    public override bool Equals(object? obj) => obj is Entity other && Id == other.Id;
    public override int GetHashCode() => Id.GetHashCode();
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Primitives\AggregateRoot.cs" @'
namespace Ebanking.SharedKernel.Primitives;

public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Primitives\IDomainEvent.cs" @'
namespace Ebanking.SharedKernel.Primitives;

public interface IDomainEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAt { get; }
    string EventType { get; }
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Primitives\DomainEvent.cs" @'
namespace Ebanking.SharedKernel.Primitives;

public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public string EventType => GetType().Name;
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Primitives\ValueObject.cs" @'
namespace Ebanking.SharedKernel.Primitives;

public abstract class ValueObject
{
    protected abstract IEnumerable<object?> GetEqualityComponents();
    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType()) return false;
        return GetEqualityComponents().SequenceEqual(((ValueObject)obj).GetEqualityComponents());
    }
    public override int GetHashCode() =>
        GetEqualityComponents().Aggregate(0, (hash, component) => HashCode.Combine(hash, component));
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Results\Result.cs" @'
namespace Ebanking.SharedKernel.Results;

public class Result
{
    public bool IsSuccess { get; }
    public string? Error { get; }
    public bool IsFailure => !IsSuccess;

    protected Result(bool isSuccess, string? error)
    {
        if (isSuccess && error is not null) throw new InvalidOperationException();
        if (!isSuccess && error is null) throw new InvalidOperationException();
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, null);
    public static Result Failure(string error) => new(false, error);
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(string error) => Result<T>.Failure(error);
}

public class Result<T> : Result
{
    public T? Value { get; }
    private Result(T? value, bool isSuccess, string? error) : base(isSuccess, error) => Value = value;
    public static Result<T> Success(T value) => new(value, true, null);
    public new static Result<T> Failure(string error) => new(default, false, error);
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\ValueObjects\Money.cs" @'
using Ebanking.SharedKernel.Primitives;

namespace Ebanking.SharedKernel.ValueObjects;

public sealed class Money : ValueObject
{
    public decimal Amount { get; }
    public string Currency { get; }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Money Create(decimal amount, string currency)
    {
        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            throw new ArgumentException("Currency must be ISO 4217 code.", nameof(currency));
        return new Money(decimal.Round(amount, 4, MidpointRounding.AwayFromZero), currency.ToUpperInvariant());
    }

    public static Money Zero(string currency) => Create(0, currency);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return Create(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        return Create(Amount - other.Amount, Currency);
    }

    public bool IsGreaterThan(Money other)
    {
        EnsureSameCurrency(other);
        return Amount > other.Amount;
    }

    private void EnsureSameCurrency(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Currency mismatch: {Currency} vs {other.Currency}");
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString() => $"{Amount} {Currency}";
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\ValueObjects\Iban.cs" @'
using System.Text;
using Ebanking.SharedKernel.Primitives;

namespace Ebanking.SharedKernel.ValueObjects;

public sealed class Iban : ValueObject
{
    public string Value { get; }
    public string CountryCode => Value[..2];
    public bool IsIranian => CountryCode == "IR";

    private Iban(string value) => Value = value;

    public static Iban Create(string raw)
    {
        var normalized = new string((raw ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (normalized.Length < 15 || normalized.Length > 34)
            throw new ArgumentException("IBAN length invalid.", nameof(raw));
        if (!normalized.All(c => char.IsLetterOrDigit(c)))
            throw new ArgumentException("IBAN contains invalid characters.", nameof(raw));
        if (!IsValidChecksum(normalized))
            throw new ArgumentException("IBAN checksum invalid.", nameof(raw));
        return new Iban(normalized);
    }

    public static Iban GenerateIranian(string bbanWithoutCheck)
    {
        // IR + check digits + 24 digit BBAN (bank+branch+account)
        var digits = new string(bbanWithoutCheck.Where(char.IsDigit).ToArray());
        if (digits.Length != 24)
            throw new ArgumentException("Iranian BBAN must be 24 digits.", nameof(bbanWithoutCheck));
        var check = CalculateCheckDigits("IR", digits);
        return Create($"IR{check}{digits}");
    }

    public static bool TryCreate(string raw, out Iban? iban)
    {
        try { iban = Create(raw); return true; }
        catch { iban = null; return false; }
    }

    private static string CalculateCheckDigits(string country, string bban)
    {
        for (var i = 0; i < 100; i++)
        {
            var candidate = $"{country}{i:00}{bban}";
            if (IsValidChecksum(candidate)) return i.ToString("00");
        }
        throw new InvalidOperationException("Unable to calculate IBAN check digits.");
    }

    private static bool IsValidChecksum(string iban)
    {
        var rearranged = iban[4..] + iban[..4];
        var sb = new StringBuilder();
        foreach (var c in rearranged)
        {
            if (char.IsDigit(c)) sb.Append(c);
            else sb.Append(c - 'A' + 10);
        }

        // mod 97 for large number
        var remainder = 0;
        foreach (var ch in sb.ToString())
            remainder = (remainder * 10 + (ch - '0')) % 97;
        return remainder == 1;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Abstractions\IUnitOfWork.cs" @'
namespace Ebanking.SharedKernel.Abstractions;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Abstractions\IIntegrationEvent.cs" @'
namespace Ebanking.SharedKernel.Abstractions;

public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAt { get; }
    string EventType { get; }
    int Version { get; }
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Abstractions\IntegrationEvent.cs" @'
namespace Ebanking.SharedKernel.Abstractions;

public abstract record IntegrationEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public string EventType => GetType().Name;
    public int Version { get; init; } = 1;
    public string? CorrelationId { get; init; }
    public string? CausationId { get; init; }
}
'@

Write-File "$Root\src\building-blocks\Ebanking.SharedKernel\Exceptions\DomainException.cs" @'
namespace Ebanking.SharedKernel.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
'@

# ========== Application ==========
Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Application\Behaviors\ValidationBehavior.cs" @'
using FluentValidation;
using MediatR;

namespace Ebanking.BuildingBlocks.Application.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;
    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators) => _validators = validators;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (!_validators.Any()) return await next();
        var context = new ValidationContext<TRequest>(request);
        var failures = (await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, cancellationToken))))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();
        if (failures.Count != 0)
            throw new ValidationException(failures);
        return await next();
    }
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Application\Messaging\ICommand.cs" @'
using MediatR;

namespace Ebanking.BuildingBlocks.Application.Messaging;

public interface ICommand : IRequest { }
public interface ICommand<TResponse> : IRequest<TResponse> { }
public interface IQuery<TResponse> : IRequest<TResponse> { }
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Application\DependencyInjection.cs" @'
using System.Reflection;
using Ebanking.BuildingBlocks.Application.Behaviors;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Ebanking.BuildingBlocks.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddBuildingBlocksApplication(this IServiceCollection services, Assembly assembly)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        return services;
    }
}
'@

# ========== EventBus ==========
Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.EventBus\Abstractions\IEventPublisher.cs" @'
using Ebanking.SharedKernel.Abstractions;

namespace Ebanking.BuildingBlocks.EventBus.Abstractions;

public interface IEventPublisher
{
    Task PublishAsync<T>(T @event, string topic, CancellationToken cancellationToken = default) where T : IIntegrationEvent;
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.EventBus\Abstractions\IEventHandler.cs" @'
using Ebanking.SharedKernel.Abstractions;

namespace Ebanking.BuildingBlocks.EventBus.Abstractions;

public interface IEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default);
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.EventBus\Kafka\KafkaOptions.cs" @'
namespace Ebanking.BuildingBlocks.EventBus.Kafka;

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string GroupId { get; set; } = "ebanking";
    public bool Enabled { get; set; } = true;
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.EventBus\Kafka\KafkaEventPublisher.cs" @'
using System.Text.Json;
using Confluent.Kafka;
using Ebanking.BuildingBlocks.EventBus.Abstractions;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ebanking.BuildingBlocks.EventBus.Kafka;

public sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaEventPublisher> _logger;
    private readonly bool _enabled;

    public KafkaEventPublisher(IOptions<KafkaOptions> options, ILogger<KafkaEventPublisher> logger)
    {
        _logger = logger;
        _enabled = options.Value.Enabled;
        var config = new ProducerConfig { BootstrapServers = options.Value.BootstrapServers, Acks = Acks.All };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishAsync<T>(T @event, string topic, CancellationToken cancellationToken = default) where T : IIntegrationEvent
    {
        var payload = JsonSerializer.Serialize(@event, @event.GetType());
        if (!_enabled)
        {
            _logger.LogInformation("Kafka disabled. Skipping publish {EventType} to {Topic}", @event.EventType, topic);
            return;
        }

        var message = new Message<string, string>
        {
            Key = @event.EventId.ToString(),
            Value = payload,
            Headers = new Headers
            {
                { "event-type", System.Text.Encoding.UTF8.GetBytes(@event.EventType) },
                { "event-version", System.Text.Encoding.UTF8.GetBytes(@event.Version.ToString()) }
            }
        };

        var result = await _producer.ProduceAsync(topic, message, cancellationToken);
        _logger.LogInformation("Published {EventType} to {Topic} offset {Offset}", @event.EventType, topic, result.Offset);
    }

    public void Dispose() => _producer.Dispose();
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.EventBus\Kafka\KafkaConsumerHostedService.cs" @'
using System.Text.Json;
using Confluent.Kafka;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ebanking.BuildingBlocks.EventBus.Kafka;

public sealed class KafkaConsumerHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaConsumerHostedService> _logger;
    private readonly IReadOnlyDictionary<string, Type> _eventTypes;
    private readonly string[] _topics;

    public KafkaConsumerHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<KafkaOptions> options,
        ILogger<KafkaConsumerHostedService> logger,
        IEnumerable<KafkaSubscription> subscriptions)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
        var list = subscriptions.ToList();
        _topics = list.Select(s => s.Topic).Distinct().ToArray();
        _eventTypes = list.ToDictionary(s => s.EventTypeName, s => s.EventClrType, StringComparer.OrdinalIgnoreCase);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled || _topics.Length == 0)
        {
            _logger.LogInformation("Kafka consumer disabled or no subscriptions.");
            return;
        }

        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(_topics);
        _logger.LogInformation("Kafka consumer subscribed to {Topics}", string.Join(',', _topics));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var cr = consumer.Consume(TimeSpan.FromMilliseconds(500));
                if (cr is null) continue;

                var eventTypeHeader = cr.Message.Headers.FirstOrDefault(h => h.Key == "event-type");
                var eventTypeName = eventTypeHeader is null
                    ? null
                    : System.Text.Encoding.UTF8.GetString(eventTypeHeader.GetValueBytes());

                if (eventTypeName is null || !_eventTypes.TryGetValue(eventTypeName, out var clrType))
                {
                    consumer.Commit(cr);
                    continue;
                }

                var integrationEvent = (IIntegrationEvent?)JsonSerializer.Deserialize(cr.Message.Value, clrType);
                if (integrationEvent is null)
                {
                    consumer.Commit(cr);
                    continue;
                }

                using var scope = _scopeFactory.CreateScope();
                var handlerType = typeof(Abstractions.IEventHandler<>).MakeGenericType(clrType);
                var handler = scope.ServiceProvider.GetService(handlerType);
                if (handler is not null)
                {
                    var method = handlerType.GetMethod("HandleAsync")!;
                    await (Task)method.Invoke(handler, [integrationEvent, stoppingToken])!;
                }

                consumer.Commit(cr);
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka consume error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Kafka handler error");
            }
        }
    }
}

public sealed record KafkaSubscription(string Topic, string EventTypeName, Type EventClrType);
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.EventBus\DependencyInjection.cs" @'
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
'@

# ========== Infrastructure Outbox ==========
Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Infrastructure\Outbox\OutboxMessage.cs" @'
namespace Ebanking.BuildingBlocks.Infrastructure.Outbox;

public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = default!;
    public string Content { get; set; } = default!;
    public string Topic { get; set; } = default!;
    public DateTimeOffset OccurredOn { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedOn { get; set; }
    public string? Error { get; set; }
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Infrastructure\Outbox\InboxMessage.cs" @'
namespace Ebanking.BuildingBlocks.Infrastructure.Outbox;

public sealed class InboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = default!;
    public DateTimeOffset ProcessedOn { get; set; } = DateTimeOffset.UtcNow;
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Infrastructure\Outbox\IOutboxWriter.cs" @'
using Ebanking.SharedKernel.Abstractions;

namespace Ebanking.BuildingBlocks.Infrastructure.Outbox;

public interface IOutboxWriter
{
    Task AddAsync(IIntegrationEvent @event, string topic, CancellationToken cancellationToken = default);
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Infrastructure\Outbox\OutboxProcessor.cs" @'
using System.Text.Json;
using Ebanking.BuildingBlocks.EventBus.Abstractions;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ebanking.BuildingBlocks.Infrastructure.Outbox;

public sealed class OutboxProcessor<TDbContext> : BackgroundService where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessor<TDbContext>> _logger;

    public OutboxProcessor(IServiceScopeFactory scopeFactory, ILogger<OutboxProcessor<TDbContext>> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TDbContext>();
                var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
                var set = db.Set<OutboxMessage>();
                var pending = await set.Where(x => x.ProcessedOn == null)
                    .OrderBy(x => x.OccurredOn)
                    .Take(50)
                    .ToListAsync(stoppingToken);

                foreach (var message in pending)
                {
                    try
                    {
                        var type = Type.GetType(message.Type) ?? AppDomain.CurrentDomain.GetAssemblies()
                            .SelectMany(a => a.GetTypes())
                            .FirstOrDefault(t => t.FullName == message.Type || t.Name == message.Type);

                        if (type is null)
                        {
                            message.Error = $"Unknown type {message.Type}";
                            message.ProcessedOn = DateTimeOffset.UtcNow;
                            continue;
                        }

                        var evt = (IIntegrationEvent?)JsonSerializer.Deserialize(message.Content, type);
                        if (evt is null) continue;
                        await publisher.PublishAsync(evt, message.Topic, stoppingToken);
                        message.ProcessedOn = DateTimeOffset.UtcNow;
                        message.Error = null;
                    }
                    catch (Exception ex)
                    {
                        message.Error = ex.Message;
                        _logger.LogError(ex, "Failed processing outbox {Id}", message.Id);
                    }
                }

                if (pending.Count > 0)
                    await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox processor loop failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Infrastructure\Idempotency\IdempotencyRecord.cs" @'
namespace Ebanking.BuildingBlocks.Infrastructure.Idempotency;

public sealed class IdempotencyRecord
{
    public string Key { get; set; } = default!;
    public string RequestHash { get; set; } = default!;
    public string ResponseBody { get; set; } = default!;
    public int StatusCode { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
'@

Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Infrastructure\DependencyInjection.cs" @'
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ebanking.BuildingBlocks.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOutboxProcessor<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext
    {
        services.AddHostedService<OutboxProcessor<TDbContext>>();
        return services;
    }
}
'@

# ========== Observability ==========
Write-File "$Root\src\building-blocks\Ebanking.BuildingBlocks.Observability\ObservabilityExtensions.cs" @'
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

namespace Ebanking.BuildingBlocks.Observability;

public static class ObservabilityExtensions
{
    public static WebApplicationBuilder AddEbankingObservability(this WebApplicationBuilder builder, string serviceName)
    {
        builder.Host.UseSerilog((ctx, cfg) =>
            cfg.ReadFrom.Configuration(ctx.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Service", serviceName)
                .WriteTo.Console());

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(serviceName))
            .WithTracing(t => t
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddOtlpExporter())
            .WithMetrics(m => m
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddOtlpExporter());

        builder.Services.AddHealthChecks();
        return builder;
    }

    public static WebApplication UseEbankingObservability(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        app.MapHealthChecks("/health");
        return app;
    }
}
'@

Write-Host 'Foundation source files generated'

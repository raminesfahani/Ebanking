using Ebanking.SharedKernel.Abstractions;

namespace Ebanking.Contracts.Events;

public sealed record UserRegisteredIntegrationEvent(Guid UserId, string Email) : IntegrationEvent;

public sealed record CustomerChangedIntegrationEvent(
    Guid AggregateId,
    Guid UserId,
    string FullName,
    int KycStatus,
    string Action) : IntegrationEvent;

public sealed record AccountChangedIntegrationEvent(
    Guid AccountId,
    Guid CustomerId,
    string Currency,
    decimal ProjectedBalance,
    int AccountType,
    bool IsClosed,
    string Action) : IntegrationEvent;

public sealed record LedgerLineDto(string AccountId, int Side, decimal Amount, string Currency);

public sealed record LedgerChangedIntegrationEvent(
    Guid JournalId,
    string Reference,
    IReadOnlyList<LedgerLineDto> Lines,
    string Action) : IntegrationEvent;

public sealed record PaymentChangedIntegrationEvent(
    Guid TransferId,
    string Source,
    string Destination,
    decimal Amount,
    string Currency,
    int Rail,
    int State,
    string Action,
    string? FailureReason = null) : IntegrationEvent;

public sealed record CardChangedIntegrationEvent(
    Guid CardId,
    Guid AccountId,
    string MaskedPan,
    int Status,
    string Action) : IntegrationEvent;

public sealed record FraudChangedIntegrationEvent(
    Guid AssessmentId,
    Guid TransferId,
    decimal Amount,
    int Score,
    int Decision,
    string Action) : IntegrationEvent;

public sealed record LoanChangedIntegrationEvent(
    Guid LoanId,
    Guid CustomerId,
    decimal Principal,
    decimal AnnualRate,
    int TermMonths,
    int Status,
    decimal InstallmentAmount,
    string Action) : IntegrationEvent;

public sealed record StatementChangedIntegrationEvent(
    Guid LineId,
    Guid AccountId,
    Guid JournalId,
    string Description,
    decimal Debit,
    decimal Credit,
    decimal Balance,
    string Currency,
    string Action) : IntegrationEvent;

public sealed record AuditChangedIntegrationEvent(
    Guid AggregateId,
    string Actor,
    string ActionName,
    string Resource,
    string Action) : IntegrationEvent;

public sealed record NotificationChangedIntegrationEvent(
    Guid AggregateId,
    string Recipient,
    string Subject,
    int Status,
    string Action) : IntegrationEvent;

public sealed record FxChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;

namespace Ebanking.Contracts.Events;

public static class EventTopics
{
    public const string UserRegistered = "ebanking.identity.user-registered";
    public const string CustomerChanged = "ebanking.customer.changed";
    public const string AccountChanged = "ebanking.account.changed";
    public const string LedgerChanged = "ebanking.ledger.changed";
    public const string PaymentChanged = "ebanking.payment.changed";
    public const string CardChanged = "ebanking.card.changed";
    public const string FraudChanged = "ebanking.fraud.changed";
    public const string LoanChanged = "ebanking.loan.changed";
    public const string StatementChanged = "ebanking.statement.changed";
    public const string AuditChanged = "ebanking.audit.changed";
    public const string NotificationChanged = "ebanking.notification.changed";
    public const string FxChanged = "ebanking.fx.changed";

    public static readonly string[] All =
    [
        UserRegistered, CustomerChanged, AccountChanged, LedgerChanged, PaymentChanged,
        CardChanged, FraudChanged, LoanChanged, StatementChanged, AuditChanged,
        NotificationChanged, FxChanged,
    ];
}

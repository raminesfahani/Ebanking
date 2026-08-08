using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Payment.Domain;

public enum TransferState { Requested, RiskCheck, Reserved, Posted, Completed, Failed }
public enum PaymentRail { Internal, SwiftMock, IranLocal }
public sealed class Transfer : AggregateRoot { public string SourceAccount {get;private set;}="";public string DestinationAccount {get;private set;}="";public decimal Amount {get;private set;}public string Currency {get;private set;}="";public PaymentRail Rail {get;private set;}public TransferState State {get;private set;}public string? FailureReason {get;private set;}
 private Transfer(){} public Transfer(string source,string destination,decimal amount,string currency,PaymentRail rail){if(amount<=0)throw new DomainException("Transfer amount must be positive.");if(source==destination)throw new DomainException("Accounts must differ.");SourceAccount=source;DestinationAccount=destination;Amount=amount;Currency=currency.ToUpperInvariant();Rail=rail;State=TransferState.Requested;}
 public void BeginRiskCheck()=>Move(TransferState.Requested,TransferState.RiskCheck);public void Reserve()=>Move(TransferState.RiskCheck,TransferState.Reserved);public void MarkPosted()=>Move(TransferState.Reserved,TransferState.Posted);public void Complete()=>Move(TransferState.Posted,TransferState.Completed);public void Fail(string reason){if(State is TransferState.Completed or TransferState.Failed)throw new DomainException("Transfer is final.");FailureReason=reason;State=TransferState.Failed;}
 private void Move(TransferState expected,TransferState next){if(State!=expected)throw new DomainException($"Cannot move transfer from {State} to {next}.");State=next;UpdatedAt=DateTimeOffset.UtcNow;}
}

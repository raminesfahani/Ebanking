using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Statement.Domain;

public sealed class StatementLine : AggregateRoot {public Guid AccountId {get;private set;}public Guid JournalEntryId {get;private set;}public DateTimeOffset BookingDate {get;private set;}public string Description {get;private set;}="";public decimal Debit {get;private set;}public decimal Credit {get;private set;}public decimal Balance {get;private set;}public string Currency {get;private set;}="";
 private StatementLine(){}public StatementLine(Guid accountId,Guid journalId,string description,decimal debit,decimal credit,decimal balance,string currency){if(debit<0||credit<0||(debit==0&&credit==0))throw new DomainException("Invalid statement line.");AccountId=accountId;JournalEntryId=journalId;Description=description;Debit=debit;Credit=credit;Balance=balance;Currency=currency;BookingDate=DateTimeOffset.UtcNow;}
}

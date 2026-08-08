using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Account.Domain;

public enum AccountType { Current, Savings, Deposit }
public sealed class BankAccount : AggregateRoot {
 public Guid CustomerId {get;private set;} public string Iban {get;private set;}=""; public string Currency {get;private set;}="IRR"; public AccountType Type {get;private set;} public decimal ProjectedBalance {get;private set;} public bool IsClosed {get;private set;}
 private BankAccount(){} public BankAccount(Guid customerId,AccountType type,string currency,string? iban=null){CustomerId=customerId;Type=type;Currency=currency.ToUpperInvariant();Iban=iban is null?Ebanking.SharedKernel.ValueObjects.Iban.GenerateIranian($"{Random.Shared.NextInt64(0,999999999999999999):000000000000000000}{Random.Shared.Next(0,10000):0000}").Value:Ebanking.SharedKernel.ValueObjects.Iban.Create(iban).Value;}
 public void Project(decimal delta){if(IsClosed)throw new DomainException("Account is closed.");ProjectedBalance+=delta;UpdatedAt=DateTimeOffset.UtcNow;} public void Close(){if(ProjectedBalance!=0)throw new DomainException("Only zero-balance accounts can close.");IsClosed=true;}
}

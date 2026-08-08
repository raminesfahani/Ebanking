using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Card.Domain;

public enum CardStatus { Active, Blocked }
public sealed class BankCard : AggregateRoot {public Guid AccountId {get;private set;}public string MaskedPan {get;private set;}="";public CardStatus Status {get;private set;}
 private BankCard(){} public BankCard(Guid accountId){AccountId=accountId;var pan="603799"+Random.Shared.NextInt64(0,9999999999).ToString("0000000000");MaskedPan=pan[..6]+"******"+pan[^4..];Status=CardStatus.Active;}public void Block()=>Status=CardStatus.Blocked;public void Unblock()=>Status=CardStatus.Active;
}

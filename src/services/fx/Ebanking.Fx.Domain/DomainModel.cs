using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Fx.Domain;

public sealed class FxRate : AggregateRoot {public string BaseCurrency {get;private set;}="";public string QuoteCurrency {get;private set;}="";public decimal Rate {get;private set;}public DateTimeOffset EffectiveAt {get;private set;}
 private FxRate(){}public FxRate(string from,string to,decimal rate){if(rate<=0||from.Length!=3||to.Length!=3)throw new DomainException("Invalid FX rate.");BaseCurrency=from.ToUpperInvariant();QuoteCurrency=to.ToUpperInvariant();Rate=rate;EffectiveAt=DateTimeOffset.UtcNow;}public decimal Convert(decimal amount)=>decimal.Round(amount*Rate,4);
}

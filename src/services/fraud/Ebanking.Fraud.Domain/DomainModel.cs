using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Fraud.Domain;

public enum RiskDecision { Approve, Review, Reject }
public sealed class RiskAssessment : AggregateRoot {public Guid TransferId {get;private set;}public decimal Amount {get;private set;}public int Score {get;private set;}public RiskDecision Decision {get;private set;}
 private RiskAssessment(){}public RiskAssessment(Guid transferId,decimal amount){TransferId=transferId;Amount=amount;Score=amount>=100000?90:amount>=10000?55:10;Decision=Score>=80?RiskDecision.Reject:Score>=50?RiskDecision.Review:RiskDecision.Approve;}
}

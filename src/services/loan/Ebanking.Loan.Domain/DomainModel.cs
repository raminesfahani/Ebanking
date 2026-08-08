using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Loan.Domain;

public enum LoanStatus { Applied, Approved, Disbursed, Rejected, Repaid }
public sealed class LoanApplication : AggregateRoot {public Guid CustomerId {get;private set;}public decimal Principal {get;private set;}public decimal AnnualRate {get;private set;}public int TermMonths {get;private set;}public LoanStatus Status {get;private set;}public decimal InstallmentAmount {get;private set;}
 private LoanApplication(){}public LoanApplication(Guid customerId,decimal principal,decimal rate,int months){if(principal<=0||rate<0||months<=0)throw new DomainException("Invalid loan terms.");CustomerId=customerId;Principal=principal;AnnualRate=rate;TermMonths=months;Status=LoanStatus.Applied;InstallmentAmount=decimal.Round((principal*(1+rate/100))/months,2);}
 public void Approve(){if(Status!=LoanStatus.Applied)throw new DomainException("Only applied loans can be approved.");Status=LoanStatus.Approved;}public void Reject(){if(Status!=LoanStatus.Applied)throw new DomainException("Only applied loans can be rejected.");Status=LoanStatus.Rejected;}public void Disburse(){if(Status!=LoanStatus.Approved)throw new DomainException("Loan must be approved.");Status=LoanStatus.Disbursed;}
}

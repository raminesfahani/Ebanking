using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Customer.Domain;

public enum KycStatus { Pending, Verified, Rejected }
public sealed class CustomerProfile : AggregateRoot {
 public Guid UserId { get; private set; } public string FullName { get; private set; } = ""; public string NationalId { get; private set; } = ""; public KycStatus KycStatus { get; private set; }
 private CustomerProfile() {} public CustomerProfile(Guid userId,string fullName,string nationalId) { if(string.IsNullOrWhiteSpace(fullName)||string.IsNullOrWhiteSpace(nationalId)) throw new DomainException("Name and national id are required."); UserId=userId;FullName=fullName;NationalId=nationalId;KycStatus=KycStatus.Pending; }
 public void SetKyc(KycStatus status){KycStatus=status;UpdatedAt=DateTimeOffset.UtcNow;}
}

using Ebanking.SharedKernel.Primitives;using Ebanking.SharedKernel.Exceptions;namespace Ebanking.Identity.Domain;
public static class BankRoles { public static readonly string[] All=["Customer","Teller","BackOffice","Compliance","Admin"]; }
public sealed class UserProfile : AggregateRoot {public string Email{get;private set;}="";public bool MfaEnabled{get;private set;}private UserProfile(){}public UserProfile(string email){if(string.IsNullOrWhiteSpace(email))throw new DomainException("Email required.");Email=email;}public void EnableMfa()=>MfaEnabled=true;}

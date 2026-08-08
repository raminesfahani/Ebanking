using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Notification.Domain;

public enum NotificationStatus { Queued, Sent, Failed }
public sealed class NotificationMessage : AggregateRoot {public string Recipient {get;private set;}="";public string Subject {get;private set;}="";public string Body {get;private set;}="";public NotificationStatus Status {get;private set;}
 private NotificationMessage(){}public NotificationMessage(string recipient,string subject,string body){if(string.IsNullOrWhiteSpace(recipient)||string.IsNullOrWhiteSpace(body))throw new DomainException("Recipient and body are required.");Recipient=recipient;Subject=subject;Body=body;Status=NotificationStatus.Queued;}public void MarkSent()=>Status=NotificationStatus.Sent;
}

using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Audit.Domain;

public sealed class AuditRecord : AggregateRoot {public string Actor {get;private set;}="";public string Action {get;private set;}="";public string Resource {get;private set;}="";public string Data {get;private set;}="";public string PreviousHash {get;private set;}="";public string Hash {get;private set;}="";
 private AuditRecord(){}public AuditRecord(string actor,string action,string resource,string data,string previousHash){Actor=actor;Action=action;Resource=resource;Data=data;PreviousHash=previousHash;Hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{actor}|{action}|{resource}|{data}|{previousHash}|{CreatedAt:O}"))); }
}

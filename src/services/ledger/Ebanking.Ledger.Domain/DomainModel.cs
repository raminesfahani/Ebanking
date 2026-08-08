using Ebanking.SharedKernel.Primitives;
using Ebanking.SharedKernel.Exceptions;
namespace Ebanking.Ledger.Domain;

public enum EntrySide { Debit, Credit }
public sealed class JournalLine : Entity { public string AccountId {get;private set;}=""; public EntrySide Side {get;private set;} public decimal Amount {get;private set;} public string Currency {get;private set;}=""; private JournalLine(){} public JournalLine(string accountId,EntrySide side,decimal amount,string currency){if(amount<=0)throw new DomainException("Line amount must be positive.");AccountId=accountId;Side=side;Amount=amount;Currency=currency.ToUpperInvariant();} }
public sealed class JournalEntry : AggregateRoot { private readonly List<JournalLine> _lines=[]; public IReadOnlyCollection<JournalLine> Lines=>_lines; public string Reference {get;private set;}=""; public bool Posted {get;private set;} public DateTimeOffset? PostedAt {get;private set;}
 private JournalEntry(){} public JournalEntry(string reference,IEnumerable<JournalLine> lines){Reference=reference;_lines.AddRange(lines);ValidateBalanced();}
 public void Post(){ValidateBalanced();if(Posted)throw new DomainException("Journal entry already posted.");Posted=true;PostedAt=DateTimeOffset.UtcNow;}
 private void ValidateBalanced(){if(_lines.Count<2)throw new DomainException("At least two journal lines are required.");foreach(var g in _lines.GroupBy(x=>x.Currency)){var debit=g.Where(x=>x.Side==EntrySide.Debit).Sum(x=>x.Amount);var credit=g.Where(x=>x.Side==EntrySide.Credit).Sum(x=>x.Amount);if(debit!=credit)throw new DomainException($"Journal entry is not balanced for {g.Key}.");}}
}

extern alias AccountApi;
extern alias LedgerApi;
extern alias PaymentApi;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ebanking.Account.Infrastructure;
using Ebanking.Ledger.Infrastructure;
using Ebanking.Payment.Infrastructure;
using Ebanking.Testing;

namespace Ebanking.CoreFlows.Integration.Tests;

[Collection(PostgresCollection.Name)]
public sealed class AccountLedgerPaymentTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly PostgresFixture _postgres;

    public AccountLedgerPaymentTests(PostgresFixture postgres) => _postgres = postgres;

    [Fact]
    public async Task Account_open_persists_and_returns_iban()
    {
        SkipIfNoDocker();
        var cs = await _postgres.CreateDatabaseAsync($"account_{Guid.NewGuid():N}");
        await using var factory = new TestApiFactory<AccountApi::Program>(cs);
        await factory.EnsureDatabaseCreatedAsync<AccountDbContext>();
        var client = factory.CreateClient().WithBearer(JwtTestToken.Create(roles: "Customer"));
        var customerId = Guid.NewGuid();

        var create = await client.PostAsJsonAsync("/accounts", new
        {
            customerId,
            type = 0,
            currency = "IRR",
            iban = (string?)null
        });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var account = await create.Content.ReadFromJsonAsync<AccountDto>(JsonOptions);
        Assert.NotNull(account);
        Assert.Equal(customerId, account.CustomerId);
        Assert.StartsWith("IR", account.Iban);
        Assert.Equal(26, account.Iban.Length); // IR + 2 check + 22 BBAN

        var get = await client.GetAsync($"/accounts/{account.Id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
    }

    [Fact]
    public async Task Ledger_posts_balanced_entry_and_reports_balance()
    {
        SkipIfNoDocker();
        var cs = await _postgres.CreateDatabaseAsync($"ledger_{Guid.NewGuid():N}");
        await using var factory = new TestApiFactory<LedgerApi::Program>(cs);
        await factory.EnsureDatabaseCreatedAsync<LedgerDbContext>();
        var client = factory.CreateClient().WithBearer(JwtTestToken.Create(roles: "Admin"));

        var post = await client.PostAsJsonAsync("/ledger", new
        {
            reference = "DEP-1",
            lines = new[]
            {
                new { accountId = "cash", side = 0, amount = 1000m, currency = "USD" },
                new { accountId = "customer-1", side = 1, amount = 1000m, currency = "USD" }
            }
        });

        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        var balances = await client.GetFromJsonAsync<List<BalanceDto>>("/ledger/balances/customer-1", JsonOptions);
        Assert.NotNull(balances);
        var usd = Assert.Single(balances, b => b.Key == "USD");
        Assert.Equal(1000m, usd.Balance);
    }

    [Fact]
    public async Task Ledger_rejects_unbalanced_entry()
    {
        SkipIfNoDocker();
        var cs = await _postgres.CreateDatabaseAsync($"ledger_{Guid.NewGuid():N}");
        await using var factory = new TestApiFactory<LedgerApi::Program>(cs);
        await factory.EnsureDatabaseCreatedAsync<LedgerDbContext>();
        var client = factory.CreateClient().WithBearer(JwtTestToken.Create(roles: "Admin"));

        var response = await client.PostAsJsonAsync("/ledger", new
        {
            reference = "BAD",
            lines = new[]
            {
                new { accountId = "a", side = 0, amount = 10m, currency = "USD" },
                new { accountId = "b", side = 1, amount = 9m, currency = "USD" }
            }
        });

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Payment_saga_advances_to_completed()
    {
        SkipIfNoDocker();
        var cs = await _postgres.CreateDatabaseAsync($"payment_{Guid.NewGuid():N}");
        await using var factory = new TestApiFactory<PaymentApi::Program>(cs);
        await factory.EnsureDatabaseCreatedAsync<PaymentDbContext>();
        var client = factory.CreateClient().WithBearer(JwtTestToken.Create(roles: "Customer"));

        var create = await client.PostAsJsonAsync("/payments", new
        {
            source = "ACC-A",
            destination = "ACC-B",
            amount = 250m,
            currency = "USD",
            rail = 0
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var payment = await create.Content.ReadFromJsonAsync<PaymentDto>(JsonOptions);
        Assert.NotNull(payment);
        Assert.Equal(0, payment.State);

        for (var i = 0; i < 4; i++)
        {
            var advance = await client.PostAsync($"/payments/{payment.Id}/advance", null);
            Assert.Equal(HttpStatusCode.OK, advance.StatusCode);
            payment = await advance.Content.ReadFromJsonAsync<PaymentDto>(JsonOptions);
            Assert.NotNull(payment);
        }

        Assert.Equal(4, payment!.State);
    }

    [Fact]
    public async Task End_to_end_deposit_transfer_and_ledger_balances()
    {
        SkipIfNoDocker();

        var accountCs = await _postgres.CreateDatabaseAsync($"flow_account_{Guid.NewGuid():N}");
        var ledgerCs = await _postgres.CreateDatabaseAsync($"flow_ledger_{Guid.NewGuid():N}");
        var paymentCs = await _postgres.CreateDatabaseAsync($"flow_payment_{Guid.NewGuid():N}");

        await using var accountFactory = new TestApiFactory<AccountApi::Program>(accountCs);
        await using var ledgerFactory = new TestApiFactory<LedgerApi::Program>(ledgerCs);
        await using var paymentFactory = new TestApiFactory<PaymentApi::Program>(paymentCs);

        await accountFactory.EnsureDatabaseCreatedAsync<AccountDbContext>();
        await ledgerFactory.EnsureDatabaseCreatedAsync<LedgerDbContext>();
        await paymentFactory.EnsureDatabaseCreatedAsync<PaymentDbContext>();

        var token = JwtTestToken.Create(roles: "Customer");
        var accounts = accountFactory.CreateClient().WithBearer(token);
        var ledger = ledgerFactory.CreateClient().WithBearer(token);
        var payments = paymentFactory.CreateClient().WithBearer(token);

        var sourceCreate = await accounts.PostAsJsonAsync("/accounts", new { customerId = Guid.NewGuid(), type = 0, currency = "USD", iban = (string?)null });
        var destCreate = await accounts.PostAsJsonAsync("/accounts", new { customerId = Guid.NewGuid(), type = 0, currency = "USD", iban = (string?)null });
        Assert.Equal(HttpStatusCode.Created, sourceCreate.StatusCode);
        Assert.Equal(HttpStatusCode.Created, destCreate.StatusCode);
        var source = (await sourceCreate.Content.ReadFromJsonAsync<AccountDto>(JsonOptions))!;
        var dest = (await destCreate.Content.ReadFromJsonAsync<AccountDto>(JsonOptions))!;

        var deposit = await ledger.PostAsJsonAsync("/ledger", new
        {
            reference = $"DEP-{source.Id}",
            lines = new[]
            {
                new { accountId = "cash", side = 0, amount = 500m, currency = "USD" },
                new { accountId = source.Id.ToString(), side = 1, amount = 500m, currency = "USD" }
            }
        });
        Assert.Equal(HttpStatusCode.Created, deposit.StatusCode);

        var project = await accounts.PostAsync($"/accounts/{source.Id}/project?delta=500", null);
        Assert.Equal(HttpStatusCode.OK, project.StatusCode);

        var transferCreate = await payments.PostAsJsonAsync("/payments", new
        {
            source = source.Id.ToString(),
            destination = dest.Id.ToString(),
            amount = 125m,
            currency = "USD",
            rail = 0
        });
        Assert.Equal(HttpStatusCode.Created, transferCreate.StatusCode);
        var transfer = (await transferCreate.Content.ReadFromJsonAsync<PaymentDto>(JsonOptions))!;

        for (var i = 0; i < 4; i++)
        {
            var advance = await payments.PostAsync($"/payments/{transfer.Id}/advance", null);
            Assert.True(advance.IsSuccessStatusCode, await advance.Content.ReadAsStringAsync());
        }

        var journal = await ledger.PostAsJsonAsync("/ledger", new
        {
            reference = $"TRF-{transfer.Id}",
            lines = new[]
            {
                new { accountId = source.Id.ToString(), side = 0, amount = 125m, currency = "USD" },
                new { accountId = dest.Id.ToString(), side = 1, amount = 125m, currency = "USD" }
            }
        });
        Assert.Equal(HttpStatusCode.Created, journal.StatusCode);

        await accounts.PostAsync($"/accounts/{source.Id}/project?delta=-125", null);
        await accounts.PostAsync($"/accounts/{dest.Id}/project?delta=125", null);

        var sourceBal = await ledger.GetFromJsonAsync<List<BalanceDto>>($"/ledger/balances/{source.Id}", JsonOptions);
        var destBal = await ledger.GetFromJsonAsync<List<BalanceDto>>($"/ledger/balances/{dest.Id}", JsonOptions);
        Assert.Equal(375m, Assert.Single(sourceBal!, b => b.Key == "USD").Balance);
        Assert.Equal(125m, Assert.Single(destBal!, b => b.Key == "USD").Balance);

        var sourceAccount = await accounts.GetFromJsonAsync<AccountDto>($"/accounts/{source.Id}", JsonOptions);
        var destAccount = await accounts.GetFromJsonAsync<AccountDto>($"/accounts/{dest.Id}", JsonOptions);
        Assert.Equal(375m, sourceAccount!.ProjectedBalance);
        Assert.Equal(125m, destAccount!.ProjectedBalance);

        var finalPayment = await payments.GetFromJsonAsync<PaymentDto>($"/payments/{transfer.Id}", JsonOptions);
        Assert.Equal(4, finalPayment!.State);
    }

    private void SkipIfNoDocker()
    {
        if (!_postgres.IsAvailable)
            Assert.Fail($"PostgreSQL Testcontainers unavailable: {_postgres.UnavailableReason}. Start Docker Desktop and re-run.");
    }

    private sealed record AccountDto(Guid Id, Guid CustomerId, string Iban, string Currency, decimal ProjectedBalance);
    private sealed record BalanceDto(string Key, decimal Balance);
    private sealed record PaymentDto(Guid Id, int State, decimal Amount, string Currency);
}

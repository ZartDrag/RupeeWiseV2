using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Repository;
using RupeeWise.Server.Tests.Support;
using System.Net;
using System.Net.Http.Json;

namespace RupeeWise.Server.Tests
{
    [Collection("database")]
    public sealed class MultiUserIsolationTests : IAsyncLifetime
    {
        private readonly RupeeWiseApiFactory _factory;

        public MultiUserIsolationTests(RupeeWiseApiFactory factory)
        {
            _factory = factory;
        }

        public Task InitializeAsync() => _factory.DeleteTestUsersAsync();

        public Task DisposeAsync() => _factory.DeleteTestUsersAsync();

        [Fact]
        public async Task Authenticated_user_can_read_payment_methods()
        {
            var response = await _factory.CreateClientFor(TestUsers.A).GetAsync("/api/Expense/GetPaymentMethods");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("Card", body);
        }

        [Fact]
        public async Task Anonymous_request_is_unauthorized()
        {
            var response = await _factory.CreateClient().GetAsync("/api/Expense/GetPaymentMethods");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Users_cannot_see_each_others_records()
        {
            var userA = _factory.CreateClientFor(TestUsers.A);
            var userB = _factory.CreateClientFor(TestUsers.B);

            await PostOk(userA, "/api/Bank/AddUpdateBankInfo", new { accountNumber = "phase2-a-acct", bankName = "phase2-a-bank", balance = 200 });
            await PostOk(userA, "/api/Card/AddUpdateCardInfo", new { cardNumber = "4111111111110001", name = "phase2-a-card", limit = 1000, billingCycle = 1, availableLimit = 1000 });
            await PostOk(userA, "/api/Cash/AddCashInfo", new { amount = 40 });
            await PostOk(userA, "/api/ExpenseGroup/AddUpdateExpenseGroup", new { name = "phase2-a-group", limit = 100, category = "Essential" });

            var bankId = await SourceId(userA, paymentMethod: 2, "phase2-a-bank");
            var groupId = await GroupId(userA, "phase2-a-group");
            await PostOk(userA, "/api/Expense/AddExpenseInfo", new
            {
                name = "phase2-a-expense",
                amount = 20,
                date = "2026-12-19",
                expenseAction = 2,
                paymentMethod = 2,
                paymentId = bankId,
                expenseGroupId = groupId
            });

            Assert.Single(await GetList<BankInfo>(userA, "/api/Bank/GetAllBanksInfo"));
            Assert.Single(await GetList<CardInfo>(userA, "/api/Card/GetAllCardsInfo"));
            Assert.Single(await GetList<CashInfo>(userA, "/api/Cash/GetCashInfo"));
            Assert.Single(await GetList<ExpenseGroupInfo>(userA, "/api/ExpenseGroup/GetAllExpenseGroups"));
            Assert.Single(await GetList<ExpenseResponse>(userA, "/api/Expense/GetAllExpensesInfo"));
            Assert.Single(await GetList<ExpenseResponse>(userA, "/api/Expense/GetBankExpensesInfo"));

            var bank = await GetOk<BankInfo>(userA, "/api/Bank/GetBankInfo?accountNumber=phase2-a-acct");
            Assert.Equal(180, bank.Balance);

            Assert.Empty(await GetList<BankInfo>(userB, "/api/Bank/GetAllBanksInfo"));
            Assert.Empty(await GetList<CardInfo>(userB, "/api/Card/GetAllCardsInfo"));
            Assert.Empty(await GetList<CashInfo>(userB, "/api/Cash/GetCashInfo"));
            Assert.Empty(await GetList<ExpenseGroupInfo>(userB, "/api/ExpenseGroup/GetAllExpenseGroups"));
            Assert.Empty(await GetList<ExpenseResponse>(userB, "/api/Expense/GetAllExpensesInfo"));
            Assert.Empty(await GetList<ExpenseResponse>(userB, "/api/Expense/GetCardExpensesInfo"));
            Assert.Empty(await GetList<ExpenseResponse>(userB, "/api/Expense/GetCashExpensesInfo"));

            var bankSources = await GetOk<Dictionary<string, string>>(userB, "/api/Expense/GetPaymentSources?paymentMethod=2");
            var cardSources = await GetOk<Dictionary<string, string>>(userB, "/api/Expense/GetPaymentSources?paymentMethod=1");
            Assert.DoesNotContain(bankId.ToString(), bankSources.Keys);
            Assert.Empty(cardSources);

            var hiddenBank = await userB.GetAsync("/api/Bank/GetBankInfo?accountNumber=phase2-a-acct");
            Assert.Equal(HttpStatusCode.BadRequest, hiddenBank.StatusCode);
            var deleted = await userB.DeleteAsync("/api/Bank/DeleteBankInfo?accountNumber=phase2-a-acct");
            Assert.Equal(HttpStatusCode.BadRequest, deleted.StatusCode);
            Assert.Single(await GetList<BankInfo>(userA, "/api/Bank/GetAllBanksInfo"));
        }

        [Fact]
        public async Task Cross_user_payment_and_group_references_are_rejected()
        {
            var userA = _factory.CreateClientFor(TestUsers.A);
            var userB = _factory.CreateClientFor(TestUsers.B);

            await PostOk(userA, "/api/Bank/AddUpdateBankInfo", new { accountNumber = "phase2-a-acct", bankName = "phase2-a-bank", balance = 200 });
            await PostOk(userA, "/api/ExpenseGroup/AddUpdateExpenseGroup", new { name = "phase2-a-group", limit = 100, category = "Essential" });
            var bankId = await SourceId(userA, paymentMethod: 2, "phase2-a-bank");
            var groupId = await GroupId(userA, "phase2-a-group");

            var stolen = await userB.PostAsJsonAsync("/api/Expense/AddExpenseInfo", new
            {
                name = "stolen",
                amount = 40,
                date = "2026-12-19",
                expenseAction = 2,
                paymentMethod = 2,
                paymentId = bankId,
                expenseGroupId = groupId
            });
            Assert.Equal(HttpStatusCode.BadRequest, stolen.StatusCode);

            var bank = await GetOk<BankInfo>(userA, "/api/Bank/GetBankInfo?accountNumber=phase2-a-acct");
            Assert.Equal(200, bank.Balance);
            Assert.Empty(await GetList<ExpenseResponse>(userA, "/api/Expense/GetAllExpensesInfo"));

            await PostOk(userB, "/api/Bank/AddUpdateBankInfo", new { accountNumber = "phase2-b-acct", bankName = "phase2-b-bank", balance = 80 });
            await PostOk(userB, "/api/ExpenseGroup/AddUpdateExpenseGroup", new { name = "phase2-b-group", limit = 50, category = "Essential" });
            var ownBankId = await SourceId(userB, paymentMethod: 2, "phase2-b-bank");
            var foreignGroup = await userB.PostAsJsonAsync("/api/Expense/AddExpenseInfo", new
            {
                name = "foreign-group",
                amount = 15,
                date = "2026-12-19",
                expenseAction = 2,
                paymentMethod = 2,
                paymentId = ownBankId,
                expenseGroupId = groupId
            });
            Assert.Equal(HttpStatusCode.BadRequest, foreignGroup.StatusCode);

            var ownBank = await GetOk<BankInfo>(userB, "/api/Bank/GetBankInfo?accountNumber=phase2-b-acct");
            Assert.Equal(80, ownBank.Balance);
            Assert.Empty(await GetList<ExpenseResponse>(userB, "/api/Expense/GetAllExpensesInfo"));
        }

        [Fact]
        public async Task Bootstrap_seeds_three_groups_once_per_user()
        {
            var userA = _factory.CreateClientFor(TestUsers.A);
            var userB = _factory.CreateClientFor(TestUsers.B);

            await PostOk(userA, "/api/bootstrap", new { });
            var first = await GetList<ExpenseGroupInfo>(userA, "/api/ExpenseGroup/GetAllExpenseGroups");
            Assert.Equal(3, first.Count);
            Assert.Contains(first, group => group.Name == "Grocery" && group.Limit == 1000 && group.Category == "Essential");
            Assert.Contains(first, group => group.Name == "Eat Out" && group.Limit == 4000 && group.Category == "Essential");
            Assert.Contains(first, group => group.Name == "Entertainment" && group.Limit == 3000 && group.Category == "Non Essential");
            Assert.Equal(1, await OnboardingCount(TestUsers.A));

            await PostOk(userA, "/api/bootstrap", new { });
            Assert.Equal(3, (await GetList<ExpenseGroupInfo>(userA, "/api/ExpenseGroup/GetAllExpenseGroups")).Count);

            Assert.Empty(await GetList<ExpenseGroupInfo>(userB, "/api/ExpenseGroup/GetAllExpenseGroups"));
            await PostOk(userB, "/api/bootstrap", new { });
            Assert.Equal(3, (await GetList<ExpenseGroupInfo>(userB, "/api/ExpenseGroup/GetAllExpenseGroups")).Count);
            Assert.Equal(3, (await GetList<ExpenseGroupInfo>(userA, "/api/ExpenseGroup/GetAllExpenseGroups")).Count);

            var deleted = await userA.DeleteAsync("/api/ExpenseGroup/DeleteExpenseGroupInfo?expenseGroupName=Entertainment");
            Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
            await PostOk(userA, "/api/ExpenseGroup/AddDefaultExpenseGroups", new { });

            var after = await GetList<ExpenseGroupInfo>(userA, "/api/ExpenseGroup/GetAllExpenseGroups");
            Assert.Equal(2, after.Count);
            Assert.DoesNotContain(after, group => group.Name == "Entertainment");
            Assert.Contains((await GetList<ExpenseGroupInfo>(userB, "/api/ExpenseGroup/GetAllExpenseGroups")), group => group.Name == "Entertainment");
            Assert.Equal(1, await OnboardingCount(TestUsers.A));
        }

        [Fact]
        public async Task Deleting_an_expense_reverses_the_balance_in_one_transaction()
        {
            var userA = _factory.CreateClientFor(TestUsers.A);
            await PostOk(userA, "/api/Bank/AddUpdateBankInfo", new { accountNumber = "phase2-a-acct", bankName = "phase2-a-bank", balance = 200 });
            await PostOk(userA, "/api/ExpenseGroup/AddUpdateExpenseGroup", new { name = "phase2-a-group", limit = 100, category = "Essential" });
            var bankId = await SourceId(userA, paymentMethod: 2, "phase2-a-bank");
            var groupId = await GroupId(userA, "phase2-a-group");
            var created = await userA.PostAsJsonAsync("/api/Expense/AddExpenseInfo", new
            {
                name = "phase2-a-expense",
                amount = 20,
                date = "2026-12-19",
                expenseAction = 2,
                paymentMethod = 2,
                paymentId = bankId,
                expenseGroupId = groupId
            });
            await AssertOk(created);
            var expenseId = await created.Content.ReadFromJsonAsync<int>();

            var deleted = await userA.DeleteAsync($"/api/Expense/DeleteExpenseInfo?expenseId={expenseId}&updateAmount=true");
            await AssertOk(deleted);

            var bank = await GetOk<BankInfo>(userA, "/api/Bank/GetBankInfo?accountNumber=phase2-a-acct");
            Assert.Equal(200, bank.Balance);
            Assert.Empty(await GetList<ExpenseResponse>(userA, "/api/Expense/GetAllExpensesInfo"));
        }

        [Fact]
        public async Task Stale_balance_save_is_a_conflict()
        {
            var client = _factory.CreateClientFor(TestUsers.A);
            await PostOk(client, "/api/Bank/AddUpdateBankInfo", new { accountNumber = "phase2-stale", bankName = "phase2-stale-bank", balance = 100 });

            await using var scope1 = _factory.Services.CreateAsyncScope();
            await using var scope2 = _factory.Services.CreateAsyncScope();
            RupeeWiseApiFactory.SetUser(scope1.ServiceProvider, TestUsers.A);
            var db1 = scope1.ServiceProvider.GetRequiredService<RupeeWiseDbContext>();
            var db2 = scope2.ServiceProvider.GetRequiredService<RupeeWiseDbContext>();
            var bank1 = await db1.BankMasters.SingleAsync();
            var bank2 = await db2.BankMasters.SingleAsync();
            bank1.Balance += 10;
            bank2.Balance += 25;
            await db1.SaveChangesAsync();

            var repository = scope2.ServiceProvider.GetRequiredService<IRepository>();
            var error = await Assert.ThrowsAsync<RupeeWiseException>(() => repository.SaveAsync());
            Assert.Equal(HttpStatusCode.Conflict, error.StatusCode);

            await using var check = _factory.Services.CreateAsyncScope();
            RupeeWiseApiFactory.SetUser(check.ServiceProvider, TestUsers.A);
            var database = check.ServiceProvider.GetRequiredService<RupeeWiseDbContext>();
            var balance = await database.BankMasters.Select(bank => bank.Balance).SingleAsync();
            Assert.Equal(110, balance);
        }

        [Fact(Timeout = 20000)]
        public async Task Concurrent_deposits_keep_the_committed_balance_and_return_conflict()
        {
            var firstClient = _factory.CreateClientFor(TestUsers.A);
            var secondClient = _factory.CreateClientFor(TestUsers.A);
            await PostOk(firstClient, "/api/Bank/AddUpdateBankInfo", new { accountNumber = "phase2-race", bankName = "phase2-race-bank", balance = 100 });

            var interceptor = new HoldFirstBankUpdateInterceptor();
            TestCommandInterceptor.Current = interceptor;
            try
            {
                var first = firstClient.PostAsJsonAsync("/api/Bank/DepositBankAmount", new { accountNumber = "phase2-race", amount = 10 });
                var started = await Task.WhenAny(interceptor.Started, Task.Delay(TimeSpan.FromSeconds(10)));
                Assert.Same(interceptor.Started, started);

                var second = await secondClient.PostAsJsonAsync("/api/Bank/DepositBankAmount", new { accountNumber = "phase2-race", amount = 25 });
                interceptor.Release();
                var firstResponse = await first;

                var statuses = new[] { firstResponse.StatusCode, second.StatusCode };
                Assert.Contains(HttpStatusCode.OK, statuses);
                Assert.Contains(HttpStatusCode.Conflict, statuses);

                var bank = await GetOk<BankInfo>(firstClient, "/api/Bank/GetBankInfo?accountNumber=phase2-race");
                Assert.Equal(125, bank.Balance);
            }
            finally
            {
                interceptor.Release();
                TestCommandInterceptor.Current = null;
            }
        }

        private async Task<int> OnboardingCount(Guid userId)
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            RupeeWiseApiFactory.SetUser(scope.ServiceProvider, userId);
            var database = scope.ServiceProvider.GetRequiredService<RupeeWiseDbContext>();
            return await database.UserOnboardings.CountAsync();
        }

        private static async Task<int> SourceId(HttpClient client, int paymentMethod, string name)
        {
            var sources = await GetOk<Dictionary<string, string>>(client, $"/api/Expense/GetPaymentSources?paymentMethod={paymentMethod}");
            return int.Parse(sources.Single(pair => pair.Value == name).Key);
        }

        private static async Task<int> GroupId(HttpClient client, string name)
        {
            var groups = await GetOk<Dictionary<string, string>>(client, "/api/ExpenseGroup/GetExpenseCategories");
            return int.Parse(groups.Single(pair => pair.Value == name).Key);
        }

        private static async Task<List<T>> GetList<T>(HttpClient client, string url)
        {
            return await GetOk<List<T>>(client, url) ?? [];
        }

        private static async Task<T> GetOk<T>(HttpClient client, string url)
        {
            var response = await client.GetAsync(url);
            await AssertOk(response);
            var body = await response.Content.ReadFromJsonAsync<T>();
            Assert.NotNull(body);
            return body;
        }

        private static async Task PostOk(HttpClient client, string url, object body)
        {
            var response = await client.PostAsJsonAsync(url, body);
            await AssertOk(response);
        }

        private static async Task AssertOk(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"{(int)response.StatusCode}: {body}");
        }
    }

    [CollectionDefinition("database")]
    public sealed class DatabaseCollection : ICollectionFixture<RupeeWiseApiFactory>
    {
    }
}

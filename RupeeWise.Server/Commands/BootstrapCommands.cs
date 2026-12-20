using Microsoft.EntityFrameworkCore;
using Npgsql;
using RupeeWise.Server.Auth;
using RupeeWise.Server.DAO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class BootstrapCommands(
        IRepository repository,
        IConfiguration configuration,
        ICurrentUserService currentUser,
        ILogger<BootstrapCommands> logger) : IBootstrapCommands
    {
        public async Task BootstrapAsync()
        {
            try
            {
                await repository.ExecuteInTransactionAsync(async () =>
                {
                    if (await repository.HasUserOnboardingAsync())
                    {
                        logger.LogInformation("Bootstrap skipped because the user is already seeded");
                        return;
                    }

                    List<ExpenseGroupMaster> groups = configuration.GetSection("ExpenseGroups").Get<List<ExpenseGroupMaster>>()
                        ?? throw new InvalidOperationException("ExpenseGroups configuration is required.");
                    await repository.InsertExpenseGroupsInfoAsync(groups);
                    await repository.InsertUserOnboardingAsync(new UserOnboarding
                    {
                        UserId = currentUser.UserId,
                        SeededAt = DateTimeOffset.UtcNow
                    });
                    await repository.SaveAsync();
                    logger.LogInformation("Bootstrap seeded default expense groups");
                });
            }
            catch (DbUpdateException exception) when (IsUniqueViolation(exception))
            {
                if (!await repository.HasUserOnboardingAsync())
                {
                    throw;
                }

                logger.LogInformation("Bootstrap skipped after a concurrent seed");
            }
        }

        private static bool IsUniqueViolation(Exception exception)
        {
            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                if (current is PostgresException postgres && postgres.SqlState == PostgresErrorCodes.UniqueViolation)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

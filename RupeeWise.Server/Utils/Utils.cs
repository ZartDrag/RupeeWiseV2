using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using System.Net;

namespace RupeeWise.Server.Utils
{
    public static class Utils
    {
        public static void EnsureNotNull<T>(T obj)
        {
            IEnumerable<string> fields = typeof(T).GetProperties()
                .Where(p => (Nullable.GetUnderlyingType(p.PropertyType) != null || !p.PropertyType.IsValueType) && p.GetValue(obj) == null)
                .Select(p => p.Name);

            if (fields.Any())
            {
                throw new RupeeWiseException(HttpStatusCode.BadRequest, $"The following required fields are null: {string.Join(", ", fields)}");
            }
        }

        public static async Task<IActionResult> ExceptionWrapper<T>(this Controller controller, Func<Task<T>> operation)
        {
            try
            {
                T result = await operation();
                return controller.Ok(result);
            }
            catch (RupeeWiseException ex)
            {
                return controller.StatusCode((int)ex.StatusCode, ex.Message);
            }
            catch (SqliteException ex)
            {
                return controller.StatusCode(500, "An error occured while interacting with the DB. Check logs for details");
            }
            catch (Exception ex)
            {
                 return controller.StatusCode(500, $"Unhandled Exception: {ex.Message}\n{ex.InnerException}");
            }
        }

        public static async Task<IActionResult> ExceptionWrapper(this Controller controller, Func<Task> operation)
        {
            try
            {
                await operation();
                return controller.Ok();
            }
            catch (RupeeWiseException ex)
            {
                return controller.StatusCode((int)ex.StatusCode, ex.Message);
            }
            catch (SqliteException ex)
            {
                return controller.StatusCode(500, "An error occured while interacting with the DB. Check logs for details");
            }
            catch (Exception ex)
            {
                return controller.StatusCode(500, $"Unhandled Exception: {ex.Message}\n{ex.InnerException}");
            }
        }
    }
}

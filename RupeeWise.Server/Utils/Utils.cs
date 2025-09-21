using Microsoft.AspNetCore.Mvc;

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
                throw new InvalidOperationException($"The following required fields are null: {string.Join(", ", fields)}");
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
            catch (Exception ex)
            {
                return controller.StatusCode(500, $"Unhandled Exception: {ex.Message}");
            }
        }
    }
}

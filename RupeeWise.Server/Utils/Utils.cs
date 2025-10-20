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
    }
}

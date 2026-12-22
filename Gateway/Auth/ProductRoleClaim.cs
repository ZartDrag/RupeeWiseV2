using System.Text;
using System.Text.Json;

namespace Gateway.Auth;

public static class ProductRoleClaim
{
    public const string Name = "rupeewise_roles";

    public static IReadOnlySet<string> ReadAccessToken(string accessToken)
    {
        var values = new List<string>();
        try
        {
            var payload = ReadPayload(accessToken);
            if (payload.ValueKind == JsonValueKind.Object
                && payload.TryGetProperty(Name, out var claim))
            {
                Collect(claim, values);
            }
        }
        catch (JsonException)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }
        catch (FormatException)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        return ToRoleSet(values);
    }

    public static bool Allows(IReadOnlySet<string> roles)
    {
        return roles.Contains("user") || roles.Contains("admin");
    }

    private static JsonElement ReadPayload(string accessToken)
    {
        var parts = accessToken.Split('.');
        if (parts.Length < 2)
        {
            throw new FormatException("Access token payload is missing.");
        }

        var json = Encoding.UTF8.GetString(Decode(parts[1]));
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static void Collect(JsonElement claim, List<string> values)
    {
        if (claim.ValueKind == JsonValueKind.String)
        {
            var text = claim.GetString();
            if (!string.IsNullOrEmpty(text))
            {
                values.Add(text);
            }

            return;
        }

        if (claim.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in claim.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var text = item.GetString();
                    if (!string.IsNullOrEmpty(text))
                    {
                        values.Add(text);
                    }
                }
            }
        }
    }

    private static HashSet<string> ToRoleSet(IEnumerable<string> values)
    {
        var roles = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in values)
        {
            if (value is "user" or "admin")
            {
                roles.Add(value);
                continue;
            }

            if (value.Length > 0 && value[0] == '[')
            {
                try
                {
                    var items = JsonSerializer.Deserialize<string[]>(value);
                    if (items is null)
                    {
                        continue;
                    }

                    foreach (var item in items)
                    {
                        if (item is "user" or "admin")
                        {
                            roles.Add(item);
                        }
                    }
                }
                catch (JsonException)
                {
                }
            }
        }

        return roles;
    }

    private static byte[] Decode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2:
                padded += "==";
                break;
            case 3:
                padded += "=";
                break;
        }

        return Convert.FromBase64String(padded);
    }
}

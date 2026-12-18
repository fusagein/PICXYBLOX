namespace PICXYBLOX.Launcher;

/// <summary>
/// Parses official Roblox game links and builds supported launch URIs.
/// Used by the Game Library for one-click access to experiences.
/// </summary>
public static class RobloxLinkParser
{
    /// <summary>Extracts a numeric place ID from an official Roblox games URL or a raw ID.</summary>
    public static bool TryParsePlaceId(string input, out long placeId)
    {
        placeId = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;
        input = input.Trim();

        if (long.TryParse(input, out var direct) && direct > 0)
        {
            placeId = direct;
            return true;
        }

        // https://www.roblox.com/games/1234567890/Optional-Name
        var marker = "/games/";
        var idx = input.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
        {
            var rest = input[(idx + marker.Length)..];
            var idPart = rest.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (idPart is not null && long.TryParse(idPart, out var parsed) && parsed > 0)
            {
                placeId = parsed;
                return true;
            }
        }
        return false;
    }

    /// <summary>Builds the official roblox:// experience URI (supported protocol).</summary>
    public static string BuildExperienceUri(long placeId) => $"roblox://experiences/start?placeId={placeId}";

    /// <summary>Builds the official web page URL for an experience.</summary>
    public static string BuildWebUrl(long placeId) => $"https://www.roblox.com/games/{placeId}";
}

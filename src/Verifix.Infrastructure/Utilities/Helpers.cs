using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Verifix.Infrastructure.Utilities;

public static class SlugHelper
{
    public static string Generate(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        normalized = normalized.Replace('ʻ', ' ').Replace('’', ' ').Replace('\'', ' ');
        var slug = Regex.Replace(normalized, @"[^a-z0-9\s-]", string.Empty);
        slug = Regex.Replace(slug, @"\s+", "-");
        slug = Regex.Replace(slug, @"-+", "-").Trim('-');

        if (string.IsNullOrWhiteSpace(slug))
        {
            slug = "company";
        }

        return $"{slug}-{Guid.NewGuid().ToString("N")[..6]}";
    }
}

public static class GeofenceHelper
{
    public static bool IsWithinCircularZone(
        double latitude,
        double longitude,
        double centerLatitude,
        double centerLongitude,
        double radiusMeters)
    {
        var distance = HaversineDistanceMeters(latitude, longitude, centerLatitude, centerLongitude);
        return distance <= radiusMeters;
    }

    private static double HaversineDistanceMeters(
        double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadius = 6371000;
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return earthRadius * c;
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
}

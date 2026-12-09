using System;

namespace TrafficControlSimulator.Map;

/// Web Mercator math (the projection OpenStreetMap uses).
/// "World" coordinates go from 0 to 1 in both directions:
/// x = 0 is longitude -180, x = 1 is +180; y = 0 is the far north, y = 1 the far south.
public static class TileMath
{
    public const int TileSize = 256;               // OSM tiles are 256x256 pixels
    public const double MaxLatitude = 85.05112878; // where Web Mercator makes the world a perfect square

    public static double LonToX(double longitude) => (longitude + 180.0) / 360.0;

    public static double LatToY(double latitude)
    {
        double clampedLatitude = Math.Clamp(latitude, -MaxLatitude, MaxLatitude);
        double latitudeRadians = clampedLatitude * Math.PI / 180.0;
        double mercator = Math.Log(Math.Tan(latitudeRadians) + 1.0 / Math.Cos(latitudeRadians));
        return (1.0 - mercator / Math.PI) / 2.0;
    }

    public static double XToLon(double x) => x * 360.0 - 180.0;

    public static double YToLat(double y)
    {
        double mercator = Math.PI * (1.0 - 2.0 * y);
        double latitudeRadians = Math.Atan(Math.Sinh(mercator));
        return latitudeRadians * 180.0 / Math.PI;
    }
}
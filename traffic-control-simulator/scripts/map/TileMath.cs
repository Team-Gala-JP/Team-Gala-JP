using System;

namespace TrafficControlSimulator.Map;

/// <summary>
/// Web Mercator math (the projection OpenStreetMap uses).
/// "World" coordinates go from 0 to 1 in both directions:
/// x = 0 is longitude -180, x = 1 is +180; y = 0 is the far north, y = 1 the far south.
/// Doubles, not floats: floats lose precision at street-level zoom.
/// </summary>
public static class TileMath
{
    public const int TileSize = 256;               // OSM tiles are 256x256 pixels
    public const double MaxLatitude = 85.05112878; // where Web Mercator makes the world a perfect square

    public static double LonToX(double lon) => (lon + 180.0) / 360.0;

    public static double LatToY(double lat)
    {
        lat = Math.Clamp(lat, -MaxLatitude, MaxLatitude);
        double rad = lat * Math.PI / 180.0;
        return (1.0 - Math.Log(Math.Tan(rad) + 1.0 / Math.Cos(rad)) / Math.PI) / 2.0;
    }

    public static double XToLon(double x) => x * 360.0 - 180.0;

    public static double YToLat(double y)
    {
        double n = Math.PI * (1.0 - 2.0 * y);
        return Math.Atan(Math.Sinh(n)) * 180.0 / Math.PI;
    }
}
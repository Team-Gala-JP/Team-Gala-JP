namespace TrafficControlSimulator.Map;

/// <summary>
/// Where one OpenStreetMap tile sits in the tile grid.
/// Z = zoom level, X = column (from the left), Y = row (from the top).
/// </summary>
public readonly record struct TilePosition(int Z, int X, int Y);
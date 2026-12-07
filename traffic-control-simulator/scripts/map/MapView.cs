using Godot;
using System;
using System.Collections.Generic;

namespace TrafficControlSimulator.Map;

/// <summary>
/// A scrollable, zoomable OpenStreetMap view.
/// Drag with the left or middle mouse button to pan, scroll the wheel to zoom.
/// </summary>
public partial class MapView : Control
{
    // Fired whenever the map moves or zooms
    [Signal] public delegate void ViewChangedEventHandler();

    // ----- Settings you can change in Godot's Inspector -----

    [Export] public double StartLatitude { get; set; } = 33.4242;   // Tempe, AZ
    [Export] public double StartLongitude { get; set; } = -111.9281;
    [Export] public double StartZoom { get; set; } = 16;
    [Export] public double MinZoom { get; set; } = 3;
    [Export] public double MaxZoom { get; set; } = 19;              // OSM's most zoomed-in level

    // ----- State -----

    private TileCache tileCache;
    private double centerX, centerY;   // map center in world coordinates (0 to 1)
    private double zoom;               // can be fractional, e.g. 16.25
    private bool isDragging;

    public double Zoom => zoom;
    public (double Latitude, double Longitude) Center => (TileMath.YToLat(centerY), TileMath.XToLon(centerX));

    // Width of the whole world in screen pixels at the current zoom
    private double WorldSize => TileMath.TileSize * Math.Pow(2, zoom);

    // ----- Godot lifecycle -----

    public override void _Ready()
    {
        ClipContents = true;                 // don't draw outside this control
        MouseFilter = MouseFilterEnum.Stop;  // this control receives the mouse
        tileCache = new TileCache();
        Resized += OnViewChanged;
        CenterOn(StartLatitude, StartLongitude, StartZoom);
    }

    public override void _ExitTree() => tileCache?.Dispose();

    public override void _Process(double delta)
    {
        if (tileCache.ProcessFinished()) QueueRedraw(); // new tiles arrived, draw them
    }

    // ----- Helpers (used later for JSON positions and selecting a section) -----

    public void CenterOn(double latitude, double longitude, double zoomLevel)
    {
        centerX = TileMath.LonToX(longitude);
        centerY = TileMath.LatToY(latitude);
        zoom = Math.Clamp(zoomLevel, MinZoom, MaxZoom);
        OnViewChanged();
    }

    public (double Latitude, double Longitude) ScreenToLatLon(Vector2 screenPoint)
    {
        double worldSize = WorldSize;
        double worldX = centerX + (screenPoint.X - Size.X / 2) / worldSize;
        double worldY = centerY + (screenPoint.Y - Size.Y / 2) / worldSize;
        return (TileMath.YToLat(worldY), TileMath.XToLon(worldX));
    }

    public Vector2 LatLonToScreen(double latitude, double longitude)
    {
        double worldSize = WorldSize;
        return new Vector2(
            (float)((TileMath.LonToX(longitude) - centerX) * worldSize + Size.X / 2),
            (float)((TileMath.LatToY(latitude) - centerY) * worldSize + Size.Y / 2));
    }

    /// <summary>The latitude/longitude box that's currently on screen.</summary>
    public (double South, double West, double North, double East) GetVisibleBounds()
    {
        var (north, west) = ScreenToLatLon(Vector2.Zero);
        var (south, east) = ScreenToLatLon(Size);
        return (south, west, north, east);
    }

    // ----- Mouse input -----

    public override void _GuiInput(InputEvent inputEvent)
    {
        switch (inputEvent)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } wheelUp:
                ZoomAt(wheelUp.Position, ZoomStep(wheelUp));
                AcceptEvent();
                break;

            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } wheelDown:
                ZoomAt(wheelDown.Position, -ZoomStep(wheelDown));
                AcceptEvent();
                break;

            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Middle } button:
                isDragging = button.Pressed;
                AcceptEvent();
                break;

            case InputEventMouseMotion motion when isDragging:
                Pan(motion.Relative);
                AcceptEvent();
                break;
        }
    }

    // One wheel click has Factor 1; touchpads send smaller fractional scrolls
    private static double ZoomStep(InputEventMouseButton wheel) => 0.25 * (wheel.Factor > 0 ? wheel.Factor : 1);

    private void Pan(Vector2 screenDelta)
    {
        double worldSize = WorldSize;
        centerX -= screenDelta.X / worldSize;
        centerY -= screenDelta.Y / worldSize;
        WrapAndClamp();
        OnViewChanged();
    }

    private void ZoomAt(Vector2 screenPoint, double zoomDelta)
    {
        double newZoom = Math.Clamp(zoom + zoomDelta, MinZoom, MaxZoom);
        if (newZoom == zoom) return;

        // Keep the spot under the mouse in the same place while zooming
        Vector2 offsetFromCenter = screenPoint - Size / 2;
        double pointX = centerX + offsetFromCenter.X / WorldSize;
        double pointY = centerY + offsetFromCenter.Y / WorldSize;
        zoom = newZoom;
        centerX = pointX - offsetFromCenter.X / WorldSize;
        centerY = pointY - offsetFromCenter.Y / WorldSize;
        WrapAndClamp();
        OnViewChanged();
    }

    private void WrapAndClamp()
    {
        centerX -= Math.Floor(centerX);          // wrap around the date line
        centerY = Math.Clamp(centerY, 0.0, 1.0); // can't scroll past the poles
    }

    private void OnViewChanged()
    {
        QueueRedraw();
        EmitSignal(SignalName.ViewChanged);
    }

    // ----- Drawing -----

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.9f, 0.9f, 0.88f)); // background

        int tileZoom = (int)Math.Floor(zoom);      // which zoom level's tiles to use
        int tilesAcross = 1 << tileZoom;           // tiles across the world at that level (2^tileZoom)
        double worldSize = WorldSize;
        float tileSizeOnScreen = (float)(worldSize / tilesAcross); // 256 to 512 pixels

        // World coordinates of the screen's top-left corner
        double left = centerX - Size.X / 2 / worldSize;
        double top = centerY - Size.Y / 2 / worldSize;

        int firstColumn = (int)Math.Floor(left * tilesAcross);
        int lastColumn = (int)Math.Floor((left + Size.X / worldSize) * tilesAcross);
        int firstRow = Math.Max(0, (int)Math.Floor(top * tilesAcross));
        int lastRow = Math.Min(tilesAcross - 1, (int)Math.Floor((top + Size.Y / worldSize) * tilesAcross));

        var onScreen = new HashSet<TilePosition>();
        var missing = new List<TilePosition>();

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                int wrappedColumn = ((column % tilesAcross) + tilesAcross) % tilesAcross; // wrap around the world
                var tilePosition = new TilePosition(tileZoom, wrappedColumn, row);
                var tileRect = new Rect2(
                    (float)((column / (double)tilesAcross - left) * worldSize),
                    (float)((row / (double)tilesAcross - top) * worldSize),
                    tileSizeOnScreen + 0.5f, tileSizeOnScreen + 0.5f); // +0.5 hides hairline gaps
                onScreen.Add(tilePosition);

                if (tileCache.TryGet(tilePosition, out ImageTexture texture))
                {
                    DrawTextureRect(texture, tileRect, false);
                }
                else
                {
                    DrawLowerResFallback(tilePosition, tileRect);
                    missing.Add(tilePosition);
                }
            }
        }

        tileCache.SetWanted(onScreen);                       // first say what's on screen...
        foreach (TilePosition missingPosition in missing)    // ...then ask for what's missing
            tileCache.Request(missingPosition);
    }

    // While a tile downloads, stretch part of a lower-zoom tile we already have so the screen isn't blank
    private void DrawLowerResFallback(TilePosition tilePosition, Rect2 tileRect)
    {
        for (int levelsUp = 1; levelsUp <= 5 && tilePosition.Z - levelsUp >= 0; levelsUp++)
        {
            var parentPosition = new TilePosition(tilePosition.Z - levelsUp, tilePosition.X >> levelsUp, tilePosition.Y >> levelsUp);
            if (!tileCache.TryGet(parentPosition, out ImageTexture parentTexture)) continue;

            int piecesAcross = 1 << levelsUp;   // the parent tile is split into piecesAcross x piecesAcross pieces
            float pieceSize = TileMath.TileSize / (float)piecesAcross;
            var sourceRect = new Rect2(
                (tilePosition.X % piecesAcross) * pieceSize,
                (tilePosition.Y % piecesAcross) * pieceSize,
                pieceSize, pieceSize);
            DrawTextureRectRegion(parentTexture, tileRect, sourceRect);
            return;
        }
    }
}
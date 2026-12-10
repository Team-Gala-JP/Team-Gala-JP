using Godot;
using System;
using System.Collections.Generic;

namespace TrafficControlSimulator.Map;

// A scrollable, zoomable OpenStreetMap view.
// Drag with the left or middle mouse button to pan, scroll the wheel to zoom.
public partial class MapView : Control
{
    // Fired whenever the map moves, zooms or resizes
    [Signal] public delegate void ViewChangedEventHandler();

    // ----- Settings you can change in Godot's Inspector -----

    [Export] public double StartLatitude { get; set; } = 42.2565;   // Oregon Tech, Klamath Falls, OR
    [Export] public double StartLongitude { get; set; } = -121.7855;
    [Export] public double StartZoom { get; set; } = 16;
    [Export] public double MinZoom { get; set; } = 3;
    [Export] public double MaxZoom { get; set; } = 19;              // the Standard layer's most zoomed-in level

    // ----- State -----

    private TileCache tileCache;
    private double centerX;   // map center in world coordinates (0 to 1), from TileMath
    private double centerY;
    private double zoom;      // can be fractional, like 16.25
    private bool isDragging;

    // Read-only views of the state, for other code (like saving to JSON)
    public double Zoom => zoom;
    public (double Latitude, double Longitude) Center => (TileMath.YToLat(centerY), TileMath.XToLon(centerX));
    //New Location getter to save to json file
    public Vector3 Location => new Vector3((float)Center.Latitude, (float)Center.Longitude, (float)zoom);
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

    public override void _Process(double delta)
    {
        if (tileCache.ProcessFinished())
        {
            QueueRedraw(); // new tiles arrived, so draw them
        }
    }

    // Everything that changes the view ends here: redraw, and tell anyone listening
    private void OnViewChanged()
    {
        QueueRedraw();
        EmitSignal(SignalName.ViewChanged);
    }

    // ----- Moving the map, and converting between screen and lat/lon -----

    // Moves the map so this place is in the middle of the control, at this zoom.
    public void CenterOn(double latitude, double longitude, double zoomLevel)
    {
        centerX = TileMath.LonToX(longitude);
        centerY = TileMath.LatToY(latitude);
        zoom = Math.Clamp(zoomLevel, MinZoom, MaxZoom);
        OnViewChanged();
    }

    // What place is under this pixel?
    public (double Latitude, double Longitude) ScreenToLatLon(Vector2 screenPoint)
    {
        double worldSize = WorldSize;
        double worldX = centerX + (screenPoint.X - Size.X / 2) / worldSize;
        double worldY = centerY + (screenPoint.Y - Size.Y / 2) / worldSize;
        return (TileMath.YToLat(worldY), TileMath.XToLon(worldX));
    }

    // Where on screen is this place?
    public Vector2 LatLonToScreen(double latitude, double longitude)
    {
        double worldSize = WorldSize;
        double screenX = (TileMath.LonToX(longitude) - centerX) * worldSize + Size.X / 2;
        double screenY = (TileMath.LatToY(latitude) - centerY) * worldSize + Size.Y / 2;
        return new Vector2((float)screenX, (float)screenY); // only the final, small screen number becomes a float
    }

    // The lat/lon box on screen right now, in OSM's (south, west, north, east) order.
    public (double South, double West, double North, double East) GetVisibleBounds()
    {
        (double north, double west) = ScreenToLatLon(Vector2.Zero);
        (double south, double east) = ScreenToLatLon(Size);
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

    // One wheel click is a quarter zoom level. Touchpads send smaller, fractional scrolls.
    private static double ZoomStep(InputEventMouseButton wheel) => 0.25 * (wheel.Factor > 0 ? wheel.Factor : 1);

    // Moves the map with the mouse, so the spot you grabbed stays under the cursor
    private void Pan(Vector2 screenDelta)
    {
        double worldSize = WorldSize;
        centerX -= screenDelta.X / worldSize;
        centerY -= screenDelta.Y / worldSize;
        WrapAndClamp();
        OnViewChanged();
    }

    // Zooms in or out, keeping the spot under the mouse in the same place
    private void ZoomAt(Vector2 screenPoint, double zoomDelta)
    {
        double newZoom = Math.Clamp(zoom + zoomDelta, MinZoom, MaxZoom);
        if (newZoom == zoom)
        {
            return; // already at the limit
        }

        Vector2 offsetFromCenter = screenPoint - Size / 2;
        double pointX = centerX + offsetFromCenter.X / WorldSize; // world position under the mouse, before zooming
        double pointY = centerY + offsetFromCenter.Y / WorldSize;

        zoom = newZoom; // WorldSize changes here

        centerX = pointX - offsetFromCenter.X / WorldSize; // move the center so that spot is back under the mouse
        centerY = pointY - offsetFromCenter.Y / WorldSize;
        WrapAndClamp();
        OnViewChanged();
    }

    // Keeps the center inside the world: wraps around the date line, stops at the poles
    private void WrapAndClamp()
    {
        centerX -= Math.Floor(centerX);
        centerY = Math.Clamp(centerY, 0.0, 1.0);
    }

    // ----- Drawing -----

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.9f, 0.9f, 0.88f)); // background, shows wherever no tile is drawn

        int tileZoom = (int)Math.Floor(zoom);                      // which zoom level's tiles to use
        int tilesAcross = 1 << tileZoom;                           // tiles across the world at that level
        double worldSize = WorldSize;
        float tileSizeOnScreen = (float)(worldSize / tilesAcross); // 256 to 512 pixels, depending on the fraction

        // World coordinates of the screen's top-left corner
        double left = centerX - Size.X / 2 / worldSize;
        double top = centerY - Size.Y / 2 / worldSize;

        // Which columns and rows of tiles touch the screen
        int firstColumn = (int)Math.Floor(left * tilesAcross);
        int lastColumn = (int)Math.Floor((left + Size.X / worldSize) * tilesAcross);
        int firstRow = Math.Max(0, (int)Math.Floor(top * tilesAcross));
        int lastRow = Math.Min(tilesAcross - 1, (int)Math.Floor((top + Size.Y / worldSize) * tilesAcross));

        HashSet<TilePosition> onScreen = new HashSet<TilePosition>();
        List<TilePosition> missing = new List<TilePosition>();

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                int wrappedColumn = ((column % tilesAcross) + tilesAcross) % tilesAcross; // wrap around the date line
                TilePosition tilePosition = new TilePosition(tileZoom, wrappedColumn, row);
                Rect2 tileRect = new Rect2(
                    (float)((column / (double)tilesAcross - left) * worldSize),
                    (float)((row / (double)tilesAcross - top) * worldSize),
                    tileSizeOnScreen + 0.5f, // +0.5 hides hairline gaps between tiles
                    tileSizeOnScreen + 0.5f);
                onScreen.Add(tilePosition);

                if (tileCache.TryGet(tilePosition, out ImageTexture texture))
                {
                    DrawTextureRect(texture, tileRect, false);
                }
                else
                {
                    DrawLowerResStandIn(tilePosition, tileRect);
                    missing.Add(tilePosition);
                }
            }
        }

        tileCache.SetWanted(onScreen); // first say what's on screen...
        foreach (TilePosition missingPosition in missing)
        {
            tileCache.Request(missingPosition); // ...then ask for what's missing
        }
    }

    // While a tile downloads, stretch part of a lower-zoom tile we already have, so the screen isn't blank.
    private void DrawLowerResStandIn(TilePosition tilePosition, Rect2 tileRect)
    {
        for (int levelsUp = 1; levelsUp <= 5 && tilePosition.Z - levelsUp >= 0; levelsUp++)
        {
            TilePosition parentPosition = new TilePosition(tilePosition.Z - levelsUp, tilePosition.X >> levelsUp, tilePosition.Y >> levelsUp);
            if (!tileCache.TryGet(parentPosition, out ImageTexture parentTexture))
            {
                continue; // don't have that one either, so try one level further out
            }

            int piecesAcross = 1 << levelsUp; // the parent covers piecesAcross x piecesAcross of our tiles
            float pieceSize = TileMath.TileSize / (float)piecesAcross;
            Rect2 sourceRect = new Rect2(
                (tilePosition.X % piecesAcross) * pieceSize,
                (tilePosition.Y % piecesAcross) * pieceSize,
                pieceSize,
                pieceSize);
            DrawTextureRectRegion(parentTexture, tileRect, sourceRect);
            return;
        }
    }
}
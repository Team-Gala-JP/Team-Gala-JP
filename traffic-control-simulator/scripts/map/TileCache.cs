using Godot;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using HttpClient = System.Net.Http.HttpClient; // Godot has its own HttpClient; we mean .NET's

namespace TrafficControlSimulator.Map;

/// Gets OSM tile images: memory first, then the disk cache, then the internet.
/// Call the public methods from the main thread; loading runs in the background.
public class TileCache
{
    // ----- Constants -----

    // OSM requires a User-Agent that names the app (a contact is optional)
    private const string UserAgent = "TrafficControlSimulator/0.1 (CST 316 student project; https://github.com/Team-Gala-JP/Team-Gala-JP)";
    private const string TileUrl = "https://tile.openstreetmap.org/{0}/{1}/{2}.png";
    private const int MaxDownloadsAtOnce = 2;
    private const int MaxTexturesInMemory = 400;
    private const int KeepOnDiskDays = 7;
    private const int RetryAfterSeconds = 30;

    // ----- Small helper types -----

    // One tile in memory, plus the last frame it was drawn (used to pick what to throw away)
    private class Entry
    {
        public ImageTexture Texture { get; init; }
        public ulong LastUsedFrame { get; set; }
    }

    // What a background load hands back to the main thread
    private readonly record struct LoadResult(TilePosition Position, Image Image, bool Failed);

    // ----- One HttpClient for the whole app -----

    private static readonly HttpClient httpClient = CreateHttpClient();

    // ----- Fields shared by the main thread and background loads -----

    private readonly SemaphoreSlim downloadSlots = new(MaxDownloadsAtOnce);
    private readonly string diskFolder = ProjectSettings.GlobalizePath("user://tile_cache");
    private readonly ConcurrentQueue<LoadResult> finished = new();
    private volatile HashSet<TilePosition> wanted = new();

    // ----- Fields used only on the main thread -----

    private readonly Dictionary<TilePosition, Entry> textures = new();
    private readonly Dictionary<TilePosition, DateTime> retryAfter = new();
    private readonly HashSet<TilePosition> inFlight = new();

    // Builds the one HttpClient that every TileCache shares
    private static HttpClient CreateHttpClient()
    {
        SocketsHttpHandler handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(15), // reconnect now and then to notice server address changes
        };

        HttpClient client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(15), // give up on a stuck download
        };

        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
        return client;
    }

    // ---------- Called by MapView on the main thread ----------

    /// Gives back the tile's texture if it's already in memory.
    public bool TryGet(TilePosition tilePosition, out ImageTexture texture)
    {
        if (textures.TryGetValue(tilePosition, out Entry entry))
        {
            entry.LastUsedFrame = Engine.GetProcessFrames(); // "drawn this frame", so it's kept longer
            texture = entry.Texture;
            return true;
        }

        texture = null;
        return false;
    }

    /// Tells background loads which tiles are on screen right now.
    /// Always pass a NEW set, because a background load might still be reading the old one.
    public void SetWanted(HashSet<TilePosition> onScreen) => wanted = onScreen;

    /// Starts loading a tile in the background. Does nothing if it's already loading or failed recently.
    public void Request(TilePosition tilePosition)
    {
        if (textures.ContainsKey(tilePosition) || inFlight.Contains(tilePosition))
        {
            return; // already have it, or it's on its way
        }

        if (retryAfter.TryGetValue(tilePosition, out DateTime retryTime) && DateTime.UtcNow < retryTime)
        {
            return; // failed recently, so wait before asking OSM again
        }

        inFlight.Add(tilePosition);
        _ = Task.Run(() => LoadAsync(tilePosition)); // start it in the background, don't wait for it
    }

    /// Call once per frame from MapView. Turns finished background loads into textures.
    /// Returns true if any new tile arrived, so MapView knows to redraw.
    public bool ProcessFinished()
    {
        bool anyNew = false;

        while (finished.TryDequeue(out LoadResult result))
        {
            inFlight.Remove(result.Position); // no longer "on its way"

            if (result.Image != null)
            {
                textures[result.Position] = new Entry
                {
                    Texture = ImageTexture.CreateFromImage(result.Image),
                    LastUsedFrame = Engine.GetProcessFrames(),
                };
                retryAfter.Remove(result.Position);
                anyNew = true;
            }
            else if (result.Failed)
            {
                retryAfter[result.Position] = DateTime.UtcNow.AddSeconds(RetryAfterSeconds);
            }
        }

        if (textures.Count > MaxTexturesInMemory)
        {
            EvictOldest();
        }

        return anyNew;
    }

    // Frees memory by dropping the tiles that haven't been drawn for the longest time
    private void EvictOldest()
    {
        int removeCount = textures.Count - MaxTexturesInMemory + 50; // 50 extra, so this doesn't run every frame
        List<TilePosition> oldest = textures
            .OrderBy(pair => pair.Value.LastUsedFrame)
            .Take(removeCount)
            .Select(pair => pair.Key)
            .ToList();

        foreach (TilePosition tilePosition in oldest)
        {
            textures.Remove(tilePosition);
        }
    }

    // ---------- Runs on a background thread ----------

    // Loads one tile from disk or the internet, decodes it, and hands it to the main thread
    private async Task LoadAsync(TilePosition tilePosition)
    {
        Image image = null;
        bool failed = false;

        try
        {
            string path = Path.Combine(diskFolder, tilePosition.Z.ToString(), tilePosition.X.ToString(), tilePosition.Y + ".png");
            bool isFresh = File.Exists(path)
                && DateTime.UtcNow - File.GetLastWriteTimeUtc(path) < TimeSpan.FromDays(KeepOnDiskDays);

            byte[] pngBytes = isFresh
                ? await File.ReadAllBytesAsync(path)
                : await DownloadAsync(tilePosition, path);

            if (pngBytes != null)
            {
                image = new Image();
                if (image.LoadPngFromBuffer(pngBytes) != Error.Ok)
                {
                    image = null;
                    failed = true;
                }
            }
        }
        catch (Exception exception)
        {
            failed = true;
            GD.PushWarning($"Tile {tilePosition} failed: {exception.Message}");
        }

        finished.Enqueue(new LoadResult(tilePosition, image, failed));
    }

    /// Downloads one tile (at most 2 at a time) and saves it to disk.
    /// Returns null if the tile scrolled off screen while it waited for a slot.
    private async Task<byte[]> DownloadAsync(TilePosition tilePosition, string path)
    {
        await downloadSlots.WaitAsync(); // take 1 of the 2 slots, or wait here until one frees up
        try
        {
            if (!wanted.Contains(tilePosition))
            {
                return null; // you scrolled away while it waited, so skip it
            }

            bool haveOldCopy = File.Exists(path);
            string url = string.Format(TileUrl, tilePosition.Z, tilePosition.X, tilePosition.Y);

            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
            if (haveOldCopy)
            {
                // "Only send the tile if it changed since I last saved it"
                request.Headers.IfModifiedSince = File.GetLastWriteTimeUtc(path);
            }

            using HttpResponseMessage response = await httpClient.SendAsync(request);

            if (response.StatusCode == HttpStatusCode.NotModified && haveOldCopy)
            {
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow); // confirmed current, so good for 7 more days
                return await File.ReadAllBytesAsync(path);
            }

            if (!response.IsSuccessStatusCode)
            {
                if (haveOldCopy)
                {
                    return await File.ReadAllBytesAsync(path); // the server had a problem; an old tile beats no tile
                }
                throw new HttpRequestException($"HTTP {(int)response.StatusCode}");
            }

            byte[] pngBytes = await response.Content.ReadAsByteArrayAsync();

            // Save to a temporary file, then swap it in, so a half-written file never looks like a real tile
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tempPath = path + ".tmp";
            await File.WriteAllBytesAsync(tempPath, pngBytes);
            File.Move(tempPath, path, overwrite: true);

            return pngBytes;
        }
        finally
        {
            downloadSlots.Release(); // always give the slot back, even if something failed
        }
    }
}
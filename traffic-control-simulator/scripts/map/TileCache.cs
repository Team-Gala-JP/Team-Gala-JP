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
// Godot also has a class called HttpClient, so say which one we mean
using HttpClient = System.Net.Http.HttpClient;

namespace TrafficControlSimulator.Map;

/// <summary>
/// Gets OSM tile images: memory first, then the disk cache, then the internet.
/// Call the public methods from the main thread; loading runs in the background.
/// </summary>
public sealed class TileCache : IDisposable
{
    // ----- Constants -----

    // OSM requires a User-Agent that names the app and gives a way to contact you
    private const string UserAgent = "TrafficControlSimulator/0.1 (CST 316 student project; https://github.com/Team-Gala-JP/Team-Gala-JP)";
    private const string TileUrl = "https://tile.openstreetmap.org/{0}/{1}/{2}.png";
    private const int MaxDownloadsAtOnce = 2;
    private const int MaxTexturesInMemory = 400;
    private static readonly TimeSpan KeepOnDiskFor = TimeSpan.FromDays(7);
    private static readonly TimeSpan RetryFailedAfter = TimeSpan.FromSeconds(30);

    // ----- Small helper types -----

    private sealed class Entry
    {
        public ImageTexture Texture { get; init; }
        public ulong LastUsedFrame { get; set; }
    }

    private readonly record struct LoadResult(TilePosition Position, Image Image, bool Failed);

    // ----- Fields shared by the main thread and background loads -----

    private readonly HttpClient http;
    private readonly SemaphoreSlim downloadSlots = new(MaxDownloadsAtOnce);
    private readonly string diskFolder;
    private readonly ConcurrentQueue<LoadResult> finished = new();
    private volatile HashSet<TilePosition> wanted = new();
    private volatile bool disposed;

    // ----- Fields used only on the main thread -----

    private readonly Dictionary<TilePosition, Entry> textures = new();
    private readonly Dictionary<TilePosition, DateTime> retryAfter = new();
    private readonly HashSet<TilePosition> inFlight = new();

    public TileCache()
    {
        // user:// is %APPDATA%\Godot\app_userdata\<project name> on Windows
        diskFolder = ProjectSettings.GlobalizePath("user://tile_cache");
        http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
    }

    /// <summary>Gives back the tile's texture if it's already in memory.</summary>
    public bool TryGet(TilePosition tilePosition, out ImageTexture texture)
    {
        if (textures.TryGetValue(tilePosition, out Entry entry))
        {
            entry.LastUsedFrame = Engine.GetProcessFrames();
            texture = entry.Texture;
            return true;
        }
        texture = null;
        return false;
    }

    /// <summary>
    /// Tells background loads which tiles are on screen right now.
    /// Always pass a NEW set, because a background load might still be reading the old one.
    /// </summary>
    public void SetWanted(HashSet<TilePosition> onScreen) => wanted = onScreen;

    /// <summary>Starts loading a tile in the background. Does nothing if it's already loading.</summary>
    public void Request(TilePosition tilePosition)
    {
        if (textures.ContainsKey(tilePosition) || inFlight.Contains(tilePosition)) return;
        if (retryAfter.TryGetValue(tilePosition, out DateTime retryTime) && DateTime.UtcNow < retryTime) return;

        inFlight.Add(tilePosition);
        _ = Task.Run(() => LoadAsync(tilePosition)); // start it, don't wait for it
    }

    /// <summary>Call once per frame. Turns finished loads into textures. Returns true if any arrived.</summary>
    public bool ProcessFinished()
    {
        bool anyNew = false;
        while (finished.TryDequeue(out LoadResult result))
        {
            inFlight.Remove(result.Position);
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
                retryAfter[result.Position] = DateTime.UtcNow + RetryFailedAfter;
            }
        }

        if (textures.Count > MaxTexturesInMemory) EvictOldest();
        return anyNew;
    }

    // Frees memory by dropping the tiles that haven't been drawn for the longest time
    private void EvictOldest()
    {
        int removeCount = textures.Count - MaxTexturesInMemory + 50;
        List<TilePosition> oldest = textures.OrderBy(pair => pair.Value.LastUsedFrame)
                                            .Take(removeCount)
                                            .Select(pair => pair.Key)
                                            .ToList();
        foreach (TilePosition tilePosition in oldest) textures.Remove(tilePosition);
    }

    // ---------- Everything below runs on a background thread ----------

    private async Task LoadAsync(TilePosition tilePosition)
    {
        Image image = null;
        bool failed = false;
        try
        {
            string path = Path.Combine(diskFolder, tilePosition.Z.ToString(), tilePosition.X.ToString(), tilePosition.Y + ".png");
            bool isFresh = File.Exists(path) && DateTime.UtcNow - File.GetLastWriteTimeUtc(path) < KeepOnDiskFor;
            byte[] bytes = isFresh ? await File.ReadAllBytesAsync(path) : await DownloadAsync(tilePosition, path);

            if (bytes != null)
            {
                image = new Image();
                if (image.LoadPngFromBuffer(bytes) != Error.Ok)
                {
                    image = null;
                    failed = true;
                }
            }
        }
        catch (Exception exception)
        {
            failed = true;
            if (!disposed) GD.PushWarning($"Tile {tilePosition} failed: {exception.Message}");
        }
        finished.Enqueue(new LoadResult(tilePosition, image, failed));
    }

    /// <summary>Downloads a tile and saves it to disk. Returns null if it scrolled off screen while waiting.</summary>
    private async Task<byte[]> DownloadAsync(TilePosition tilePosition, string path)
    {
        await downloadSlots.WaitAsync();
        try
        {
            if (!wanted.Contains(tilePosition)) return null; // you scrolled away, skip it

            bool haveOldCopy = File.Exists(path);
            string url = string.Format(TileUrl, tilePosition.Z, tilePosition.X, tilePosition.Y);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (haveOldCopy)
                request.Headers.IfModifiedSince = File.GetLastWriteTimeUtc(path); // "only send it if it changed"

            using HttpResponseMessage response = await http.SendAsync(request);

            if (response.StatusCode == HttpStatusCode.NotModified && haveOldCopy)
            {
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow); // still good, keep it 7 more days
                return await File.ReadAllBytesAsync(path);
            }
            if (!response.IsSuccessStatusCode)
            {
                if (haveOldCopy) return await File.ReadAllBytesAsync(path); // an old tile beats no tile
                throw new HttpRequestException($"HTTP {(int)response.StatusCode}");
            }

            byte[] bytes = await response.Content.ReadAsByteArrayAsync();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            await File.WriteAllBytesAsync(path, bytes);
            return bytes;
        }
        finally
        {
            downloadSlots.Release(); // always free the slot, even if something failed
        }
    }

    public void Dispose()
    {
        disposed = true;
        http.Dispose();
    }
}
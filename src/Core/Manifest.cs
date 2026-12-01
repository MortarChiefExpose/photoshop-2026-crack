using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PhotoshopPatch.Core;

public sealed record Product(string Id, string Label, string Version, string[] Targets, int Signatures, string Notes);

public sealed record Channel(string Version, string Sha256, long Size, Dictionary<string, int> Offsets, bool Deprecated);

public sealed class Manifest
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public List<Product> Products { get; init; } = [];
    public List<Channel> Channels { get; init; } = [];

    public static Manifest Load(string directory)
    {
        var products = Path.Combine(directory, "products.json");
        var channel = Path.Combine(directory, "channel.json");

        if (!File.Exists(products)) throw new FileNotFoundException("products.json missing", products);
        if (!File.Exists(channel)) throw new FileNotFoundException("channel.json missing", channel);

        var manifest = new Manifest
        {
            Products = JsonSerializer.Deserialize<List<Product>>(File.ReadAllText(products), Options) ?? [],
            Channels = new ManifestChannel { Channels = [] }.Channels
        };

        var doc = JsonSerializer.Deserialize<ManifestChannel>(File.ReadAllText(channel), Options) ?? new ManifestChannel();
        return new Manifest { Products = manifest.Products, Channels = doc.Channels };
    }

    public Channel? Latest() => Channels.Find(c => !c.Deprecated);

    public Product? Find(string id) => Products.Find(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    private sealed class ManifestChannel
    {
        [JsonPropertyName("channels")]
        public List<Channel> Channels { get; init; } = [];
    }
}

// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Net.Http.Json;
using System.Text.Json;

namespace TrmnlByos.Dashboard.Sources;

/// <summary>Fills <see cref="DashboardData.Pack"/> from the immich-dog-tagger metrics endpoints.</summary>
public sealed class DogTaggerSource(IHttpClientFactory httpClientFactory, ILogger<DogTaggerSource> logger) : IDashboardSource
{
    public string Name => "dog tagger";

    public bool IsEnabled(DashboardOptions options) => !string.IsNullOrWhiteSpace(options.DogTaggerUrl);

    public async Task<Func<DashboardData, DashboardData>> FetchAsync(SourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        using var client = httpClientFactory.CreateClient(DashboardService.HttpClientName);
        var root = context.Options.DogTaggerUrl!.TrimEnd('/');
        var libraries = await client.GetFromJsonAsync<JsonElement>(new Uri($"{root}/metrics/pets-per-library"), cancellationToken).ConfigureAwait(false);
        int detected = 0, identified = 0;
        foreach (var library in libraries.GetProperty("libraries").EnumerateArray())
        {
            detected += library.GetProperty("dogs_detected").GetInt32() + library.GetProperty("cats_detected").GetInt32();
            identified += library.GetProperty("dogs_identified").GetInt32() + library.GetProperty("cats_identified").GetInt32();
        }

        var pets = new List<PetCount>();
        try
        {
            var friends = await client.GetFromJsonAsync<JsonElement>(new Uri($"{root}/metrics/friends-in-frame"), cancellationToken).ConfigureAwait(false);
            foreach (var node in friends.GetProperty("nodes").EnumerateArray())
            {
                pets.Add(new PetCount(
                    node.GetProperty("name").GetString() ?? "?",
                    node.GetProperty("species").GetString() ?? "dog",
                    node.GetProperty("image_count").GetInt32()));
            }
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning("Dashboard: could not load pet counts: {Message}", ex.Message);
        }

        var pack = new PackStats(detected, identified, pets.OrderByDescending(p => p.Photos).Take(5).ToList());
        return data => data with { Pack = pack };
    }
}

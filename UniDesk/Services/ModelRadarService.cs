using System.Buffers;
using System.Collections.Frozen;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using UniDesk.Helpers;
using UniDesk.Models;

namespace UniDesk.Services;

public sealed partial class ModelRadarService : IModelRadarService, IDisposable
{
    internal const int MaximumResponseBytes = 8 * 1024 * 1024;
    private const int MaximumCacheBytes = MaximumResponseBytes + (64 * 1024);
    private const int CurrentCacheVersion = 2;
    private static readonly StringComparer RankingTextComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("en-US"), ignoreCase: false);
    private static readonly Uri LatestRadarUri = new(
        "https://modeldial.com/data/overview.json",
        UriKind.Absolute);

    [GeneratedRegex(
        @"^five-axis-b(?<b>\d+)-f(?<f>\d+)-(?:mc(?<mc>\d+)|k(?<k>\d+))-a(?<a>\d+)-m(?<m>\d+)(?:-|$)",
        RegexOptions.CultureInvariant)]
    private static partial Regex FiveAxisPolicyRegex();

    private readonly HttpClient _httpClient;
    private readonly string _cachePath;
    private readonly TimeProvider _timeProvider;
    private readonly bool _ownsHttpClient;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private bool _disposed;

    public ModelRadarService()
        : this(
            CreateHttpClient(),
            Path.Combine(DirectoryHelper.CacheDirectory, "modeldial-radar.json"),
            TimeProvider.System,
            ownsHttpClient: true)
    {
    }

    internal ModelRadarService(
        HttpClient httpClient,
        string cachePath,
        TimeProvider? timeProvider = null,
        bool ownsHttpClient = false)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(cachePath);

        _httpClient = httpClient;
        _cachePath = cachePath;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _ownsHttpClient = ownsHttpClient;
    }

    public async Task<ModelRadarServiceResult> ReadCacheAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var (result, _) = await ReadCacheWithEtagAsync(cancellationToken);
        return result;
    }

    private async Task<(ModelRadarServiceResult Result, string? Etag)> ReadCacheWithEtagAsync(
        CancellationToken cancellationToken)
    {
        if (!File.Exists(_cachePath))
        {
            return (Result(ModelRadarServiceStatus.NotFound), null);
        }

        try
        {
            var fileInfo = new FileInfo(_cachePath);
            if (fileInfo.Length <= 0 || fileInfo.Length > MaximumCacheBytes)
            {
                return (Result(ModelRadarServiceStatus.InvalidCache), null);
            }

            var bytes = await ReadBoundedAsync(
                new FileStream(
                    _cachePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    81920,
                    FileOptions.Asynchronous | FileOptions.SequentialScan),
                MaximumCacheBytes,
                cancellationToken);
            using var document = JsonDocument.Parse(bytes);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !TryGetInt32(root, "cacheVersion", out var cacheVersion) ||
                cacheVersion is not (1 or CurrentCacheVersion) ||
                !TryGetDateTimeOffset(root, "cachedAtUtc", out var cachedAtUtc) ||
                !root.TryGetProperty("payload", out var payload))
            {
                return (Result(ModelRadarServiceStatus.InvalidCache), null);
            }

            string? etag = null;
            if (root.TryGetProperty("etag", out var etagElement) &&
                etagElement.ValueKind == JsonValueKind.String)
            {
                etag = etagElement.GetString();
            }

            var snapshot = cacheVersion == CurrentCacheVersion
                ? ReadCompactSnapshot(payload)
                : ParseSnapshot(payload);
            return (new ModelRadarServiceResult
            {
                Status = ModelRadarServiceStatus.Success,
                Snapshot = snapshot,
                CachedAtUtc = cachedAtUtc,
                CachePersisted = true
            }, etag);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or JsonException or SchemaException or ResponseTooLargeException)
        {
            return (Result(ModelRadarServiceStatus.InvalidCache), null);
        }
    }

    public async Task<ModelRadarServiceResult> RefreshAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!await _refreshGate.WaitAsync(0, cancellationToken))
        {
            return Result(ModelRadarServiceStatus.AlreadyRefreshing);
        }

        try
        {
            var (cachedResult, cachedEtag) = await ReadCacheWithEtagAsync(cancellationToken);
            var existingSnapshot = cachedResult.Status == ModelRadarServiceStatus.Success
                ? cachedResult.Snapshot
                : null;

            using var request = new HttpRequestMessage(HttpMethod.Get, LatestRadarUri);
            request.Headers.Accept.ParseAdd("application/json");
            request.Headers.TryAddWithoutValidation(
                "User-Agent",
                $"UniDesk/{AppVersionProvider.CurrentVersion}");
            if (existingSnapshot != null && !string.IsNullOrWhiteSpace(cachedEtag))
            {
                request.Headers.TryAddWithoutValidation("If-None-Match", cachedEtag);
            }

            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotModified && existingSnapshot != null)
            {
                var notModifiedAtUtc = _timeProvider.GetUtcNow();
                var responseEtagOn304 = ExtractEtag(response) ?? cachedEtag;
                var updatedCache = await TryWriteCacheAsync(
                    existingSnapshot,
                    responseEtagOn304,
                    notModifiedAtUtc,
                    cancellationToken);
                return new ModelRadarServiceResult
                {
                    Status = ModelRadarServiceStatus.Success,
                    Snapshot = existingSnapshot,
                    CachedAtUtc = notModifiedAtUtc,
                    CachePersisted = updatedCache
                };
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return Result(ModelRadarServiceStatus.NotFound);
            }

            if (!response.IsSuccessStatusCode)
            {
                return Result(ModelRadarServiceStatus.NetworkError);
            }

            var contentLength = response.Content.Headers.ContentLength;
            if (contentLength is > MaximumResponseBytes)
            {
                return Result(ModelRadarServiceStatus.ResponseTooLarge);
            }

            var payload = await ReadBoundedAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                MaximumResponseBytes,
                cancellationToken);

            using var document = JsonDocument.Parse(payload);
            var snapshot = ParseSnapshot(document.RootElement);
            var cachedAtUtc = _timeProvider.GetUtcNow();
            var responseEtag = ExtractEtag(response);
            var cachePersisted = await TryWriteCacheAsync(
                snapshot,
                responseEtag,
                cachedAtUtc,
                cancellationToken);

            return new ModelRadarServiceResult
            {
                Status = ModelRadarServiceStatus.Success,
                Snapshot = snapshot,
                CachedAtUtc = cachedAtUtc,
                CachePersisted = cachePersisted
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return Result(ModelRadarServiceStatus.NetworkError);
        }
        catch (ResponseTooLargeException)
        {
            return Result(ModelRadarServiceStatus.ResponseTooLarge);
        }
        catch (SchemaException)
        {
            return Result(ModelRadarServiceStatus.SchemaError);
        }
        catch (JsonException)
        {
            return Result(ModelRadarServiceStatus.SchemaError);
        }
        catch (Exception ex) when (
            ex is HttpRequestException or IOException or UnauthorizedAccessException)
        {
            return Result(ModelRadarServiceStatus.NetworkError);
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private static string? ExtractEtag(HttpResponseMessage response)
    {
        if (response.Headers.ETag is { Tag.Length: > 0 } etag)
        {
            return etag.ToString();
        }

        return response.Headers.TryGetValues("ETag", out var values)
            ? values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))
            : null;
    }

    private static HttpClient CreateHttpClient()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.GZip |
                                     DecompressionMethods.Deflate |
                                     DecompressionMethods.Brotli,
            UseProxy = true
        };

        return new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    private static async Task<byte[]> ReadBoundedAsync(
        Stream stream,
        int maximumBytes,
        CancellationToken cancellationToken)
    {
        await using (stream)
        {
            var buffer = ArrayPool<byte>.Shared.Rent(81920);
            try
            {
                using var output = new MemoryStream();
                while (true)
                {
                    var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                    if (read == 0)
                    {
                        return output.ToArray();
                    }

                    if (output.Length + read > maximumBytes)
                    {
                        throw new ResponseTooLargeException();
                    }

                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }
    }

    private static ModelRadarSnapshot ParseSnapshot(JsonElement root)
    {
        RequireKind(root, JsonValueKind.Object);

        if (root.TryGetProperty("snapshot", out _))
        {
            return ParsePublication(root);
        }

        var schemaVersion = RequireString(root, "schemaVersion");
        if (!schemaVersion.StartsWith("1.", StringComparison.Ordinal) ||
            !Version.TryParse(schemaVersion, out var version) ||
            version.Major != 1)
        {
            throw new SchemaException();
        }

        var source = RequireObject(root, "source");
        if (!string.Equals(
                RequireString(source, "license"),
                "CC BY 4.0",
                StringComparison.Ordinal))
        {
            throw new SchemaException();
        }

        var backendBatch = RequireObject(root, "batch");
        var backendBatchId = RequireString(backendBatch, "id");
        var backendPublishedAt = RequireDateTimeOffset(backendBatch, "publishedAt");
        var overallRankingsElement = RequireArray(root, "overallRankings");
        var backendRankingsElement = RequireArray(root, "rankings");

        var overallEntries = ParseEntries(overallRankingsElement);
        var backendEntries = ParseEntries(backendRankingsElement);
        var hasOverallBatch = root.TryGetProperty("overallBatch", out var overallBatch) &&
                              overallBatch.ValueKind == JsonValueKind.Object;
        if (root.TryGetProperty("overallBatch", out overallBatch) &&
            overallBatch.ValueKind is not (JsonValueKind.Object or JsonValueKind.Null))
        {
            throw new SchemaException();
        }

        var isPending = !hasOverallBatch || overallEntries.Count == 0;
        if (isPending)
        {
            var backendTop = backendEntries
                .Take(5)
                .Select((entry, index) => new ModelRadarListItem(
                    index + 1,
                    entry,
                    entry.BackendScore))
                .ToArray();

            return new ModelRadarSnapshot
            {
                SchemaVersion = schemaVersion,
                BatchId = backendBatchId,
                PublishedAt = backendPublishedAt,
                IsPending = true,
                IsLegacySnapshot = true,
                ValueRecommendation = backendEntries.FirstOrDefault(HasValueTag),
                BackendTop = backendTop
            };
        }

        var overallBatchId = RequireString(overallBatch, "id");
        var overallPublishedAt = RequireDateTimeOffset(overallBatch, "publishedAt");
        return new ModelRadarSnapshot
        {
            SchemaVersion = schemaVersion,
            BatchId = overallBatchId,
            PublishedAt = overallPublishedAt,
            IsLegacySnapshot = true,
            OverallLeader = overallEntries[0],
            ValueRecommendation = overallEntries.FirstOrDefault(HasValueTag),
            OverallTop = CreatePublisherOrderTop(overallEntries, entry => entry.OverallScore),
            BackendTop = CreateDerivedTop(overallEntries, entry => entry.BackendScore),
            FrontendTop = CreateDerivedTop(overallEntries, entry => entry.FrontendScore),
            KnowledgeTop = CreateDerivedTop(overallEntries, entry => entry.KnowledgeScore)
        };
    }

    private static (Dictionary<string, int> Weights, bool UsesAutonomousDelivery) ParsePolicyWeights(string policyId)
    {
        var match = FiveAxisPolicyRegex().Match(policyId);
        if (!match.Success)
        {
            throw new SchemaException();
        }

        var backend = ParsePositiveWeight(match.Groups["b"].Value);
        var frontend = ParsePositiveWeight(match.Groups["f"].Value);
        var usesAutonomousDelivery = match.Groups["mc"].Success;
        var middleAxisKey = usesAutonomousDelivery ? "mainline_closure" : "knowledge";
        var middleWeight = ParsePositiveWeight(usesAutonomousDelivery ? match.Groups["mc"].Value : match.Groups["k"].Value);
        var aesthetic = ParsePositiveWeight(match.Groups["a"].Value);
        var maintainability = ParsePositiveWeight(match.Groups["m"].Value);

        if (backend + frontend + middleWeight + aesthetic + maintainability != 100)
        {
            throw new SchemaException();
        }

        var weights = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["backend"] = backend,
            ["frontend"] = frontend,
            [middleAxisKey] = middleWeight,
            ["aesthetic"] = aesthetic,
            ["maintainability"] = maintainability
        };
        return (weights, usesAutonomousDelivery);
    }

    private static int ParsePositiveWeight(string raw)
    {
        if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var weight) || weight <= 0)
        {
            throw new SchemaException();
        }

        return weight;
    }

    private static ModelRadarSnapshot ParsePublication(JsonElement root)
    {
        var publicationKey = RequireString(root, "publicationKey");
        var quality = RequireObject(root, "qualityScores");
        if (RequirePositiveInt32(quality, "schema_version") != 1 ||
            RequireString(quality, "base_publication_key") != publicationKey)
        {
            throw new SchemaException();
        }

        var qualityPolicyId = RequireString(quality, "policy_id");
        var (qualityScoreWeights, qualityUsesAutonomousDelivery) = ParsePolicyWeights(qualityPolicyId);
        var declaredWeights = RequireObject(quality, "weights");
        foreach (var (axisName, expectedWeight) in qualityScoreWeights)
        {
            var jsonWeightKey = axisName == "mainline_closure" && !declaredWeights.TryGetProperty("mainline_closure", out _)
                ? "knowledge"
                : axisName;
            if (RequirePositiveInt32(declaredWeights, jsonWeightKey) != expectedWeight)
            {
                throw new SchemaException();
            }
        }

        var topPolicyId = TryGetOptionalString(root, "qualityPolicy");
        if (root.TryGetProperty("qualityPublication", out var qualityPublication))
        {
            RequireKind(qualityPublication, JsonValueKind.Object);
            var pubPolicyId = TryGetOptionalString(qualityPublication, "policy_id");
            if (pubPolicyId != null)
            {
                if (topPolicyId != null && !string.Equals(topPolicyId, pubPolicyId, StringComparison.Ordinal))
                {
                    throw new SchemaException();
                }

                topPolicyId ??= pubPolicyId;
            }
        }

        string activePolicyId;
        Dictionary<string, int> activeWeights;
        bool usesAutonomousDelivery;
        if (!string.IsNullOrWhiteSpace(topPolicyId))
        {
            activePolicyId = topPolicyId;
            (activeWeights, usesAutonomousDelivery) = ParsePolicyWeights(topPolicyId);
        }
        else
        {
            activePolicyId = qualityPolicyId;
            activeWeights = qualityScoreWeights;
            usesAutonomousDelivery = qualityUsesAutonomousDelivery;
        }

        var isOutdatedPolicy = activePolicyId.EndsWith("-v2", StringComparison.Ordinal);

        var source = RequireObject(root, "snapshot");
        var batchId = RequireString(source, "batch_id");
        var publishedAt = RequireDateTimeOffset(source, "published_at");
        var hiddenIds = ReadStringArray(root, "hiddenModelIds").ToHashSet(StringComparer.Ordinal);
        var names = root.TryGetProperty("displayNames", out var displayNames) ? displayNames : default;
        var effortNames = root.TryGetProperty("effortDisplayNames", out var effortDisplayNames) ? effortDisplayNames : default;
        var releaseDates = root.TryGetProperty("modelReleaseDates", out var modelReleaseDates) ? modelReleaseDates : default;
        var metrics = root.TryGetProperty("metrics", out var metricValues) ? metricValues : default;
        if (names.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Object) ||
            effortNames.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Object) ||
            releaseDates.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Object) ||
            metrics.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Object))
        {
            throw new SchemaException();
        }

        var recentModelIds = ReadRecentModelIds(root);
        var entries = new List<ModelRadarEntry>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var position = 0;
        foreach (var element in RequireArray(source, "entries").EnumerateArray())
        {
            RequireKind(element, JsonValueKind.Object);
            var id = RequireString(element, "candidate_id");
            var model = RequireString(element, "model_id");
            var effort = RequireString(element, "reasoning_effort");
            if (!ids.Add(id) || RequireString(element, "score_policy") != "five-axis")
            {
                throw new SchemaException();
            }

            var overall = ReadScore(element, "overall_score");
            var mainlineClosure = ReadScore(element, "mainline_closure_score");
            var backend = ReadScore(element, "backend_score");
            var frontend = ReadScore(element, "frontend_score");
            var knowledge = ReadScore(element, "knowledge_score");
            var aesthetic = ReadScore(element, "aesthetic_score");
            var maintainability = ReadScore(element, "maintainability_score");
            if (overall != null)
            {
                var hasMiddleAxis = usesAutonomousDelivery
                    ? mainlineClosure != null
                    : (knowledge != null || mainlineClosure != null);
                if (backend == null || frontend == null || !hasMiddleAxis ||
                    aesthetic == null || maintainability == null)
                {
                    throw new SchemaException();
                }
            }

            position++;
            if (hiddenIds.Contains(id) || hiddenIds.Contains(model) ||
                TryGetOptionalString(element, "product_kind") == "bot")
            {
                continue;
            }

            var displayName = ResolveDisplayName(names, model);
            var displayEffort = ResolveDisplayEffort(effortNames, model, effort);
            var releaseDate = releaseDates.ValueKind == JsonValueKind.Object
                ? TryGetOptionalString(releaseDates, model) ?? string.Empty
                : string.Empty;
            var categoryMetrics = ReadCategoryMetrics(metrics, id);
            categoryMetrics.TryGetValue(ModelRadarCategory.Overall, out var overallMetrics);

            entries.Add(new ModelRadarEntry
            {
                Id = id,
                Model = model,
                DisplayName = displayName,
                ModelDisplayName = displayName,
                ReasoningEffort = effort,
                DisplayReasoningEffort = displayEffort,
                ConnectionId = TryGetOptionalString(element, "connection_id") ?? string.Empty,
                ReleaseDate = releaseDate,
                IsRecentHighlight = recentModelIds.Contains(model),
                PublishedPosition = position,
                OverallScore = overall,
                AutonomousDeliveryScore = mainlineClosure,
                BackendScore = backend,
                FrontendScore = frontend,
                KnowledgeScore = knowledge,
                AestheticScore = aesthetic,
                MaintainabilityScore = maintainability,
                ElapsedMilliseconds = overallMetrics?.ElapsedMilliseconds,
                EstimatedReferenceCostUsd = overallMetrics?.EstimatedReferenceCostUsd,
                Metrics = categoryMetrics,
                DecisionTags = ReadStringArray(element, "decisionTags")
            });
        }

        var overallTop = CreateModelTop(entries, entry => entry.OverallScore);
        var autonomousTop = CreateModelTop(entries, entry => entry.AutonomousDeliveryScore);
        var knowledgeTop = CreateModelTop(entries, entry => entry.KnowledgeScore);
        var autonomousBoard = ParseAutonomousExecutionBoard(
            root,
            hiddenIds,
            names,
            effortNames,
            releaseDates,
            recentModelIds,
            publishedAt);

        return new ModelRadarSnapshot
        {
            SchemaVersion = "publication-2",
            BatchId = batchId,
            PublishedAt = publishedAt,
            PolicyId = activePolicyId,
            ScoreWeights = activeWeights.ToFrozenDictionary(StringComparer.Ordinal),
            UsesAutonomousDeliveryAxis = usesAutonomousDelivery || (autonomousTop.Count > 0 && knowledgeTop.Count == 0),
            IsOutdatedPolicy = isOutdatedPolicy,
            IsPending = overallTop.Count == 0,
            OverallLeader = overallTop.FirstOrDefault()?.Entry,
            ValueRecommendation = entries.FirstOrDefault(entry => entry.OverallScore != null && HasValueTag(entry)),
            OverallTop = overallTop,
            AutonomousDeliveryTop = autonomousTop,
            BackendTop = CreateModelTop(entries, entry => entry.BackendScore),
            FrontendTop = CreateModelTop(entries, entry => entry.FrontendScore),
            KnowledgeTop = knowledgeTop,
            AestheticTop = CreateModelTop(entries, entry => entry.AestheticScore),
            MaintainabilityTop = CreateModelTop(entries, entry => entry.MaintainabilityScore),
            AutonomousExecution = autonomousBoard
        };
    }

    private static string ResolveDisplayName(JsonElement names, string model, string? rowFallback = null)
    {
        if (names.ValueKind == JsonValueKind.Object)
        {
            var mapped = TryGetOptionalString(names, model);
            if (!string.IsNullOrWhiteSpace(mapped))
            {
                return mapped;
            }
        }

        return !string.IsNullOrWhiteSpace(rowFallback) ? rowFallback : model;
    }

    private static string ResolveDisplayEffort(JsonElement effortNames, string model, string effort)
    {
        if (effortNames.ValueKind == JsonValueKind.Object &&
            effortNames.TryGetProperty(model, out var modelEffortNames))
        {
            RequireKind(modelEffortNames, JsonValueKind.Object);
            return TryGetOptionalString(modelEffortNames, effort) ?? effort;
        }

        return effort;
    }

    private static ModelRadarAutonomousBoardSnapshot? ParseAutonomousExecutionBoard(
        JsonElement root,
        HashSet<string> hiddenIds,
        JsonElement names,
        JsonElement effortNames,
        JsonElement releaseDates,
        HashSet<string> recentModelIds,
        DateTimeOffset fallbackPublishedAt)
    {
        if (!root.TryGetProperty("autonomousExecution", out var ae) ||
            ae.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (ae.ValueKind != JsonValueKind.Object ||
            !ae.TryGetProperty("rows", out var rowsElement) ||
            rowsElement.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var revision = TryGetOptionalString(ae, "revision") ?? string.Empty;
        var boardPublishedAt = TryGetDateTimeOffset(ae, "published_at", out var parsedPublishedAt)
            ? parsedPublishedAt
            : fallbackPublishedAt;

        var entries = new List<ModelRadarEntry>();
        var position = 0;
        foreach (var row in rowsElement.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var id = TryGetOptionalString(row, "candidate_id") ?? TryGetOptionalString(row, "configuration_id");
            var model = TryGetOptionalString(row, "model_id");
            var effort = TryGetOptionalString(row, "reasoning_effort");
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(model) || string.IsNullOrWhiteSpace(effort))
            {
                continue;
            }

            position++;
            if (hiddenIds.Contains(id) || hiddenIds.Contains(model))
            {
                continue;
            }

            if (!row.TryGetProperty("summary", out var summary) || summary.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var overall = ReadScore(summary, "score");
            double? delivery = null, resilience = null, riskHandling = null, verification = null, economy = null;
            if (summary.TryGetProperty("subaxes", out var subaxes) && subaxes.ValueKind == JsonValueKind.Object)
            {
                delivery = ReadSubaxisScore(subaxes, "delivery");
                resilience = ReadSubaxisScore(subaxes, "resilience");
                riskHandling = ReadSubaxisScore(subaxes, "risk_handling");
                verification = ReadSubaxisScore(subaxes, "verification");
                economy = ReadSubaxisScore(subaxes, "execution_economy");
            }

            long? elapsedMs = null;
            double? costUsd = null;
            int? totalTurns = null;
            if (row.TryGetProperty("insights", out var insights) && insights.ValueKind == JsonValueKind.Object)
            {
                var elapsedSeconds = ReadOptionalNonNegativeDouble(insights, "total_elapsed_seconds");
                if (elapsedSeconds != null)
                {
                    elapsedMs = (long)Math.Round(elapsedSeconds.Value * 1000d, MidpointRounding.AwayFromZero);
                }

                var rawCost = ReadOptionalNonNegativeDouble(insights, "total_cost_usd");
                var coverage = TryGetOptionalString(insights, "cost_coverage");
                if (IsSupportedCostCoverage(coverage))
                {
                    costUsd = rawCost;
                }

                if (TryGetInt32(insights, "total_turns", out var turns) && turns >= 0)
                {
                    totalTurns = turns;
                }
            }

            var rowDisplayName = TryGetOptionalString(row, "display_name");
            var displayName = ResolveDisplayName(names, model, rowDisplayName);
            var displayEffort = ResolveDisplayEffort(effortNames, model, effort);
            var releaseDate = releaseDates.ValueKind == JsonValueKind.Object
                ? TryGetOptionalString(releaseDates, model) ?? string.Empty
                : string.Empty;

            var connectionId = id.Contains(':', StringComparison.Ordinal)
                ? id[..id.IndexOf(':')]
                : string.Empty;

            var metricsDict = new Dictionary<ModelRadarCategory, ModelRadarMetrics>
            {
                [ModelRadarCategory.Overall] = new(elapsedMs, costUsd)
            }.ToFrozenDictionary();

            entries.Add(new ModelRadarEntry
            {
                Id = id,
                Model = model,
                DisplayName = displayName,
                ModelDisplayName = displayName,
                ReasoningEffort = effort,
                DisplayReasoningEffort = displayEffort,
                ConnectionId = connectionId,
                ReleaseDate = releaseDate,
                IsRecentHighlight = recentModelIds.Contains(model),
                PublishedPosition = position,
                OverallScore = overall,
                AutonomousDeliveryScore = delivery,
                BackendScore = resilience,
                AestheticScore = riskHandling,
                FrontendScore = verification,
                MaintainabilityScore = economy,
                TotalTurns = totalTurns,
                ElapsedMilliseconds = elapsedMs,
                EstimatedReferenceCostUsd = costUsd,
                Metrics = metricsDict
            });
        }

        if (entries.Count == 0)
        {
            return null;
        }

        var overallTop = CreateModelTop(entries, e => e.OverallScore);
        if (overallTop.Count == 0)
        {
            return null;
        }

        return new ModelRadarAutonomousBoardSnapshot
        {
            Revision = revision,
            PublishedAt = boardPublishedAt,
            OverallLeader = overallTop[0].Entry,
            OverallTop = overallTop,
            DeliveryTop = CreateModelTop(entries, e => e.AutonomousDeliveryScore),
            ResilienceTop = CreateModelTop(entries, e => e.BackendScore),
            RiskHandlingTop = CreateModelTop(entries, e => e.AestheticScore),
            VerificationTop = CreateModelTop(entries, e => e.FrontendScore),
            ExecutionEconomyTop = CreateModelTop(entries, e => e.MaintainabilityScore)
        };
    }

    private static double? ReadSubaxisScore(JsonElement subaxes, string axisName)
    {
        if (!subaxes.TryGetProperty(axisName, out var axis) || axis.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return ReadScore(axis, "score");
    }

    private static bool IsSupportedCostCoverage(string? coverage) =>
        coverage is "complete" or "estimated";

    private static IReadOnlyList<ModelRadarListItem> CreateModelTop(
        IReadOnlyList<ModelRadarEntry> entries, Func<ModelRadarEntry, double?> scoreSelector)
    {
        var rankedEntries = entries.Where(entry => scoreSelector(entry) != null)
            .GroupBy(entry => entry.Model, StringComparer.Ordinal)
            .Select(configurations => configurations
                .OrderByDescending(scoreSelector)
                .ThenByDescending(entry => entry.OverallScore)
                .ThenBy(entry => GetEffortOrder(entry.ReasoningEffort))
                .ThenBy(entry => entry.Id, RankingTextComparer)
                .First())
            .OrderByDescending(scoreSelector)
            .ThenBy(entry => entry.ModelDisplayName, RankingTextComparer)
            .Take(5)
            .ToArray();
        var result = new ModelRadarListItem[rankedEntries.Length];
        var rank = 0;
        double? previousScore = null;
        for (var index = 0; index < rankedEntries.Length; index++)
        {
            var score = scoreSelector(rankedEntries[index]);
            if (score != previousScore) rank = index + 1;
            result[index] = new ModelRadarListItem(rank, rankedEntries[index], score);
            previousScore = score;
        }

        return result;
    }

    private static int GetEffortOrder(string effort) => effort switch
    {
        "default" => 0,
        "minimal" => 1,
        "low" => 2,
        "medium" => 3,
        "high" => 4,
        "xhigh" => 5,
        "max" => 6,
        "ultra" => 7,
        _ => 0
    };

    private static IReadOnlyDictionary<ModelRadarCategory, ModelRadarMetrics> ReadCategoryMetrics(
        JsonElement metrics, string candidateId)
    {
        if (metrics.ValueKind != JsonValueKind.Object || !metrics.TryGetProperty(candidateId, out var configurationMetrics))
            return FrozenDictionary<ModelRadarCategory, ModelRadarMetrics>.Empty;

        RequireKind(configurationMetrics, JsonValueKind.Object);
        var values = new Dictionary<ModelRadarCategory, ModelRadarMetrics>();
        foreach (var (name, category) in new[]
                 {
                     ("overall", ModelRadarCategory.Overall),
                     ("mainline_closure", ModelRadarCategory.AutonomousDelivery),
                     ("backend", ModelRadarCategory.Backend),
                     ("frontend", ModelRadarCategory.Frontend),
                     ("knowledge", ModelRadarCategory.Knowledge),
                     ("aesthetic", ModelRadarCategory.Aesthetic),
                     ("maintainability", ModelRadarCategory.Maintainability)
                 })
        {
            if (!configurationMetrics.TryGetProperty(name, out var categoryMetrics)) continue;
            RequireKind(categoryMetrics, JsonValueKind.Object);
            var elapsed = ReadOptionalNonNegativeInt64(categoryMetrics, "elapsed_ms");
            var referenceCost = ReadOptionalNonNegativeDouble(categoryMetrics, "estimated_api_cost_usd");
            var coverage = TryGetOptionalString(categoryMetrics, "cost_coverage");
            var cost = IsSupportedCostCoverage(coverage) ? referenceCost : null;
            values.Add(category, new ModelRadarMetrics(elapsed, cost));
        }

        return values.ToFrozenDictionary();
    }

    private static HashSet<string> ReadRecentModelIds(JsonElement root)
    {
        var modelIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var newModelId in ReadStringArray(root, "newModelIds"))
        {
            modelIds.Add(newModelId);
        }

        if (!root.TryGetProperty("highlights", out var highlights)) return modelIds;
        RequireKind(highlights, JsonValueKind.Object);
        foreach (var slot in RequireArray(highlights, "slots").EnumerateArray())
        {
            RequireKind(slot, JsonValueKind.Object);
            var modelId = RequireString(slot, "model_id");
            var tags = ReadStringArray(slot, "tags");
            if (TryGetOptionalString(slot, "tag") == "new" || tags.Contains("new", StringComparer.Ordinal))
                modelIds.Add(modelId);
        }

        return modelIds;
    }

    private static IReadOnlyList<ModelRadarEntry> ParseEntries(JsonElement array)
    {
        var entries = new List<ModelRadarEntry>(array.GetArrayLength());
        var position = 0;
        foreach (var element in array.EnumerateArray())
        {
            position++;
            RequireKind(element, JsonValueKind.Object);
            var rank = RequirePositiveInt32(element, "rank");
            var backendRank = TryGetOptionalPositiveInt32(element, "backendRank");
            var id = RequireString(element, "id");
            var model = RequireString(element, "model");
            var reasoningEffort = RequireString(element, "reasoningEffort");
            var displayName = TryGetOptionalString(element, "displayName") ??
                              $"{model} / {reasoningEffort}";
            var route = RequireString(element, "route");

            ValidateScore(element, "score");
            var overallScore = ReadScore(element, "overallScore");
            var backendScore = ReadScore(element, "backendScore");
            var frontendScore = ReadScore(element, "frontendScore");
            var knowledgeScore = ReadScore(element, "knowledgeScore");
            var elapsedMilliseconds = ReadOptionalNonNegativeInt64(element, "elapsedMs");
            var estimatedReferenceCostUsd = ReadOptionalNonNegativeDouble(
                element,
                "estimatedReferenceCostUsd");
            var decisionTags = ReadStringArray(element, "decisionTags");

            entries.Add(new ModelRadarEntry
            {
                PublishedPosition = position,
                Rank = rank,
                BackendRank = backendRank,
                Id = id,
                Model = model,
                DisplayName = displayName,
                ReasoningEffort = reasoningEffort,
                Route = route,
                OverallScore = overallScore,
                BackendScore = backendScore,
                FrontendScore = frontendScore,
                KnowledgeScore = knowledgeScore,
                ElapsedMilliseconds = elapsedMilliseconds,
                EstimatedReferenceCostUsd = estimatedReferenceCostUsd,
                DecisionTags = decisionTags
            });
        }

        return entries;
    }

    private static IReadOnlyList<ModelRadarListItem> CreatePublisherOrderTop(
        IReadOnlyList<ModelRadarEntry> entries,
        Func<ModelRadarEntry, double?> scoreSelector) =>
        entries
            .Take(5)
            .Select((entry, index) => new ModelRadarListItem(
                index + 1,
                entry,
                scoreSelector(entry)))
            .ToArray();

    private static IReadOnlyList<ModelRadarListItem> CreateDerivedTop(
        IReadOnlyList<ModelRadarEntry> entries,
        Func<ModelRadarEntry, double?> scoreSelector) =>
        entries
            .OrderBy(entry => scoreSelector(entry) is null)
            .ThenByDescending(entry => scoreSelector(entry))
            .ThenBy(entry => entry.PublishedPosition)
            .Take(5)
            .Select((entry, index) => new ModelRadarListItem(
                index + 1,
                entry,
                scoreSelector(entry)))
            .ToArray();

    private async Task<bool> TryWriteCacheAsync(
        ModelRadarSnapshot snapshot,
        string? etag,
        DateTimeOffset cachedAtUtc,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_cachePath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        var tempPath = $"{_cachePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(directory);
            await using (var stream = new FileStream(
                tempPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                32768,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                using var writer = new Utf8JsonWriter(stream);
                writer.WriteStartObject();
                writer.WriteNumber("cacheVersion", CurrentCacheVersion);
                writer.WriteString("cachedAtUtc", cachedAtUtc);
                if (!string.IsNullOrWhiteSpace(etag))
                {
                    writer.WriteString("etag", etag);
                }

                writer.WritePropertyName("payload");
                WriteCompactSnapshot(writer, snapshot);
                writer.WriteEndObject();
                await writer.FlushAsync(cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(_cachePath))
            {
                File.Replace(tempPath, _cachePath, destinationBackupFileName: null);
            }
            else
            {
                try
                {
                    File.Move(tempPath, _cachePath);
                }
                catch (IOException) when (File.Exists(_cachePath))
                {
                    File.Replace(tempPath, _cachePath, destinationBackupFileName: null);
                }
            }

            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Logger.LogError(ex, "ModelRadarService.WriteCache");
            return false;
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Logger.LogError(ex, "ModelRadarService.WriteCache.CleanupTemporaryFile");
            }
        }
    }

    private static void WriteCompactSnapshot(Utf8JsonWriter writer, ModelRadarSnapshot snapshot)
    {
        writer.WriteStartObject();
        writer.WriteString("schemaVersion", snapshot.SchemaVersion);
        writer.WriteString("policyId", snapshot.PolicyId);
        writer.WriteBoolean("usesAutonomousDeliveryAxis", snapshot.UsesAutonomousDeliveryAxis);
        writer.WriteBoolean("isOutdatedPolicy", snapshot.IsOutdatedPolicy);
        writer.WriteString("batchId", snapshot.BatchId);
        writer.WriteString("publishedAt", snapshot.PublishedAt);
        writer.WriteBoolean("isPending", snapshot.IsPending);
        writer.WriteBoolean("isLegacySnapshot", snapshot.IsLegacySnapshot);

        writer.WritePropertyName("scoreWeights");
        writer.WriteStartObject();
        foreach (var (key, value) in snapshot.ScoreWeights)
        {
            writer.WriteNumber(key, value);
        }
        writer.WriteEndObject();

        writer.WritePropertyName("overallLeader");
        WriteEntryOrNull(writer, snapshot.OverallLeader);
        writer.WritePropertyName("valueRecommendation");
        WriteEntryOrNull(writer, snapshot.ValueRecommendation);

        WriteListItems(writer, "overallTop", snapshot.OverallTop);
        WriteListItems(writer, "autonomousDeliveryTop", snapshot.AutonomousDeliveryTop);
        WriteListItems(writer, "backendTop", snapshot.BackendTop);
        WriteListItems(writer, "frontendTop", snapshot.FrontendTop);
        WriteListItems(writer, "knowledgeTop", snapshot.KnowledgeTop);
        WriteListItems(writer, "aestheticTop", snapshot.AestheticTop);
        WriteListItems(writer, "maintainabilityTop", snapshot.MaintainabilityTop);

        if (snapshot.AutonomousExecution is { } ae)
        {
            writer.WritePropertyName("autonomousExecution");
            writer.WriteStartObject();
            writer.WriteString("revision", ae.Revision);
            writer.WriteString("publishedAt", ae.PublishedAt);
            writer.WritePropertyName("overallLeader");
            WriteEntryOrNull(writer, ae.OverallLeader);
            WriteListItems(writer, "overallTop", ae.OverallTop);
            WriteListItems(writer, "deliveryTop", ae.DeliveryTop);
            WriteListItems(writer, "resilienceTop", ae.ResilienceTop);
            WriteListItems(writer, "riskHandlingTop", ae.RiskHandlingTop);
            WriteListItems(writer, "verificationTop", ae.VerificationTop);
            WriteListItems(writer, "executionEconomyTop", ae.ExecutionEconomyTop);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }

    private static void WriteListItems(Utf8JsonWriter writer, string propertyName, IReadOnlyList<ModelRadarListItem> items)
    {
        writer.WritePropertyName(propertyName);
        writer.WriteStartArray();
        foreach (var item in items)
        {
            writer.WriteStartObject();
            writer.WriteNumber("position", item.Position);
            if (item.Score is { } score) writer.WriteNumber("score", score);
            else writer.WriteNull("score");
            writer.WritePropertyName("entry");
            WriteEntryOrNull(writer, item.Entry);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
    }

    private static void WriteEntryOrNull(Utf8JsonWriter writer, ModelRadarEntry? entry)
    {
        if (entry == null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartObject();
        writer.WriteNumber("publishedPosition", entry.PublishedPosition);
        writer.WriteNumber("rank", entry.Rank);
        writer.WriteNumber("backendRank", entry.BackendRank);
        writer.WriteString("id", entry.Id);
        writer.WriteString("model", entry.Model);
        writer.WriteString("displayName", entry.DisplayName);
        writer.WriteString("modelDisplayName", entry.ModelDisplayName);
        writer.WriteString("reasoningEffort", entry.ReasoningEffort);
        writer.WriteString("displayReasoningEffort", entry.DisplayReasoningEffort);
        writer.WriteString("connectionId", entry.ConnectionId);
        writer.WriteString("releaseDate", entry.ReleaseDate);
        writer.WriteBoolean("isRecentHighlight", entry.IsRecentHighlight);
        writer.WriteString("route", entry.Route);
        WriteNullableDouble(writer, "overallScore", entry.OverallScore);
        WriteNullableDouble(writer, "autonomousDeliveryScore", entry.AutonomousDeliveryScore);
        WriteNullableDouble(writer, "backendScore", entry.BackendScore);
        WriteNullableDouble(writer, "frontendScore", entry.FrontendScore);
        WriteNullableDouble(writer, "knowledgeScore", entry.KnowledgeScore);
        WriteNullableDouble(writer, "aestheticScore", entry.AestheticScore);
        WriteNullableDouble(writer, "maintainabilityScore", entry.MaintainabilityScore);
        if (entry.TotalTurns is { } turns) writer.WriteNumber("totalTurns", turns);
        if (entry.ElapsedMilliseconds is { } elapsed) writer.WriteNumber("elapsedMilliseconds", elapsed);
        WriteNullableDouble(writer, "estimatedReferenceCostUsd", entry.EstimatedReferenceCostUsd);

        writer.WritePropertyName("metrics");
        writer.WriteStartObject();
        foreach (var (cat, metric) in entry.Metrics)
        {
            writer.WritePropertyName(cat.ToString());
            writer.WriteStartObject();
            if (metric.ElapsedMilliseconds is { } ms) writer.WriteNumber("elapsedMs", ms);
            else writer.WriteNull("elapsedMs");
            WriteNullableDouble(writer, "costUsd", metric.EstimatedReferenceCostUsd);
            writer.WriteEndObject();
        }
        writer.WriteEndObject();

        writer.WritePropertyName("decisionTags");
        writer.WriteStartArray();
        foreach (var tag in entry.DecisionTags)
        {
            writer.WriteStringValue(tag);
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteNullableDouble(Utf8JsonWriter writer, string name, double? value)
    {
        if (value is { } v) writer.WriteNumber(name, v);
        else writer.WriteNull(name);
    }

    private static ModelRadarSnapshot ReadCompactSnapshot(JsonElement root)
    {
        RequireKind(root, JsonValueKind.Object);
        var schemaVersion = RequireString(root, "schemaVersion");
        var batchId = RequireString(root, "batchId");
        var publishedAt = RequireDateTimeOffset(root, "publishedAt");

        var weights = new Dictionary<string, int>(StringComparer.Ordinal);
        if (root.TryGetProperty("scoreWeights", out var weightsObj) && weightsObj.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in weightsObj.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetInt32(out var w))
                {
                    weights[prop.Name] = w;
                }
            }
        }

        ModelRadarAutonomousBoardSnapshot? ae = null;
        if (root.TryGetProperty("autonomousExecution", out var aeElement) && aeElement.ValueKind == JsonValueKind.Object)
        {
            ae = new ModelRadarAutonomousBoardSnapshot
            {
                Revision = ReadRawString(aeElement, "revision"),
                PublishedAt = RequireDateTimeOffset(aeElement, "publishedAt"),
                OverallLeader = ReadCompactEntryOrNull(aeElement, "overallLeader"),
                OverallTop = ReadCompactListItems(aeElement, "overallTop"),
                DeliveryTop = ReadCompactListItems(aeElement, "deliveryTop"),
                ResilienceTop = ReadCompactListItems(aeElement, "resilienceTop"),
                RiskHandlingTop = ReadCompactListItems(aeElement, "riskHandlingTop"),
                VerificationTop = ReadCompactListItems(aeElement, "verificationTop"),
                ExecutionEconomyTop = ReadCompactListItems(aeElement, "executionEconomyTop")
            };
        }

        return new ModelRadarSnapshot
        {
            SchemaVersion = schemaVersion,
            PolicyId = ReadRawString(root, "policyId"),
            ScoreWeights = weights.ToFrozenDictionary(StringComparer.Ordinal),
            UsesAutonomousDeliveryAxis = ReadBoolean(root, "usesAutonomousDeliveryAxis"),
            IsOutdatedPolicy = ReadBoolean(root, "isOutdatedPolicy"),
            BatchId = batchId,
            PublishedAt = publishedAt,
            IsPending = ReadBoolean(root, "isPending"),
            IsLegacySnapshot = ReadBoolean(root, "isLegacySnapshot"),
            OverallLeader = ReadCompactEntryOrNull(root, "overallLeader"),
            ValueRecommendation = ReadCompactEntryOrNull(root, "valueRecommendation"),
            OverallTop = ReadCompactListItems(root, "overallTop"),
            AutonomousDeliveryTop = ReadCompactListItems(root, "autonomousDeliveryTop"),
            BackendTop = ReadCompactListItems(root, "backendTop"),
            FrontendTop = ReadCompactListItems(root, "frontendTop"),
            KnowledgeTop = ReadCompactListItems(root, "knowledgeTop"),
            AestheticTop = ReadCompactListItems(root, "aestheticTop"),
            MaintainabilityTop = ReadCompactListItems(root, "maintainabilityTop"),
            AutonomousExecution = ae
        };
    }

    private static IReadOnlyList<ModelRadarListItem> ReadCompactListItems(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var list = new List<ModelRadarListItem>(array.GetArrayLength());
        foreach (var item in array.EnumerateArray())
        {
            RequireKind(item, JsonValueKind.Object);
            var position = RequirePositiveInt32(item, "position");
            var score = ReadScore(item, "score");
            var entry = ReadCompactEntryOrNull(item, "entry") ?? throw new SchemaException();
            list.Add(new ModelRadarListItem(position, entry, score));
        }

        return list.ToArray();
    }

    private static ModelRadarEntry? ReadCompactEntryOrNull(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        RequireKind(element, JsonValueKind.Object);
        var metrics = new Dictionary<ModelRadarCategory, ModelRadarMetrics>();
        if (element.TryGetProperty("metrics", out var metricsObj) && metricsObj.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in metricsObj.EnumerateObject())
            {
                if (!Enum.TryParse<ModelRadarCategory>(prop.Name, out var category)) continue;
                RequireKind(prop.Value, JsonValueKind.Object);
                var elapsed = ReadOptionalNonNegativeInt64(prop.Value, "elapsedMs");
                var cost = ReadOptionalNonNegativeDouble(prop.Value, "costUsd");
                metrics[category] = new ModelRadarMetrics(elapsed, cost);
            }
        }

        TryGetInt32(element, "publishedPosition", out var publishedPosition);
        TryGetInt32(element, "rank", out var rank);
        TryGetInt32(element, "backendRank", out var backendRank);
        int? totalTurns = TryGetInt32(element, "totalTurns", out var turns) ? turns : null;

        return new ModelRadarEntry
        {
            PublishedPosition = publishedPosition,
            Rank = rank,
            BackendRank = backendRank,
            Id = RequireString(element, "id"),
            Model = RequireString(element, "model"),
            DisplayName = ReadRawString(element, "displayName"),
            ModelDisplayName = ReadRawString(element, "modelDisplayName"),
            ReasoningEffort = RequireString(element, "reasoningEffort"),
            DisplayReasoningEffort = ReadRawString(element, "displayReasoningEffort"),
            ConnectionId = ReadRawString(element, "connectionId"),
            ReleaseDate = ReadRawString(element, "releaseDate"),
            IsRecentHighlight = ReadBoolean(element, "isRecentHighlight"),
            Route = ReadRawString(element, "route"),
            OverallScore = ReadScore(element, "overallScore"),
            AutonomousDeliveryScore = ReadScore(element, "autonomousDeliveryScore"),
            BackendScore = ReadScore(element, "backendScore"),
            FrontendScore = ReadScore(element, "frontendScore"),
            KnowledgeScore = ReadScore(element, "knowledgeScore"),
            AestheticScore = ReadScore(element, "aestheticScore"),
            MaintainabilityScore = ReadScore(element, "maintainabilityScore"),
            TotalTurns = totalTurns,
            ElapsedMilliseconds = ReadOptionalNonNegativeInt64(element, "elapsedMilliseconds"),
            EstimatedReferenceCostUsd = ReadOptionalNonNegativeDouble(element, "estimatedReferenceCostUsd"),
            Metrics = metrics.ToFrozenDictionary(),
            DecisionTags = ReadStringArray(element, "decisionTags").ToArray()
        };
    }

    private static string ReadRawString(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return string.Empty;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw new SchemaException();
        }

        return value.GetString() ?? string.Empty;
    }

    private static bool ReadBoolean(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) &&
        value.ValueKind is JsonValueKind.True or JsonValueKind.False &&
        value.GetBoolean();

    private static bool HasValueTag(ModelRadarEntry entry) =>
        entry.DecisionTags.Contains("value", StringComparer.Ordinal);

    private static JsonElement RequireObject(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Object)
        {
            throw new SchemaException();
        }

        return value;
    }

    private static JsonElement RequireArray(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            throw new SchemaException();
        }

        return value;
    }

    private static string RequireString(JsonElement parent, string name) =>
        TryGetOptionalString(parent, name) ?? throw new SchemaException();

    private static string? TryGetOptionalString(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw new SchemaException();
        }

        var text = value.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static int RequirePositiveInt32(JsonElement parent, string name)
    {
        if (!TryGetInt32(parent, name, out var value) || value <= 0)
        {
            throw new SchemaException();
        }

        return value;
    }

    private static int TryGetOptionalPositiveInt32(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return 0;
        }

        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var result) || result <= 0)
        {
            throw new SchemaException();
        }

        return result;
    }

    private static bool TryGetInt32(JsonElement parent, string name, out int value)
    {
        value = default;
        return parent.TryGetProperty(name, out var element) &&
               element.ValueKind == JsonValueKind.Number &&
               element.TryGetInt32(out value);
    }

    private static DateTimeOffset RequireDateTimeOffset(JsonElement parent, string name) =>
        TryGetDateTimeOffset(parent, name, out var value) ? value : throw new SchemaException();

    private static bool TryGetDateTimeOffset(
        JsonElement parent,
        string name,
        out DateTimeOffset value)
    {
        value = default;
        return parent.TryGetProperty(name, out var element) &&
               element.ValueKind == JsonValueKind.String &&
               DateTimeOffset.TryParse(
                   element.GetString(),
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.RoundtripKind,
                   out value);
    }

    private static double? ReadScore(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (element.ValueKind != JsonValueKind.Number ||
            !element.TryGetDouble(out var value) ||
            !double.IsFinite(value) ||
            value is < 0 or > 100)
        {
            throw new SchemaException();
        }

        return value;
    }

    private static void ValidateScore(JsonElement parent, string name)
    {
        _ = ReadScore(parent, name);
    }

    private static long? ReadOptionalNonNegativeInt64(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (element.ValueKind != JsonValueKind.Number ||
            !element.TryGetInt64(out var value) ||
            value < 0)
        {
            throw new SchemaException();
        }

        return value;
    }

    private static double? ReadOptionalNonNegativeDouble(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (element.ValueKind != JsonValueKind.Number ||
            !element.TryGetDouble(out var value) ||
            !double.IsFinite(value) ||
            value < 0)
        {
            throw new SchemaException();
        }

        return value;
    }

    private static IReadOnlyList<string> ReadStringArray(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return [];
        }

        if (element.ValueKind != JsonValueKind.Array)
        {
            throw new SchemaException();
        }

        var values = new List<string>(element.GetArrayLength());
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(item.GetString()))
            {
                throw new SchemaException();
            }

            values.Add(item.GetString()!);
        }

        return values;
    }

    private static void RequireKind(JsonElement element, JsonValueKind expected)
    {
        if (element.ValueKind != expected)
        {
            throw new SchemaException();
        }
    }

    private static ModelRadarServiceResult Result(ModelRadarServiceStatus status) =>
        new() { Status = status };

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    private sealed class SchemaException : Exception;
    private sealed class ResponseTooLargeException : Exception;
}

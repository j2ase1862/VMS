using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using VMS.Core.DeepLearning;
using VMS.Core.Security;

namespace VMS.Core.Services
{
    /// <summary>레지스트리가 참조를 풀어 알려 주는 것.</summary>
    public sealed class ResolvedModel
    {
        [JsonPropertyName("modelId")] public Guid ModelId { get; set; }
        [JsonPropertyName("modelVersionId")] public Guid ModelVersionId { get; set; }
        [JsonPropertyName("number")] public int Number { get; set; }
        [JsonPropertyName("sha256")] public string Sha256 { get; set; } = string.Empty;
        [JsonPropertyName("sizeBytes")] public long SizeBytes { get; set; }
        [JsonPropertyName("stage")] public string Stage { get; set; } = string.Empty;
        [JsonPropertyName("artifactUrl")] public string ArtifactUrl { get; set; } = string.Empty;
    }

    /// <summary>레지스트리의 모델 계열 한 줄 (고르는 화면이 쓴다).</summary>
    public sealed class RegistryModel
    {
        [JsonPropertyName("id")] public Guid Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("taskType")] public string TaskType { get; set; } = string.Empty;
        [JsonPropertyName("classes")] public string[] Classes { get; set; } = Array.Empty<string>();
        [JsonPropertyName("description")] public string? Description { get; set; }
    }

    /// <summary>모델 한 계열의 버전 한 줄.</summary>
    public sealed class RegistryModelVersion
    {
        [JsonPropertyName("id")] public Guid Id { get; set; }
        [JsonPropertyName("number")] public int Number { get; set; }
        [JsonPropertyName("stage")] public string Stage { get; set; } = string.Empty;
        [JsonPropertyName("sha256")] public string Sha256 { get; set; } = string.Empty;
        [JsonPropertyName("sizeBytes")] public long SizeBytes { get; set; }
        [JsonPropertyName("createdAt")] public DateTime CreatedAt { get; set; }
    }

    /// <summary>레지스트리에 닿지 못했거나 참조를 풀 수 없을 때.</summary>
    public sealed class ModelRegistryException : Exception
    {
        public ModelRegistryException(string message, Exception? inner = null) : base(message, inner) { }

        public ModelRegistryException(string message, bool refused) : base(message) { Refused = refused; }

        /// <summary>
        /// 레지스트리가 <b>"이 참조로는 라인에 내줄 것이 없다"</b> 고 답했다 —
        /// 409 <c>NotDeployable</c>(후보·폐기 단계) 또는 404 <c>NoVersionToDeploy</c>(그 단계에 버전이 없거나 고정한 번호가 없다).
        ///
        /// <para>
        /// "서버에 닿지 못했다" 와 갈라야 한다. 닿지 못한 것이면 캐시에 있는 파일로 검사를 이어 가지만,
        /// 이것은 사람이 그 버전을 내렸다는 답이라 캐시에 파일이 남아 있어도 쓰면 안 된다.
        /// </para>
        /// </summary>
        public bool Refused { get; }
    }

    /// <summary>
    /// MLOps 모델 레지스트리 클라이언트 (개발 문서 §5.1 배포).
    ///
    /// <para>
    /// Bearer 토큰 하나로 붙는다. 라인 PC 는 <c>ln_</c> 로 시작하는 서비스 계정 토큰을 쓰고,
    /// 그 토큰이 할 수 있는 일은 참조를 풀고 아티팩트를 받는 것뿐이다.
    /// 모델 등록·승격은 MLOps 웹에서 엔지니어가 한다 — 이 클라이언트는 올리지 않는다.
    /// </para>
    /// <para>
    /// 서버 주소가 비어 있으면 단독 모드로 본다. 그때는 참조를 풀지 못하고, 캐시에 이미 있는 모델만 쓴다.
    /// </para>
    /// </summary>
    public sealed class ModelRegistryClient : IDisposable
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
        };

        /// <summary>
        /// 버퍼링 응답의 상한. HttpClient 가 int 범위까지만 받아서 2GB 를 넘길 수 없다.
        /// 아티팩트는 어차피 스트리밍으로 받아 캐시에 바로 쓰므로 이 값에 걸리지 않는다 —
        /// 실제 안전장치는 받으면서 계산하는 SHA-256 대조다. 이 값이 막는 것은 JSON 응답이다.
        /// </summary>
        private const long MaxBufferedResponseBytes = int.MaxValue;

        private readonly HttpClient _http;
        private readonly string _baseUrl;

        public ModelRegistryClient(string baseUrl, string bearerToken)
        {
            _baseUrl = (baseUrl ?? string.Empty).TrimEnd('/');
            if (_baseUrl.Length == 0) throw new ArgumentException("레지스트리 주소가 필요합니다.", nameof(baseUrl));
            InsecureUrlGuard.Check(_baseUrl, nameof(ModelRegistryClient));

            _http = HttpClientPolicy.Build(TimeSpan.FromMinutes(10), maxResponseBytes: MaxBufferedResponseBytes);
            if (!string.IsNullOrWhiteSpace(bearerToken))
            {
                _http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", bearerToken.Trim());
            }
        }

        /// <summary>참조 → 실제 버전. 어느 파일을 받아야 하는지가 여기서 정해진다.</summary>
        public async Task<ResolvedModel> ResolveAsync(ModelReference reference, CancellationToken ct = default)
        {
            if (reference is null) throw new ArgumentNullException(nameof(reference));

            var query = reference.Kind == ModelReferenceKind.Version
                ? "version=" + reference.Version.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : "stage=" + reference.Stage;
            var url = $"{_baseUrl}/api/models/{reference.ModelId:D}/resolve?{query}";

            HttpResponseMessage response;
            try
            {
                response = await _http.GetAsync(url, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new ModelRegistryException($"모델 레지스트리에 닿지 못했습니다: {_baseUrl}", ex);
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
                    throw new ModelRegistryException("라인 계정 토큰이 없거나 거부되었습니다. 관리자에게 토큰 재발급을 요청하세요.");
                // 거절을 먼저 본다 — "내줄 버전이 없다" 는 404 로 오므로, 아래의 일반 404 보다 앞서야 한다
                if (await ReadRefusalAsync(response, ct).ConfigureAwait(false) is { } refusal)
                    throw new ModelRegistryException($"레지스트리가 {reference} 를 내주지 않습니다 — {refusal}", refused: true);
                if (response.StatusCode == HttpStatusCode.NotFound)
                    throw new ModelRegistryException($"참조를 풀 수 없습니다: {reference}. 레지스트리에 그 모델 계열이 없습니다 (서버 주소가 맞는지 확인하세요).");
                if (!response.IsSuccessStatusCode)
                    throw new ModelRegistryException($"모델 참조 해석 실패 ({(int)response.StatusCode}): {reference}");

                var json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                var resolved = JsonSerializer.Deserialize<ResolvedModel>(json, JsonOptions);
                if (resolved is null || string.IsNullOrWhiteSpace(resolved.Sha256))
                    throw new ModelRegistryException($"레지스트리 응답을 읽지 못했습니다: {reference}");
                return resolved;
            }
        }

        /// <summary>레지스트리가 "라인에 내주지 않는 단계" 라고 답할 때 쓰는 오류 코드 (MLOps <c>ErrorCodes.NotDeployable</c>).</summary>
        public const string NotDeployableCode = "NotDeployable";

        /// <summary>
        /// 모델 계열은 있는데 그 참조로 내줄 버전이 없을 때의 오류 코드 (MLOps <c>ErrorCodes.NoVersionToDeploy</c>, 404) —
        /// 그 단계에 올라온 버전이 없거나(운영에서 내리고 새 버전을 올리지 않았다), 고정한 번호의 버전이 없다(지웠다).
        /// 계열 자체가 없을 때의 404(<c>NotFound</c>)와 다르다: 그쪽은 서버를 새로 깔았거나 주소가 틀린 고장일 수 있어
        /// 캐시본으로 검사를 잇지만, 이것은 사람이 내렸다는 답이다.
        /// </summary>
        public const string NoVersionToDeployCode = "NoVersionToDeploy";

        /// <summary>
        /// 레지스트리가 거절한 것이면(409 <c>NotDeployable</c> · 404 <c>NoVersionToDeploy</c>) 서버가 말한 이유를, 아니면 null 을 돌려준다.
        /// 서버는 사람이 읽을 문장(어느 버전이 어느 단계라 내려가지 않는지, 무엇을 하면 되는지)을 함께 보낸다 —
        /// 그것을 버리고 "해석 실패 (409)" 만 남기면 현장에서는 이유를 알 길이 없다.
        /// 상태 코드와 오류 코드가 <b>둘 다</b> 맞아야 거절이다 — 옛 서버의 404·다른 이유의 409 는 거절로 읽지 않는다.
        /// </summary>
        private static async Task<string?> ReadRefusalAsync(HttpResponseMessage response, CancellationToken ct)
        {
            var expected = response.StatusCode switch
            {
                HttpStatusCode.Conflict => NotDeployableCode,
                HttpStatusCode.NotFound => NoVersionToDeployCode,
                _ => null,
            };
            if (expected is null) return null;
            try
            {
                var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object) return null;
                if (!root.TryGetProperty("code", out var code) || code.ValueKind != JsonValueKind.String
                    || !string.Equals(code.GetString(), expected, StringComparison.Ordinal))
                    return null;
                var message = root.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
                if (!string.IsNullOrWhiteSpace(message)) return message;
                return expected == NotDeployableCode
                    ? "후보·폐기 단계의 버전은 라인에 내려가지 않습니다."
                    : "그 참조로 내줄 버전이 레지스트리에 없습니다.";
            }
            catch (Exception ex) when (ex is JsonException or HttpRequestException or IOException)
            {
                return null;   // 본문을 못 읽으면 일반 실패로 둔다 — 거절이라고 단정하지 않는다
            }
        }

        /// <summary>아티팩트를 캐시에 받아 넣고 로컬 경로를 돌려준다. 해시가 다르면 캐시에 넣지 않는다.</summary>
        public async Task<string> DownloadAsync(ResolvedModel resolved, ModelArtifactCache cache, CancellationToken ct = default)
        {
            if (resolved is null) throw new ArgumentNullException(nameof(resolved));
            if (cache is null) throw new ArgumentNullException(nameof(cache));

            var cached = cache.TryGet(resolved.Sha256);
            if (cached is not null) return cached;

            var url = resolved.ArtifactUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? resolved.ArtifactUrl
                : _baseUrl + "/" + resolved.ArtifactUrl.TrimStart('/');

            var started = Stopwatch.StartNew();
            HttpResponseMessage response;
            try
            {
                response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new ModelRegistryException($"모델 아티팩트를 받지 못했습니다: {url}", ex);
            }

            using (response)
            {
                if (await ReadRefusalAsync(response, ct).ConfigureAwait(false) is { } refusal)
                    throw new ModelRegistryException($"레지스트리가 v{resolved.Number} 을(를) 내주지 않습니다 — {refusal}", refused: true);
                if (!response.IsSuccessStatusCode)
                    throw new ModelRegistryException($"모델 아티팩트 내려받기 실패 ({(int)response.StatusCode}): {url}");

                using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                var path = await cache.PutAsync(resolved.Sha256, stream, ct).ConfigureAwait(false);
                Debug.WriteLine($"[ModelRegistry] {resolved.Sha256[..12]} {resolved.SizeBytes / 1024 / 1024}MB " +
                                $"{started.ElapsedMilliseconds}ms → {path}");
                return path;
            }
        }

        /// <summary>모델 계열 목록. 참조를 고르는 화면이 쓴다.</summary>
        public async Task<IReadOnlyList<RegistryModel>> ListModelsAsync(string? taskType = null, CancellationToken ct = default)
        {
            var url = $"{_baseUrl}/api/models?archived=false";
            if (!string.IsNullOrWhiteSpace(taskType)) url += "&taskType=" + Uri.EscapeDataString(taskType!);
            return await GetListAsync<RegistryModel>(url, "모델 목록", ct).ConfigureAwait(false);
        }

        /// <summary>한 계열의 버전 목록. 어느 버전을 못 박을지 고를 때 쓴다.</summary>
        public async Task<IReadOnlyList<RegistryModelVersion>> ListVersionsAsync(Guid modelId, CancellationToken ct = default) =>
            await GetListAsync<RegistryModelVersion>(
                $"{_baseUrl}/api/models/{modelId:D}/versions", "버전 목록", ct).ConfigureAwait(false);

        private async Task<IReadOnlyList<T>> GetListAsync<T>(string url, string what, CancellationToken ct)
        {
            HttpResponseMessage response;
            try
            {
                response = await _http.GetAsync(url, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new ModelRegistryException($"{what}을(를) 받지 못했습니다: {_baseUrl}", ex);
            }

            using (response)
            {
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                    throw new ModelRegistryException("라인 계정 토큰이 없거나 거부되었습니다.");
                if (!response.IsSuccessStatusCode)
                    throw new ModelRegistryException($"{what} 조회 실패 ({(int)response.StatusCode})");

                var json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                return JsonSerializer.Deserialize<List<T>>(json, JsonOptions) ?? new List<T>();
            }
        }

        /// <summary>서버가 살아 있고 토큰이 통하는지. 설정 화면의 [연결 확인] 이 쓴다.</summary>
        public async Task<(bool Ok, string Message)> CheckAsync(CancellationToken ct = default)
        {
            try
            {
                using var response = await _http.GetAsync($"{_baseUrl}/api/line-clients/me", ct).ConfigureAwait(false);
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                    return (false, "토큰이 거부되었습니다. 관리자에게 재발급을 요청하세요.");
                if (!response.IsSuccessStatusCode)
                    return (false, $"서버가 {(int)response.StatusCode} 로 답했습니다.");

                var json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                using var document = JsonDocument.Parse(json);
                var lineId = document.RootElement.TryGetProperty("lineId", out var v) ? v.GetString() : null;
                return (true, string.IsNullOrWhiteSpace(lineId) ? "연결됨" : $"연결됨 · 라인 {lineId}");
            }
            catch (Exception ex)
            {
                return (false, $"닿지 못했습니다: {ex.Message}");
            }
        }

        public void Dispose() => _http.Dispose();
    }
}

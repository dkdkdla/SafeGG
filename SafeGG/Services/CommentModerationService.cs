using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SafeGG.Services
{
    public sealed class CommentModerationResult
    {
        public bool IsAllowed { get; init; }
        public bool IsServiceAvailable { get; init; }
        public string UserMessage { get; init; } = string.Empty;
        public IReadOnlyList<string> FlaggedCategories { get; init; }
            = Array.Empty<string>();
    }

    /// <summary>
    /// OpenAI Moderation API를 이용해 댓글, 상품 게시글 등 사용자 작성 내용을 검사한다.
    /// API Key는 appsettings.json에 저장하지 않고 User Secrets 또는
    /// OPENAI_API_KEY 환경 변수에서 읽는다.
    /// </summary>
    public sealed class CommentModerationService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<CommentModerationService> _logger;
        private readonly IWebHostEnvironment _environment;

        public CommentModerationService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<CommentModerationService> logger,
            IWebHostEnvironment environment)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
            _environment = environment;
        }

        /// <summary>
        /// 제목, 설명처럼 여러 사용자 입력 필드를 한 번의 Moderation API 요청으로 검사한다.
        /// 비어 있는 값은 제외하고, 모든 값이 비어 있으면 허용으로 처리한다.
        /// </summary>
        public Task<CommentModerationResult> CheckFieldsAsync(
            IEnumerable<string?> values,
            CancellationToken cancellationToken = default)
        {
            string combinedContent = string.Join(
                "\n\n",
                values
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Select(value => value!.Trim())
            );

            if (string.IsNullOrWhiteSpace(combinedContent))
            {
                return Task.FromResult(
                    new CommentModerationResult
                    {
                        IsAllowed = true,
                        IsServiceAvailable = true
                    }
                );
            }

            return CheckAsync(
                combinedContent,
                cancellationToken
            );
        }

        public async Task<CommentModerationResult> CheckAsync(
            string content,
            CancellationToken cancellationToken = default)
        {
            bool enabled =
                _configuration.GetValue(
                    "OpenAI:ModerationEnabled",
                    true
                );

            if (!enabled)
            {
                return new CommentModerationResult
                {
                    IsAllowed = true,
                    IsServiceAvailable = true
                };
            }

            string? apiKey =
                _configuration["OpenAI:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                apiKey =
                    Environment.GetEnvironmentVariable(
                        "OPENAI_API_KEY"
                    );
            }

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogError(
                    "OpenAI moderation API key is not configured. " +
                    "Expected configuration key OpenAI:ApiKey or environment variable OPENAI_API_KEY."
                );

                return ConfigurationUnavailable(
                    "OpenAI API Key가 설정되어 있지 않습니다. " +
                    "Visual Studio의 사용자 암호 관리에서 OpenAI:ApiKey를 확인해주세요."
                );
            }

            string model =
                _configuration["OpenAI:ModerationModel"]
                ?? "omni-moderation-latest";

            string endpoint =
                _configuration["OpenAI:ModerationEndpoint"]
                ?? "https://api.openai.com/v1/moderations";

            try
            {
                using var request =
                    new HttpRequestMessage(
                        HttpMethod.Post,
                        endpoint
                    );

                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        apiKey.Trim()
                    );

                request.Content =
                    JsonContent.Create(
                        new
                        {
                            model,
                            input = content
                        }
                    );

                using var response =
                    await _httpClient.SendAsync(
                        request,
                        HttpCompletionOption.ResponseContentRead,
                        cancellationToken
                    );

                string responseBody =
                    await response.Content.ReadAsStringAsync(
                        cancellationToken
                    );

                if (!response.IsSuccessStatusCode)
                {
                    var apiError = ParseApiError(responseBody);

                    _logger.LogWarning(
                        "OpenAI moderation request failed. StatusCode: {StatusCode}, ErrorCode: {ErrorCode}, ErrorType: {ErrorType}, Message: {Message}",
                        (int)response.StatusCode,
                        apiError.Code ?? "(none)",
                        apiError.Type ?? "(none)",
                        apiError.Message ?? "(none)"
                    );

                    return ApiFailure(
                        response.StatusCode,
                        apiError.Code,
                        apiError.Type,
                        apiError.Message,
                        responseBody
                    );
                }

                using var json =
                    JsonDocument.Parse(responseBody);

                if (!json.RootElement.TryGetProperty(
                        "results",
                        out JsonElement results
                    )
                    || results.ValueKind != JsonValueKind.Array
                    || results.GetArrayLength() == 0)
                {
                    _logger.LogWarning(
                        "OpenAI moderation response did not contain results. Body: {Body}",
                        Truncate(responseBody, 1000)
                    );

                    return ServiceUnavailable(
                        "OpenAI 검열 응답 형식이 예상과 다릅니다. Visual Studio 출력 창의 로그를 확인해주세요."
                    );
                }

                JsonElement result =
                    results[0];

                bool flagged =
                    result.TryGetProperty(
                        "flagged",
                        out JsonElement flaggedElement
                    )
                    && flaggedElement.GetBoolean();

                if (!flagged)
                {
                    return new CommentModerationResult
                    {
                        IsAllowed = true,
                        IsServiceAvailable = true
                    };
                }

                var flaggedCategories =
                    new List<string>();

                if (result.TryGetProperty(
                        "categories",
                        out JsonElement categories
                    )
                    && categories.ValueKind
                        == JsonValueKind.Object)
                {
                    foreach (var category
                        in categories.EnumerateObject())
                    {
                        if (category.Value.ValueKind
                                == JsonValueKind.True)
                        {
                            flaggedCategories.Add(
                                category.Name
                            );
                        }
                    }
                }

                _logger.LogInformation(
                    "User content was blocked by AI moderation. Categories: {Categories}",
                    string.Join(", ", flaggedCategories)
                );

                return new CommentModerationResult
                {
                    IsAllowed = false,
                    IsServiceAvailable = true,
                    FlaggedCategories = flaggedCategories,
                    UserMessage =
                        "AI 검열 결과 부적절한 표현이 감지되어 등록할 수 없습니다. "
                        + "욕설·혐오·위협·성적 또는 폭력적 표현을 수정해주세요."
                };
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "OpenAI moderation request timed out."
                );

                return ServiceUnavailable(
                    "OpenAI 콘텐츠 검열 요청 시간이 초과되었습니다. 잠시 후 다시 시도해주세요."
                );
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "OpenAI moderation request failed because of a network error."
                );

                return ServiceUnavailable(
                    "OpenAI 서버와 연결하지 못했습니다. 인터넷 연결 또는 방화벽 설정을 확인해주세요."
                );
            }
            catch (JsonException ex)
            {
                _logger.LogError(
                    ex,
                    "OpenAI moderation response could not be parsed."
                );

                return ServiceUnavailable(
                    "OpenAI 검열 응답을 해석하지 못했습니다. Visual Studio 출력 창의 로그를 확인해주세요."
                );
            }
        }

        private CommentModerationResult ApiFailure(
            HttpStatusCode statusCode,
            string? errorCode,
            string? errorType,
            string? apiMessage,
            string responseBody)
        {
            string message = statusCode switch
            {
                HttpStatusCode.Unauthorized =>
                    "OpenAI API Key 인증에 실패했습니다. User Secrets의 OpenAI:ApiKey가 전체 키인지 확인해주세요.",

                HttpStatusCode.Forbidden =>
                    "OpenAI API Key에 Moderation API 사용 권한이 없습니다. API Key 권한 설정을 확인해주세요.",

                HttpStatusCode.BadRequest =>
                    "OpenAI 검열 요청 형식이 올바르지 않습니다. 모델명과 요청 설정을 확인해주세요.",

                HttpStatusCode.TooManyRequests =>
                    "OpenAI API가 HTTP 429를 반환했습니다. 아래 상세 오류의 type/code/message를 확인해주세요.",

                _ =>
                    $"OpenAI 콘텐츠 검열 호출에 실패했습니다. HTTP {(int)statusCode} 오류가 발생했습니다."
            };

            // 개발 환경에서만 OpenAI가 반환한 실제 오류 정보를 화면에 보여준다.
            // API Key는 요청 Authorization 헤더에만 존재하므로 여기에는 절대 출력하지 않는다.
            if (_environment.IsDevelopment())
            {
                var detailParts = new List<string>
                {
                    $"HTTP {(int)statusCode} ({statusCode})"
                };

                if (!string.IsNullOrWhiteSpace(errorType))
                {
                    detailParts.Add($"type={errorType}");
                }

                if (!string.IsNullOrWhiteSpace(errorCode))
                {
                    detailParts.Add($"code={errorCode}");
                }

                message += " [" + string.Join(" | ", detailParts) + "]";

                if (!string.IsNullOrWhiteSpace(apiMessage))
                {
                    message += $" API message: {Truncate(apiMessage, 500)}";
                }
                else if (!string.IsNullOrWhiteSpace(responseBody))
                {
                    // 예상한 error JSON 구조가 아닐 경우에도 원문 일부를 확인할 수 있게 한다.
                    message += $" Raw response: {Truncate(responseBody, 700)}";
                }
            }

            return new CommentModerationResult
            {
                IsAllowed = false,
                IsServiceAvailable = false,
                UserMessage = message
            };
        }

        private static CommentModerationResult ConfigurationUnavailable(
            string message)
        {
            return new CommentModerationResult
            {
                IsAllowed = false,
                IsServiceAvailable = false,
                UserMessage = message
            };
        }

        private static CommentModerationResult ServiceUnavailable(
            string message)
        {
            return new CommentModerationResult
            {
                IsAllowed = false,
                IsServiceAvailable = false,
                UserMessage = message
            };
        }

        private static (string? Code, string? Type, string? Message) ParseApiError(
            string responseBody)
        {
            try
            {
                using var json = JsonDocument.Parse(responseBody);

                if (!json.RootElement.TryGetProperty(
                        "error",
                        out JsonElement error
                    )
                    || error.ValueKind != JsonValueKind.Object)
                {
                    return (null, null, null);
                }

                string? code = null;
                string? type = null;
                string? message = null;

                if (error.TryGetProperty("code", out JsonElement codeElement)
                    && codeElement.ValueKind == JsonValueKind.String)
                {
                    code = codeElement.GetString();
                }

                if (error.TryGetProperty("type", out JsonElement typeElement)
                    && typeElement.ValueKind == JsonValueKind.String)
                {
                    type = typeElement.GetString();
                }

                if (error.TryGetProperty("message", out JsonElement messageElement)
                    && messageElement.ValueKind == JsonValueKind.String)
                {
                    message = messageElement.GetString();
                }

                return (code, type, message);
            }
            catch (JsonException)
            {
                return (null, null, null);
            }
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)
                || value.Length <= maxLength)
            {
                return value;
            }

            return value[..maxLength] + "...";
        }
    }
}

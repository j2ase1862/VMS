using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using VMS.Core.Security;
using VMS.Core.Services;
using VMS.Services;
using VMS.ViewModels;
using Xunit;

namespace VMS.Tests.ViewModels
{
    /// <summary>
    /// LoginViewModel 의 SSO 라우팅 검증 (SSO PR4):
    /// - WebSsoConfig.Enabled=false → 기존 로컬 Authenticate
    /// - WebSsoConfig.Enabled=true + local-admin → 로컬 Authenticate 폴백 (Web 미호출)
    /// - WebSsoConfig.Enabled=true + 일반 사용자 → AuthenticateViaWebAsync
    ///   - Web 거부 / 도달 불가 시 일반 사용자는 폴백 미허용, 안내 메시지
    /// </summary>
    public class LoginViewModelSsoTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly UserService _userService;

        public LoginViewModelSsoTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"users_lvm_{Guid.NewGuid():N}");
            _userService = new UserService(_tempDir);
            // Option C: admin 명시 시드 (디폴트 시드 제거됨)
            _userService.SeedInitialAdmin("Admin#123", "Administrator");
            _userService.SetLocalFallbackPassword("Fallback#123");   // 설정 마법사에서 정한 것으로 친다
        }

        public void Dispose()
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { /* best effort */ }
        }

        private static WebAuthClient ClientFactory(HttpStatusCode status, string body, int? retryAfterSeconds = null)
            => new("http://localhost:5292", new HttpClient(new StubHandler(status, body, retryAfterSeconds)));

        // ─── SSO 비활성 — 기존 동작 ─────────────────────────────

        [Fact]
        public async Task SSO_disabled_uses_local_Authenticate()
        {
            var vm = new LoginViewModel(_userService,
                WebSsoConfig.Disabled,
                url => throw new InvalidOperationException("Web should not be called"));

            vm.Username = "admin";
            vm.Password = "Admin#123";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.True(vm.IsAuthenticated);
            Assert.Equal(string.Empty, vm.ErrorMessage);
        }

        [Fact]
        public async Task SSO_disabled_with_wrong_password_returns_error()
        {
            var vm = new LoginViewModel(_userService,
                WebSsoConfig.Disabled,
                url => throw new InvalidOperationException("Web should not be called"));

            vm.Username = "admin";
            vm.Password = "wrong";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.False(vm.IsAuthenticated);
            Assert.Contains("올바르지 않습니다", vm.ErrorMessage);
            // 몇 번째 실패인지는 알리지 않고 규칙만 알린다 (VO-21)
            Assert.Contains("5번 연속 틀리면 15분 동안 잠깁니다", vm.ErrorMessage);
            Assert.DoesNotContain("/5", vm.ErrorMessage);
        }

        [Fact]
        public async Task SSO_disabled_unknown_user_and_wrong_password_show_same_message()
        {
            // 횟수를 보여 주면 계정이 있다는 사실이 드러난다 — 없는 계정과 틀린 비밀번호가 같은 문장이어야 한다
            var vm = new LoginViewModel(_userService, WebSsoConfig.Disabled,
                url => throw new InvalidOperationException("Web should not be called"));

            vm.Username = "admin";
            vm.Password = "wrong";
            await vm.LoginCommand.ExecuteAsync(null);
            var wrongPassword = vm.ErrorMessage;

            vm.Username = "nobody";
            vm.Password = "wrong";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.Equal(wrongPassword, vm.ErrorMessage);
        }

        // ─── SSO 활성 + local-admin 폴백 ────────────────────────

        [Fact]
        public async Task SSO_enabled_local_admin_uses_local_Authenticate_bypassing_Web()
        {
            // Web 호출되면 throw → local-admin 은 Web 미호출 보장
            var ssoOn = new WebSsoConfig { Enabled = true, WebServerUrl = "http://localhost:5292" };
            var vm = new LoginViewModel(_userService, ssoOn,
                url => throw new InvalidOperationException("local-admin must not call Web"));

            vm.Username = UserService.LocalFallbackUsername;
            vm.Password = "Fallback#123";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.True(vm.IsAuthenticated);
            Assert.True(_userService.CurrentUser!.IsLocalFallback);
        }

        [Fact]
        public async Task SSO_enabled_local_admin_uppercase_also_bypasses_Web()
        {
            // username 비교 대소문자 무관
            var ssoOn = new WebSsoConfig { Enabled = true, WebServerUrl = "http://localhost:5292" };
            var vm = new LoginViewModel(_userService, ssoOn,
                url => throw new InvalidOperationException("local-admin must not call Web"));

            vm.Username = "LOCAL-ADMIN";
            vm.Password = "Fallback#123";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.True(vm.IsAuthenticated);
        }

        // ─── SSO 활성 + 일반 사용자 → Web 위임 ──────────────────

        [Fact]
        public async Task SSO_enabled_general_user_routes_to_Web()
        {
            var ssoOn = new WebSsoConfig { Enabled = true, WebServerUrl = "http://localhost:5292" };
            var vm = new LoginViewModel(_userService, ssoOn,
                url => ClientFactory(HttpStatusCode.OK,
                    "{\"token\":\"t\",\"username\":\"alice\",\"displayName\":\"Alice\",\"role\":\"Admin\"}"));

            vm.Username = "alice";
            vm.Password = "secret12";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.True(vm.IsAuthenticated);
            Assert.False(_userService.CurrentUser!.IsLocalFallback);
        }

        [Fact]
        public async Task SSO_enabled_web_rejects_shows_credentials_message_not_network_hint()
        {
            // VO-21: Web 은 틀림 · 잠김 · 승인 대기를 같은 401 로 준다. 서버가 답했으니
            // "네트워크 단절 시 local-admin" 안내를 띄우면 안 되고, 규칙(5번 · 15분)을 알린다.
            var ssoOn = new WebSsoConfig { Enabled = true, WebServerUrl = "http://localhost:5292" };
            var vm = new LoginViewModel(_userService, ssoOn,
                url => ClientFactory(HttpStatusCode.Unauthorized, ""));

            vm.Username = "alice";
            vm.Password = "wrong";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.False(vm.IsAuthenticated);
            Assert.StartsWith("사용자명 또는 비밀번호가 올바르지 않습니다.", vm.ErrorMessage);
            Assert.Contains("5번 연속 틀리면 15분 동안 잠깁니다", vm.ErrorMessage);
            Assert.Contains("승인 대기", vm.ErrorMessage);
            Assert.DoesNotContain("네트워크", vm.ErrorMessage);
            Assert.DoesNotContain(UserService.LocalFallbackUsername, vm.ErrorMessage);
        }

        [Fact]
        public async Task SSO_enabled_general_user_web_unreachable_returns_no_fallback_message()
        {
            var ssoOn = new WebSsoConfig { Enabled = true, WebServerUrl = "http://localhost:5292" };
            var vm = new LoginViewModel(_userService, ssoOn,
                url => ClientFactory(HttpStatusCode.ServiceUnavailable, ""));

            vm.Username = "alice";
            vm.Password = "x";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.False(vm.IsAuthenticated);
            Assert.StartsWith("Web 서버에 연결할 수 없습니다.", vm.ErrorMessage);
            Assert.Contains(UserService.LocalFallbackUsername, vm.ErrorMessage);
        }

        [Fact]
        public async Task SSO_enabled_web_rate_limited_shows_wait_message()
        {
            var ssoOn = new WebSsoConfig { Enabled = true, WebServerUrl = "http://localhost:5292" };
            var vm = new LoginViewModel(_userService, ssoOn,
                url => ClientFactory(HttpStatusCode.TooManyRequests, "", retryAfterSeconds: 37));

            vm.Username = "alice";
            vm.Password = "x";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.False(vm.IsAuthenticated);
            Assert.Equal("로그인 시도가 너무 잦습니다. 37초 뒤 다시 시도하세요.", vm.ErrorMessage);
        }

        [Fact]
        public async Task SSO_enabled_web_unexpected_response_is_not_reported_as_network_down()
        {
            var ssoOn = new WebSsoConfig { Enabled = true, WebServerUrl = "http://localhost:5292" };
            var vm = new LoginViewModel(_userService, ssoOn,
                url => ClientFactory(HttpStatusCode.NotFound, ""));

            vm.Username = "alice";
            vm.Password = "x";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.False(vm.IsAuthenticated);
            Assert.StartsWith("Web 서버가 로그인 요청에 예상하지 못한 응답을 보냈습니다.", vm.ErrorMessage);
            Assert.DoesNotContain("네트워크", vm.ErrorMessage);
        }

        [Fact]
        public async Task SSO_enabled_factory_blocked_by_security_policy_shows_error_not_crash()
        {
            // WebAuthClient ctor 의 InsecureUrlGuard 가 Production + 원격 http 를 거부하는
            // 상황 — RelayCommand 로 예외가 새지 않고 안내 메시지로 표시돼야 한다.
            var ssoOn = new WebSsoConfig { Enabled = true, WebServerUrl = "http://192.168.0.10:5292" };
            var vm = new LoginViewModel(_userService, ssoOn,
                url => throw new InvalidOperationException("보안 정책 위반 — Production 모드에서 HTTPS 가 필수입니다."));

            vm.Username = "alice";
            vm.Password = "x";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.False(vm.IsAuthenticated);
            Assert.Contains("보안 정책", vm.ErrorMessage);
        }

        // ─── 입력 검증 ─────────────────────────────────────────

        [Theory]
        [InlineData("", "pw")]
        [InlineData("  ", "pw")]
        [InlineData("user", "")]
        [InlineData("user", "  ")]
        public async Task Empty_input_rejected_with_message(string username, string password)
        {
            var vm = new LoginViewModel(_userService, WebSsoConfig.Disabled,
                url => throw new InvalidOperationException("should not call Web"));

            vm.Username = username;
            vm.Password = password;
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.False(vm.IsAuthenticated);
            Assert.False(string.IsNullOrEmpty(vm.ErrorMessage));
        }

        [Fact]
        public void IsWebSsoEnabled_reflects_config()
        {
            var vmOff = new LoginViewModel(_userService, WebSsoConfig.Disabled, _ => null!);
            Assert.False(vmOff.IsWebSsoEnabled);

            var vmOn = new LoginViewModel(_userService,
                new WebSsoConfig { Enabled = true, WebServerUrl = "http://x" }, _ => null!);
            Assert.True(vmOn.IsWebSsoEnabled);
        }

        // ─── helper ─────────────────────────────────────────────

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _body;
            private readonly int? _retryAfterSeconds;
            public StubHandler(HttpStatusCode status, string body, int? retryAfterSeconds = null)
            { _status = status; _body = body; _retryAfterSeconds = retryAfterSeconds; }
            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var resp = new HttpResponseMessage(_status)
                {
                    Content = new StringContent(_body, Encoding.UTF8, "application/json")
                };
                if (_retryAfterSeconds is { } s)
                    resp.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(s));
                return Task.FromResult(resp);
            }
        }
    }
}

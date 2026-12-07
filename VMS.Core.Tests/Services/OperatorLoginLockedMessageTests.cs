using System;
using System.Net.Http;
using System.Net.Http.Headers;
using VMS.Core.Services;
using Xunit;

namespace VMS.Core.Tests.Services
{
    /// <summary>
    /// 작업자 PIN 연속 실패 잠금 — Web 이 423 + Retry-After(초)로 알려 주면 키오스크가 남은 시간을 말한다
    /// (Web 사용자 로그인과 같은 5회 · 15분, GS 보안성).
    /// </summary>
    public class OperatorLoginLockedMessageTests
    {
        private static HttpResponseMessage Locked(TimeSpan? retryAfter)
        {
            var resp = new HttpResponseMessage(OperatorAuthService.LockedStatus);
            if (retryAfter is { } r) resp.Headers.RetryAfter = new RetryConditionHeaderValue(r);
            return resp;
        }

        [Fact]
        public void Says_how_many_minutes_to_wait()
        {
            using var resp = Locked(TimeSpan.FromSeconds(14 * 60 + 5));
            var msg = OperatorAuthService.DescribeLocked(resp);
            Assert.Contains("잠겼습니다", msg);
            Assert.Contains("15분 뒤", msg);   // 올림
            Assert.Contains("PIN 을 다시 정하면", msg);
        }

        [Fact]
        public void Less_than_a_minute_still_says_one_minute()
        {
            using var resp = Locked(TimeSpan.FromSeconds(20));
            Assert.Contains("1분 뒤", OperatorAuthService.DescribeLocked(resp));
        }

        [Fact]
        public void Without_retry_after_it_still_explains_the_lock()
        {
            using var resp = Locked(null);
            var msg = OperatorAuthService.DescribeLocked(resp);
            Assert.Contains("잠겼습니다", msg);
            Assert.Contains("잠시 뒤", msg);
        }

        [Fact]
        public void Status_is_423() => Assert.Equal(423, (int)OperatorAuthService.LockedStatus);
    }
}

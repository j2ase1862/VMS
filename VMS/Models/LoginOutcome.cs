namespace VMS.Models
{
    public enum LoginFailure
    {
        None,
        /// <summary>없는 사용자 · 틀린 비밀번호 · 잘못된 입력 — 어느 쪽인지 알려 주지 않는다</summary>
        InvalidCredentials,
        /// <summary>연속 실패로 잠김</summary>
        LockedOut,
        /// <summary>비상 계정 local-admin 의 비밀번호가 정해지지 않았거나 예전 초기값 그대로</summary>
        LocalFallbackPasswordNotSet,
    }

    /// <summary>로컬 로그인 결과. <see cref="Message"/> 는 로그인 창에 그대로 보여 주는 문장이다.</summary>
    public sealed record LoginOutcome(bool Success, LoginFailure Failure, TimeSpan? LockedFor = null)
    {
        public static LoginOutcome Ok { get; } = new(true, LoginFailure.None);
        public static LoginOutcome Fail(LoginFailure failure) => new(false, failure);
        public static LoginOutcome Locked(TimeSpan remaining) => new(false, LoginFailure.LockedOut, remaining);

        public string Message => Failure switch
        {
            LoginFailure.None => string.Empty,
            LoginFailure.LockedOut =>
                $"비밀번호를 {Services.UserService.MaxFailedLoginAttempts}번 연속 틀려 이 계정이 잠겼습니다. " +
                $"{Math.Max(1, (int)Math.Ceiling((LockedFor ?? Services.UserService.LockoutDuration).TotalMinutes))}분 뒤 다시 시도하세요.",
            LoginFailure.LocalFallbackPasswordNotSet =>
                "비상 계정 local-admin 의 비밀번호가 아직 정해지지 않았습니다. " +
                "VMS 설정 마법사 2단계에서 local-admin 비밀번호를 정한 뒤 로그인하세요.",
            // 몇 번째인지(1/5)는 알리지 않는다 — 없는 계정에는 셀 횟수가 없어 숫자가 나오는 순간 계정이 있다는 뜻이 된다.
            // 대신 규칙을 늘 함께 보여 준다.
            _ => "사용자명 또는 비밀번호가 올바르지 않습니다. " + LoginMessages.LockoutRule,
        };
    }

    /// <summary>로그인 창 실패 문장 — 로컬 · Web(SSO) 경로가 같은 말투를 쓰도록 한곳에 둔다.</summary>
    public static class LoginMessages
    {
        /// <summary>"같은 계정으로 5번 연속 틀리면 15분 동안 잠깁니다."</summary>
        public static string LockoutRule =>
            $"같은 계정으로 {Services.UserService.MaxFailedLoginAttempts}번 연속 틀리면 " +
            $"{(int)Services.UserService.LockoutDuration.TotalMinutes}분 동안 잠깁니다.";

        /// <summary>
        /// Web(SSO) 로그인 실패 문장. Web 은 계정 열거를 막으려고 틀린 비밀번호 · 없는 계정 · 잠긴 계정 ·
        /// 승인 대기를 모두 같은 401 로 주므로 그 넷은 한 문장으로 안내하고, 서버가 답한 경우와
        /// 서버에 닿지 못한 경우만 나눈다 — 닿지 못했을 때만 비상 계정 local-admin 을 안내한다.
        /// </summary>
        public static string DescribeWebFailure(Core.Services.WebAuthResult result) => result.Kind switch
        {
            Core.Services.WebAuthResultKind.InvalidCredentials =>
                "사용자명 또는 비밀번호가 올바르지 않습니다. " + LockoutRule +
                " 잠긴 동안과 Web 승인 대기 중에도 이 안내가 나옵니다.",
            Core.Services.WebAuthResultKind.TooManyAttempts =>
                "로그인 시도가 너무 잦습니다. " +
                (result.RetryAfter is { } wait && wait > TimeSpan.Zero
                    ? $"{Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds))}초 뒤 다시 시도하세요."
                    : "1분쯤 뒤 다시 시도하세요."),
            Core.Services.WebAuthResultKind.WebUnreachable =>
                "Web 서버에 연결할 수 없습니다. " +
                $"네트워크 단절 시에는 비상 계정 '{Services.UserService.LocalFallbackUsername}' 만 로그인 가능합니다.",
            _ =>
                "Web 서버가 로그인 요청에 예상하지 못한 응답을 보냈습니다. 잠시 뒤 다시 시도하고, 계속되면 관리자에게 알리세요.",
        };
    }
}

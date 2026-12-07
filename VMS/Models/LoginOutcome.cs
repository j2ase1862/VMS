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
            _ => "사용자명 또는 비밀번호가 올바르지 않습니다.",
        };
    }
}

using System.Threading;
using System.Threading.Tasks;
using VMS.Core.Services;
using VMS.Models;

namespace VMS.Interfaces
{
    public interface IUserService
    {
        User? CurrentUser { get; }
        bool IsLoggedIn { get; }

        bool Authenticate(string username, string password);

        /// <summary>로컬 로그인 — 거절 이유(연속 실패 잠금 · local-admin 비밀번호 미설정 등)와 화면 문장을 함께 돌려준다.</summary>
        LoginOutcome AuthenticateDetailed(string username, string password);

        /// <summary>
        /// BODA.VMS.Web 의 /api/auth/login 으로 SSO 위임. Web 응답이 Success 면 CurrentUser 를
        /// in-memory User 로 set (DB 영속 없음). 실패 분기는 AuditLog 기록 + false 반환 — 호출자가
        /// 비상 로컬 폴백 여부 판단 (SSO Migration Plan §2.2). (SSO PR2)
        /// </summary>
        Task<bool> AuthenticateViaWebAsync(string username, string password,
            WebAuthClient client, CancellationToken ct = default);

        /// <summary>
        /// <see cref="AuthenticateViaWebAsync"/> 와 같되 결과 종류(틀림 · 횟수 제한 · 서버에 닿지 못함 · 서버 오류)를
        /// 돌려준다 — 로그인 창이 "비밀번호가 틀렸다" 와 "네트워크가 끊겼다" 를 다르게 안내하는 데 쓴다.
        /// </summary>
        Task<WebAuthResult> AuthenticateViaWebDetailedAsync(string username, string password,
            WebAuthClient client, CancellationToken ct = default);

        void Logout();
        /// <summary>권한 판정 — 거부되면 감사 로그(PermissionDenied)를 남긴다. 실제 조작 시도에 쓴다.</summary>
        bool HasPermission(UserPermission permission);

        /// <summary>권한 판정만 — 감사 로그를 남기지 않는다. 화면의 버튼 활성 · 표시 여부에 쓴다 (VM-22).</summary>
        bool IsGranted(UserPermission permission);

        /// <summary>
        /// 초기 admin 계정 시드 — Option C (2026-06-04): 디폴트 admin/admin123 시드 제거 후
        /// AppSetup wizard 가 호출. 이미 존재하면 false (보존). 빈 비밀번호 / 길이 8 미만 거부.
        /// </summary>
        bool SeedInitialAdmin(string password, string displayName = "Administrator");

        /// <summary>
        /// 비상 local-admin 비밀번호 변경 — AppSetup wizard 가 호출 (SSO PR4).
        /// 빈 값이면 무동작. BCrypt 해시로만 저장.
        /// </summary>
        bool SetLocalFallbackPassword(string newPassword);

        bool CreateUser(string username, string password, string displayName, UserGrade grade);
        bool UpdateUser(int userId, string displayName, UserGrade grade);
        bool ChangePassword(int userId, string newPassword);
        bool DeleteUser(int userId);
        List<User> GetAllUsers();
    }
}

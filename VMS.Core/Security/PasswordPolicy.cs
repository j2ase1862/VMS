using System.Linq;

namespace VMS.Core.Security
{
    /// <summary>
    /// 데스크톱 시스템 사용자 비밀번호 규칙 — Web(BODA.VMS.Web <c>Validators/PasswordPolicy</c>)과 같은 정의다.
    /// 대문자 · 소문자 · 숫자 · 특수문자 가운데 3종 이상이면 8자 이상, 2종이면 10자 이상 (KISA 패스워드 가이드).
    /// 새로 정하거나 바꾸는 비밀번호에만 적용한다 — 이미 쓰고 있는 비밀번호는 바꿀 때까지 그대로 통한다.
    /// <para>AppSetup 은 VMS.Core 를 참조하지 않아 이 파일을 Linked Compile 한다(ProductInfo 와 같은 방식, PRODUCTINFO_INTERNAL).</para>
    /// </summary>
#if PRODUCTINFO_INTERNAL
    internal
#else
    public
#endif
    static class PasswordPolicy
    {
        /// <summary>화면 안내 문구 — 입력란 옆 · 오류 창에 같은 문장을 쓴다.</summary>
        public const string Rule = "비밀번호는 대문자 · 소문자 · 숫자 · 특수문자 가운데 3종을 섞으면 8자 이상, 2종이면 10자 이상이어야 합니다.";

        public static int CharacterClasses(string? password)
        {
            if (string.IsNullOrEmpty(password)) return 0;
            int classes = 0;
            if (password.Any(char.IsUpper)) classes++;
            if (password.Any(char.IsLower)) classes++;
            if (password.Any(char.IsDigit)) classes++;
            if (password.Any(c => !char.IsLetterOrDigit(c))) classes++;
            return classes;
        }

        public static bool IsComplexEnough(string? password)
        {
            if (string.IsNullOrEmpty(password)) return false;
            int classes = CharacterClasses(password);
            return (classes >= 3 && password.Length >= 8) || (classes >= 2 && password.Length >= 10);
        }
    }
}

using System;
using System.IO;
using Microsoft.Data.Sqlite;
using VMS.Core.Security;
using VMS.Models;
using VMS.Services;
using VMS.ViewModels;
using Xunit;

namespace VMS.Tests.Services
{
    /// <summary>
    /// 데스크톱 시스템 사용자 로그인 잠금 — Web 사용자 로그인과 같은 규칙(연속 5회 실패 → 15분 잠금).
    /// GS 보안성: 무차별 대입을 막는 장치가 데스크톱 로그인에 없었다.
    /// </summary>
    public class UserServiceLockoutTests : IDisposable
    {
        private const string Pw = "Engineer#1";
        private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"users_lock_{Guid.NewGuid():N}");
        private readonly UserService _service;
        private readonly int _userId;

        public UserServiceLockoutTests()
        {
            _service = new UserService(_tempDir);
            Assert.True(_service.CreateUser("eng", Pw, "Engineer", UserGrade.Engineer));
            _userId = _service.GetAllUsers().Find(u => u.Username == "eng")!.UserId;
        }

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            try { Directory.Delete(_tempDir, recursive: true); } catch { /* best effort */ }
        }

        private LoginOutcome Fail() => _service.AuthenticateDetailed("eng", "wrong-password");

        private void SetLockoutUntil(DateTime? until)
        {
            using var conn = new SqliteConnection($"Data Source={Path.Combine(_tempDir, "BodaVision.db")}");
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Users SET LockoutUntil = @u WHERE Username = 'eng'";
            cmd.Parameters.AddWithValue("@u", until is { } t ? t.ToString("o") : DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        [Fact]
        public void Five_consecutive_failures_lock_the_account_for_15_minutes()
        {
            for (int i = 0; i < UserService.MaxFailedLoginAttempts - 1; i++)
                Assert.Equal(LoginFailure.InvalidCredentials, Fail().Failure);

            var fifth = Fail();
            Assert.Equal(LoginFailure.LockedOut, fifth.Failure);
            Assert.Contains("15분", fifth.Message);

            // 잠긴 동안에는 맞는 비밀번호도 받지 않는다
            var right = _service.AuthenticateDetailed("eng", Pw);
            Assert.False(right.Success);
            Assert.Equal(LoginFailure.LockedOut, right.Failure);
            Assert.Null(_service.CurrentUser);
        }

        [Fact]
        public void Lock_survives_a_restart()
        {
            for (int i = 0; i < UserService.MaxFailedLoginAttempts; i++) Fail();

            var restarted = new UserService(_tempDir);
            Assert.Equal(LoginFailure.LockedOut, restarted.AuthenticateDetailed("eng", Pw).Failure);
        }

        [Fact]
        public void After_the_lock_expires_the_right_password_works_and_the_count_starts_over()
        {
            for (int i = 0; i < UserService.MaxFailedLoginAttempts; i++) Fail();
            SetLockoutUntil(DateTime.UtcNow.AddSeconds(-1));

            Assert.True(_service.AuthenticateDetailed("eng", Pw).Success);
            // 다시 5번 허용 — 4번 틀려도 잠기지 않는다
            for (int i = 0; i < UserService.MaxFailedLoginAttempts - 1; i++)
                Assert.Equal(LoginFailure.InvalidCredentials, Fail().Failure);
        }

        [Fact]
        public void A_successful_login_resets_the_failure_count()
        {
            for (int i = 0; i < 3; i++) Fail();
            Assert.True(_service.Authenticate("eng", Pw));
            for (int i = 0; i < 4; i++)
                Assert.Equal(LoginFailure.InvalidCredentials, Fail().Failure);
        }

        [Fact]
        public void Setting_a_new_password_unlocks_the_account()
        {
            for (int i = 0; i < UserService.MaxFailedLoginAttempts; i++) Fail();
            Assert.True(_service.ChangePassword(_userId, "Changed#123"));
            Assert.True(_service.Authenticate("eng", "Changed#123"));
        }

        [Fact]
        public void Unknown_user_is_not_told_apart_from_a_wrong_password()
        {
            var outcome = _service.AuthenticateDetailed("nobody", "whatever");
            Assert.Equal(LoginFailure.InvalidCredentials, outcome.Failure);
            Assert.Equal(Fail().Message, outcome.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task Login_window_shows_the_lock_message()
        {
            for (int i = 0; i < UserService.MaxFailedLoginAttempts; i++) Fail();
            var vm = new LoginViewModel(_service, WebSsoConfig.Disabled,
                _ => throw new InvalidOperationException("Web 호출 없음"));
            vm.Username = "eng";
            vm.Password = Pw;
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.False(vm.IsAuthenticated);
            Assert.Contains("잠겼습니다", vm.ErrorMessage);
        }

        [Fact]
        public void Existing_database_gains_the_lock_columns()
        {
            // 잠금 열이 없던 예전 DB — 열려도 깨지지 않고 열이 더해진다
            var oldDir = Path.Combine(Path.GetTempPath(), $"users_old_{Guid.NewGuid():N}");
            Directory.CreateDirectory(oldDir);
            try
            {
                using (var conn = new SqliteConnection($"Data Source={Path.Combine(oldDir, "BodaVision.db")}"))
                {
                    conn.Open();
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"CREATE TABLE Users (UserId INTEGER PRIMARY KEY AUTOINCREMENT, Username TEXT NOT NULL UNIQUE COLLATE NOCASE,
                        PasswordHash TEXT NOT NULL, DisplayName TEXT NOT NULL, Grade INTEGER NOT NULL DEFAULT 0, CreatedAt TEXT NOT NULL, LastLoginAt TEXT);
                        INSERT INTO Users (Username, PasswordHash, DisplayName, Grade, CreatedAt) VALUES ('old', @h, 'Old', 1, '2026-01-01T00:00:00Z');";
                    cmd.Parameters.AddWithValue("@h", BCrypt.Net.BCrypt.HashPassword("weak1"));   // 예전 규칙으로 만든 비밀번호도 계속 통한다
                    cmd.ExecuteNonQuery();
                }
                SqliteConnection.ClearAllPools();

                var svc = new UserService(oldDir);
                Assert.True(svc.Authenticate("old", "weak1"));
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                try { Directory.Delete(oldDir, recursive: true); } catch { /* best effort */ }
            }
        }
    }

    /// <summary>비밀번호 규칙 — Web(BODA.VMS.Web Validators/PasswordPolicy)과 같아야 한다.</summary>
    public class PasswordPolicyTests
    {
        [Theory]
        [InlineData("Abcd123!", true)]      // 4종 8자
        [InlineData("abcd123!", true)]      // 3종 8자
        [InlineData("abcd1234", false)]     // 2종 8자
        [InlineData("abcde12345", true)]    // 2종 10자
        [InlineData("abcdefghij", false)]   // 1종 10자
        [InlineData("Ab1!", false)]         // 4종 4자
        [InlineData("", false)]
        [InlineData(null, false)]
        public void Same_rule_as_web(string? password, bool ok) => Assert.Equal(ok, PasswordPolicy.IsComplexEnough(password));

        [Fact]
        public void Weak_passwords_are_refused_when_creating_or_changing()
        {
            var dir = Path.Combine(Path.GetTempPath(), $"users_pol_{Guid.NewGuid():N}");
            try
            {
                var svc = new UserService(dir);
                Assert.False(svc.CreateUser("op", "1234", "Operator", UserGrade.Operator));
                Assert.False(svc.SeedInitialAdmin("admin123"));
                Assert.True(svc.CreateUser("op", "Operator#1", "Operator", UserGrade.Operator));
                var id = svc.GetAllUsers().Find(u => u.Username == "op")!.UserId;
                Assert.False(svc.ChangePassword(id, "short"));
                Assert.True(svc.Authenticate("op", "Operator#1"), "거부된 변경은 비밀번호를 바꾸지 않는다");
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                try { Directory.Delete(dir, recursive: true); } catch { /* best effort */ }
            }
        }
    }
}

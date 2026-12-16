using System;
using System.IO;
using VMS.Camera.Configuration;
using VMS.Core.Imaging;
using Xunit;

namespace VMS.Core.Tests.Imaging
{
    /// <summary>
    /// imageSave.imageKind 로드 — 키가 없거나 알 수 없는 값이면 종전 동작(판정 화면),
    /// 있으면 대소문자 무시로 그대로. 실제 system_config.json 경로를 읽으므로 별도 인스턴스로 격리한다.
    /// </summary>
    [Collection("AppDataPathsState")]
    public class ImageSaveOptionsImageKindTests : IDisposable
    {
        private readonly string? _origEnvValue;
        private readonly string _root;

        public ImageSaveOptionsImageKindTests()
        {
            _origEnvValue = Environment.GetEnvironmentVariable(AppDataPaths.EnvVarName);
            Environment.SetEnvironmentVariable(AppDataPaths.EnvVarName, "ut-imgkind-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            AppDataPaths.ResetForTests();
            _root = AppDataPaths.Root;
            Directory.CreateDirectory(_root);
        }

        public void Dispose()
        {
            try { if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true); } catch { }
            Environment.SetEnvironmentVariable(AppDataPaths.EnvVarName, _origEnvValue);
            AppDataPaths.ResetForTests();
        }

        [Fact]
        public void Default_is_result_image_when_key_missing()
        {
            File.WriteAllText(AppDataPaths.SystemConfigFile, "{\"imageSave\":{\"saveNgImages\":true}}");
            Assert.Equal(SavedImageKind.Result, ImageSaveOptions.LoadFromAppData().ImageKind);
            Assert.Equal(SavedImageKind.Result, new ImageSaveOptions().ImageKind);
        }

        [Theory]
        [InlineData("Original", SavedImageKind.Original)]
        [InlineData("both", SavedImageKind.Both)]
        [InlineData("RESULT", SavedImageKind.Result)]
        public void Known_values_are_read_case_insensitively(string raw, SavedImageKind expected)
        {
            File.WriteAllText(AppDataPaths.SystemConfigFile,
                "{\"imageSave\":{\"saveNgImages\":true,\"imageKind\":\"" + raw + "\"}}");
            Assert.Equal(expected, ImageSaveOptions.LoadFromAppData().ImageKind);
        }

        [Theory]
        [InlineData("\"Raw\"")]
        [InlineData("\"7\"")]
        [InlineData("2")]
        [InlineData("null")]
        public void Unknown_or_non_string_values_fall_back_to_result(string rawJson)
        {
            File.WriteAllText(AppDataPaths.SystemConfigFile,
                "{\"imageSave\":{\"saveNgImages\":true,\"baseDir\":\"C:\\\\img\",\"imageKind\":" + rawJson + "}}");
            var o = ImageSaveOptions.LoadFromAppData();
            Assert.Equal(SavedImageKind.Result, o.ImageKind);
            // 잘못된 값 하나 때문에 나머지 설정까지 버리지 않는다.
            Assert.True(o.SaveNgImages);
            Assert.Equal(@"C:\img", o.BaseDir);
        }
    }
}

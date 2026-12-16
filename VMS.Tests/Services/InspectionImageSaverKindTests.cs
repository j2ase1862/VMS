using System;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VMS.Core.Imaging;
using VMS.Services;
using Xunit;

namespace VMS.Tests.Services
{
    /// <summary>
    /// 로컬 판정 이미지 저장의 "저장할 이미지" 선택 — 판정 화면(기본) · 원본 · 둘 다.
    /// 둘 다면 원본이 같은 폴더에 주 이미지 이름 + "_original" 로 짝지어 남고, 검사 이력 연결(ImageSaved)은 주 이미지 하나뿐.
    /// </summary>
    public class InspectionImageSaverKindTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ut-imgsaver-" + Guid.NewGuid().ToString("N").Substring(0, 8));

        public void Dispose()
        {
            try { if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true); } catch { }
        }

        [Fact]
        public void Result_kind_keeps_previous_behavior()
        {
            var screen = Bmp(1); var original = Bmp(2);
            var (primary, extra) = InspectionImageSaver.SelectImages(SavedImageKind.Result, screen, original);
            Assert.Same(screen, primary);
            Assert.Null(extra);
        }

        [Fact]
        public void Original_kind_saves_only_the_original()
        {
            var screen = Bmp(1); var original = Bmp(2);
            var (primary, extra) = InspectionImageSaver.SelectImages(SavedImageKind.Original, screen, original);
            Assert.Same(original, primary);
            Assert.Null(extra);
        }

        [Fact]
        public void Original_kind_without_original_falls_back_to_screen_image()
        {
            var screen = Bmp(1);
            var (primary, extra) = InspectionImageSaver.SelectImages(SavedImageKind.Original, screen, null);
            Assert.Same(screen, primary);
            Assert.Null(extra);
        }

        [Fact]
        public void Both_kind_adds_original_but_not_the_same_picture_twice()
        {
            var screen = Bmp(1); var original = Bmp(2);
            var (primary, extra) = InspectionImageSaver.SelectImages(SavedImageKind.Both, screen, original);
            Assert.Same(screen, primary);
            Assert.Same(original, extra);

            // 오버레이가 없어 원본이 곧 화면 이미지면 한 장만.
            (primary, extra) = InspectionImageSaver.SelectImages(SavedImageKind.Both, screen, screen);
            Assert.Same(screen, primary);
            Assert.Null(extra);
            (_, extra) = InspectionImageSaver.SelectImages(SavedImageKind.Both, screen, null);
            Assert.Null(extra);
        }

        [Fact]
        public void Both_writes_pair_with_suffix_and_reports_only_primary()
        {
            var opts = new ImageSaveOptions { SaveNgImages = true, BaseDir = _dir, ImageKind = SavedImageKind.Both };
            var ctx = new InspectionImageContext { Ok = false, CameraName = "Cam1", Timestamp = new DateTime(2026, 12, 16, 9, 0, 0) };

            int reported = 0; string? reportedPath = null;
            void Handler(InspectionImageContext c, string p) { if (ReferenceEquals(c, ctx)) { reported++; reportedPath = p; } }
            InspectionImageSaver.ImageSaved += Handler;
            try
            {
                // 같은 이름이 두 번 나오면(타임스탬프 동일) 두 번째 짝은 " (1)" 이 붙은 이름끼리 맞춰진다.
                InspectionImageSaver.WriteToDisk(opts, Bmp(1), Bmp(2), ctx);
                InspectionImageSaver.WriteToDisk(opts, Bmp(1), Bmp(2), ctx);
            }
            finally { InspectionImageSaver.ImageSaved -= Handler; }

            var ngDir = Path.Combine(_dir, "2026-12-16", "NG");
            var names = Directory.GetFiles(ngDir).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(new[]
            {
                "NG_Cam1_20261216_090000_000 (1).png",
                "NG_Cam1_20261216_090000_000 (1)_original.png",
                "NG_Cam1_20261216_090000_000.png",
                "NG_Cam1_20261216_090000_000_original.png",
            }, names);

            Assert.Equal(2, reported);
            Assert.DoesNotContain("_original", Path.GetFileName(reportedPath));

            // 원본 파일에는 정말 원본 픽셀이 들어갔다.
            Assert.Equal(2, PixelSeed(Path.Combine(ngDir, "NG_Cam1_20261216_090000_000_original.png")));
            Assert.Equal(1, PixelSeed(Path.Combine(ngDir, "NG_Cam1_20261216_090000_000.png")));
        }

        private static BitmapSource Bmp(byte seed)
        {
            const int w = 8, h = 4;
            var pixels = Enumerable.Repeat(seed, w * h * 3).ToArray();
            var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr24, null, pixels, w * 3);
            bmp.Freeze();
            return bmp;
        }

        private static int PixelSeed(string path)
        {
            using var fs = File.OpenRead(path);
            var frame = BitmapDecoder.Create(fs, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
            var conv = new FormatConvertedBitmap(frame, PixelFormats.Bgr24, null, 0);
            var px = new byte[3];
            conv.CopyPixels(new System.Windows.Int32Rect(0, 0, 1, 1), px, 3, 0);
            return px[0];
        }
    }
}

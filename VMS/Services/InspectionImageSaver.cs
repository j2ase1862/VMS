using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using VMS.Core.Imaging;

namespace VMS.Services
{
    /// <summary>
    /// 검사 판정 결과 이미지를 <see cref="ImageSaveOptions"/> 설정에 따라 디스크에 기록.
    /// 폴더 구조: {BaseDir}\{yyyy-MM-dd}\{OK|NG}\{규칙 파일명}.{확장자}
    /// WPF <see cref="BitmapEncoder"/> 로 포맷/품질을 적용 — OpenCV 의존 없음.
    /// 인코딩/쓰기는 UI 스레드를 막지 않도록 백그라운드에서 수행하며,
    /// 실패는 검사 흐름을 중단시키지 않게 삼킨다(Debug 로그만).
    /// </summary>
    public static class InspectionImageSaver
    {
        /// <summary>
        /// 이미지가 디스크에 기록된 뒤 백그라운드 스레드에서 발생 — (컨텍스트, 저장된 전체 경로).
        /// 로컬 검사 이력이 상관 키로 이미지 경로를 연결하는 데 사용. 핸들러 예외는 삼킨다.
        /// </summary>
        public static event Action<InspectionImageContext, string>? ImageSaved;

        /// <summary>
        /// 판정(ctx.Ok)에 해당하는 저장이 활성화되어 있고 BaseDir 가 지정된 경우에만
        /// 이미지를 비동기로 디스크에 저장. 그 외에는 즉시 반환.
        /// </summary>
        /// <param name="image">판정 화면 이미지(결과 그래픽 포함).</param>
        /// <param name="originalImage">검사 입력 원본. null 이면 원본 저장 자리에 판정 화면 이미지를 쓴다.</param>
        public static void Save(ImageSaveOptions? options, BitmapSource? image, BitmapSource? originalImage,
                                InspectionImageContext? context)
        {
            if (options == null || image == null || context == null) return;

            var enabled = context.Ok ? options.SaveOkImages : options.SaveNgImages;
            if (!enabled) return;

            if (string.IsNullOrWhiteSpace(options.BaseDir)) return;

            var (primary, extraOriginal) = SelectImages(options.ImageKind, image, originalImage);

            // 크로스 스레드 인코딩을 위해 frozen 보장 — 가변 BitmapSource 는 클론 후 freeze.
            var frozenPrimary = EnsureFrozen(primary);
            var frozenOriginal = extraOriginal == null ? null : EnsureFrozen(extraOriginal);

            var opts = options;
            var ctx = context;
            _ = Task.Run(() => WriteToDisk(opts, frozenPrimary, frozenOriginal, ctx));
        }

        /// <summary>
        /// 저장 종류에 따라 (주 이미지, 덧붙일 원본)을 고른다. 주 이미지는 원래 이름으로 저장되고
        /// 검사 이력에 연결된다. 덧붙일 원본은 "둘 다"일 때만 있다.
        /// 원본이 없으면(오버레이 없이 원본이 곧 화면인 경우 등) 원본 자리에 화면 이미지를 쓰고,
        /// 같은 그림을 두 번 저장하지 않는다.
        /// </summary>
        internal static (BitmapSource Primary, BitmapSource? ExtraOriginal) SelectImages(
            SavedImageKind kind, BitmapSource image, BitmapSource? originalImage)
        {
            var original = originalImage ?? image;
            return kind switch
            {
                SavedImageKind.Original => (original, null),
                SavedImageKind.Both => (image, ReferenceEquals(original, image) ? null : original),
                _ => (image, null),
            };
        }

        private static BitmapSource EnsureFrozen(BitmapSource image)
        {
            if (image.IsFrozen) return image;
            var clone = image.Clone();
            clone.Freeze();
            return clone;
        }

        internal static void WriteToDisk(ImageSaveOptions opts, BitmapSource image, BitmapSource? extraOriginal,
                                         InspectionImageContext ctx)
        {
            try
            {
                // {BaseDir}\{연월일}\{OK|NG}
                var dateFolder = ctx.Timestamp.ToString("yyyy-MM-dd");
                var verdictFolder = ctx.Ok ? "OK" : "NG";
                var dir = Path.Combine(opts.BaseDir, dateFolder, verdictFolder);
                Directory.CreateDirectory(dir);

                var ext = ImageSaveOptions.ExtensionFor(opts.Format);
                var baseName = opts.BuildFileName(ctx.ToTokenValues(opts));
                var fullPath = EnsureUniquePath(Path.Combine(dir, $"{baseName}.{ext}"));

                Encode(opts, image, fullPath);

                // 원본은 주 이미지가 실제로 받은 이름(중복 회피 " (1)" 포함) 뒤에 표시를 붙여 짝을 맞춘다.
                if (extraOriginal != null)
                {
                    try
                    {
                        var originalPath = EnsureUniquePath(Path.Combine(dir,
                            Path.GetFileNameWithoutExtension(fullPath) + ImageSaveOptions.OriginalFileSuffix + "." + ext));
                        Encode(opts, extraOriginal, originalPath);
                    }
                    catch (Exception oex)
                    {
                        Debug.WriteLine($"[InspectionImageSaver] 원본 이미지 저장 실패: {oex.Message}");
                    }
                }

                var handler = ImageSaved;
                if (handler != null)
                {
                    try { handler(ctx, fullPath); }
                    catch (Exception hex) { Debug.WriteLine($"[InspectionImageSaver] ImageSaved 핸들러 오류: {hex.Message}"); }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[InspectionImageSaver] {(ctx.Ok ? "OK" : "NG")} 이미지 저장 실패: {ex.Message}");
            }
        }

        private static void Encode(ImageSaveOptions opts, BitmapSource image, string path)
        {
            BitmapEncoder encoder = opts.Format switch
            {
                ImageSaveFormat.Jpeg => new JpegBitmapEncoder { QualityLevel = ImageSaveOptions.ClampQuality(opts.JpegQuality) },
                ImageSaveFormat.Bmp => new BmpBitmapEncoder(),
                ImageSaveFormat.Tiff => new TiffBitmapEncoder { Compression = TiffCompressOption.Zip },
                _ => new PngBitmapEncoder(),
            };
            encoder.Frames.Add(BitmapFrame.Create(image));

            using var stream = new FileStream(path, FileMode.Create, FileAccess.Write);
            encoder.Save(stream);
        }

        /// <summary>
        /// 타임스탬프를 끄는 등 규칙에 따라 파일명이 충돌할 수 있으므로,
        /// 동일 이름이 있으면 " (1)", " (2)" … 를 붙여 덮어쓰기를 방지.
        /// </summary>
        private static string EnsureUniquePath(string path)
        {
            if (!File.Exists(path)) return path;
            var dir = Path.GetDirectoryName(path)!;
            var name = Path.GetFileNameWithoutExtension(path);
            var ext = Path.GetExtension(path);
            for (int i = 1; i < 10000; i++)
            {
                var candidate = Path.Combine(dir, $"{name} ({i}){ext}");
                if (!File.Exists(candidate)) return candidate;
            }
            return path;
        }
    }
}

using System;
using System.IO;
using System.Linq;
using OpenCvSharp;
using VMS.VisionSetup.VisionTools.BlobAnalysis;
using VMS.VisionSetup.VisionTools.CodeReading;
using VMS.VisionSetup.VisionTools.Identification;
using Xunit;
using Xunit.Abstractions;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// GS 인쇄 타겟 설계 사전 확인 — 모의 촬영 영상(PDF 렌더 + 흐림·잡음)에 제품 도구를 직접 돌려
    /// 기대 판정(OK/NG)이 설계대로 나오는지 본다. 환경 의존(VMS_GS_SIM) — CI 는 *Diagnostic* 필터로 제외하는 진단.
    /// </summary>
    public class GsPrintTargetsPrecheckDiagnosticTests
    {
        private static readonly string SimDir = Environment.GetEnvironmentVariable("VMS_GS_SIM") ?? "";
        private const string Tessdata = @"D:\Repo\VMS\VMS.VisionSetup\bin\Debug\net8.0-windows7.0\tessdata";
        // 권장 ROI = 시야 중심 ±40 x ±30 mm (24.48 px/mm)
        private static readonly Rect Roi = new(245, 290, 1958, 1468);

        private readonly ITestOutputHelper _out;
        public GsPrintTargetsPrecheckDiagnosticTests(ITestOutputHelper o) => _out = o;

        private Mat Load(string name) => Cv2.ImRead(Path.Combine(SimDir, name), ImreadModes.Color);

        private static string D(VMS.VisionSetup.Models.VisionResult r, string k) =>
            r.Data.TryGetValue(k, out var v) ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) ?? "" : "-";

        [Fact]
        public void Diagnostic_GsPrintTargets_Precheck()
        {
            if (!Directory.Exists(SimDir)) { _out.WriteLine("VMS_GS_SIM 없음 — 스킵"); return; }

            // ── Blob ──
            foreach (var id in new[] { "BL01", "BL02", "BL03", "BL04", "BL05" })
            {
                using var img = Load($"SIM_{id}.png");
                using var roi = new Mat(img, Roi);
                var t = new BlobTool
                {
                    SegmentationPolarity = SegmentationPolarity.DarkOnLight,
                    MinCircularity = 0.8,
                };
                var r = t.Execute(roi);
                _out.WriteLine($"[Blob] {id} ok={r.Success} count={D(r, "BlobCount")} total={D(r, "TotalArea")} | {r.Message}");
            }

            // ── DataMatrix (본 페이지 + 손상 후보) ──
            var dmFiles = new[] { "SIM_DM01.png", "SIM_DM02.png", "SIM_DM03.png", "SIM_DM04.png" }
                .Concat(Directory.GetFiles(SimDir, "DMC_*.png").Select(Path.GetFileName)!);
            foreach (var f in dmFiles)
            {
                using var img = Load(f!);
                var t = new CodeReaderTool
                {
                    CodeReaderMode = CodeReaderMode.DataMatrix,
                    EnableQualityGrading = true,
                };
                var r = t.Execute(img);
                _out.WriteLine($"[DM] {f} ok={r.Success} text={D(r, "DecodedText")} n={D(r, "CodeCount")} grade={D(r, "OverallGrade")} ppm={D(r, "PixelsPerModule")} gs1={D(r, "Gs1Formatted")} | {r.Message}");
            }

            // ── OCR (Tesseract) ──
            foreach (var id in new[] { "OC01", "OC02", "OC03", "OC04" })
            {
                using var img = Load($"SIM_{id}.png");
                using var roi = new Mat(img, new Rect(1224 - 550, 1024 - 110, 1100, 220));   // 글자 줄 ±22.5 x ±4.5 mm
                var t = new OCRTool
                {
                    TessdataPath = Tessdata,
                    EnableVerification = true,
                    UseRegexMatch = true,
                    ExpectedText = @"^LOT \d{6}-A\d{2}$",
                };
                var r = t.Execute(roi);
                _out.WriteLine($"[OCR] {id} ok={r.Success} text='{D(r, "RecognizedText")}' conf={D(r, "Confidence")} | {r.Message}");
            }

            // ── OCV ──
            using (var train = Load("SIM_OV01.png"))
            using (var trainRoi = new Mat(train, Roi))
            {
                var t = new OCVTool { ExpectedText = "VMS2658K" };
                bool ok = t.TrainFromImage(trainRoi, "VMS2658K", out var err);
                _out.WriteLine($"[OCV] train ok={ok} {err}");
                foreach (var id in new[] { "OV01", "OV02", "OV03", "OV04", "OV05" })
                {
                    using var img = Load($"SIM_{id}.png");
                    using var roi = new Mat(img, Roi);
                    var r = t.Execute(roi);
                    _out.WriteLine($"[OCV] {id} ok={r.Success} read={D(r, "ReadString")} cnt={D(r, "CharCount")} bad={D(r, "BadCharCount")} min={D(r, "MinScore")} mean={D(r, "MeanScore")} | {r.Message}");
                }
            }
        }
    }
}

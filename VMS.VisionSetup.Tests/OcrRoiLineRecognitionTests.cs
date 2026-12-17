using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenCvSharp;
using VMS.VisionSetup.Models;
using VMS.VisionSetup.Services;
using VMS.VisionSetup.VisionTools.Identification;
using Xunit;
using Xunit.Abstractions;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// OCR "Read ROI as One Line" — 검출 없이 ROI 를 한 줄로 인식.
    /// 학습하지 않은 기본 검출이 타각을 놓치고, 검출 상자를 1.6배 넓혀 잘라 학습 크롭(라벨 상자)과 모양이 달라
    /// 검출 → 인식 정확도가 인식만보다 크게 낮았다 (합성 S/N, 2026-12-17). 인식 테스트는 동봉 모델이 있을 때만 돈다.
    /// </summary>
    public class OcrRoiLineRecognitionTests
    {
        private readonly ITestOutputHelper _out;
        public OcrRoiLineRecognitionTests(ITestOutputHelper o) => _out = o;

        [Fact]
        public void Option_RoundTrips_And_OldRecipesKeepDetection()
        {
            var original = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx, RecognizeWholeRoi = true };
            var jsonOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            var config = JsonSerializer.Deserialize<ToolConfig>(JsonSerializer.Serialize(ToolSerializer.SerializeTool(original), jsonOpts), jsonOpts)!;
            Assert.True(Assert.IsType<OCRTool>(ToolSerializer.DeserializeTool(config)).RecognizeWholeRoi);

            // 이 옵션이 생기기 전 레시피 — 키가 없으면 종전대로 검출 → 인식
            config.Parameters.Remove("RecognizeWholeRoi");
            Assert.False(Assert.IsType<OCRTool>(ToolSerializer.DeserializeTool(config)).RecognizeWholeRoi);
            Assert.False(new OCRTool().RecognizeWholeRoi);
        }

        [Fact]
        public void SettingsViewModel_RoundTrips_Option()
        {
            var tool = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx };
            var vm = new VMS.VisionSetup.ViewModels.ToolSettings.OCRToolSettingsViewModel(tool);
            Assert.False(vm.RecognizeWholeRoi);

            vm.RecognizeWholeRoi = true;
            Assert.True(tool.RecognizeWholeRoi);
            Assert.True(vm.RecognizeWholeRoi);

            tool.RecognizeWholeRoi = false;
            Assert.False(vm.RecognizeWholeRoi);
        }

        /// <summary>ROI 없이 켜면 영상 전체를 한 줄로 읽는다 — 결과에 이유를 남긴다 (#667 리뷰)</summary>
        [Fact]
        public void WithoutRoi_LeavesAWarning()
        {
            if (!ModelsPresent()) return;
            using var img = new Mat(70, 520, MatType.CV_8UC3, Scalar.All(235));
            Cv2.PutText(img, "LOT 261013-A01", new Point(12, 50), HersheyFonts.HersheyDuplex, 1.4, Scalar.All(20), 2);
            var r = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx, RecognizeWholeRoi = true, UseROI = false }.Execute(img);
            Assert.True(r.Data.ContainsKey("OcrWarning"));
            var withoutOption = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx, UseROI = false }.Execute(img);
            Assert.False(withoutOption.Data.ContainsKey("OcrWarning"));
        }

        [Fact]
        public void Clone_KeepsOption()
        {
            var tool = new OCRTool { RecognizeWholeRoi = true };
            Assert.True(Assert.IsType<OCRTool>(tool.Clone()).RecognizeWholeRoi);
        }

        private bool ModelsPresent()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "models", "ppocr");
            if (File.Exists(Path.Combine(dir, "ch_PP-OCRv4_rec_infer.onnx"))) return true;
            _out.WriteLine("SKIP — PP-OCR 모델 없음(CI)");
            return false;
        }

        /// <summary>ROI 한 장 = 글자 한 줄. 결과는 한 덩어리이고 상자는 ROI 전체다.</summary>
        [Fact]
        public void WholeRoi_ReadsOneLine_AsOneBlock()
        {
            if (!ModelsPresent()) return;
            using var img = new Mat(70, 520, MatType.CV_8UC3, Scalar.All(235));
            Cv2.PutText(img, "LOT 261013-A01", new Point(12, 50), HersheyFonts.HersheyDuplex, 1.4, Scalar.All(20), 2);

            using var engine = new PaddleOcrOnnxEngine();
            var line = engine.RecognizeLine(img);
            _out.WriteLine(string.Join(" | ", line.Select(r => $"{r.Text} ({r.Confidence:F2})")));
            var only = Assert.Single(line);
            Assert.Equal("LOT 261013-A01", only.Text);
            Assert.Equal(new[] { 0f, 520f }, new[] { only.Polygon.Min(p => p.X), only.Polygon.Max(p => p.X) });

            var tool = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx, RecognizeWholeRoi = true };
            var r = tool.Execute(img);
            Assert.True(r.Success, r.Message);
            Assert.Equal("LOT 261013-A01", Convert.ToString(r.Data["RecognizedText"]));
            // 한 줄이면 가장 자신 없는 줄 = 평균 (MLOps 모니터링이 MinConfidence 를 쓴다)
            Assert.Equal(Convert.ToDouble(r.Data["Confidence"]), Convert.ToDouble(r.Data["MinConfidence"]), 3);
        }

        /// <summary>여러 줄이면 MinConfidence 는 평균보다 크지 않다. 못 읽었으면 값이 없다(0 이 아니다).</summary>
        [Fact]
        public void MinConfidence_IsTheWeakestLine_AndAbsentWhenNothingRead()
        {
            if (!ModelsPresent()) return;
            using var img = new Mat(160, 520, MatType.CV_8UC3, Scalar.All(235));
            Cv2.PutText(img, "LOT 261013-A01", new Point(12, 50), HersheyFonts.HersheyDuplex, 1.4, Scalar.All(20), 2);
            Cv2.PutText(img, "SN 7781-0042", new Point(12, 130), HersheyFonts.HersheyDuplex, 1.4, Scalar.All(20), 2);
            var r = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx }.Execute(img);
            _out.WriteLine($"{r.Data["WordConfidences"]} → min {r.Data["MinConfidence"]} / mean {r.Data["Confidence"]}");
            Assert.True(Convert.ToInt32(r.Data["WordCount"]) >= 2);
            Assert.True(Convert.ToDouble(r.Data["MinConfidence"]) <= Convert.ToDouble(r.Data["Confidence"]) + 1e-6);

            using var blank = new Mat(48, 200, MatType.CV_8UC3, Scalar.All(235));
            var none = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx, RecognizeWholeRoi = true, UseROI = false }.Execute(blank);
            Assert.False(none.Data.ContainsKey("MinConfidence"));
        }

        [Fact]
        public void BlankRoi_ReadsNothing()
        {
            if (!ModelsPresent()) return;
            using var blank = new Mat(48, 200, MatType.CV_8UC3, Scalar.All(235));
            using var engine = new PaddleOcrOnnxEngine();
            Assert.Empty(engine.RecognizeLine(blank));
            using var tiny = new Mat(1, 1, MatType.CV_8UC3, Scalar.All(0));
            Assert.Empty(engine.RecognizeLine(tiny));
        }
    }
}

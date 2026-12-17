using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using VMS.Core.Services;
using VMS.Services;
using VMS.VisionSetup.VisionTools.DeepLearning;
using VMS.VisionSetup.VisionTools.Identification;
using Xunit;

namespace VMS.Tests.Services
{
    /// <summary>
    /// 검사 결과에 실어 보내는 DL 신호(신뢰도 + 모델 식별자). MLOps 모니터링이 이 둘로 모델별 신뢰도를 집계한다.
    /// OCR 도구는 신뢰도를 0~100 으로 쓰고 모델 칸 이름도 달라(CustomRecModelPath) 예전에는 통째로 빠졌다.
    /// </summary>
    public class InspectionDlSignalTests : IDisposable
    {
        private readonly string _cacheDir = Path.Combine(Path.GetTempPath(), $"dl_signal_{Guid.NewGuid():N}");

        public void Dispose()
        {
            try { if (Directory.Exists(_cacheDir)) Directory.Delete(_cacheDir, recursive: true); } catch { }
        }

        private static Dictionary<string, object> OcrData(double mean, double? min)
        {
            var data = new Dictionary<string, object> { ["Confidence"] = mean, ["WordCount"] = min.HasValue ? 2 : 0 };
            if (min.HasValue) data["MinConfidence"] = min.Value;
            return data;
        }

        [Fact]
        public void PpOcr_WithCustomRecModel_ReportsWeakestLine_AsZeroToOne()
        {
            var tool = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx, CustomRecModelPath = @"D:\models\sn_rec.onnx" };

            Assert.Equal(0.62, InspectionService.ExtractToolConfidence(tool, OcrData(mean: 91.0, min: 62.0))!.Value, 6);
            Assert.Equal("OCRTool:sn_rec.onnx", InspectionService.TryGetModelVersion(tool, resolver: null));
        }

        /// <summary>한 글자도 못 읽었으면 신뢰도 표본이 아니다 — 0 으로 넣으면 평균이 끌려 내려간다.</summary>
        [Fact]
        public void PpOcr_NothingRead_HasNoConfidence()
        {
            var tool = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx, CustomRecModelPath = @"D:\models\sn_rec.onnx" };
            Assert.Null(InspectionService.ExtractToolConfidence(tool, OcrData(mean: 0, min: null)));
        }

        /// <summary>
        /// 우리가 학습한 모델이 아니면 빠진다. 넣으면 스텝의 신뢰도 최소값을 가져가
        /// 같은 스텝의 실제 DL 모델 신호를 가리고, 붙일 모델 식별자도 없다.
        /// </summary>
        [Theory]
        [InlineData(OcrEngineType.Tesseract, @"D:\models\sn_rec.onnx")]
        [InlineData(OcrEngineType.PPOcrOnnx, "")]
        public void BuiltInOrTesseract_IsNotMonitored(OcrEngineType engine, string recPath)
        {
            var tool = new OCRTool { OcrEngine = engine, CustomRecModelPath = recPath };
            Assert.Null(InspectionService.ExtractToolConfidence(tool, OcrData(mean: 40, min: 10)));
            Assert.Null(InspectionService.TryGetModelVersion(tool, resolver: null));
        }

        /// <summary>model:// 로 받은 인식 모델은 그 버전 id 로 이어진다 — MLOps 가 모델 줄을 만드는 값이다.</summary>
        [Fact]
        public void PpOcr_ModelReference_ReportsVersionIdentity()
        {
            var bytes = Encoding.UTF8.GetBytes("ocr-rec-v2");
            var sha = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            var cache = new ModelArtifactCache(_cacheDir);
            cache.PutAsync(sha, new MemoryStream(bytes)).GetAwaiter().GetResult();
            var reference = $"model://{Guid.NewGuid():D}@production";
            var versionId = Guid.NewGuid();
            File.WriteAllText(Path.Combine(_cacheDir, ModelReferenceResolver.IndexFileName), JsonSerializer.Serialize(
                new Dictionary<string, object>
                {
                    [reference] = new { sha256 = sha, modelVersionId = versionId, resolvedAtUtc = DateTime.UtcNow }
                }));
            using var resolver = new ModelReferenceResolver(cache, () => null);

            var tool = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx, CustomRecModelPath = reference };

            var identity = InspectionService.TryGetModelVersion(tool, resolver);
            Assert.Equal(DlModelIdentity.ForVersion(versionId), identity);
            Assert.Equal(versionId, DlModelIdentity.TryReadVersionId(identity));
        }

        /// <summary>기존 DL 도구는 그대로 — ModelPath 와 검출 최소 신뢰도.</summary>
        [Fact]
        public void Detection_IsUnchanged()
        {
            var tool = new DetectionTool { ModelPath = @"D:\models\best.onnx" };
            var data = new Dictionary<string, object> { ["Det0_Confidence"] = 0.9, ["Det1_Confidence"] = 0.4 };

            Assert.Equal(0.4, InspectionService.ExtractToolConfidence(tool, data)!.Value, 6);
            Assert.Equal("DetectionTool:best.onnx", InspectionService.TryGetModelVersion(tool, resolver: null));
        }

        private static Dictionary<string, VMS.VisionSetup.Models.VisionResult> Results(
            params (VMS.VisionSetup.Models.VisionToolBase Tool, Dictionary<string, object> Data)[] items)
        {
            var map = new Dictionary<string, VMS.VisionSetup.Models.VisionResult>();
            foreach (var (tool, data) in items)
                map[tool.Id] = new VMS.VisionSetup.Models.VisionResult { Success = true, Data = data };
            return map;
        }

        /// <summary>
        /// 결함 검출에서 "아무것도 안 잡힘" 은 양품이다. 그 사이클에도 모델 식별자가 실려야 MLOps 모니터링이
        /// 그 모델의 검사 건수를 온전히 센다 — 빠지면 불량률이 "무언가 잡힌 사이클" 만으로 계산된다.
        /// 신뢰도는 표본이 없으므로 비운다.
        /// </summary>
        [Fact]
        public void Detection_WithNoDetections_StillCarriesModelIdentity()
        {
            var tool = new DetectionTool { ModelPath = @"D:\models\best.onnx" };
            var results = Results((tool, new Dictionary<string, object> { ["DetectionCount"] = 0 }));

            var (confidence, model) = InspectionService.ExtractDlSignal(new[] { tool }, results, resolver: null);

            Assert.Null(confidence);
            Assert.Equal("DetectionTool:best.onnx", model);
        }

        /// <summary>신뢰도를 내지 않는 DL 도구(의미 분할)의 모델도 검사 건수·불량률에는 잡혀야 한다.</summary>
        [Fact]
        public void ToolWithoutConfidence_StillCarriesModelIdentity()
        {
            var tool = new SegmentationTool { ModelPath = @"D:\models\seg.onnx" };
            var results = Results((tool, new Dictionary<string, object> { ["ForegroundRatio"] = 0.1 }));

            var (confidence, model) = InspectionService.ExtractDlSignal(new[] { tool }, results, resolver: null);

            Assert.Null(confidence);
            Assert.Equal("SegmentationTool:seg.onnx", model);
        }

        /// <summary>RF-DETR 분할은 YOLO 분할과 같은 결과 키를 낸다 — 가장 약한 인스턴스가 신뢰도다.</summary>
        [Fact]
        public void RfdetrSeg_ReportsWeakestInstance()
        {
            var tool = new RfdetrSegTool { ModelPath = @"D:\models\rfdetr.onnx" };
            var data = new Dictionary<string, object> { ["Inst0_Score"] = 0.91f, ["Inst1_Score"] = 0.55f };

            Assert.Equal(0.55, InspectionService.ExtractToolConfidence(tool, data)!.Value, 4);

            var (confidence, model) = InspectionService.ExtractDlSignal(new[] { tool }, Results((tool, data)), resolver: null);
            Assert.Equal(0.55, confidence!.Value, 4);
            Assert.Equal("RfdetrSegTool:rfdetr.onnx", model);
        }

        /// <summary>
        /// 신뢰도를 낸 도구가 있으면 종전 규칙 그대로 — 가장 낮은 신뢰도의 도구가 그 사이클의 모델이다.
        /// 신뢰도 없는 도구가 앞에 있어도 그것이 식별자를 가져가지 않는다.
        /// </summary>
        [Fact]
        public void WhenSomeToolReportsConfidence_ItsModelWins()
        {
            var silent = new DetectionTool { ModelPath = @"D:\models\silent.onnx" };
            var strong = new DetectionTool { ModelPath = @"D:\models\strong.onnx" };
            var weak = new DetectionTool { ModelPath = @"D:\models\weak.onnx" };
            var results = Results(
                (silent, new Dictionary<string, object>()),
                (strong, new Dictionary<string, object> { ["Det0_Confidence"] = 0.9 }),
                (weak, new Dictionary<string, object> { ["Det0_Confidence"] = 0.3 }));

            var (confidence, model) = InspectionService.ExtractDlSignal(new[] { silent, strong, weak }, results, resolver: null);

            Assert.Equal(0.3, confidence!.Value, 6);
            Assert.Equal("DetectionTool:weak.onnx", model);
        }

        /// <summary>모델을 쓰지 않는 도구만 있는 스텝은 종전대로 아무것도 싣지 않는다 (내장 OCR 포함).</summary>
        [Fact]
        public void StepWithoutModelTools_CarriesNothing()
        {
            var ocr = new OCRTool { OcrEngine = OcrEngineType.Tesseract };
            var results = Results((ocr, OcrData(mean: 80, min: 70)));

            var (confidence, model) = InspectionService.ExtractDlSignal(new[] { ocr }, results, resolver: null);

            Assert.Null(confidence);
            Assert.Null(model);
        }
    }
}

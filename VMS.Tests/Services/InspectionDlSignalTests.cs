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
    }
}

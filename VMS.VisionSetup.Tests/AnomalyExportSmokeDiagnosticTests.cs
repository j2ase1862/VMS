using System;
using System.IO;
using System.Linq;
using OpenCvSharp;
using VMS.VisionSetup.VisionTools.DeepLearning;
using Xunit;
using Xunit.Abstractions;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// train_anomaly.py 가 내보낸 ONNX 를 제품 AnomalyTool 로 돌려 본다 — 환경 의존(VMS_ANO_ONNX · VMS_ANO_DS), CI 는 *Diagnostic* 필터로 제외하는 진단.
    /// </summary>
    public class AnomalyExportSmokeDiagnosticTests
    {
        private readonly ITestOutputHelper _out;
        public AnomalyExportSmokeDiagnosticTests(ITestOutputHelper o) => _out = o;

        [Fact]
        public void Diagnostic_AnomalyExport_Smoke()
        {
            var model = Environment.GetEnvironmentVariable("VMS_ANO_ONNX");
            var ds = Environment.GetEnvironmentVariable("VMS_ANO_DS");
            if (string.IsNullOrEmpty(model) || !File.Exists(model) || string.IsNullOrEmpty(ds)) { _out.WriteLine("환경 없음 — 스킵"); return; }
            int size = int.TryParse(Environment.GetEnvironmentVariable("VMS_ANO_SIZE"), out var s) ? s : 224;
            var tool = new AnomalyTool { ModelPath = model, InputSize = size, AnomalyThreshold = 0.5 };
            foreach (var sub in new[] { "test/good", "test/defect" })
            {
                foreach (var f in Directory.GetFiles(Path.Combine(ds, sub), "*.png").OrderBy(x => x))
                {
                    using var img = Cv2.ImRead(f, ImreadModes.Color);
                    var r = tool.Execute(img);
                    _out.WriteLine($"{sub}/{Path.GetFileName(f)} ok={r.Success} score={(r.Data.TryGetValue("AnomalyScore", out var v) ? Convert.ToDouble(v).ToString("F4") : "-")} | {r.Message}");
                }
            }
        }
    }
}

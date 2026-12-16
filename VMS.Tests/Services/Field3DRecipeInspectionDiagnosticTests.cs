using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using OpenCvSharp;
using VMS.Camera.Models;
using VMS.Services;
using VMS.VisionSetup.Models;
using VMS.VisionSetup.Services;
using Xunit;
using Xunit.Abstractions;

namespace VMS.Tests.Services
{
    /// <summary>
    /// VisionSetup 에서 만든 3D 예제 레시피(Field3DRecipeDiagnosticTests 산출물)를 VMS 본체 검사 엔진
    /// (InspectionService — 수동 검사·AUTO RUN 경로)에 그대로 태워, 같은 레시피가 라인에서 어떻게 도는지 본다.
    /// 입력은 CameraViewModel.ManualInspectAsync 와 같다: 카메라 2D 영상(.vpc 색상으로 대신) + 점군.
    /// v1.42.6 까지는 점군을 넘기지 않아 전 도구 NG 였다 — v1.42.7 에서 VisionSetup 값과 같아져야 한다.
    /// 환경 의존(D:\3D Image-1) — CI 는 *Diagnostic* 필터로 제외.
    /// </summary>
    [Collection(InspectionServiceStaticsCollection.Name)]
    public class Field3DRecipeInspectionDiagnosticTests
    {
        private static readonly string RecipePath = Environment.GetEnvironmentVariable("VMS_FIELD3D_RECIPE")
            ?? @"D:\3D Image-1\Recipe\recipe_Field3D_Frame_Demo.json";
        private static readonly string ScanDir = Environment.GetEnvironmentVariable("VMS_FIELD3D_SCANDIR")
            ?? @"D:\3D Image-1";

        private readonly ITestOutputHelper _out;
        public Field3DRecipeInspectionDiagnosticTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public async Task Diagnostic_Field3DRecipe_InVmsInspectionService()
        {
            if (!File.Exists(RecipePath) || !Directory.Exists(ScanDir)) { _out.WriteLine("데이터 없음 — 스킵"); return; }

            var recipe = JsonSerializer.Deserialize<Recipe>(File.ReadAllText(RecipePath), RecipeJson.Options)!;
            var service = new InspectionService();
            var vs = VisionService.Instance;
            service.SetRecipeContext(recipe);
            _out.WriteLine($"레시피 {recipe.Name} ({RecipePath})");
            try
            {
                foreach (var scan in Directory.GetFiles(ScanDir, "*.vpc").OrderBy(f => f))
                {
                    using var cloud = PointCloudData.LoadFromFile(scan);
                    using var image = TextureOf(cloud);
                    var line = $"{Path.GetFileName(scan),-30}";
                    foreach (var (step, i) in recipe.Steps.OrderBy(s => s.Sequence).Select((s, i) => (s, i)))
                    {
                        var result = await service.ExecuteStepAsync(step, image, cloud);
                        result.OverlayImage?.Dispose();
                        string V(string tool, string key, string fmt = "F2") =>
                            result.ToolResults.FirstOrDefault(t => t.ToolName == tool) is { } t && t.Data.TryGetValue(key, out var v)
                                ? Convert.ToDouble(v).ToString(fmt) : "-";
                        line += $" │ 1-{i + 1} {(result.Success ? "OK" : "NG")}";
                        line += i == 0
                            ? $" H={V("Frame Height", "Distance3D")} {V("Frame Cluster", "Cluster0_Length", "F0")}×{V("Frame Cluster", "Cluster0_Width", "F0")}"
                            : $" rotZ={V("Frame Registration", "RotationZ", "F1")} conf={V("Frame Registration", "Confidence")} dev={V("Frame Deviation", "DefectRatio", "P1")}";
                        foreach (var t in result.ToolResults.Where(t => !t.Success))
                            line += $"\n      NG {t.ToolName}: {Short(t.Message)}";
                    }
                    _out.WriteLine(line);
                    Assert.Null(vs.CurrentPointCloud);           // 스텝이 끝나면 3D 입력 해제
                    Assert.Null(vs.CurrentHeightMapMetadata);
                }
            }
            finally
            {
                service.ClearCache();
                vs.CurrentPointCloud = null;
            }
        }

        /// <summary>점군 색상(격자) → BGR 영상 — VMS 가 3D 카메라에서 받는 2D 영상 자리.</summary>
        private static Mat TextureOf(PointCloudData cloud)
        {
            var mat = new Mat(cloud.GridHeight, cloud.GridWidth, MatType.CV_8UC3);
            var idx = mat.GetGenericIndexer<Vec3b>();
            for (int y = 0; y < cloud.GridHeight; y++)
                for (int x = 0; x < cloud.GridWidth; x++)
                {
                    var c = cloud.Colors[y * cloud.GridWidth + x];
                    idx[y, x] = new Vec3b(c.B, c.G, c.R);
                }
            return mat;
        }

        private static string Short(string? s) => s == null ? "" : (s.Length > 150 ? s[..150] + "…" : s);
    }
}

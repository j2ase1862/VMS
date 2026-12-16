using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using OpenCvSharp;
using VMS.Camera.Models;
using VMS.VisionSetup.Interfaces;
using VMS.VisionSetup.Models;
using VMS.VisionSetup.Services;
using VMS.VisionSetup.Services.BatchTesting;
using VMS.VisionSetup.ViewModels;
using VMS.VisionSetup.VisionTools.ImageProcessing;
using VMS.VisionSetup.VisionTools.PatternMatching;
using Xunit;
using Xunit.Abstractions;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// GS 시험자료 — 실측 피팅 이미지로 Feature Match · Shape Match 시연 레시피를 만들고,
    /// 저장한 JSON 을 다시 읽어 제품의 배치 테스트(BatchTestRunner + CsvReportWriter)로 기대 결과표를 산출한다.
    /// 환경 의존(D:\GS_TestData\_source\PatternMatch) — CI 는 *Diagnostic* 필터로 제외하는 진단.
    /// </summary>
    [Collection("VisionServiceSingleton")]
    public class GsPatternMatchRecipeDiagnosticTests
    {
        private static readonly string SrcDir = Environment.GetEnvironmentVariable("VMS_GS_PM_SRC") ?? @"D:\GS_TestData\_source\PatternMatch";
        private static readonly string OutDir = Environment.GetEnvironmentVariable("VMS_GS_PM_OUT") ?? @"D:\GS_TestData\PatternMatch";
        private static string ImgDir => Path.Combine(OutDir, "images");
        private static string RecipePath => Path.Combine(OutDir, "recipe", "recipe_GS_PatternMatch_Fitting.json");

        // 학습 이미지(PM01)의 부품 영역 — 윤곽 둘레 여백 20px
        private static readonly Rect TrainRoi = new(1210, 849, 455, 349);

        // 원본 사진 — 2026-09-28 실측 촬영본(옛 D:\Fitting Image, 노트북 초기화로 소실)을 PM 이름으로 보관한 사본 (2026-10-23)
        private static readonly (string name, string? src)[] Images =
        {
            ("PM01_train_upright.png", Path.Combine(SrcDir, "PM01_train_upright.png")),
            ("PM02_rotate.png",        Path.Combine(SrcDir, "PM02_rotate.png")),
            ("PM03_rotate_180.png",    Path.Combine(SrcDir, "PM03_rotate_180.png")),
            ("PM04_shift.png",         Path.Combine(SrcDir, "PM04_shift.png")),
            ("PM05_scale_synth.png",   null),   // PM01 을 화면 중심 기준 1.05 배 확대(합성)
            ("PM06_multi_2ea.png",     Path.Combine(SrcDir, "PM06_multi_2ea.png")),
            ("PM07_occluded.png",      Path.Combine(SrcDir, "PM07_occluded.png")),
            ("PM08_empty.png",         Path.Combine(SrcDir, "PM08_empty.png")),
        };

        private static double EnvD(string k, double f) => double.TryParse(Environment.GetEnvironmentVariable(k), out var v) ? v : f;
        private static readonly double ShapeScore = EnvD("VMS_GS_SM_SCORE", 0.8);
        private static readonly double ShapeAngleStep = EnvD("VMS_GS_SM_ANGLESTEP", 5);

        private readonly ITestOutputHelper _out;
        public GsPatternMatchRecipeDiagnosticTests(ITestOutputHelper o) => _out = o;

        [Fact]
        public void Diagnostic_GsPatternMatch_AuthorSaveReloadBatch()
        {
            if (!GsRuleBasedRecipeDiagnosticTests.GenEnabled) { _out.WriteLine("VMS_GS_GEN=1 일 때만 생성 — 스킵"); return; }
            if (!Directory.Exists(SrcDir)) { _out.WriteLine("데이터 없음 — 스킵"); return; }
            PrepareImages();

            RunSta(async () =>
            {
                var camera = CameraService.Instance.LoadCameraRegistry().FirstOrDefault(c => c.CameraType == CameraType.AreaScan2D)
                             ?? new CameraInfo { Id = "gs-basler-2d", Name = "Camera 1", Manufacturer = "Basler", CameraType = CameraType.AreaScan2D };

                // ── ① 레시피 작성 + 학습 ──
                var recipe = BuildRecipe(camera.Id);
                Directory.CreateDirectory(Path.GetDirectoryName(RecipePath)!);
                recipe.ModifiedAt = DateTime.UtcNow;
                GsRuleBasedRecipeDiagnosticTests.LayoutSteps(recipe);
                File.WriteAllText(RecipePath, JsonSerializer.Serialize(recipe, RecipeJson.Options));
                _out.WriteLine($"[작성] {RecipePath} (카메라 {camera.Name} {camera.Id})");

                // ── ② 저장본을 다시 읽어 스텝마다 배치 테스트 ──
                var loaded = JsonSerializer.Deserialize<Recipe>(File.ReadAllText(RecipePath), RecipeJson.Options)!;
                var host = new RecipeHost();
                var vm = new MainViewModel(VisionService.Instance, host, new FixedCameraService(camera), new NullDialogService(), () => { });
                host.SetCurrentRecipe(loaded);
                try
                {
                    var expectedDir = Path.Combine(OutDir, "expected");
                    Directory.CreateDirectory(expectedDir);
                    var summary = new List<string> { "step,tool,image,verdict,match_count,score,center_x,center_y,angle,scale,coverage,message" };
                    foreach (var (step, stepIdx) in loaded.Steps.Select((s, i) => (s, i + 1)))
                    {
                        vm.SelectedStep = step;
                        await Task.Yield();
                        var runner = new BatchTestRunner(VisionService.Instance);
                        var results = await Task.Run(() => runner.Run(new BatchTestConfig { ImageFolder = ImgDir, SaveFailureOverlays = false }));
                        var csv = Path.Combine(expectedDir, $"batch_step{stepIdx}_{(stepIdx == 1 ? "FeatureMatch" : "ShapeMatch")}.csv");
                        CsvReportWriter.Write(csv, results, VisionService.Instance.Tools);
                        _out.WriteLine($"=== 스텝 {step.Name} → {csv}");
                        var match = VisionService.Instance.Tools.Single(t => t is FeatureMatchTool || t is ShapeMatchTool);
                        foreach (var r in results)
                        {
                            var m = r.ToolResults.TryGetValue(match.Id, out var mr) ? mr : null;
                            _out.WriteLine($"{r.FileName,-24} {(r.Success ? "OK" : "NG")} n={Get(m, "MatchCount")} {r.TotalMs,6:F0}ms  {m?.Message}");
                            int n = m != null && m.Data.TryGetValue("MatchCount", out var nv) ? Convert.ToInt32(nv) : 0;
                            string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
                            if (n == 0)
                                summary.Add($"{stepIdx},{match.Name},{r.FileName},{(r.Success ? "OK" : "NG")},0,,,,,,,{Q(m?.Message ?? "")}");
                            for (int i = 0; i < n; i++)
                                summary.Add($"{stepIdx},{match.Name},{r.FileName},{(r.Success ? "OK" : "NG")},{n},{Get(m, $"Match{i}_Score")},{Get(m, $"Match{i}_CenterX")},{Get(m, $"Match{i}_CenterY")}," +
                                            $"{Get(m, $"Match{i}_Angle")},{Get(m, $"Match{i}_Scale")},{(m!.Data.ContainsKey($"Match{i}_Coverage") ? Get(m, $"Match{i}_Coverage") : "")},{Q(i == 0 ? m.Message ?? "" : $"인스턴스 #{i + 1}")}");
                            for (int i = 0; i < n; i++)
                                _out.WriteLine($"      #{i} score={Get(m, $"Match{i}_Score")} ({Get(m, $"Match{i}_CenterX")},{Get(m, $"Match{i}_CenterY")}) ang={Get(m, $"Match{i}_Angle")} scale={Get(m, $"Match{i}_Scale")}" +
                                               (m!.Data.ContainsKey($"Match{i}_Coverage") ? $" cov={Get(m, $"Match{i}_Coverage")}" : ""));
                        }
                    }
                    // 엑셀에서 한글이 깨지지 않게 BOM 포함
                    File.WriteAllLines(Path.Combine(expectedDir, "expected_results.csv"), summary, new System.Text.UTF8Encoding(true));
                }
                finally { VisionService.Instance.ClearTools(); }
            });
        }

        private void PrepareImages()
        {
            Directory.CreateDirectory(ImgDir);
            foreach (var (name, src) in Images.Where(i => i.src != null))
                File.Copy(src!, Path.Combine(ImgDir, name), overwrite: true);
            using var basis = Cv2.ImRead(Images[0].src!, ImreadModes.Color);
            using var m = Cv2.GetRotationMatrix2D(new Point2f(basis.Width / 2f, basis.Height / 2f), 0, 1.05);
            using var scaled = new Mat();
            Cv2.WarpAffine(basis, scaled, m, basis.Size(), InterpolationFlags.Cubic, BorderTypes.Replicate);
            Cv2.ImWrite(Path.Combine(ImgDir, "PM05_scale_synth.png"), scaled);
        }

        private Recipe BuildRecipe(string cameraId)
        {
            var recipe = new Recipe
            {
                Name = "GS PatternMatch Fitting",
                Description = "GS 시험자료 — T형 원터치 피팅(실측 2448×2048). 스텝 1 Feature Match(기하 패턴 매칭), 스텝 2 Shape Match(템플릿 매칭). " +
                              "학습 이미지 PM01, 합격 점수 Feature 0.7 · Shape 0.8. PM07(가림)·PM08(대상 없음)은 NG 가 정상.",
                Author = "BODA",
                UsedCameraIds = { cameraId },
                Tags = { "GS", "PatternMatch" },
            };
            using var train = Cv2.ImRead(Images[0].src!, ImreadModes.Grayscale);

            var gray1 = new GrayscaleTool { Name = "Grayscale" };
            var fm = new FeatureMatchTool
            {
                Name = "Fitting Feature Match",
                AngleStart = -180, AngleExtent = 360, MinScale = 0.9, MaxScale = 1.1, ScaleStep = 0.01,
                MaxInstances = 5, ScoreThreshold = 0.7, MinCoverage = 0.8,
                ROI = TrainRoi, UseROI = true,
            };
            using (var crop = new Mat(train, TrainRoi))
                Assert.True(fm.TrainPattern(crop), "Feature Match 학습 실패");
            _out.WriteLine($"[학습] Feature Match 모델 {fm.Models.Count}개, 중심 ({fm.Models[0].TrainedCenterX},{fm.Models[0].TrainedCenterY}) 경고='{fm.LastTrainWarning}'");

            var gray2 = new GrayscaleTool { Name = "Grayscale" };
            var sm = new ShapeMatchTool
            {
                Name = "Fitting Shape Match",
                AngleStep = ShapeAngleStep, MinScale = 0.9, MaxScale = 1.1, ScaleStep = 0.05,
                MaxInstances = 5, ScoreThreshold = ShapeScore,
                ROI = TrainRoi, UseROI = true,
            };
            Assert.True(sm.TrainFromImage(train), "Shape Match 학습 실패");
            _out.WriteLine($"[학습] Shape Match 템플릿 {sm.TemplateWidth}×{sm.TemplateHeight}, 각도 간격 {ShapeAngleStep}°, 합격 {ShapeScore}");

            var step1 = NewStep(cameraId, 0, "Feature Match", (gray1, 80, 80), (fm, 300, 80));
            Connect(step1, gray1, fm);
            var step2 = NewStep(cameraId, 1, "Shape Match", (gray2, 80, 80), (sm, 300, 80));
            Connect(step2, gray2, sm);
            recipe.Steps.Add(step1);
            recipe.Steps.Add(step2);
            return recipe;
        }

        private static InspectionStep NewStep(string cameraId, int sequence, string name, params (VisionToolBase tool, double x, double y)[] tools)
        {
            var step = new InspectionStep { CameraId = cameraId, Sequence = sequence, Name = name, Resolution = 1.0 };
            int seq = 0;
            foreach (var (tool, x, y) in tools)
            {
                var cfg = ToolSerializer.SerializeTool(tool);
                cfg.Id = tool.Id;
                cfg.Sequence = seq++;
                cfg.X = x; cfg.Y = y;
                step.Tools.Add(cfg);
            }
            return step;
        }

        private static void Connect(InspectionStep step, VisionToolBase source, VisionToolBase target)
            => step.Tools.Single(t => t.Id == target.Id).Connections.Add(new ToolConnectionConfig { SourceToolId = source.Id, ConnectionType = "Image" });

        private static string Get(VisionResult? r, string key)
            => r?.Data != null && r.Data.TryGetValue(key, out var v) && v != null
                ? (v is double d ? d.ToString("0.###") : Convert.ToString(v) ?? "") : "-";

        private static void RunSta(Func<Task> body)
        {
            Exception? error = null;
            var thread = new Thread(() =>
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
                dispatcher.InvokeAsync(async () =>
                {
                    try { await body(); }
                    catch (Exception ex) { error = ex; }
                    finally { dispatcher.BeginInvokeShutdown(DispatcherPriority.Background); }
                });
                Dispatcher.Run();
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
        }

        #region Fakes

        private sealed class RecipeHost : IRecipeService
        {
            public Recipe? CurrentRecipe { get; set; }
            public string RecipeFolderPath => OutDir;
            public event EventHandler<Recipe?>? CurrentRecipeChanged;
            public void SetCurrentRecipe(Recipe? recipe) { CurrentRecipe = recipe; CurrentRecipeChanged?.Invoke(this, recipe); }
            public void CloseCurrentRecipe() => SetCurrentRecipe(null);
            public Recipe? LoadRecipe(string filePath) => null;
            public Recipe? ReadRecipeFile(string filePath) => null;
            public bool SaveRecipe(Recipe recipe, string? filePath = null) => true;
            public bool SaveCurrentRecipe(string? filePath = null) => true;
            public Recipe CreateNewRecipe(string? name = null) => new();
            public bool DeleteRecipe(string filePath) => true;
            public List<RecipeInfo> GetRecipeList() => new();
            public bool ExportRecipe(Recipe recipe, string exportPath) => true;
            public Recipe? ImportRecipe(string importPath) => null;
            public Recipe? DuplicateRecipe(string filePath) => null;
            public bool RenameRecipe(string filePath, string newName) => false;
            public InspectionStep? AddStep(Recipe? recipe = null, string? cameraId = null) => null;
            public void AddStep(Recipe recipe, InspectionStep step) { }
            public bool RemoveStep(Recipe? recipe, string stepId) => false;
            public bool MoveStep(Recipe? recipe, string stepId, int newSequence) => false;
            public InspectionStep? DuplicateStep(Recipe recipe, string stepId) => null;
            public InspectionStep? FindStepByRobotNode(Recipe? recipe, int nodeIndex, string? cameraId = null) => null;
            public bool AddToolToStep(InspectionStep step, ToolConfig tool) => false;
            public bool AddToolToStep(Recipe recipe, string stepId, ToolConfig tool) => false;
            public bool AddToolToStep(InspectionStep step, VisionToolBase tool) => false;
            public bool RemoveToolFromStep(InspectionStep step, string toolId) => false;
            public bool RemoveToolFromStep(Recipe recipe, string stepId, string toolId) => false;
            public List<VisionToolBase> GetToolsFromRecipe(Recipe? recipe = null) => new();
            public List<VisionToolBase> GetToolsFromStep(InspectionStep step) => new();
        }

        private sealed class FixedCameraService : ICameraService
        {
            private readonly CameraInfo _camera;
            public FixedCameraService(CameraInfo camera) => _camera = camera;
            public List<CameraInfo> LoadCameraRegistry() => new() { _camera };
            public bool SaveCameraRegistry(List<CameraInfo>? cameras = null) => true;
            public bool AddCamera(CameraInfo camera) => true;
            public bool UpdateCamera(CameraInfo camera) => true;
            public bool RemoveCamera(string id) => true;
            public CameraInfo? GetCamera(string id) => id == _camera.Id ? _camera : null;
            public List<CameraInfo> GetAllCameras() => new() { _camera };
            public List<CameraInfo> GetEnabledCameras() => new() { _camera };
            public CameraInfo CreateNewCamera() => new();
            public string GetAppDataFolderPath() => Path.GetTempPath();
        }

        private sealed class NullDialogService : IDialogService
        {
            public void ShowInformation(string message, string title) { }
            public void ShowWarning(string message, string title) { }
            public void ShowError(string message, string title) { }
            public bool ShowConfirmation(string message, string title) => false;
            public string? ShowOpenFileDialog(string title, string filter) => null;
            public string[]? ShowOpenFilesDialog(string title, string filter) => null;
            public string? ShowFolderBrowserDialog(string description) => null;
            public string? ShowSaveFileDialog(string filter, string defaultExt, string? fileName = null) => null;
            public string? ShowRenameDialog(string currentName) => null;
            public void ShowCameraManagerDialog() { }
            public Recipe? ShowRecipeManagerDialog() => null;
            public void ShowSequenceEditorDialog(IEnumerable<SequenceDeviceEntry>? extraDevices = null) { }
            public void ShowCalibrationManagerDialog() { }
            public RecipeTemplate? ShowTemplateGalleryDialog() => null;
            public Dictionary<string, string>? ShowCameraRemapDialog(
                IReadOnlyList<(string oldId, int stepCount)> unregistered,
                IReadOnlyList<CameraInfo> cameras) => null;
            public Mat? ShowTrainMaskEditorDialog(Mat templateImage, Mat? existingMask,
                double cannyLow = 50, double cannyHigh = 150) => null;
        }

        #endregion
    }
}

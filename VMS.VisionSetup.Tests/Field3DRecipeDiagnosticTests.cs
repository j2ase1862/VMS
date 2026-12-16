using System;
using System.Collections.Generic;
using System.Diagnostics;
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
using VMS.VisionSetup.ViewModels;
using VMS.VisionSetup.VisionTools.BlobAnalysis;
using VMS.VisionSetup.VisionTools.ImageProcessing;
using VMS.VisionSetup.VisionTools.Measurement;
using VMS.VisionSetup.VisionTools.PointCloud;
using Xunit;
using Xunit.Abstractions;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// 현장 Mech-Mind 촬영본(.vpc)으로 "3D 도구를 레시피로 어떻게 쓰는가" 를 끝까지 재현하는 진단 테스트.
    /// 도구를 코드로 직접 엮는 <see cref="Field3DToolValidationDiagnosticTests"/> 와 달리, 사람이 VisionSetup 에서
    /// 하는 순서를 헤드리스 MainViewModel 로 그대로 밟는다:
    ///   ① 레시피 작성(스텝 2개 + Height Slicing 저장) → ② 골든 샘플 .vpc 열기 → Run All →
    ///   Registration 의 "Save Current as Reference" → 스텝 저장 → 레시피 JSON 저장 →
    ///   ③ 저장한 JSON 을 다시 읽어 .vpc 마다 [3D 데이터 열기 → 스텝 선택 → Run All].
    /// 환경 의존(D:\3D Image) — CI 는 *Diagnostic* 필터로 제외.
    ///
    /// 산출물(VMS_FIELD3D_RECIPE_OUT, 기본 D:\3D Image\Recipe): 레시피 JSON + 기준 점군 .vpc.
    /// 좌표: v1.42.0 이전 촬영본은 내부 파라미터 없음 → X/Y = 화소, Z = mm (높이·Z 편차만 mm 로 정확).
    /// </summary>
    [Collection("VisionServiceSingleton")]
    public partial class Field3DRecipeDiagnosticTests
    {
        private static readonly string[] DataDirs =
            (Environment.GetEnvironmentVariable("VMS_FIELD3D_DIRS") ?? @"D:\3D Image;D:\3D Image-1")
            .Split(';', StringSplitOptions.RemoveEmptyEntries);
        private static readonly string OutDir = Environment.GetEnvironmentVariable("VMS_FIELD3D_RECIPE_OUT") ?? @"D:\3D Image\Recipe";
        private static readonly string GoldenName = Environment.GetEnvironmentVariable("VMS_FIELD3D_GOLDEN") ?? "Mech-Mind 3D Scan-2";
        private static readonly float ClusterTol = EnvF("VMS_FIELD3D_TOL", 45f);
        private static readonly bool Coarse = Environment.GetEnvironmentVariable("VMS_FIELD3D_COARSE") == "1";
        // 1 = Cluster 치수를 카메라 내부 파라미터로 mm 환산(AutoFromCamera) — v1.42.4 이후 촬영본(내부 파라미터 있음)용
        private static readonly bool AutoScale = Environment.GetEnvironmentVariable("VMS_FIELD3D_AUTOSCALE") == "1";
        // 1 = 판정 켜기 (v1.42.7): 프레임 높이 90±5mm · 프레임 치수 376×252±6mm · 정합 Confidence ≥ 0.3
        private static readonly bool Judge = Environment.GetEnvironmentVariable("VMS_FIELD3D_JUDGE") == "1";
        // 독립 기준값(파이썬, VMS 미사용) — {파일명: {height_center_plane, height_p50, rect_angle, ...}}
        private static readonly string? RefJson = Environment.GetEnvironmentVariable("VMS_FIELD3D_REFJSON");
        // 패널 평면 ROI 한 변(px) — 골든 샘플의 프레임 중심에 놓고, 이후 Frame Locator(Blob) 좌표로 따라간다.
        // 패널이 휘어 있어(선형 잔차 5~8mm) 패널 전체에 평면 하나를 맞추면 가장자리 부품은 높이가 16mm 까지 틀린다.
        private static readonly int PlaneRoiSize = (int)EnvF("VMS_FIELD3D_PLANE_ROI", 600f);
        private static readonly double PlaneRansacMm = EnvF("VMS_FIELD3D_PLANE_RANSAC", 10f);

        // 프레임 높이대 — 윗면 1790~1810, 가로대 1820~1835, 패널 ≥1861mm (독립 분석)
        private static readonly float PartZMin = EnvF("VMS_FIELD3D_ZMIN", 1780f);
        private static readonly float PartZMax = EnvF("VMS_FIELD3D_ZMAX", 1845f);

        private readonly ITestOutputHelper _out;
        public Field3DRecipeDiagnosticTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void Diagnostic_Field3DRecipe_AuthorSaveReloadRun()
        {
            var files = DataDirs.Where(Directory.Exists)
                .SelectMany(d => Directory.GetFiles(d, "*.vpc"))
                .OrderBy(f => Path.GetDirectoryName(f), StringComparer.Ordinal)
                .ThenBy(f => int.TryParse(Path.GetFileNameWithoutExtension(f).Split('-').Last(), out var n) ? n : int.MaxValue)
                .ToArray();
            var golden = files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == GoldenName);
            if (golden == null) { _out.WriteLine("데이터 없음 — 스킵"); return; }
            if (Environment.GetEnvironmentVariable("VMS_FIELD3D_GEN") != "1") { _out.WriteLine("VMS_FIELD3D_GEN=1 일 때만 생성(레시피 덮어씀) — 스킵"); return; }

            Directory.CreateDirectory(OutDir);
            var recipePath = Path.Combine(OutDir, "recipe_Field3D_Frame_Demo.json");
            var refPath = Path.Combine(OutDir, "frame_reference.vpc");
            var reference = LoadReference();

            RunSta(async () =>
            {
                // ── ① 레시피 작성 ──
                var camera = new CameraInfo { Id = "field3d-mechmind", Name = "Camera 1", Manufacturer = "MechMind", CameraType = CameraType.AreaScan3D };
                var registered = CameraService.Instance.LoadCameraRegistry().FirstOrDefault(c => c.CameraType == CameraType.AreaScan3D);
                if (registered != null) camera = registered;   // 이 PC 에 등록된 3D 카메라가 있으면 그 ID 로 (스텝 이름 1-1, 1-2)
                var recipe = BuildRecipe(camera.Id);
                var host = new RecipeHost();
                var dialog = new ScriptedDialogService();
                var cameras = new FixedCameraService(camera);

                // ── ② 골든 샘플로 기준 점군 만들기 (스텝 1-2) ──
                var vm = new MainViewModel(VisionService.Instance, host, cameras, dialog, () => { });
                host.SetCurrentRecipe(recipe);
                try
                {
                    vm.SelectedStep = recipe.Steps[1];
                    OpenVpc(vm, dialog, golden);
                    await vm.RunAllToolsAsync();
                    _out.WriteLine($"[작성] 1-2 골든 {Path.GetFileName(golden)} Run All → {vm.StatusMessage} (기준 점군 전이라 정합·편차 실패가 정상)");
                    var s2 = ResultsByName(vm);
                    var reg = (PointCloudRegistrationTool)vm.DroppedTools.Single(t => t.VisionTool is PointCloudRegistrationTool).VisionTool!;
                    var dev = (PointCloudDeviationTool)vm.DroppedTools.Single(t => t.VisionTool is PointCloudDeviationTool).VisionTool!;
                    Assert.True(reg.SaveCurrentAsReference(refPath), "Save Current as Reference 실패 — 파이프라인 출력 점군 없음");
                    dev.ReferencePath = refPath;
                    using (var saved = PointCloudData.LoadFromFile(refPath))
                        _out.WriteLine($"[작성] 1-2 기준 점군 저장(Save Current as Reference): {saved.PointCount:N0}pt → {refPath}");
                    vm.SaveWorkspaceToStep();

                    // 1-1: 골든 샘플의 프레임 둘레에 Plane Fit ROI 를 놓고 Run — 첫 실행에서 Frame Locator 좌표가 기준으로 잡힌다
                    var golden2 = s2["Frame Cluster"];
                    int gcx = (int)D(golden2, "Cluster0_CenterX"), gcy = (int)D(golden2, "Cluster0_CenterY");
                    vm.SelectedStep = recipe.Steps[0];
                    var plane = (PlaneFitTool)vm.DroppedTools.Single(t => t.VisionTool is PlaneFitTool).VisionTool!;
                    plane.ROI = new Rect(gcx - PlaneRoiSize / 2, gcy - PlaneRoiSize / 2, PlaneRoiSize, PlaneRoiSize);
                    plane.UseROI = true;
                    await vm.RunAllToolsAsync();
                    var s1 = ResultsByName(vm);
                    _out.WriteLine($"[작성] 1-1 Plane Fit ROI = {plane.ROI} (골든 프레임 중심 {gcx},{gcy}) → Run All {vm.StatusMessage}, " +
                                   $"높이 {D(s1["Frame Height"], "Distance3D"):F2}mm, Fixture 기준 {(plane.HasFixtureBaseROI ? $"({plane.FixtureRefX:F0},{plane.FixtureRefY:F0})" : "없음")}");
                    Assert.True(plane.HasFixtureBaseROI, "Frame Locator → Plane Fit Coordinates 기준이 잡히지 않음");
                    vm.SaveWorkspaceToStep();
                    SaveRecipeJson(recipe, recipePath);
                    _out.WriteLine($"[작성] 레시피 저장: {recipePath} (카메라 {camera.Name} {camera.Id})");
                }
                finally { Reset(vm); }

                // ── ③ 저장한 JSON 을 새로 읽어 전 파일 실행 ──
                var loaded = JsonSerializer.Deserialize<Recipe>(File.ReadAllText(recipePath), RecipeJson.Options)!;
                Assert.Equal(2, loaded.Steps.Count);
                Assert.Equal(recipe.Steps.Sum(s => s.Tools.Count), loaded.Steps.Sum(s => s.Tools.Count));
                Assert.Equal(recipe.Steps.Sum(s => s.Tools.Sum(t => t.Connections.Count)), loaded.Steps.Sum(s => s.Tools.Sum(t => t.Connections.Count)));
                Assert.NotNull(loaded.HeightSlicing);

                var host2 = new RecipeHost();
                var vm2 = new MainViewModel(VisionService.Instance, host2, cameras, dialog, () => { });
                host2.SetCurrentRecipe(loaded);
                _out.WriteLine($"[실행] 레시피 '{loaded.Name}' 스텝 {string.Join(", ", loaded.Steps.Select(s => $"{s.Name}({s.Tools.Count}도구)"))} " +
                               $"· Height Slicing [{loaded.HeightSlicing!.HeightLowerLimit}, {loaded.HeightSlicing.HeightUpperLimit}] · 프레임 높이대 [{PartZMin}, {PartZMax}] · Cluster Tolerance {ClusterTol} AutoScale {AutoScale} · Coarse {Coarse} · Plane ROI {PlaneRoiSize}px RANSAC {PlaneRansacMm}mm");
                _out.WriteLine("");
                _out.WriteLine($"{"파일",-30} │ 스텝 1-1 프레임 높이                                   │ 스텝 1-2 골든 샘플 정합·편차");
                try
                {
                    foreach (var file in files)
                    {
                        var name = Path.GetFileName(file);
                        OpenVpc(vm2, dialog, file);

                        vm2.SelectedStep = loaded.Steps[0];
                        var sw = Stopwatch.StartNew();
                        await vm2.RunAllToolsAsync();
                        long t1 = sw.ElapsedMilliseconds;
                        var s1 = ResultsByName(vm2);
                        var cl = s1["Frame Cluster"]; var pl = s1["Panel Plane"]; var h = s1["Frame Height"];
                        var planeTool = vm2.DroppedTools.Select(t => t.VisionTool).OfType<PlaneFitTool>().Single();

                        vm2.SelectedStep = loaded.Steps[1];
                        sw.Restart();
                        await vm2.RunAllToolsAsync();
                        long t2 = sw.ElapsedMilliseconds;
                        var s2 = ResultsByName(vm2);
                        var r = s2["Frame Registration"]; var d = s2["Frame Deviation"];

                        string refText = "", rotText = "";
                        if (reference.TryGetValue(name, out var rv))
                        {
                            refText = $" ref={rv.GetProperty("height_center_plane").GetDouble():F1}(p50 {rv.GetProperty("height_p50").GetDouble():F1}) " +
                                      $"Δ={D(h, "Distance3D") - rv.GetProperty("height_center_plane").GetDouble():+0.0;-0.0}";
                            if (reference.TryGetValue(Path.GetFileName(golden), out var gv))
                                rotText = $" 기대|Δθ|={Math.Abs(AxisDiff(LongAxis(rv), LongAxis(gv))):F1}°";
                        }
                        _out.WriteLine($"{Trim(name, 30),-30} │ CL {Ok(cl)} n={Get(cl, "ClusterCount")} big={Get(cl, "Cluster0_Points")} " +
                                       $"{D(cl, "Cluster0_Length"):F0}×{D(cl, "Cluster0_Width"):F0}{(AutoScale ? $"mm@{D(cl, "Cluster0_MmPerPx"):F3}" : "")} │ LOC {Ok(s1["Frame Locator"])} PL {Ok(pl)} in={Get(pl, "InlierCount")}/{Get(pl, "TotalPoints")} │ " +
                                       $"H {Ok(h)} {D(h, "Distance3D"):F2}mm{refText} [{t1}ms] │ " +
                                       $"REG {Ok(r)} rotZ={D(r, "RotationZ"):+0.0;-0.0}°{rotText} rotX={D(r, "RotationX"):F1} conf={D(r, "Confidence") * 100:F0}% err={D(r, "MeanError"):F2} │ " +
                                       $"DEV {Ok(d)} mean={D(d, "MeanDeviation"):F2} max={D(d, "MaxDeviation"):F1} defect={D(d, "DefectRatio") * 100:F1}% [{t2}ms]");
                        var loc = s1["Frame Locator"];
                        _out.WriteLine($"    LOC c=({D(loc, "CenterX"):F0},{D(loc, "CenterY"):F0}) ang={D(loc, "Angle"):F1} area={D(loc, "Area"):F0} → PlaneROI=({planeTool.ROI.X},{planeTool.ROI.Y},{planeTool.ROI.Width}x{planeTool.ROI.Height}) ang={planeTool.ROIAngle:F1} | " +
                                       $"plane n=({D(pl, "NormalX"):F3},{D(pl, "NormalY"):F3},{D(pl, "NormalZ"):F3}) d={D(pl, "PlaneD"):F1} | cluster c=({D(cl, "Cluster0_CenterX"):F0},{D(cl, "Cluster0_CenterY"):F0},{D(cl, "Cluster0_CenterZ"):F1})");
                        if (!h.Success) _out.WriteLine($"    H msg: {Short(h.Message)}");
                        if (!r.Success) _out.WriteLine($"    REG msg: {Short(r.Message)}");
                        if (!d.Success) _out.WriteLine($"    DEV msg: {Short(d.Message)}");
                        _out.WriteLine($"    상태줄: {vm2.StatusMessage}");
                    }
                }
                finally { Reset(vm2); }
            });
        }

        /// <summary>
        /// 재현: 레시피 Import → .vpc 열기 → 스텝 1-2 → 도구를 하나씩 [선택 실행] (사용자 보고 "Frame Cluster 에서 멈춤").
        /// 스텝 1-2 의 도구를 순서대로 하나씩 선택 실행하고 결과·점군 크기를 찍는다 (수정 전에는 Frame Cluster 에서 멈춤).
        /// </summary>
        [Fact]
        public void Diagnostic_Field3DRecipe_RunSelectedPerTool()
        {
            var recipePath = Path.Combine(OutDir, "recipe_Field3D_Frame_Demo.json");
            var file = DataDirs.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*.vpc"))
                .FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == GoldenName);
            if (Environment.GetEnvironmentVariable("VMS_FIELD3D_GEN") != "1") { _out.WriteLine("VMS_FIELD3D_GEN=1 일 때만 — 스킵 (VisionService 싱글턴을 건드려 다른 시험과 겹친다)"); return; }
            if (!File.Exists(recipePath) || file == null) { _out.WriteLine("데이터 없음 — 스킵"); return; }

            RunSta(() =>
            {
                var loaded = JsonSerializer.Deserialize<Recipe>(File.ReadAllText(recipePath), RecipeJson.Options)!;
                var camera = CameraService.Instance.LoadCameraRegistry().FirstOrDefault(c => c.Id == loaded.Steps[0].CameraId)
                             ?? new CameraInfo { Id = loaded.Steps[0].CameraId, Name = "Camera 1", CameraType = CameraType.AreaScan3D };
                var host = new RecipeHost();
                var dialog = new ScriptedDialogService();
                var vm = new MainViewModel(VisionService.Instance, host, new FixedCameraService(camera), dialog, () => { });
                host.SetCurrentRecipe(loaded);
                try
                {
                    OpenVpc(vm, dialog, file);
                    _out.WriteLine($"원본 점군 {vm.CurrentPointCloud!.PointCount:N0}pt · 화면 이미지 {vm.CurrentImage!.Type()} · 깊이맵32F {(VisionService.Instance.CurrentDepthMap32F != null ? "있음" : "없음")}");
                    foreach (var step in loaded.Steps)
                    {
                        vm.SelectedStep = step;
                        _out.WriteLine($"── 스텝 {step.Name}");
                        foreach (var name in vm.DroppedTools.Select(t => t.VisionTool!.Name).ToArray())
                        {
                            vm.SelectedTool = vm.DroppedTools.Single(t => t.VisionTool!.Name == name);
                            vm.RunSelectedCommand.Execute(null);
                            var r = vm.DroppedTools.ToDictionary(t => t.VisionTool!.Name, t => t.VisionTool!.LastResult ?? new VisionResult { Success = false, Message = "실행 결과 없음" });
                            _out.WriteLine($"[선택 실행] {name} → {vm.StatusMessage}");
                            _out.WriteLine($"    {string.Join(" · ", r.Select(kv => $"{kv.Key} {Ok(kv.Value)}"))} · 현재 점군 {VisionService.Instance.CurrentPointCloud?.PointCount:N0}pt");
                        }
                    }
                }
                finally { Reset(vm); }
                return Task.CompletedTask;
            });
        }

        /// <summary>
        /// PointCloud Line Fit 현장 확인 (v1.42.7): 골든 샘플 프레임 윗면의 한쪽 절반(독립 계산 성분 bbox)을
        /// Height Slicer → Mask Crop(ROI) 으로 잘라 직선을 맞춘다. 기대: 긴 변 방향 ≈ 3.9°(minAreaRect), 길이 ≈ 375.
        /// </summary>
        [Fact]
        public void Diagnostic_LineFit_GoldenFrameRail()
        {
            var golden = DataDirs.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*.vpc"))
                .FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == GoldenName);
            if (Environment.GetEnvironmentVariable("VMS_FIELD3D_GEN") != "1") { _out.WriteLine("VMS_FIELD3D_GEN=1 일 때만 — 스킵"); return; }
            if (golden == null) { _out.WriteLine("데이터 없음 — 스킵"); return; }

            var vs = VisionService.Instance;
            using var cloud = PointCloudData.LoadFromFile(golden);
            vs.Set3DInput(cloud, new HeightSlicingSettings { HeightLowerLimit = 1700, HeightUpperLimit = 2000 });
            try
            {
                using var depth = vs.CurrentDepthMap32F!.Clone();
                var slice = new HeightSlicerTool { MinZ = PartZMin, MaxZ = PartZMax }.Execute(depth);
                var crop = new PointCloudMaskCropTool { UseROI = true, ROI = new Rect(914, 744, 379, 140) }.Execute(slice.OutputImage!);
                foreach (var thr in new[] { 2f, 5f, 10f })
                {
                    var lf = new PointCloudLineFitTool { DistanceThreshold = thr };
                    var r = lf.Execute(slice.OutputImage!);
                    _out.WriteLine($"[crop {Short(crop.Message)}] thr={thr} → {r.Message} · AngleXY={D(r, "AngleXY"):F2}° " +
                                   $"Elevation={D(r, "Elevation"):F2}° InlierRatio={D(r, "InlierRatio"):P0} [{lf.ExecutionTime:F0}ms]");
                }
            }
            finally { vs.Clear3DInput(cloud); }
        }

        // ── 레시피 ──

        /// <summary>
        /// 스텝 1-1 「프레임 높이」: Height Slicer ─┬→ Mask Crop → Cluster ────────────────┐
        ///                                          └→ Blob(위치) ═좌표═> Plane Fit(패널) ─┴→ 3D Geometry(점-평면)
        /// 스텝 1-2 「골든 샘플 정합·편차」: Height Slicer → Mask Crop → Cluster(가장 큰 것) → Filter(복셀) →
        ///                                  Registration(기준 점군) → Deviation(기준 점군)
        /// </summary>
        private static Recipe BuildRecipe(string cameraId)
        {
            var recipe = new Recipe
            {
                Name = "Field3D Frame Demo",
                Description = "현장 Mech-Mind .vpc 예제 — 휜 패널 위 금속 프레임. " +
                              "1-1 프레임 높이(프레임 둘레 패널 평면 ↔ 프레임 중심), 1-2 골든 샘플 정합·편차. " +
                              (AutoScale
                                  ? "Frame Cluster 치수(길이·폭)는 카메라 내부 파라미터로 mm 환산. 정합·편차·평면의 X/Y 는 화소(≈1.0mm), Z 는 mm."
                                  : "X/Y 는 화소, Z 는 mm(내부 파라미터 없는 촬영본)."),
                Author = "Field3DRecipeDiagnosticTests",
                UsedCameraIds = { cameraId },
                Tags = { "3D", "example" },
                // .vpc 를 열면 이 범위로 Height Map 을 만든다(패널+프레임 모두 보이게)
                HeightSlicing = new HeightSlicingSettings
                {
                    HeightBaseline = 0f, HeightLowerLimit = 1700f, HeightUpperLimit = 2000f,
                    DepthRangeMin = 1700f, DepthRangeMax = 2000f,
                },
            };

            // 스텝 1-1
            var slicer1 = new HeightSlicerTool { Name = "Frame Slicer", MinZ = PartZMin, MaxZ = PartZMax };
            var crop1 = new PointCloudMaskCropTool { Name = "Frame Crop" };
            var cluster1 = new PointCloudClusterTool
            {
                Name = "Frame Cluster", Tolerance = ClusterTol, MinPoints = 2000,
                OutputMode = PointCloudClusterTool.ClusterOutputMode.KeepOriginal,
                ScaleMode = AutoScale ? PointCloudClusterTool.DimensionScaleMode.AutoFromCamera : PointCloudClusterTool.DimensionScaleMode.Manual,
                EnableJudgment = Judge, UseCountJudgment = false, UseSizeJudgment = true,
                ExpectedLength = 376, ExpectedWidth = 252, SizeToleranceMinus = 6, SizeTolerancePlus = 6, MaxReportedClusters = 1,
            };
            // 높이대 안 화소(프레임)를 2D 로 찾아 좌표만 낸다 — Plane Fit ROI 가 부품을 따라가게
            var locator = new BlobTool
            {
                Name = "Frame Locator", UseInternalThreshold = true, ThresholdValue = 1,
                SegmentationPolarity = SegmentationPolarity.LightOnDark, MinArea = 3000, MaxBlobCount = 1,
            };
            var plane = new PlaneFitTool
            {
                Name = "Panel Plane", FitMethod = PlaneFitMethod.RANSAC, RansacThreshold = PlaneRansacMm,
                RansacIterations = 300, SampleStride = 2, UseROI = true,
            };
            var height = new Geometry3DTool
            {
                Name = "Frame Height", Operation = Geometry3DOperation.PointToPlaneDistance,
                UseManualPoints = false, SourceAClusterIndex = 0,
                EnableJudgment = Judge, ExpectedValue = 90, ToleranceMinus = 5, TolerancePlus = 5,
            };
            var step1 = NewStep(cameraId, 0,
                (slicer1, 80, 80), (crop1, 300, 80), (cluster1, 520, 80), (locator, 300, 260), (plane, 520, 260), (height, 740, 170));
            Connect(step1, slicer1, crop1, "Image");
            Connect(step1, slicer1, locator, "Image");
            Connect(step1, locator, plane, "Coordinates");
            Connect(step1, crop1, cluster1, "Result");
            Connect(step1, plane, height, "Result");
            Connect(step1, cluster1, height, "Result");

            // 스텝 1-2
            var slicer2 = new HeightSlicerTool { Name = "Frame Slicer", MinZ = PartZMin, MaxZ = PartZMax };
            var crop2 = new PointCloudMaskCropTool { Name = "Frame Crop" };
            var cluster2 = new PointCloudClusterTool
            {
                Name = "Frame Cluster", Tolerance = ClusterTol, MinPoints = 2000,
                OutputMode = PointCloudClusterTool.ClusterOutputMode.LargestOnly,
                ScaleMode = AutoScale ? PointCloudClusterTool.DimensionScaleMode.AutoFromCamera : PointCloudClusterTool.DimensionScaleMode.Manual,
            };
            var filter = new PointCloudFilterTool { Name = "Downsample", EnableVoxelGrid = true, VoxelSize = 4f, EnableSor = false };
            var reg = new PointCloudRegistrationTool
            {
                Name = "Frame Registration", EnableCoarseAlignment = Coarse, ApplyTransformToSource = true,
                MaxIterations = 50, Tolerance = 2f, ConfidenceDistanceMm = 3f,
                EnableJudgment = Judge, MinConfidence = 0.3,
            };
            var dev = new PointCloudDeviationTool
            {
                Name = "Frame Deviation", ToleranceMm = 5f, MaxDefectRatioPercent = 15f, HeatmapRangeMm = 10f,
                OutputMode = PointCloudDeviationTool.DeviationOutputMode.KeepOriginal,
            };
            var step2 = NewStep(cameraId, 1,
                (slicer2, 80, 80), (crop2, 300, 80), (cluster2, 520, 80), (filter, 740, 80), (reg, 520, 260), (dev, 740, 260));
            Connect(step2, slicer2, crop2, "Image");
            Connect(step2, crop2, cluster2, "Result");
            Connect(step2, cluster2, filter, "Result");
            Connect(step2, filter, reg, "Result");
            Connect(step2, reg, dev, "Result");

            // 템플릿과 같은 층 배치(위→아래, 한 줄 3개) — 워크스페이스 폭 700 안에 들어간다
            foreach (var step in new[] { step1, step2 })
            {
                var index = step.Tools.Select((t, i) => (t.Id, i)).ToDictionary(p => p.Id, p => p.i);
                var edges = step.Tools.SelectMany(t => t.Connections.Select(c => (index[c.SourceToolId], index[t.Id])));
                var positions = RecipeTemplateCatalog.ComputeInsertPositions(Array.Empty<(double, double)>(), step.Tools.Count, edges);
                for (int i = 0; i < step.Tools.Count; i++)
                    (step.Tools[i].X, step.Tools[i].Y) = positions[i];
            }

            recipe.Steps.Add(step1);
            recipe.Steps.Add(step2);
            return recipe;
        }

        private static InspectionStep NewStep(string cameraId, int sequence, params (VisionToolBase tool, double x, double y)[] tools)
        {
            var step = new InspectionStep { CameraId = cameraId, Sequence = sequence, Resolution = 1.0 };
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

        private static void Connect(InspectionStep step, VisionToolBase source, VisionToolBase target, string type)
            => step.Tools.Single(t => t.Id == target.Id).Connections.Add(new ToolConnectionConfig { SourceToolId = source.Id, ConnectionType = type });

        private static void SaveRecipeJson(Recipe recipe, string path)
        {
            recipe.ModifiedAt = DateTime.UtcNow;
            File.WriteAllText(path, JsonSerializer.Serialize(recipe, RecipeJson.Options));
        }

        // ── UI 동작 재현 ──

        /// <summary>툴바 [3D 데이터 열기] — 파일 대화상자가 path 를 돌려준 것처럼.</summary>
        private static void OpenVpc(MainViewModel vm, ScriptedDialogService dialog, string path)
        {
            dialog.NextOpenFile = path;
            vm.LoadPointCloudCommand.Execute(null);
            Assert.NotNull(vm.CurrentPointCloud);
            Assert.NotNull(vm.CurrentImage);   // 레시피의 Height Slicing 범위로 Height Map 자동 생성
        }

        private static Dictionary<string, VisionResult> ResultsByName(MainViewModel vm)
        {
            var map = new Dictionary<string, VisionResult>();
            foreach (var item in vm.DroppedTools)
            {
                var tool = item.VisionTool!;
                map[tool.Name] = VisionService.Instance.LastExecutionResultsById.TryGetValue(tool.Id, out var r)
                    ? r : new VisionResult { Success = false, Message = "실행 결과 없음" };
            }
            return map;
        }

        private static void Reset(MainViewModel vm)
        {
            var cloud = vm.CurrentPointCloud;
            vm.CurrentPointCloud = null;
            cloud?.Dispose();
            VisionService.Instance.ClearTools();
            VisionService.Instance.CurrentPointCloud = null;
        }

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

        private static Dictionary<string, JsonElement> LoadReference()
        {
            if (RefJson == null || !File.Exists(RefJson)) return new();
            using var doc = JsonDocument.Parse(File.ReadAllText(RefJson));
            return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone());
        }

        /// <summary>독립 기준값의 minAreaRect 에서 긴 변 방향(도).</summary>
        private static double LongAxis(JsonElement v)
        {
            double a = v.GetProperty("rect_angle").GetDouble();
            var wh = v.GetProperty("rect_wh");
            return wh[0].GetDouble() >= wh[1].GetDouble() ? a : a + 90;
        }

        /// <summary>방향(180° 주기) 차이를 (-90, 90] 로.</summary>
        private static double AxisDiff(double a, double b)
        {
            double d = (a - b) % 180;
            if (d > 90) d -= 180;
            if (d <= -90) d += 180;
            return d;
        }

        private static float EnvF(string key, float fallback)
            => float.TryParse(Environment.GetEnvironmentVariable(key), out var v) ? v : fallback;

        private static string Ok(VisionResult r) => r.Success ? "OK" : "NG";
        private static string Get(VisionResult r, string key)
            => r.Data != null && r.Data.TryGetValue(key, out var v) ? Convert.ToString(v) ?? "" : "-";
        private static double D(VisionResult r, string key)
            => r.Data != null && r.Data.TryGetValue(key, out var v) && v != null ? Convert.ToDouble(v) : double.NaN;
        private static string Short(string? s) => s == null ? "" : (s.Length > 160 ? s[..160] + "…" : s);
        private static string Trim(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";

        #region Fakes — 헤드리스 MainViewModel 용 (레시피 변경 이벤트·파일 대화상자만 실제처럼)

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

        private sealed class ScriptedDialogService : IDialogService
        {
            public string? NextOpenFile { get; set; }
            public void ShowInformation(string message, string title) { }
            public void ShowWarning(string message, string title) { }
            public void ShowError(string message, string title) { }
            public bool ShowConfirmation(string message, string title) => false;
            public string? ShowOpenFileDialog(string title, string filter) => NextOpenFile;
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

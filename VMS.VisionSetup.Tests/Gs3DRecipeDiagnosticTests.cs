using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using OpenCvSharp;
using VMS.Camera.Models;
using VMS.VisionSetup.Models;
using VMS.VisionSetup.Services;
using VMS.VisionSetup.ViewModels;
using VMS.VisionSetup.VisionTools.BlobAnalysis;
using VMS.VisionSetup.VisionTools.ImageProcessing;
using VMS.VisionSetup.VisionTools.Measurement;
using VMS.VisionSetup.VisionTools.PointCloud;
using Xunit;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// GS 시험자료 — 3D 도구 9종 (2026-10-23). 현장 Mech-Mind 재촬영본(D:\3D Image-1, 내부 파라미터 포함) 8장 +
    /// 골든 샘플을 변형한 합성 불량 점군 4장으로, VisionSetup 오프라인 경로([3D 데이터 열기] → 스텝 선택 → Run All)
    /// 를 헤드리스 MainViewModel 로 밟아 레시피 · 기준 점군 · 기대 결과표를 만든다.
    /// 출력 D:\GS_TestData\3D. 환경 의존 — CI 는 *Diagnostic* 필터로 제외. 실행: VMS_GS_GEN=1.
    /// </summary>
    public partial class Field3DRecipeDiagnosticTests
    {
        // 2026-10-30 D 드라이브 정리로 40_Datasets 아래로 옮겨짐 — 옛 위치가 있으면 그쪽
        private static readonly string Gs3DSrc = Directory.Exists(@"D:\3D Image-1") ? @"D:\3D Image-1" : @"D:\40_Datasets\3D\3D Image-1";
        private const string Gs3DGoldenSrc = "A533EG03_20260928_102949";
        private static string Gs3DOut => Path.Combine(Environment.GetEnvironmentVariable("VMS_GS_RB_OUT") ?? @"D:\GS_TestData", "3D");

        // 프레임 높이대·치수·판정 — D:\3D Image-1\Recipe\README.md 권장값 (v1.42.7) 그대로
        private const float GsZMin = 1780f, GsZMax = 1825f, GsClusterTol = 70f;
        // 골든 프레임(레일 2개) 이 들어 있는 상자 — 높이대 1780~1825 연결 성분 x 914~1293 · y 613~884 (가로대는 높이대 밖)
        private static readonly Rect GsFrameBox = new(900, 600, 410, 295);

        /// <summary>(게시 이름, 원본 또는 합성 종류, 스텝 3 대상 여부)</summary>
        private static readonly (string name, string src)[] Gs3DFiles =
        {
            ("P3D01_golden_0deg.vpc", "A533EG03_20260928_102949"),
            ("P3D02_ok_0deg_sheet_curl.vpc", "A533EG03_20260928_102749"),
            ("P3D03_ok_rot_minus44.vpc", "A533EG03_20260928_103013"),
            ("P3D04_ok_rot_plus34.vpc", "A533EG03_20260928_103026"),
            ("P3D05_ok_rot_plus32.vpc", "A533EG03_20260928_103039"),
            ("P3D06_ok_rot_minus31.vpc", "A533EG03_20260928_103055"),
            ("P3D07_ok_rot_minus36.vpc", "A533EG03_20260928_103124"),
            ("P3D08_ng_rot_57_out_of_range.vpc", "A533EG03_20260928_103138"),
            ("P3D09_ng_height_synth.vpc", "synth:height"),
            ("P3D10_ng_short_frame_synth.vpc", "synth:short"),
            ("P3D11_ng_twist_synth.vpc", "synth:twist"),
        };

        [Fact]
        public void Diagnostic_Gs_3D()
        {
            if (!GsRuleBasedRecipeDiagnosticTests.GenEnabled) { _out.WriteLine("VMS_GS_GEN=1 일 때만 생성 — 스킵"); return; }
            if (!Directory.Exists(Gs3DSrc)) { _out.WriteLine("D:\\3D Image-1 없음 — 스킵"); return; }

            var pcDir = Path.Combine(Gs3DOut, "pointclouds");
            var recipeDir = Path.Combine(Gs3DOut, "recipe");
            var expectedDir = Path.Combine(Gs3DOut, "expected");
            foreach (var d in new[] { pcDir, recipeDir, expectedDir }) Directory.CreateDirectory(d);
            PrepareGs3DFiles(pcDir);

            var recipePath = Path.Combine(recipeDir, "recipe_GS_3D.json");
            var refPath = Path.Combine(recipeDir, "frame_reference.vpc");
            var golden = Path.Combine(pcDir, Gs3DFiles[0].name);

            RunSta(async () =>
            {
                var camera = new CameraInfo { Id = "gs-mechmind-3d", Name = "Camera 1", Manufacturer = "MechMind", CameraType = CameraType.AreaScan3D };
                var registered = CameraService.Instance.LoadCameraRegistry().FirstOrDefault(c => c.CameraType == CameraType.AreaScan3D);
                if (registered != null) camera = registered;
                var recipe = BuildGs3DRecipe(camera.Id);
                var host = new RecipeHost();
                var dialog = new ScriptedDialogService();
                var cameras = new FixedCameraService(camera);

                // ── 골든 샘플로 기준 점군 · Plane Fit ROI 기준 잡기 (사람이 VisionSetup 에서 하는 순서) ──
                var vm = new MainViewModel(VisionService.Instance, host, cameras, dialog, () => { });
                host.SetCurrentRecipe(recipe);
                try
                {
                    vm.SelectedStep = recipe.Steps[1];
                    OpenVpc(vm, dialog, golden);
                    await vm.RunAllToolsAsync();
                    var s2 = ResultsByName(vm);
                    var reg = (PointCloudRegistrationTool)vm.DroppedTools.Single(t => t.VisionTool is PointCloudRegistrationTool).VisionTool!;
                    var dev = (PointCloudDeviationTool)vm.DroppedTools.Single(t => t.VisionTool is PointCloudDeviationTool).VisionTool!;
                    Assert.True(reg.SaveCurrentAsReference(refPath), "Save Current as Reference 실패");
                    dev.ReferencePath = refPath;
                    vm.SaveWorkspaceToStep();

                    var g = s2["Frame Cluster"];
                    int gcx = (int)D(g, "Cluster0_CenterX"), gcy = (int)D(g, "Cluster0_CenterY");
                    vm.SelectedStep = recipe.Steps[0];
                    var plane = (PlaneFitTool)vm.DroppedTools.Single(t => t.VisionTool is PlaneFitTool).VisionTool!;
                    plane.ROI = new Rect(gcx - 300, gcy - 300, 600, 600);
                    plane.UseROI = true;
                    await vm.RunAllToolsAsync();
                    Assert.True(plane.HasFixtureBaseROI, "Frame Locator → Plane Fit 기준이 잡히지 않음");
                    vm.SaveWorkspaceToStep();
                    SaveRecipeJson(recipe, recipePath);
                    _out.WriteLine($"[작성] {recipePath} · 기준 점군 {refPath} · Plane ROI {plane.ROI}");
                }
                finally { Reset(vm); }

                // ── 저장한 JSON 을 다시 읽어 전 파일 실행 → 기대 결과표 ──
                var loaded = JsonSerializer.Deserialize<Recipe>(File.ReadAllText(recipePath), RecipeJson.Options)!;
                var host2 = new RecipeHost();
                var vm2 = new MainViewModel(VisionService.Instance, host2, cameras, dialog, () => { });
                host2.SetCurrentRecipe(loaded);
                var rows = new List<string> { "file,step,step_verdict,tool,tool_verdict,values,message" };
                try
                {
                    foreach (var (name, _) in Gs3DFiles)
                    {
                        OpenVpc(vm2, dialog, Path.Combine(pcDir, name));
                        foreach (var (step, idx) in loaded.Steps.Select((s, i) => (s, i + 1)))
                        {
                            vm2.SelectedStep = step;
                            await vm2.RunAllToolsAsync();
                            var res = ResultsByName(vm2);
                            bool stepOk = res.Values.All(r => r.Success);
                            _out.WriteLine($"{name,-36} 스텝{idx} {(stepOk ? "OK" : "NG")} │ " + string.Join(" · ", res.Select(kv => $"{kv.Key} {Ok(kv.Value)}")));
                            foreach (var item in vm2.DroppedTools)
                            {
                                var tool = item.VisionTool!;
                                var r = res[tool.Name];
                                string vals = Gs3DValues(tool, r);
                                rows.Add(string.Join(",", name, idx, stepOk ? "OK" : "NG", Q(tool.Name), Ok(r), Q(vals), Q(r.Message ?? "")));
                                if (!r.Success) _out.WriteLine($"      {tool.Name}: {Short(r.Message)} | {vals}");
                            }
                        }
                    }
                }
                finally { Reset(vm2); }
                File.WriteAllLines(Path.Combine(expectedDir, "expected_results.csv"), rows, new UTF8Encoding(true));
                _out.WriteLine($"[기대값] {Path.Combine(expectedDir, "expected_results.csv")} ({rows.Count - 1}행)");
            });
        }

        /// <summary>
        /// 스텝 1 「높이 · 치수」: Height Slicer ─┬→ Mask Crop → Cluster(치수 판정) ───────────┐
        ///                                       └→ Blob(위치) ═좌표═> Plane Fit(패널) ─────┴→ 3D Geometry(높이 판정)
        /// 스텝 2 「정합 · 편차」: Height Slicer → Mask Crop → Cluster(가장 큰 것) → Filter(복셀) → Registration(신뢰도 판정) → Deviation(불량 비율 판정)
        /// </summary>
        private static Recipe BuildGs3DRecipe(string cameraId)
        {
            var recipe = new Recipe
            {
                Name = "GS 3D",
                Description = "GS 시험자료 — 3D 도구 9종(저장 점군 오프라인). 현장 3칸 금속 프레임(Mech-Mind 실촬영 8장 + 골든 변형 합성 불량 4장). " +
                              "스텝 1 높이·치수: 프레임 높이 90 ±5 mm(패널 평면 ↔ 프레임 중심) · 프레임 치수 376 × 252 ±6 mm(카메라 내부 파라미터로 mm 환산). " +
                              "스텝 2 정합·편차: 골든 기준 점군에 ICP 정합(Confidence ≥ 0.3) 후 편차 5 mm 초과 점 비율 ≤ 15 %. " +
                                                            "정합·편차·평면의 X/Y 는 점군 화소(≈1.0 mm), Z 는 mm.",
                Author = "BODA",
                UsedCameraIds = { cameraId },
                Tags = { "GS", "3D" },
                HeightSlicing = new HeightSlicingSettings
                {
                    HeightBaseline = 0f, HeightLowerLimit = 1700f, HeightUpperLimit = 2000f,
                    DepthRangeMin = 1700f, DepthRangeMax = 2000f,
                },
            };

            var slicer1 = new HeightSlicerTool { Name = "Frame Slicer", MinZ = GsZMin, MaxZ = GsZMax };
            var crop1 = new PointCloudMaskCropTool { Name = "Frame Crop" };
            var cluster1 = new PointCloudClusterTool
            {
                Name = "Frame Cluster", Tolerance = GsClusterTol, MinPoints = 2000,
                OutputMode = PointCloudClusterTool.ClusterOutputMode.KeepOriginal,
                ScaleMode = PointCloudClusterTool.DimensionScaleMode.AutoFromCamera,
                EnableJudgment = true, UseCountJudgment = false, UseSizeJudgment = true,
                ExpectedLength = 376, ExpectedWidth = 252, SizeToleranceMinus = 6, SizeTolerancePlus = 6, MaxReportedClusters = 1,
            };
            var locator = new BlobTool
            {
                Name = "Frame Locator", UseInternalThreshold = true, ThresholdValue = 1,
                SegmentationPolarity = SegmentationPolarity.LightOnDark, MinArea = 3000, MaxBlobCount = 1,
            };
            var plane = new PlaneFitTool { Name = "Panel Plane", FitMethod = PlaneFitMethod.RANSAC, RansacThreshold = 10, RansacIterations = 300, SampleStride = 2, UseROI = true };
            var height = new Geometry3DTool
            {
                Name = "Frame Height", Operation = Geometry3DOperation.PointToPlaneDistance, UseManualPoints = false, SourceAClusterIndex = 0,
                EnableJudgment = true, ExpectedValue = 90, ToleranceMinus = 5, TolerancePlus = 5,
            };
            var step1 = NewStep(cameraId, 0, (slicer1, 0, 0), (crop1, 0, 0), (cluster1, 0, 0), (locator, 0, 0), (plane, 0, 0), (height, 0, 0));
            step1.Description = "Height and Size";
            Connect(step1, slicer1, crop1, "Image");
            Connect(step1, slicer1, locator, "Image");
            Connect(step1, locator, plane, "Coordinates");
            Connect(step1, crop1, cluster1, "Result");
            Connect(step1, plane, height, "Result");
            Connect(step1, cluster1, height, "Result");

            var slicer2 = new HeightSlicerTool { Name = "Frame Slicer", MinZ = GsZMin, MaxZ = GsZMax };
            var crop2 = new PointCloudMaskCropTool { Name = "Frame Crop" };
            var cluster2 = new PointCloudClusterTool
            {
                Name = "Frame Cluster", Tolerance = GsClusterTol, MinPoints = 2000,
                OutputMode = PointCloudClusterTool.ClusterOutputMode.LargestOnly,
                ScaleMode = PointCloudClusterTool.DimensionScaleMode.AutoFromCamera,
            };
            var filter = new PointCloudFilterTool { Name = "Downsample", EnableVoxelGrid = true, VoxelSize = 4f, EnableSor = false };
            var reg = new PointCloudRegistrationTool
            {
                Name = "Frame Registration", EnableCoarseAlignment = false, ApplyTransformToSource = true,
                MaxIterations = 50, Tolerance = 2f, ConfidenceDistanceMm = 3f, EnableJudgment = true, MinConfidence = 0.3,
            };
            var dev = new PointCloudDeviationTool
            {
                Name = "Frame Deviation", ToleranceMm = 5f, MaxDefectRatioPercent = 15f, HeatmapRangeMm = 10f,
                OutputMode = PointCloudDeviationTool.DeviationOutputMode.KeepOriginal,
            };
            var step2 = NewStep(cameraId, 1, (slicer2, 0, 0), (crop2, 0, 0), (cluster2, 0, 0), (filter, 0, 0), (reg, 0, 0), (dev, 0, 0));
            step2.Description = "Registration and Deviation";
            Connect(step2, slicer2, crop2, "Image");
            Connect(step2, crop2, cluster2, "Result");
            Connect(step2, cluster2, filter, "Result");
            Connect(step2, filter, reg, "Result");
            Connect(step2, reg, dev, "Result");

            foreach (var step in new[] { step1, step2 })
            {
                var index = step.Tools.Select((t, i) => (t.Id, i)).ToDictionary(p => p.Id, p => p.i);
                var edges = step.Tools.SelectMany(t => t.Connections.Select(c => (index[c.SourceToolId], index[t.Id])));
                var positions = RecipeTemplateCatalog.ComputeInsertPositions(Array.Empty<(double, double)>(), step.Tools.Count, edges);
                for (int i = 0; i < step.Tools.Count; i++)
                    (step.Tools[i].X, step.Tools[i].Y) = positions[i];
                recipe.Steps.Add(step);
            }
            return recipe;
        }


        /// <summary>원본 8장 복사 + 골든 변형 합성 4장. 프레임 = 골든에서 GsFrameBox 안 · Z 1770~1850 mm 인 점(받침 시트는 1860 이상).</summary>
        private void PrepareGs3DFiles(string pcDir)
        {
            foreach (var old in Directory.GetFiles(pcDir, "*.vpc")) File.Delete(old);
            var goldenSrc = Path.Combine(Gs3DSrc, Gs3DGoldenSrc + ".vpc");
            foreach (var (name, src) in Gs3DFiles)
            {
                var dst = Path.Combine(pcDir, name);
                if (!src.StartsWith("synth:")) { File.Copy(Path.Combine(Gs3DSrc, src + ".vpc"), dst); continue; }

                using var pc = PointCloudData.LoadFromFile(goldenSrc);
                var pos = pc.Positions;
                int n = pc.PointCount;
                static bool IsFrame(System.Numerics.Vector3 p) => p.Z >= 1770f && p.Z <= 1850f
                    && p.X >= GsFrameBox.Left && p.X < GsFrameBox.Right && p.Y >= GsFrameBox.Top && p.Y < GsFrameBox.Bottom;
                float minX = float.MaxValue, maxX = float.MinValue;
                for (int i = 0; i < n; i++)
                    if (IsFrame(pos[i])) { minX = Math.Min(minX, pos[i].X); maxX = Math.Max(maxX, pos[i].X); }
                int changed = 0;
                for (int i = 0; i < n; i++)
                {
                    var p = pos[i];
                    if (!IsFrame(p)) continue;
                    switch (src)
                    {
                        case "synth:height":   // 프레임 전체가 10 mm 낮게(카메라에서 멀리) → 높이 ≈ 80 mm
                            p.Z += 10f; break;
                        case "synth:short":    // 프레임 한쪽 끝 70 px 결손 → 길이 ≈ 306 mm
                            if (p.X <= maxX - 70f) continue;
                            p.Z = 0f; break;
                        case "synth:twist":    // 비틀림 — 레일 2개 × 구간 2개를 ±8 mm 엇갈려(안장 모양) 이동. 정합(강체)으로 못 맞추고
                                               // 무게중심 높이는 그대로 → 편차만 NG
                        {
                            bool left = p.X >= 960f && p.X < 1080f, right = p.X >= 1130f && p.X < 1250f;
                            if (!left && !right) continue;
                            bool upper = p.Y < 750f;
                            p.Z += (left == upper ? -8f : 8f);
                            break;
                        }
                    }
                    pos[i] = p;
                    changed++;
                }
                pc.Name = Path.GetFileNameWithoutExtension(name);
                pc.SaveToFile(dst);
                _out.WriteLine($"[합성] {name} ← 골든 {Gs3DGoldenSrc} ({src}, 프레임 X {minX:F0}~{maxX:F0}, 바꾼 점 {changed:N0})");
            }
        }


        // ── PointCloud Line Fit — 합성 막대(참값을 아는 점군). 현장 프레임 윗면은 폭 ~100 px · Z 흩어짐 ±6 mm 라
        //    직진도로 휨을 가를 수 없어(독립 계산: 정상 5 mm ≈ 휨 6 mm) 별도 레시피로 둔다.
        private static readonly (string name, double angleXYDeg, double riseMm, double bendMm)[] GsRodFiles =
        {
            ("LF01_ok_straight.vpc", 0, 0, 0),
            ("LF02_ok_tilted_rise20mm.vpc", 0, 20, 0),
            ("LF03_ok_diagonal_30deg.vpc", 30, 0, 0),
            ("LF04_ng_bent_8mm.vpc", 0, 0, 8),
        };
        private const double GsRodLength = 500, GsRodMaxStraightness = 3;

        [Fact]
        public void Diagnostic_Gs_3DLineFit()
        {
            if (!GsRuleBasedRecipeDiagnosticTests.GenEnabled) { _out.WriteLine("VMS_GS_GEN=1 일 때만 생성 — 스킵"); return; }
            var root = Path.Combine(Gs3DOut, "LineFit");
            var pcDir = Path.Combine(root, "pointclouds");
            foreach (var d in new[] { pcDir, Path.Combine(root, "recipe"), Path.Combine(root, "expected") }) Directory.CreateDirectory(d);
            foreach (var old in Directory.GetFiles(pcDir, "*.vpc")) File.Delete(old);

            // 640×480 격자(X = 열, Y = 행, Z = mm): 바닥 1900 mm · 막대 지름 4 px, 길이 500 px, 높이 1800 mm, 잡음 σ 0.3 mm
            const int W = 640, H = 480;
            var rng = new Random(2310);
            double G() => Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());
            var truth = new List<string> { "file,true_length_px,true_angle_xy_deg,true_rise_mm,true_bend_mm" };
            foreach (var (name, ang, rise, bend) in GsRodFiles)
            {
                var xyz = new float[W * H * 3];
                double a = ang * Math.PI / 180, cx = W / 2.0, cy = H / 2.0;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        double u = (x - cx) * Math.Cos(a) + (y - cy) * Math.Sin(a);       // 막대 방향 좌표
                        double v = -(x - cx) * Math.Sin(a) + (y - cy) * Math.Cos(a);      // 막대 폭 방향
                        double z = 1900 + G() * 0.3;
                        if (Math.Abs(u) <= GsRodLength / 2 && Math.Abs(v) <= 2)
                        {
                            double t = (u + GsRodLength / 2) / GsRodLength;
                            z = 1800 - rise / 2 + rise * t + bend * Math.Sin(Math.PI * t) + G() * 0.3;
                        }
                        int i = (y * W + x) * 3;
                        xyz[i] = x; xyz[i + 1] = y; xyz[i + 2] = (float)z;
                    }
                using var pc = PointCloudData.FromArrays(xyz, null, Path.GetFileNameWithoutExtension(name), W, H);
                pc.SaveToFile(Path.Combine(pcDir, name));
                truth.Add(string.Join(",", name, GsRodLength, ang, rise, bend));
            }
            File.WriteAllLines(Path.Combine(root, "expected", "truth_values.csv"), truth, new UTF8Encoding(true));

            var recipePath = Path.Combine(root, "recipe", "recipe_GS_3D_LineFit.json");
            RunSta(async () =>
            {
                var camera = CameraService.Instance.LoadCameraRegistry().FirstOrDefault(c => c.CameraType == CameraType.AreaScan3D)
                             ?? new CameraInfo { Id = "gs-mechmind-3d", Name = "Camera 1", Manufacturer = "MechMind", CameraType = CameraType.AreaScan3D };
                var recipe = new Recipe
                {
                    Name = "GS 3D Line Fit",
                    Description = "GS 시험자료 — 3D 직선 피팅(합성 막대, 길이 500 px · 높이 1800 mm). Height Slicer(1780~1825 mm) → Mask Crop 으로 막대 점만 남겨 " +
                                  $"PointCloud Line Fit(인라이어 거리 12 mm) → 직진도 ≤ {GsRodMaxStraightness} mm 판정. LF02 는 끝으로 갈수록 20 mm 높아지는 기울어진 막대(곧음 → OK, 고각 ≈ 2.3°), " +
                                  "LF03 은 30° 비스듬한 막대(OK), LF04 는 가운데가 8 mm 휜 막대(NG). 참값은 expected\\truth_values.csv.",
                    Author = "BODA", UsedCameraIds = { camera.Id }, Tags = { "GS", "3D" },
                    HeightSlicing = new HeightSlicingSettings { HeightBaseline = 0f, HeightLowerLimit = 1700f, HeightUpperLimit = 2000f, DepthRangeMin = 1700f, DepthRangeMax = 2000f },
                };
                var slicer = new HeightSlicerTool { Name = "Rod Slicer", MinZ = 1780f, MaxZ = 1825f };
                var line = new PointCloudLineFitTool { Name = "Rod Line", DistanceThreshold = 12f, EnableJudgment = true, MaxStraightness = GsRodMaxStraightness };
                var crop = new PointCloudMaskCropTool { Name = "Rod Crop" };
                var step = NewStep(camera.Id, 0, (slicer, 80, 80), (crop, 300, 80), (line, 520, 80));
                step.Description = "Rod Straightness";
                Connect(step, slicer, crop, "Image");
                Connect(step, crop, line, "Result");
                recipe.Steps.Add(step);
                GsRuleBasedRecipeDiagnosticTests.LayoutSteps(recipe);
                SaveRecipeJson(recipe, recipePath);

                var loaded = JsonSerializer.Deserialize<Recipe>(File.ReadAllText(recipePath), RecipeJson.Options)!;
                var host = new RecipeHost();
                var dialog = new ScriptedDialogService();
                var vm = new MainViewModel(VisionService.Instance, host, new FixedCameraService(camera), dialog, () => { });
                host.SetCurrentRecipe(loaded);
                var rows = new List<string> { "file,step,step_verdict,tool,tool_verdict,values,message" };
                try
                {
                    foreach (var (name, _, _, _) in GsRodFiles)
                    {
                        OpenVpc(vm, dialog, Path.Combine(pcDir, name));
                        vm.SelectedStep = loaded.Steps[0];
                        await vm.RunAllToolsAsync();
                        var res = ResultsByName(vm);
                        bool ok = res.Values.All(r => r.Success);
                        foreach (var item in vm.DroppedTools)
                        {
                            var r = res[item.VisionTool!.Name];
                            rows.Add(string.Join(",", name, 1, ok ? "OK" : "NG", Q(item.VisionTool.Name), Ok(r), Q(Gs3DValues(item.VisionTool, r)), Q(r.Message ?? "")));
                        }
                        var lr = res["Rod Line"];
                        _out.WriteLine($"{name,-30} {(ok ? "OK" : "NG")} │ {Gs3DValues(line, lr)} Elevation={D(lr, "Elevation"):F2} │ {Short(lr.Message)}");
                    }
                }
                finally { Reset(vm); }
                File.WriteAllLines(Path.Combine(root, "expected", "expected_results.csv"), rows, new UTF8Encoding(true));
            });
        }

        private static string Gs3DValues(VisionToolBase tool, VisionResult r)
        {
            string[] keys = tool switch
            {
                HeightSlicerTool => new[] { "MinZ", "MaxZ" },
                PointCloudMaskCropTool => new[] { "InputPoints", "OutputPoints", "KeptRatio" },
                PointCloudClusterTool => new[] { "ClusterCount", "LargestPoints", "Cluster0_Length", "Cluster0_Width", "Cluster0_MmPerPx" },
                BlobTool => new[] { "CenterX", "CenterY", "Angle", "Area" },
                PlaneFitTool => new[] { "NormalX", "NormalY", "NormalZ", "PlaneD", "Flatness", "InlierCount" },
                Geometry3DTool => new[] { "Distance3D" },
                PointCloudFilterTool => new[] { "InputPoints", "OutputPoints", "ReductionRatio" },
                PointCloudRegistrationTool => new[] { "Confidence", "MeanError", "RotationZ", "TranslationNorm" },
                PointCloudDeviationTool => new[] { "MeanDeviation", "MaxDeviation", "DefectRatio" },
                PointCloudLineFitTool => new[] { "Length", "Straightness", "AngleXY", "InlierRatio" },
                _ => Array.Empty<string>(),
            };
            return string.Join("; ", keys.Where(k => r.Data != null && r.Data.ContainsKey(k)).Select(k => $"{k}={Fmt3(r.Data[k])}"));
        }

        private static string Fmt3(object? v) => v switch
        {
            double d => d.ToString("0.###", CultureInfo.InvariantCulture),
            float f => f.ToString("0.###", CultureInfo.InvariantCulture),
            _ => Convert.ToString(v, CultureInfo.InvariantCulture) ?? "",
        };

        private static string Q(string s) => "\"" + s.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text;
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
using VMS.VisionSetup.VisionTools.BlobAnalysis;
using VMS.VisionSetup.VisionTools.CodeReading;
using VMS.VisionSetup.VisionTools.Color;
using VMS.VisionSetup.VisionTools.Identification;
using VMS.VisionSetup.VisionTools.ImageProcessing;
using VMS.VisionSetup.VisionTools.Measurement;
using VMS.VisionSetup.VisionTools.PatternMatching;
using Xunit;
using Xunit.Abstractions;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// GS 시험자료 — 인쇄 타겟 실촬영본(실증 PC, Basler acA2440-20gc)으로 룰베이스 도구 시연 레시피를 만들고,
    /// 저장한 JSON 을 다시 읽어 제품 배치 테스트(BatchTestRunner + CsvReportWriter)로 기대 결과표를 산출한다.
    /// 캘리브레이션은 제품 CalibrationService 로 사진 묶음을 돌려 기대값을 낸다.
    /// 환경 의존(D:\GS_TestData\PrintTargets\captures) — CI 는 *Diagnostic* 필터로 제외하는 진단.
    /// </summary>
    [Collection("VisionServiceSingleton")]
    public partial class GsRuleBasedRecipeDiagnosticTests
    {
        private const string Cap = @"D:\GS_TestData\PrintTargets\captures";
        private static readonly string OutRoot = Environment.GetEnvironmentVariable("VMS_GS_RB_OUT") ?? @"D:\GS_TestData";

        // 인쇄 타겟 공통 — 시야 중심 ±40 x ±30 mm (실측 약 17.5 px/mm, 촬영본 중심 약 (1220, 965))
        private static readonly Rect TargetRoi = new(520, 445, 1400, 1040);

        private readonly ITestOutputHelper _out;
        public GsRuleBasedRecipeDiagnosticTests(ITestOutputHelper o) => _out = o;

        // 시험자료를 덮어쓰는 생성기 — 로컬 dotnet test 에서 조용히 다시 만들지 않도록 VMS_GS_GEN=1 일 때만 돈다 (2026-10-23)
        internal static bool GenEnabled => Environment.GetEnvironmentVariable("VMS_GS_GEN") == "1";
        private bool Gate()
        {
            if (GenEnabled) return true;
            _out.WriteLine("VMS_GS_GEN=1 일 때만 생성 — 스킵");
            return false;
        }

        private static string CapPath(string id) => Path.Combine(Cap, $"GS_{id}.png");

        // ════════════════════════ 캘리브레이션 ════════════════════════

        // 2차 촬영(10-12): 인쇄 타겟을 단단한 판에 붙여 기울여 가며 촬영 — 판 두께만큼 카메라에 가까워
        // 판 평면의 mm/px(0.0547~0.0551)는 측정 평면(종이를 바닥에 놓은 높이, 0.0570)과 약 4 % 다르다.
        // 픽셀 크기(mm/px)는 마지막 장에서 추정되므로(CalibrationService.EstimatePixelSizeMm),
        // 체커보드 묶음 마지막에 1차 촬영의 '종이를 바닥에 평평하게 놓은 장'을 넣어 측정 평면 값을 얻는다.
        private static readonly string OldCb01 = Path.Combine(Cap, "_CB01_1차촬영");
        private const string PaperPlaneName = "CB01_18_paper_plane.png";

        /// <summary>촬영 파일(접두 + 번호, 010 같은 세 자리 포함)을 촬영 순서대로 (원본, 게시 이름) 으로.</summary>
        private static List<(string src, string name)> CaptureList(string prefix)
            => Directory.GetFiles(Cap, $"GS_{prefix}*.png")
                .Select(f => (src: f, num: int.Parse(Path.GetFileNameWithoutExtension(f)[(prefix.Length + 3)..])))
                .OrderBy(t => t.num).Select(t => (t.src, $"{prefix}{t.num:00}.png")).ToList();

        // 누적 순서 (게시 이름). 단독 RMS < 1 px 인 장만, 평평한 장을 마지막에.
        private static readonly string[] CheckerSet =
            { "CB01_02.png", "CB01_03.png", "CB01_04.png", "CB01_05.png", "CB01_06.png", "CB01_09.png",
              "CB01_12.png", "CB01_13.png", "CB01_14.png", "CB01_15.png", "CB01_01.png", PaperPlaneName };
        private static readonly string[] CirclesSet =
            { "CB02_02.png", "CB02_03.png", "CB02_04.png", "CB02_05.png", "CB02_06.png", "CB02_07.png", "CB02_08.png", "CB02_09.png",
              "CB02_10.png", "CB02_11.png", "CB02_12.png", "CB02_13.png", "CB02_14.png", "CB02_15.png", "CB02_16.png", "CB02_17.png", "CB02_01.png" };

        private static Dictionary<string, string> CheckerSources()
        {
            var d = CaptureList("CB01_").ToDictionary(t => t.name, t => t.src);
            d[PaperPlaneName] = Path.Combine(OldCb01, "GS_CB01_01.png");
            return d;
        }

        /// <summary>측정 레시피용 — 체커보드 묶음(판 11장 + 종이 측정 평면 1장) 누적 결과.</summary>
        private static CalibrationMetadata RunMeasurePlaneCalibration(out CalibrationResult last)
        {
            var src = CheckerSources();
            var svc = new CalibrationService();
            last = null!;
            foreach (var name in CheckerSet)
            {
                using var img = Cv2.ImRead(src[name], ImreadModes.Color);
                last?.Overlay?.Dispose();
                last = svc.RunCheckerboard(img, 9, 6, 7.0, true);
            }
            last.Overlay?.Dispose();
            return last.Metadata!;
        }

        [Fact]
        public void Diagnostic_Gs_Calibration()
        {
            if (!Gate()) return;
            if (!Directory.Exists(Cap)) { _out.WriteLine("captures 없음 — 스킵"); return; }
            var dir = Path.Combine(OutRoot, "Calibration");
            var rows = new List<string> { "target,image,single_ok,single_rms_px,single_pixel_mm,in_set,set_order,accum_ok,accum_rms_px,accum_pixel_mm,accum_views,message" };

            foreach (var (target, sources, set, circles) in new[]
                     {
                         ("Checkerboard 9x6 7mm", CheckerSources(), CheckerSet, false),
                         ("CirclesGrid asym 4x11 5mm", CaptureList("CB02_").ToDictionary(t => t.name, t => t.src), CirclesSet, true),
                     })
            {
                var imgDir = Path.Combine(dir, "images", circles ? "circles_grid" : "checkerboard");
                if (Directory.Exists(imgDir)) foreach (var o in Directory.GetFiles(imgDir, "*.png")) File.Delete(o);
                Directory.CreateDirectory(imgDir);
                var accum = new CalibrationService();
                var accumByName = new Dictionary<string, CalibrationResult>();
                foreach (var name in set)
                {
                    using var img = Cv2.ImRead(sources[name], ImreadModes.Color);
                    var r = circles ? accum.RunCirclesGrid(img, 4, 11, 5.0, true, true) : accum.RunCheckerboard(img, 9, 6, 7.0, true);
                    r.Overlay?.Dispose();
                    accumByName[name] = r;
                }
                foreach (var (name, src) in sources.OrderBy(kv => kv.Key))
                {
                    File.Copy(src, Path.Combine(imgDir, name), overwrite: true);
                    using var img = Cv2.ImRead(src, ImreadModes.Color);
                    var s = circles ? new CalibrationService().RunCirclesGrid(img, 4, 11, 5.0, true, false) : new CalibrationService().RunCheckerboard(img, 9, 6, 7.0, false);
                    s.Overlay?.Dispose();
                    int order = Array.IndexOf(set, name);
                    accumByName.TryGetValue(name, out var a);
                    string F(double v, string f) => v.ToString(f, CultureInfo.InvariantCulture);
                    rows.Add(string.Join(",", target, name, s.Success ? "OK" : "NG",
                        s.Metadata != null ? F(s.Metadata.ReprojectionError, "0.000") : "",
                        s.Metadata != null ? F(s.Metadata.PixelSizeMm, "0.00000") : "",
                        order >= 0 ? "Y" : "N", order >= 0 ? (order + 1).ToString() : "",
                        a == null ? "" : a.Success ? "OK" : "NG",
                        a?.Metadata != null ? F(a.Metadata.ReprojectionError, "0.000") : "",
                        a?.Metadata != null ? F(a.Metadata.PixelSizeMm, "0.00000") : "",
                        a?.ViewCount.ToString() ?? "",
                        Q(s.Message)));
                    _out.WriteLine($"{target} {name} single={s.Success} {s.Message} | set#{(order >= 0 ? order + 1 : 0)} {(a == null ? "" : a.Message)}");
                }
                var final = accumByName[set[^1]];
                var m = final.Metadata!;
                _out.WriteLine($"=== {target} 최종 ({set.Length}장): ok={final.Success} RMS={m.ReprojectionError:F3} px · {m.PixelSizeMm:F5} mm/px · fx={m.CameraMatrix![0][0]:F1} fy={m.CameraMatrix[1][1]:F1} cx={m.CameraMatrix[0][2]:F1} cy={m.CameraMatrix[1][2]:F1} k1={m.DistortionCoeffs![0]:F4}");
            }
            WriteCsv(Path.Combine(dir, "expected", "expected_calibration.csv"), rows);
        }

        // ════════════════════════ 레시피 그룹 ════════════════════════

        // StepImageDir: 스텝마다 다른 이미지 묶음을 쓸 때 images\ 아래 하위 폴더 (Photometric Stereo — 장면별 조명 4장)
        private sealed record Group(string Folder, string RecipeFile, (string name, string src)[] Images, Func<string, Recipe> Build,
                                    Func<int, string>? StepImageDir = null);

        [Fact] public void Diagnostic_Gs_Blob() => RunGroup(BlobGroup());
        [Fact] public void Diagnostic_Gs_Measure() => RunGroup(MeasureGroup());
        [Fact] public void Diagnostic_Gs_DataMatrix() => RunGroup(DataMatrixGroup());
        [Fact] public void Diagnostic_Gs_Ocr() => RunGroup(OcrGroup());
        [Fact] public void Diagnostic_Gs_Ocv() => RunGroup(OcvGroup());
        [Fact] public void Diagnostic_Gs_Color() => RunGroup(ColorGroup());
        [Fact] public void Diagnostic_Gs_Preprocess() => RunGroup(PreprocessGroup());

        // ── Blob ──
        private Group BlobGroup() => new("Blob", "recipe_GS_Blob.json", new[]
        {
            ("BL01_ok_6ea.png", CapPath("BL01")),
            ("BL02_ng_count_7ea.png", CapPath("BL02")),
            ("BL03_ng_count_5ea.png", CapPath("BL03")),
            ("BL04_ng_small_area.png", CapPath("BL04")),
            ("BL05_ng_shape_defect.png", CapPath("BL05")),
        }, cameraId =>
        {
            var recipe = NewRecipe("GS Blob", "GS 시험자료 — Blob 개수·총면적·형상(원형도) 판정. 인쇄 타겟 BL01~05 실촬영. " +
                                   "개수 = 6 · 총면적 = BL01 실측 ±5 % · 원형도 0.8 이상만 계수(결손 원 제외).", cameraId, "Blob");
            var blob = new BlobTool
            {
                Name = "Hole Blob",
                SegmentationPolarity = SegmentationPolarity.DarkOnLight, ThresholdValue = 128,
                MinArea = 1000, MinCircularity = 0.8,
                ROI = TargetRoi, UseROI = true,
            };
            // 총면적 기준 = BL01 실측 (제품 도구로 직접 산출)
            using (var basis = Cv2.ImRead(CapPath("BL01"), ImreadModes.Color))
            {
                var r = blob.Execute(basis);
                double area = Convert.ToDouble(r.Data["TotalArea"]);
                blob.EnableJudgment = true; blob.UseCountJudgment = true; blob.CountMode = CountJudgmentMode.Equal; blob.ExpectedCount = 6;
                blob.UseAreaJudgment = true;
                blob.ExpectedArea = Math.Round(area);
                blob.AreaTolerancePlus = blob.AreaToleranceMinus = Math.Round(area * 0.05);
                _out.WriteLine($"[Blob] 기준 총면적 BL01 = {area:F1} px² → {blob.ExpectedArea} ±{blob.AreaTolerancePlus}");
            }
            recipe.Steps.Add(NewStep(cameraId, 0, "Blob", 0, (blob, 120, 80)));
            return recipe;
        });

        // ── 치수 측정 (Caliper · Circle Fit · Line Fit · Geometry) ──
        private Group MeasureGroup() => new("Measure", "recipe_GS_Measure.json", new[]
        {
            ("MS01_ok_nominal.png", CapPath("MS01")),
            ("MS02_ok_within_tol.png", CapPath("MS02")),
            ("MS03_ng_bar_width.png", CapPath("MS03")),
            ("MS04_ng_hole_pitch.png", CapPath("MS04")),
            ("MS05_ng_block_angle.png", CapPath("MS05")),
        }, cameraId =>
        {
            var cal = RunMeasurePlaneCalibration(out var calResult);
            double mmPerPx = cal.PixelSizeMm;
            _out.WriteLine($"[Measure] 캘리브레이션(체커보드 판 {CheckerSet.Length - 1}장 + 종이 측정 평면 1장) {calResult.Message} → {mmPerPx:F5} mm/px");

            var recipe = NewRecipe("GS Measure", "GS 시험자료 — 치수 측정. 막대 폭(Caliper Edge Pair 8.00 ±0.3 mm) · 구멍 Ø8 중심 거리(Circle Fit ×2 → Geometry 20.00 ±0.3 mm) · " +
                                   "블록 윗변-왼변 각도(Line Fit ×2 → Geometry 90.0 ±0.5°). 캘리브레이션 = 체커보드(판에 붙여 기울인 11장 + 마지막에 종이를 측정 평면에 평평하게 놓은 1장) 실촬영으로 산출해 레시피에 저장.", cameraId, "Measure");
            recipe.Calibration = cal;

            double nominalWidthPx = 8.0 / mmPerPx, tolPx = 0.3 / mmPerPx;
            var caliper = new CaliperTool
            {
                Name = "Bar Width",
                Mode = CaliperMode.EdgePair, Polarity = EdgePolarity.Any,
                ExpectedWidth = Math.Round(nominalWidthPx, 1), WidthTolerance = Math.Round(tolPx, 1),
                ROI = new Rect(500, 900, 300, 160), UseROI = true,
            };
            var holeA = new CircleFitTool { Name = "Hole A", ROI = new Rect(923, 897, 140, 140), UseROI = true, SearchLength = 80, NumCalipers = 24, FitMethod = CircleFitMethod.RANSAC, RansacThreshold = 2 };
            var holeB = new CircleFitTool { Name = "Hole B", ROI = new Rect(1276, 897, 140, 140), UseROI = true, SearchLength = 80, NumCalipers = 24, FitMethod = CircleFitMethod.RANSAC, RansacThreshold = 2 };
            var top = new LineFitTool { Name = "Block Top Edge", ROI = new Rect(1630, 640, 180, 180), UseROI = true, SearchAxis = LineSearchAxis.AlongHeight, Polarity = EdgePolarity.LightToDark, NumCalipers = 12, FitMethod = LineFitMethod.RANSAC, RansacThreshold = 2 };
            var left = new LineFitTool { Name = "Block Left Edge", ROI = new Rect(1440, 860, 180, 220), UseROI = true, SearchAxis = LineSearchAxis.AlongWidth, Polarity = EdgePolarity.LightToDark, NumCalipers = 12, FitMethod = LineFitMethod.RANSAC, RansacThreshold = 2 };
            var pitch = new GeometryTool { Name = "Hole Pitch", Operation = GeometryOperation.CircleCircleDistance, EnableJudgment = true, JudgmentUnit = GeometryJudgmentUnit.Mm, ExpectedValue = 20.0, ToleranceMinus = 0.3, TolerancePlus = 0.3 };
            var angle = new GeometryTool { Name = "Block Angle", Operation = GeometryOperation.LineLineAngle, EnableJudgment = true, ExpectedValue = 90.0, ToleranceMinus = 0.5, TolerancePlus = 0.5 };

            var step = NewStep(cameraId, 0, "Measure", mmPerPx,
                (caliper, 80, 60), (holeA, 80, 180), (holeB, 80, 300), (top, 80, 420), (left, 80, 540), (pitch, 340, 240), (angle, 340, 480));
            Connect(step, holeA, pitch, "Result"); Connect(step, holeB, pitch, "Result");
            Connect(step, top, angle, "Result"); Connect(step, left, angle, "Result");
            recipe.Steps.Add(step);
            return recipe;
        });

        // ── DataMatrix ──
        private Group DataMatrixGroup() => new("DataMatrix", "recipe_GS_DataMatrix.json", new[]
        {
            ("DM01_ok.png", CapPath("DM01")),
            ("DM02_gs1.png", CapPath("DM02")),
            ("DM03_ok_damaged.png", CapPath("DM03")),
            ("DM04_ng_unreadable.png", CapPath("DM04")),
        }, cameraId =>
        {
            var recipe = NewRecipe("GS DataMatrix", "GS 시험자료 — DataMatrix 판독. 스텝 1 = 문자열 검증 'VMS-GS-2609-0001'(DM01·DM03 OK, DM02 는 다른 코드라 NG, DM04 판독 불가 NG). " +
                                   "스텝 2 = GS1 해석(DM02 만 OK — AI 01·17·10·21).", cameraId, "DataMatrix");
            var dm = new CodeReaderTool { Name = "DM Verify", CodeReaderMode = CodeReaderMode.DataMatrix, EnableVerification = true, ExpectedText = "VMS-GS-2609-0001", ROI = TargetRoi, UseROI = true };
            var gs1 = new CodeReaderTool { Name = "DM GS1", CodeReaderMode = CodeReaderMode.DataMatrix, ParseGs1 = true, EnableVerification = true, UseRegexMatch = true, ExpectedText = @"^\x1D?01\d{14}", ROI = TargetRoi, UseROI = true };
            recipe.Steps.Add(NewStep(cameraId, 0, "DataMatrix Verify", 0, (dm, 120, 80)));
            recipe.Steps.Add(NewStep(cameraId, 1, "DataMatrix GS1", 0, (gs1, 120, 80)));
            return recipe;
        });

        // ── OCR ──
        private Group OcrGroup() => new("OCR", "recipe_GS_OCR.json", new[]
        {
            ("OC01_ok.png", CapPath("OC01")),
            ("OC02_ok.png", CapPath("OC02")),
            ("OC03_ng_format.png", CapPath("OC03")),
            ("OC04_ng_print_defect.png", CapPath("OC04")),
        }, cameraId =>
        {
            var recipe = NewRecipe("GS OCR", "GS 시험자료 — OCR(Tesseract) 로트 번호 판독. 형식 검증 정규식 ^LOT \\d{6}-A\\d{2}$ . " +
                                   "ROI 는 글자 줄에 맞춘 800×160 px.", cameraId, "OCR");
            var ocr = new OCRTool { Name = "Lot OCR", EnableVerification = true, UseRegexMatch = true, ExpectedText = @"^LOT \d{6}-A\d{2}$", ROI = new Rect(820, 885, 800, 160), UseROI = true };
            recipe.Steps.Add(NewStep(cameraId, 0, "OCR", 0, (ocr, 120, 80)));
            return recipe;
        });

        // ── OCV ──
        private Group OcvGroup() => new("OCV", "recipe_GS_OCV.json", new[]
        {
            ("OV01_train.png", CapPath("OV01")),
            ("OV02_ok.png", CapPath("OV02")),
            ("OV03_ok_shift_rotate.png", CapPath("OV03")),
            ("OV04_ng_missing_char.png", CapPath("OV04")),
            ("OV05_ng_smudge.png", CapPath("OV05")),
        }, cameraId =>
        {
            var recipe = NewRecipe("GS OCV", "GS 시험자료 — OCV 인쇄 문자 검증. OV01 에서 'VMS2658K' 학습, 합격 점수 0.65.", cameraId, "OCV");
            var ocv = new OCVTool { Name = "Mark OCV", ExpectedText = "VMS2658K", MatchThreshold = 0.65, ROI = TargetRoi, UseROI = true, SearchRegion = TargetRoi, UseSearchRegion = true };
            using (var train = Cv2.ImRead(CapPath("OV01"), ImreadModes.Color))
            using (var crop = new Mat(train, TargetRoi))
                Assert.True(ocv.TrainFromImage(crop, "VMS2658K", out var err), "OCV 학습 실패: " + err);
            recipe.Steps.Add(NewStep(cameraId, 0, "OCV", 0, (ocv, 120, 80)));
            return recipe;
        });

        // ── 색상 (Color Match → Blob 면적) ──
        private static readonly Rect ColorSearch = new(860, 450, 960, 1110);

        private Group ColorGroup() => new("Color", "recipe_GS_Color.json", new[]
        {
            ("CL01_ok_blue_cap_train.png", CapPath("CL01")),
            ("CL02_ok_shift.png", CapPath("CL02")),
            ("CL03_ng_white_fitting.png", CapPath("CL03")),
            ("CL04_ng_faded_synth.png", "synth:faded"),
        }, cameraId =>
        {
            var recipe = NewRecipe("GS Color", "GS 시험자료 — 색상 검사. Color Match(파란 캡 Lab 평균 학습, ΔE ≤ 25) 마스크 → Blob 총면적 판정(CL01 실측 ±25 %). " +
                                   "CL03 흰 피팅·CL04 탈색(합성)은 NG.", cameraId, "Color");
            var cm = new ColorMatchTool { Name = "Cap Color", ColorTolerance = 25, ROI = new Rect(1150, 560, 190, 40), UseROI = true, SearchRegion = ColorSearch, UseSearchRegion = true };
            cm.SelectedModel!.Name = "Blue Cap";
            using (var train = Cv2.ImRead(CapPath("CL01"), ImreadModes.Color))
            {
                Assert.True(cm.TrainFromImage(train), "Color Match 학습 실패");
                _out.WriteLine($"[Color] 학습 Lab = {cm.SelectedModel.AverageLabText}");
                var blob = new BlobTool { Name = "Cap Area", SegmentationPolarity = SegmentationPolarity.LightOnDark, MinArea = 2000 };
                using var mask = cm.Execute(train).OutputImage!;
                var r = blob.Execute(mask);
                double area = Convert.ToDouble(r.Data["TotalArea"]);
                blob.EnableJudgment = true; blob.UseAreaJudgment = true;
                blob.ExpectedArea = Math.Round(area);
                blob.AreaTolerancePlus = blob.AreaToleranceMinus = Math.Round(area * 0.25);
                _out.WriteLine($"[Color] 기준 캡 면적 CL01 = {area:F0} px² ({r.Data["BlobCount"]}개) → ±25 %");
                var step = NewStep(cameraId, 0, "Color", 0, (cm, 80, 80), (blob, 320, 80));
                Connect(step, cm, blob, "Image");
                recipe.Steps.Add(step);
            }
            return recipe;
        });

        // ── 전처리 (Grayscale·Blur·Histogram·Enhance·Threshold·Morphology·Edge → Blob) ──
        private Group PreprocessGroup() => new("Preprocess", "recipe_GS_Preprocess.json", new[]
        {
            ("PP01_reference.png", CapPath("PM01")),
            ("PP02_low_contrast.png", CapPath("PP02_lowcontrast")),
        }, cameraId =>
        {
            var recipe = NewRecipe("GS Preprocess", "GS 시험자료 — 전처리 체인. Grayscale → Blur(Gaussian 5) → Histogram(Equalize) → Image Enhance(Unsharp) → " +
                                   "Threshold(Otsu, 반전) → Morphology(Open) → Blob(피팅 1개 · 면적 PP01 실측 ±5 %), Edge Detection(Canny) 분기. " +
                                   "저대비 PP02 도 같은 판정이 나오는지 본다.", cameraId, "Preprocess");
            var gray = new GrayscaleTool { Name = "Grayscale" };
            var blur = new BlurTool { Name = "Blur", BlurType = BlurType.Gaussian, KernelSize = 5 };
            var hist = new HistogramTool { Name = "Histogram", Operation = HistogramOperation.Equalize };
            var enh = new ImageEnhanceTool { Name = "Enhance", Mode = ImageEnhanceMode.UnsharpMask };
            var thr = new ThresholdTool { Name = "Threshold", UseOtsu = true, ThresholdType = ThresholdType.BinaryInv };
            var morph = new MorphologyTool { Name = "Morphology", Operation = MorphologyOperation.Open, KernelWidth = 5, KernelHeight = 5 };
            var edge = new EdgeDetectionTool { Name = "Edge", Method = EdgeDetectionMethod.Canny };
            var blob = new BlobTool { Name = "Fitting Blob", UseInternalThreshold = false, SegmentationPolarity = SegmentationPolarity.LightOnDark, MinArea = 50000, ROI = new Rect(700, 430, 770, 1020), UseROI = true };

            var step = NewStep(cameraId, 0, "Preprocess", 0,
                (gray, 60, 60), (blur, 60, 160), (hist, 60, 260), (enh, 60, 360), (thr, 60, 460), (morph, 60, 560), (edge, 320, 360), (blob, 320, 560));
            Connect(step, gray, blur, "Image"); Connect(step, blur, hist, "Image"); Connect(step, hist, enh, "Image");
            Connect(step, enh, thr, "Image"); Connect(step, thr, morph, "Image"); Connect(step, morph, blob, "Image");
            Connect(step, hist, edge, "Image");
            recipe.Steps.Add(step);
            // 면적 기준은 배치 1회차(판정 없음)의 PP01 실측으로 — RunGroup 이 아니라 여기서 체인을 직접 돌린다
            using (var img = Cv2.ImRead(CapPath("PM01"), ImreadModes.Color))
            {
                Mat cur = img;
                var owned = new List<Mat>();
                foreach (VisionToolBase t in new VisionToolBase[] { gray, blur, hist, enh, thr, morph })
                {
                    var r = t.Execute(cur);
                    Assert.True(r.Success, $"{t.Name} 실패: {r.Message}");
                    cur = r.OutputImage!;
                    owned.Add(cur);
                }
                var br = blob.Execute(cur);
                double area = Convert.ToDouble(br.Data["TotalArea"]);
                blob.EnableJudgment = true; blob.UseCountJudgment = true; blob.CountMode = CountJudgmentMode.Equal; blob.ExpectedCount = 1;
                blob.UseAreaJudgment = true;
                blob.ExpectedArea = Math.Round(area);
                blob.AreaTolerancePlus = blob.AreaToleranceMinus = Math.Round(area * 0.05);
                _out.WriteLine($"[Preprocess] 기준 면적 PP01 = {area:F0} px² ({br.Data["BlobCount"]}개)");
                foreach (var m in owned) m.Dispose();
                // 판정값을 넣었으니 스텝 직렬화를 다시 한다
                step.Tools.Single(c => c.Id == blob.Id).Parameters = ToolSerializer.SerializeTool(blob).Parameters;
            }
            return recipe;
        });

        // ════════════════════════ 얼라인 ════════════════════════

        private const string PmImg = @"D:\GS_TestData\PatternMatch\images";
        // 패턴 매칭 시험자료와 같은 학습 영역 (PM01 피팅 둘레 여백 20px)
        private static readonly Rect FittingRoi = new(1210, 849, 455, 349);

        [Fact] public void Diagnostic_Gs_MatchAlign() => RunGroup(MatchAlignGroup());

        // ── Match Align (1점, 학습 기준) — 피팅 실사 재사용 ──
        private Group MatchAlignGroup() => new(@"Align\MatchAlign", "recipe_GS_MatchAlign.json", new[]
        {
            ("AL01_reference.png", Path.Combine(PmImg, "PM01_train_upright.png")),
            ("AL02_shift.png", Path.Combine(PmImg, "PM04_shift.png")),
            ("AL03_rotate_33.png", Path.Combine(PmImg, "PM02_rotate.png")),
            ("AL04_ng_rotate_180.png", Path.Combine(PmImg, "PM03_rotate_180.png")),
        }, cameraId =>
        {
            var recipe = NewRecipe("GS Match Align", "GS 시험자료 — 표준 2D 매치 얼라인(1점, 학습 기준). Feature Match 로 피팅 포즈를 찾아 학습 포즈 대비 ΔX/ΔY/Δθ 를 낸다. " +
                                   "보정 가능 범위 판정: 위치 600 px · 각도 45° 이내. AL04(180° 뒤집힘)는 범위 밖 NG.", cameraId, "Align");
            using var train = Cv2.ImRead(Path.Combine(PmImg, "PM01_train_upright.png"), ImreadModes.Grayscale);
            var gray = new GrayscaleTool { Name = "Grayscale" };
            var fm = new VMS.VisionSetup.VisionTools.PatternMatching.FeatureMatchTool
            {
                Name = "Fitting Feature Match",
                AngleStart = -180, AngleExtent = 360, MinScale = 0.9, MaxScale = 1.1, ScaleStep = 0.01,
                MaxInstances = 1, ScoreThreshold = 0.7, MinCoverage = 0.8,
                ROI = FittingRoi, UseROI = true,
            };
            using (var crop = new Mat(train, FittingRoi))
                Assert.True(fm.TrainPattern(crop), "Feature Match 학습 실패");
            var align = new VMS.VisionSetup.VisionTools.PatternMatching.MatchAlignTool
            {
                Name = "Match Align",
                Mode = VMS.VisionSetup.VisionTools.PatternMatching.MatchAlignMode.SinglePoint,
                UseTrainedReference = true,
                EnableJudgment = true, JudgmentUnit = GeometryJudgmentUnit.Px, MaxDeltaXY = 600, MaxDeltaTheta = 45,
            };
            var step = NewStep(cameraId, 0, "Match Align", 0, (gray, 60, 80), (fm, 260, 80), (align, 460, 80));
            Connect(step, gray, fm, "Image");
            Connect(step, fm, align, "Result");
            recipe.Steps.Add(step);
            return recipe;
        });

        // ── Multi-Step Align (2-FOV) — PM01 실사를 알려진 양만큼 이동·회전한 뒤 두 시야로 잘라 만든 합성 장면 ──
        // 카메라 시야 A/B = 원본 영상의 고정 창, Baseline = B 창 원점 − A 창 원점 (px, 캘리브레이션 없음).
        private static readonly Rect FovA = new(900, 700, 600, 700);
        private static readonly Rect FovB = new(1400, 700, 600, 700);
        // 각 시야의 학습 영역(시야 로컬 좌표) — 피팅 왼쪽(캡 · 몸통 · 귀) / 오른쪽
        private static readonly Rect FeatA = new(1215 - 900, 860 - 700, 185, 330);
        private static readonly Rect FeatB = new(1490 - 1400, 860 - 700, 210, 330);
        private static readonly Point2f Pivot = new(1446f, 1050f);   // 피팅 중심 (PM01)

        private static readonly (string id, double dx, double dy, double theta)[] MsaScenes =
        {
            ("MS01_reference", 0, 0, 0),
            ("MS02_shift", 30, -20, 0),
            ("MS03_rotate_3deg", 0, 0, 3),
            ("MS04_ng_rotate_8deg", 0, 0, 8),
        };

        private static Mat SceneAffine(double dx, double dy, double theta)
        {
            // cv2 규약: +각도 = 화면에서 반시계
            var m = Cv2.GetRotationMatrix2D(Pivot, theta, 1.0);
            m.Set(0, 2, m.Get<double>(0, 2) + dx);
            m.Set(1, 2, m.Get<double>(1, 2) + dy);
            return m;
        }

        private static Point2d Apply(Mat m, Point2d p) => new(
            m.Get<double>(0, 0) * p.X + m.Get<double>(0, 1) * p.Y + m.Get<double>(0, 2),
            m.Get<double>(1, 0) * p.X + m.Get<double>(1, 1) * p.Y + m.Get<double>(1, 2));

        [Fact]
        public void Diagnostic_Gs_MultiStepAlign()
        {
            if (!Gate()) return;
            if (!File.Exists(Path.Combine(PmImg, "PM01_train_upright.png"))) { _out.WriteLine("PatternMatch 이미지 없음 — 스킵"); return; }
            var dir = Path.Combine(OutRoot, "Align", "MultiStepAlign");
            var imgDir = Path.Combine(dir, "images");
            Directory.CreateDirectory(imgDir);
            foreach (var old in Directory.GetFiles(imgDir, "*.png")) File.Delete(old);

            // ── 장면 쌍 합성 ──
            using (var src = Cv2.ImRead(Path.Combine(PmImg, "PM01_train_upright.png"), ImreadModes.Color))
                foreach (var (id, dx, dy, th) in MsaScenes)
                {
                    using var m = SceneAffine(dx, dy, th);
                    using var warped = new Mat();
                    Cv2.WarpAffine(src, warped, m, src.Size(), InterpolationFlags.Cubic, BorderTypes.Replicate);
                    using (var a = new Mat(warped, FovA)) Cv2.ImWrite(Path.Combine(imgDir, $"{id}_A.png"), a);
                    using (var b = new Mat(warped, FovB)) Cv2.ImWrite(Path.Combine(imgDir, $"{id}_B.png"), b);
                }
            var recipePath = Path.Combine(dir, "recipe", "recipe_GS_MultiStepAlign.json");

            RunSta(async () =>
            {
                var camera = CameraService.Instance.LoadCameraRegistry().FirstOrDefault(c => c.CameraType == CameraType.AreaScan2D)
                             ?? new CameraInfo { Id = "gs-basler-2d", Name = "Camera 1", Manufacturer = "Basler", CameraType = CameraType.AreaScan2D };

                // ── ① 레시피 작성 + 학습 (기준 장면 MS01) ──
                var recipe = NewRecipe("GS Multi-Step Align", "GS 시험자료 — 2-스텝(2-FOV) 매치 얼라인. 스텝 A 가 피팅 왼쪽, 스텝 B 가 오른쪽을 매칭하고 " +
                                       "Multi-Step Align 이 두 점을 합쳐 ΔX/ΔY/Δθ 를 낸다. Baseline (500, 0) px. 판정: 위치 50 px · 각도 5° 이내. " +
                                       "장면은 PM01 실사를 알려진 양만큼 이동·회전해 두 시야로 자른 합성.", camera.Id, "Align");
                FeatureMatchTool NewFm(string name, Rect roi, string file)
                {
                    var fm = new FeatureMatchTool
                    {
                        Name = name, AngleStart = -30, AngleExtent = 60, MinScale = 0.95, MaxScale = 1.05, ScaleStep = 0.01,
                        MaxInstances = 1, ScoreThreshold = 0.7, MinCoverage = 0.8, ROI = roi, UseROI = true,
                    };
                    using var g = Cv2.ImRead(Path.Combine(imgDir, file), ImreadModes.Grayscale);
                    using var crop = new Mat(g, roi);
                    Assert.True(fm.TrainPattern(crop), $"{name} 학습 실패");
                    return fm;
                }
                var grayA = new GrayscaleTool { Name = "Grayscale" };
                var fmA = NewFm("Feature Match A", FeatA, "MS01_reference_A.png");
                var grayB = new GrayscaleTool { Name = "Grayscale" };
                var fmB = NewFm("Feature Match B", FeatB, "MS01_reference_B.png");
                var msa = new VMS.VisionSetup.VisionTools.PatternMatching.MultiStepAlignTool
                {
                    Name = "Multi-Step Align", BaselineX = FovB.X - FovA.X, BaselineY = FovB.Y - FovA.Y,
                    EnableJudgment = true, MaxDeltaXY = 50, MaxDeltaTheta = 5,
                };
                var stepA = NewStep(camera.Id, 0, "Align A", 0, (grayA, 60, 80), (fmA, 260, 80));
                Connect(stepA, grayA, fmA, "Image");
                var stepB = NewStep(camera.Id, 1, "Align B", 0, (grayB, 60, 80), (fmB, 260, 80), (msa, 460, 80));
                Connect(stepB, grayB, fmB, "Image");
                Connect(stepB, fmB, msa, "Result");
                var msaCfg = stepB.Tools.Single(t => t.Id == msa.Id);
                msa.SourceStepIdA = stepA.Id; msa.SourceToolIdA = fmA.Id;
                msa.SourceStepIdB = stepB.Id; msa.SourceToolIdB = fmB.Id;
                msaCfg.Parameters = ToolSerializer.SerializeTool(msa).Parameters;
                recipe.Steps.Add(stepA);
                recipe.Steps.Add(stepB);

                var host = new RecipeHost(dir);
                var vm = new MainViewModel(VisionService.Instance, host, new FixedCameraService(camera), new NullDialogService(), () => { });
                try
                {
                    // 장면 하나 = A 스텝 실행 → B 스텝 실행 (VisionSetup 에서 스텝을 차례로 Run 하는 것과 같다)
                    async Task<(VisionResult? a, VisionResult? b, VisionResult? align)> RunScene(Recipe r, string id)
                    {
                        VisionResult? Res(Type t) => VisionService.Instance.Tools.Where(x => x.GetType() == t)
                            .Select(x => VisionService.Instance.LastExecutionResultsById.TryGetValue(x.Id, out var v) ? v : null).FirstOrDefault();
                        vm.SelectedStep = r.Steps[0]; await Task.Yield();
                        using (var ia = Cv2.ImRead(Path.Combine(imgDir, $"{id}_A.png"), ImreadModes.Color)) VisionService.Instance.SetImage(ia);
                        await VisionService.Instance.ExecuteAllAsync();
                        var ra = Res(typeof(FeatureMatchTool));
                        vm.SelectedStep = r.Steps[1]; await Task.Yield();
                        using (var ib = Cv2.ImRead(Path.Combine(imgDir, $"{id}_B.png"), ImreadModes.Color)) VisionService.Instance.SetImage(ib);
                        await VisionService.Instance.ExecuteAllAsync();
                        return (ra, Res(typeof(FeatureMatchTool)), Res(typeof(VMS.VisionSetup.VisionTools.PatternMatching.MultiStepAlignTool)));
                    }

                    // ── ② 기준 등록 = 기준 부품(MS01)으로 A→B Run 후 [현재 두 점을 기준으로 등록] 과 같은 값 ──
                    host.SetCurrentRecipe(recipe);
                    await RunScene(recipe, "MS01_reference");
                    var live = (VMS.VisionSetup.VisionTools.PatternMatching.MultiStepAlignTool)VisionService.Instance.Tools.Single(t => t is VMS.VisionSetup.VisionTools.PatternMatching.MultiStepAlignTool);
                    Assert.True(live.TryComputeCurrentPoints(out var ax, out var ay, out var bx, out var by, out var unit, out var err), err);
                    msa.RefAX = ax; msa.RefAY = ay; msa.RefBX = bx; msa.RefBY = by; msa.HasReference = true;
                    msaCfg.Parameters = ToolSerializer.SerializeTool(msa).Parameters;
                    _out.WriteLine($"[기준] A=({ax:F2},{ay:F2}) B=({bx:F2},{by:F2}) {unit}");

                    Directory.CreateDirectory(Path.GetDirectoryName(recipePath)!);
                    recipe.ModifiedAt = DateTime.UtcNow;
                    LayoutSteps(recipe);
                    File.WriteAllText(recipePath, JsonSerializer.Serialize(recipe, RecipeJson.Options));
                    _out.WriteLine($"[작성] {recipePath}");

                    // ── ③ 저장본을 다시 읽어 장면마다 A→B 실행 ──
                    var loaded = JsonSerializer.Deserialize<Recipe>(File.ReadAllText(recipePath), RecipeJson.Options)!;
                    host.SetCurrentRecipe(loaded);
                    // 참값: 기준 두 점(원본 좌표 = 시야 A 원점 + 로컬)에 장면 변환을 적용
                    var refA = new Point2d(ax + FovA.X, ay + FovA.Y);
                    var refB = new Point2d(bx + FovA.X, by + FovA.Y);
                    var rows = new List<string> { "scene,verdict,true_dx_px,true_dy_px,true_dtheta_deg,delta_x_px,delta_y_px,delta_theta_deg,scale_ratio,fm_a_score,fm_b_score,message" };
                    foreach (var (id, dx, dy, th) in MsaScenes)
                    {
                        var (ra, rb, r) = await RunScene(loaded, id);
                        using var m = SceneAffine(dx, dy, th);
                        var pa = Apply(m, refA); var pb = Apply(m, refB);
                        double tdx = (pa.X + pb.X) / 2 - (refA.X + refB.X) / 2, tdy = (pa.Y + pb.Y) / 2 - (refA.Y + refB.Y) / 2;
                        double tth = (Math.Atan2(pb.Y - pa.Y, pb.X - pa.X) - Math.Atan2(refB.Y - refA.Y, refB.X - refA.X)) * 180 / Math.PI;
                        string G(VisionResult? v, string k) => v != null && v.Data.TryGetValue(k, out var o) && o != null ? Fmt(o) : "";
                        string ok = r?.Success == true ? "OK" : "NG";
                        _out.WriteLine($"{id,-22} {ok} 참값 Δ=({tdx:F2},{tdy:F2}) Δθ={tth:F3} | 측정 Δ=({G(r, "DeltaX")},{G(r, "DeltaY")}) Δθ={G(r, "DeltaTheta")} scale={G(r, "ScaleRatio")} | FM A {G(ra, "Score")} B {G(rb, "Score")} | {r?.Message}");
                        rows.Add(string.Join(",", id, ok, tdx.ToString("0.###", CultureInfo.InvariantCulture), tdy.ToString("0.###", CultureInfo.InvariantCulture),
                            tth.ToString("0.###", CultureInfo.InvariantCulture), G(r, "DeltaX"), G(r, "DeltaY"), G(r, "DeltaTheta"), G(r, "ScaleRatio"),
                            G(ra, "Score"), G(rb, "Score"), Q(r?.Message ?? "")));
                    }
                    WriteCsv(Path.Combine(dir, "expected", "expected_results.csv"), rows);
                }
                finally { VisionService.Instance.ClearTools(); }
            });
        }

        // ════════════════════════ 딥러닝 — 결함 허용성 ════════════════════════

        private const string FtModels = @"D:\GS_TestData\DeepLearning\FaultTolerance\models";

        [Fact] public void Diagnostic_Gs_FaultTolerance() => RunGroup(FaultToleranceGroup());

        // 스텝마다 정상 도구(Blob) + 딥러닝 도구 4종에 문제 모델 하나를 지정 — 딥러닝 도구만 실패하고
        // Blob 판정과 다음 이미지 · 다음 스텝 실행이 그대로 이어지는지 본다.
        private Group FaultToleranceGroup() => new(@"DeepLearning\FaultTolerance", "recipe_GS_FaultTolerance.json", new[]
        {
            ("FT_IMG01_blob_ok.png", CapPath("BL01")),
            ("FT_IMG02_blob_ng.png", CapPath("BL02")),
        }, cameraId =>
        {
            var recipe = NewRecipe("GS Fault Tolerance", "GS 시험자료 — 딥러닝 모델 결함 허용성. 스텝마다 문제 ONNX(손상 · 규약 불일치 · 0바이트)를 " +
                                   "Detection · Segmentation · Anomaly · Classify 에 지정하고, 같은 스텝의 규칙 기반 Blob 은 정상 판정되는지 확인.", cameraId, "FaultTolerance");
            int seq = 0;
            foreach (var (label, file) in new[] { ("FT01 Corrupt", "FT01_corrupt.onnx"), ("FT02 Wrong Contract", "FT02_wrong_contract.onnx"), ("FT03 Empty", "FT03_empty.onnx") })
            {
                string model = Path.Combine(FtModels, file);
                var blob = new BlobTool
                {
                    Name = "Hole Blob", SegmentationPolarity = SegmentationPolarity.DarkOnLight, MinArea = 1000, MinCircularity = 0.8,
                    ROI = TargetRoi, UseROI = true, EnableJudgment = true, UseCountJudgment = true, ExpectedCount = 6,
                };
                var det = new VMS.VisionSetup.VisionTools.DeepLearning.DetectionTool { Name = "Detection", ModelPath = model };
                var seg = new VMS.VisionSetup.VisionTools.DeepLearning.SegmentationTool { Name = "Segmentation", ModelPath = model };
                var ano = new VMS.VisionSetup.VisionTools.DeepLearning.AnomalyTool { Name = "Anomaly", ModelPath = model };
                var cls = new VMS.VisionSetup.VisionTools.DeepLearning.ClassifyTool { Name = "Classify", ModelPath = model };
                recipe.Steps.Add(NewStep(cameraId, seq++, label, 0, (blob, 60, 60), (det, 260, 60), (seg, 260, 160), (ano, 260, 260), (cls, 260, 360)));
            }
            return recipe;
        });

        // ════════════════════════ 딥러닝 — OCR(PP-OCR) 촬영본 점검 ════════════════════════

        [Fact]
        public void Diagnostic_Gs_DlOcrCaptureCheck()
        {
            const string dir = @"D:\GS_TestData\DeepLearning\captures";
            var truth = File.Exists(@"D:\GS_TestData\DeepLearning\print\ocr_truth.csv")
                ? File.ReadAllLines(@"D:\GS_TestData\DeepLearning\print\ocr_truth.csv").Skip(1)
                    .Select(l => l.Split(',')).ToDictionary(a => a[0], a => a[1])
                : new Dictionary<string, string>();
            foreach (var f in Directory.GetFiles(dir, "DL_C_OCR*.png").OrderBy(x => x))
            {
                string id = Path.GetFileNameWithoutExtension(f)["DL_C_".Length..];
                using var img = Cv2.ImRead(f, ImreadModes.Color);
                foreach (var (label, roi) in new (string, Rect?)[] { ("전체", null), ("중앙 ROI", new Rect(1224 - 650, 1024 - 260, 1300, 520)) })
                {
                    var t = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx };
                    if (roi is Rect r) { t.ROI = r; t.UseROI = true; }
                    var res = t.Execute(img);
                    string text = res.Data.TryGetValue("RecognizedText", out var v) ? Convert.ToString(v) ?? "" : "";
                    string expect = truth.TryGetValue(id, out var e) ? e : "?";
                    bool match = string.Equals(text.Replace("\n", " / ").Trim(), expect.Trim(), StringComparison.Ordinal);
                    _out.WriteLine($"{id} [{label}] {(match ? "일치" : "불일치")} 인식='{text.Replace("\n", " / ")}' 정답='{expect}' conf={(res.Data.TryGetValue("Confidence", out var c) ? c : "-")}");
                }
            }
        }

        [Fact]
        public void Diagnostic_Ocr05FontProbe()
        {
            const string dir = @"D:\Temp\ocr05_probe";
            if (!Directory.Exists(dir)) return;
            var files = Directory.GetFiles(dir, "*.png").OrderBy(x => x).Append(@"D:\GS_TestData\DeepLearning\captures\DL_C_OCR05.png");
            foreach (var f in files)
            {
                using var img = Cv2.ImRead(f, ImreadModes.Color);
                var r = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx }.Execute(img);
                string t = Convert.ToString(r.Data.GetValueOrDefault("RecognizedText")) ?? "";
                _out.WriteLine($"{Path.GetFileNameWithoutExtension(f),-28} {(t == "QC PASS 0815" ? "일치" : "불일치")} '{t}' conf={r.Data.GetValueOrDefault("Confidence")}");
            }
        }

        [Fact]
        public void Diagnostic_PpocrWordSplitProbe()
        {
            foreach (var (txt, scale, thick, w) in new[] { ("LOT 260928", 2.6, 6, 900), ("LOT 260928", 1.2, 2, 500), ("LOT 260928", 1.6, 3, 600), ("AB 12 CD", 1.4, 3, 500) })
            {
                using var img = new Mat(160, w, MatType.CV_8UC3, Scalar.All(235));
                Cv2.PutText(img, txt, new Point(20, 100), HersheyFonts.HersheyDuplex, scale, Scalar.All(20), thick);
                var r = new OCRTool { OcrEngine = OcrEngineType.PPOcrOnnx }.Execute(img);
                _out.WriteLine($"{txt} s={scale} → '{r.Data.GetValueOrDefault("RecognizedText")}' words=[{r.Data.GetValueOrDefault("Words")}]");
            }
        }

        // ════════════════════════ 딥러닝 — 학습 모델 시험 ════════════════════════
        // 학습: D:\GS_TestData\DeepLearning\train_tools (데이터셋 datasets\ · 라벨 labels\ · 원본 captures\)

        private const string DlRoot = @"D:\GS_TestData\DeepLearning";
        private static string DlCap(string name) => Path.Combine(DlRoot, "captures", name + ".png");
        private static string DlRoiCrop(string name) => Path.Combine(DlRoot, @"datasets\B_roi", name + ".png");
        // B세트 칸 ROI — labels\tools\build_b_datasets.py 의 크롭과 같은 사각형
        private static readonly Rect BCellRoi = new(520, 380, 1460, 1260);
        // OCR 글자 줄 ROI (시야 중앙 1300×520) — 전체 화면이면 모서리 ㄱ 표시를 글자로 읽는다
        private static readonly Rect DlOcrRoi = new(1224 - 650, 1024 - 260, 1300, 520);

        /// <summary>학습 산출 모델을 그룹 폴더 models\ 로 복사하고 그 경로를 돌려준다 (레시피는 이 경로를 가리킨다).</summary>
        private static string DlModel(string group, string srcRel, string name)
        {
            string dst = Path.Combine(OutRoot, group, "models", name);   // group = @"DeepLearning\…" (OutRoot 기준)
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            File.Copy(Path.Combine(DlRoot, "models", srcRel), dst, overwrite: true);
            return dst;
        }

        private static (string, string)[] DlImages(string prefix, IEnumerable<(string tag, string src)> items)
            => items.Select((it, i) => ($"{prefix}{i + 1:00}_{it.tag}.png", it.src)).ToArray();

        private static IEnumerable<(string, string)> ATest(int n) =>
            Enumerable.Range(1, n).Select(i => ($"A_TEST_{i:00}", DlCap($"DL_A_TEST_{i:00}")));

        [Fact] public void Diagnostic_Gs_DlDetection() => RunGroup(DlDetectionGroup());
        [Fact] public void Diagnostic_Gs_DlInstanceSeg() => RunGroup(DlInstanceSegGroup());
        [Fact] public void Diagnostic_Gs_DlSemanticSeg() => RunGroup(DlSemanticSegGroup());
        [Fact] public void Diagnostic_Gs_DlClassification() => RunGroup(DlClassificationGroup());
        [Fact] public void Diagnostic_Gs_DlOcr() => RunGroup(DlOcrGroup());
        [Fact] public void Diagnostic_Gs_DlEnsemble() => RunGroup(DlEnsembleGroup());

        // ── 객체 검출 (D-FINE, T·Y 2클래스) — 대상 포함 10 · 대상 없음 2 ──
        private Group DlDetectionGroup() => new(@"DeepLearning\Detection", "recipe_GS_DL_Detection.json",
            DlImages("DET", ATest(10).Append(("empty_paper", DlCap("DL_A_EMPTY_01"))).Append(("white_fitting_only", DlCap("DL_A_EMPTY_02")))),
            cameraId =>
            {
                string model = DlModel(@"DeepLearning\Detection", @"dfine\best.onnx", "GS_DL_dfine_TY.onnx");
                var recipe = NewRecipe("GS DL Detection", "GS 시험자료 — 객체 검출(D-FINE small, T·Y 2클래스, 입력 640). 화면 전체, 신뢰도 0.5. " +
                                       "검출 0개는 NG(빈 종이 · 흰 피팅만 있는 장).", cameraId, "DL-Detection");
                var det = new VMS.VisionSetup.VisionTools.DeepLearning.DetectionTool { Name = "Fitting Detection", ModelPath = model, InputSize = 640, ConfidenceThreshold = 0.5, IouThreshold = 0.45 };
                recipe.Steps.Add(NewStep(cameraId, 0, "Detection", 0, (det, 120, 80)));
                return recipe;
            });

        // ── 인스턴스 분할 (RF-DETR-seg medium, 입력 552 — 모델에서 읽음) ──
        private Group DlInstanceSegGroup() => new(@"DeepLearning\InstanceSeg", "recipe_GS_DL_InstanceSeg.json",
            DlImages("INS", ATest(10)),
            cameraId =>
            {
                string model = DlModel(@"DeepLearning\InstanceSeg", @"rfdetr_seg\best.onnx", "GS_DL_rfdetrseg_TY.onnx");
                var recipe = NewRecipe("GS DL Instance Segmentation", "GS 시험자료 — 인스턴스 분할(RF-DETR-seg medium, T·Y 2클래스). 화면 전체, 신뢰도 0.5.", cameraId, "DL-InstanceSeg");
                var seg = new VMS.VisionSetup.VisionTools.DeepLearning.RfdetrSegTool { Name = "Fitting InstanceSeg", ModelPath = model, ConfidenceThreshold = 0.5f };
                recipe.Steps.Add(NewStep(cameraId, 0, "InstanceSeg", 0, (seg, 120, 80)));
                return recipe;
            });

        // ── 시맨틱 분할 (DeepLabV3 MobileNetV3, 512, 0=배경 1=T 2=Y) ──
        private Group DlSemanticSegGroup() => new(@"DeepLearning\SemanticSeg", "recipe_GS_DL_SemanticSeg.json",
            DlImages("SEM", ATest(6)),
            cameraId =>
            {
                string model = DlModel(@"DeepLearning\SemanticSeg", @"deeplab_sem\best.onnx", "GS_DL_deeplabv3_TY.onnx");
                var recipe = NewRecipe("GS DL Semantic Segmentation", "GS 시험자료 — 시맨틱 분할(DeepLabV3 MobileNetV3-Large, 입력 512, ImageNet 정규화). " +
                                       "클래스 0 배경 · 1 T · 2 Y.", cameraId, "DL-SemanticSeg");
                var seg = new VMS.VisionSetup.VisionTools.DeepLearning.SegmentationTool { Name = "Fitting SemanticSeg", ModelPath = model, InputSize = 512, UseImageNetNormalization = true, BackgroundClass = 0 };
                recipe.Steps.Add(NewStep(cameraId, 0, "SemanticSeg", 0, (seg, 120, 80)));
                return recipe;
            });

        // ── 분류 (ResNet18, 448, OK · cap · pen · tape) — 칸 ROI ──
        private Group DlClassificationGroup() => new(@"DeepLearning\Classification", "recipe_GS_DL_Classification.json",
            DlImages("CLS", Enumerable.Range(71, 10).Select(i => ($"OK_{i}", DlCap($"DL_B_OK_{i}")))
                .Concat(new[] { "cap", "pen", "tape" }.SelectMany(c => Enumerable.Range(7, 4).Select(i => ($"NG_{c}_{i:00}", DlCap($"DL_B_NG_{c}_{i:00}")))))),
            cameraId =>
            {
                string model = DlModel(@"DeepLearning\Classification", @"classifier\classifier.onnx", "GS_DL_resnet18_cls.onnx");
                var recipe = NewRecipe("GS DL Classification", "GS 시험자료 — 분류(ResNet18, 입력 448, ImageNet 정규화). 클래스 OK · cap(캡 누락) · pen(흰 이물) · tape(테이프 이물). " +
                                       "ROI = 배치판 B 칸(520,380,1460×1260). 도구 판정은 양품 클래스(OK Classes = OK)로 분류되고 신뢰도 ≥ 0.5 일 때 OK (VMS 1.42.20 이상).", cameraId, "DL-Classification");
                var cls = new VMS.VisionSetup.VisionTools.DeepLearning.ClassifyTool { Name = "Defect Classify", ModelPath = model, InputWidth = 448, InputHeight = 448, ConfidenceThreshold = 0.5, UseImageNetNormalization = true, OkClassesText = "OK", ROI = BCellRoi, UseROI = true };
                recipe.Steps.Add(NewStep(cameraId, 0, "Classification", 0, (cls, 120, 80)));
                return recipe;
            });

        // ── 이상 탐지 (PatchCore) — 칸 ROI 로 미리 자른 이미지(자동 임계값 산출이 ROI 를 쓰지 않으므로) ──
        [Fact]
        public void Diagnostic_Gs_DlAnomaly()
        {
            if (!Gate()) return;
            const string group = @"DeepLearning\Anomaly";
            string calib = Path.Combine(OutRoot, group, "calibration_good");
            Directory.CreateDirectory(calib);
            foreach (var old in Directory.GetFiles(calib, "*.png")) File.Delete(old);
            for (int i = 41; i <= 70; i++)
                File.Copy(DlRoiCrop($"DL_B_OK_{i}"), Path.Combine(calib, $"CAL{i - 40:00}_OK_{i}.png"));
            string model = DlModel(group, DlAnomalySrc, "GS_DL_patchcore.onnx");
            var probe = new VMS.VisionSetup.VisionTools.DeepLearning.AnomalyTool { ModelPath = model, InputSize = DlAnomalySize, CalibrationFolder = calib, CalibrationSigma = DlAnomalySigma };
            Assert.True(probe.CalibrateThresholdAsync().GetAwaiter().GetResult(), probe.CalibrationReport);
            _out.WriteLine("[자동 임계값] " + probe.CalibrationReport);
            File.WriteAllText(Path.Combine(OutRoot, group, "calibration_report.txt"),
                $"폴더 calibration_good (정상 30장, DL_B_OK_41~70 칸 크롭) · CalibrationSigma {DlAnomalySigma}{Environment.NewLine}{probe.CalibrationReport}{Environment.NewLine}", new UTF8Encoding(true));
            double thr = probe.AnomalyThreshold;
            RunGroup(new Group(group, "recipe_GS_DL_Anomaly.json",
                DlImages("ANO", Enumerable.Range(71, 10).Select(i => ($"good_OK_{i}", DlRoiCrop($"DL_B_OK_{i}")))
                    .Concat(new[] { "cap", "pen", "tape" }.SelectMany(c => Enumerable.Range(7, 4).Select(i => ($"defect_{c}_{i:00}", DlRoiCrop($"DL_B_NG_{c}_{i:00}")))))),
                cameraId =>
                {
                    var recipe = NewRecipe("GS DL Anomaly", $"GS 시험자료 — 이상 탐지(PatchCore, 입력 {DlAnomalySize}). 정상만으로 학습. 임계값은 calibration_good 정상 30장으로 " +
                                           $"자동 산출(mean + {DlAnomalySigma}σ) = {thr:F3}. 입력은 배치판 B 칸 크롭(1460×1260).", cameraId, "DL-Anomaly");
                    var ano = new VMS.VisionSetup.VisionTools.DeepLearning.AnomalyTool { Name = "Fitting Anomaly", ModelPath = model, InputSize = DlAnomalySize, AnomalyThreshold = thr, CalibrationFolder = calib, CalibrationSigma = DlAnomalySigma };
                    recipe.Steps.Add(NewStep(cameraId, 0, "Anomaly", 0, (ano, 120, 80)));
                    return recipe;
                }));
        }

        private const string DlAnomalySrc = @"anomaly\anomaly.onnx";
        private const int DlAnomalySize = 224;
        // 3σ(도구 기본)면 cap_09(0.552)를 놓친다(임계값 0.598) — 2σ 로 0.545. 비교: train_tools\eval_anomaly_sep.py
        private const double DlAnomalySigma = 2.0;

        // ── OCR (PP-OCR ONNX 엔진) — 글자 줄 ROI, 기대 문자열은 print\ocr_truth.csv ──
        private Group DlOcrGroup() => new(@"DeepLearning\OCR", "recipe_GS_DL_OCR.json",
            Enumerable.Range(1, 10).Select(i => ($"OCR{i:00}.png", DlCap($"DL_C_OCR{i:00}"))).ToArray(),
            cameraId =>
            {
                var recipe = NewRecipe("GS DL OCR", "GS 시험자료 — 문자 인식(PP-OCR ONNX 엔진: 글자 영역 검출 + 인식 + 문자 사전). 글자 줄 ROI 1300×520. " +
                                       "정답 문자열은 ocr_truth.csv (판독 결과를 그대로 대조).", cameraId, "DL-OCR");
                var ocr = new OCRTool { Name = "PP-OCR", OcrEngine = OcrEngineType.PPOcrOnnx, ROI = DlOcrRoi, UseROI = true };
                recipe.Steps.Add(NewStep(cameraId, 0, "OCR", 0, (ocr, 120, 80)));
                return recipe;
            });

        // ── 앙상블 (검출 + 이상 탐지 → 판정 모드 4종) ──
        private Group DlEnsembleGroup() => new(@"DeepLearning\Ensemble", "recipe_GS_DL_Ensemble.json",
            DlImages("ENS", new[]
            {
                ("ok_OK_79", DlCap("DL_B_OK_79")), ("ok_OK_80", DlCap("DL_B_OK_80")),
                ("defect_pen_09", DlCap("DL_B_NG_pen_09")), ("defect_cap_07", DlCap("DL_B_NG_cap_07")),
                ("other_Y_fitting", DlCap("DL_B_X_Y")), ("empty_cell", DlCap("DL_B_X_empty")),
            }),
            cameraId =>
            {
                string det = DlModel(@"DeepLearning\Ensemble", @"dfine\best.onnx", "GS_DL_dfine_TY.onnx");
                string anoModel = DlModel(@"DeepLearning\Ensemble", DlAnomalySrc, "GS_DL_patchcore.onnx");
                double thr = DlEnsembleAnomalyThreshold;
                var recipe = NewRecipe("GS DL Ensemble", "GS 시험자료 — 앙상블 판정. 검출(D-FINE, 화면 전체, 0.5) + 이상 탐지(PatchCore, 칸 ROI, 임계값 " +
                                       $"{thr:F3} = Anomaly 시험자료 자동 산출값)을 Result 연결로 Ensemble 4개(AND · OR · Weighted · Consensus)에 넣는다. " +
                                       "Weighted = 0.5 × 검출 실패 비율 + 1.0 × 이상 점수 > 0.5 이면 NG.", cameraId, "DL-Ensemble");
                var d = new VMS.VisionSetup.VisionTools.DeepLearning.DetectionTool { Name = "Fitting Detection", ModelPath = det, InputSize = 640, ConfidenceThreshold = 0.5, IouThreshold = 0.45 };
                var a = new VMS.VisionSetup.VisionTools.DeepLearning.AnomalyTool { Name = "Fitting Anomaly", ModelPath = anoModel, InputSize = DlAnomalySize, AnomalyThreshold = thr, ROI = BCellRoi, UseROI = true };
                var modes = new[] { VMS.VisionSetup.VisionTools.DeepLearning.EnsembleMode.And, VMS.VisionSetup.VisionTools.DeepLearning.EnsembleMode.Or,
                                    VMS.VisionSetup.VisionTools.DeepLearning.EnsembleMode.Weighted, VMS.VisionSetup.VisionTools.DeepLearning.EnsembleMode.Consensus };
                var ens = modes.Select(m => new VMS.VisionSetup.VisionTools.DeepLearning.EnsembleTool
                {
                    Name = $"Ensemble {m}", Mode = m, DetectionWeight = 0.5, AnomalyWeight = 1.0, WeightedThreshold = 0.5,
                }).ToArray();
                var tools = new List<(VisionToolBase, double, double)> { (d, 60, 60), (a, 60, 200) };
                tools.AddRange(ens.Select((e, i) => ((VisionToolBase)e, 300.0, 40.0 + i * 90)));
                var step = NewStep(cameraId, 0, "Ensemble", 0, tools.ToArray());
                foreach (var e in ens) { Connect(step, d, e, "Result"); Connect(step, a, e, "Result"); }
                recipe.Steps.Add(step);
                return recipe;
            });

        // Anomaly 시험자료의 자동 산출값(calibration_report.txt)을 앙상블에도 쓴다 — Anomaly 를 먼저 돌릴 것
        private static double DlEnsembleAnomalyThreshold
        {
            get
            {
                string rep = Path.Combine(OutRoot, @"DeepLearning\Anomaly\calibration_report.txt");
                var m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(rep), @"적용: ([\d.]+)");
                Assert.True(m.Success, "Anomaly 시험자료를 먼저 생성하세요 (calibration_report.txt)");
                return double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            }
        }

        // ════════════════════════ 공통 실행 ════════════════════════

        private void RunGroup(Group g)
        {
            if (!Gate()) return;
            if (!Directory.Exists(Cap)) { _out.WriteLine("captures 없음 — 스킵"); return; }
            var dir = Path.Combine(OutRoot, g.Folder);
            var imgDir = Path.Combine(dir, "images");
            Directory.CreateDirectory(imgDir);
            foreach (var old in Directory.GetFiles(imgDir, "*.png", SearchOption.AllDirectories)) File.Delete(old);
            foreach (var (name, src) in g.Images)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(imgDir, name))!);
                if (src == "synth:faded") MakeFaded(CapPath("CL01"), Path.Combine(imgDir, name));
                else File.Copy(src, Path.Combine(imgDir, name), overwrite: true);
            }
            var recipePath = Path.Combine(dir, "recipe", g.RecipeFile);

            RunSta(async () =>
            {
                var camera = CameraService.Instance.LoadCameraRegistry().FirstOrDefault(c => c.CameraType == CameraType.AreaScan2D)
                             ?? new CameraInfo { Id = "gs-basler-2d", Name = "Camera 1", Manufacturer = "Basler", CameraType = CameraType.AreaScan2D };

                var recipe = g.Build(camera.Id);
                Directory.CreateDirectory(Path.GetDirectoryName(recipePath)!);
                recipe.ModifiedAt = DateTime.UtcNow;
                LayoutSteps(recipe);
                File.WriteAllText(recipePath, JsonSerializer.Serialize(recipe, RecipeJson.Options));
                _out.WriteLine($"[작성] {recipePath}");

                var loaded = JsonSerializer.Deserialize<Recipe>(File.ReadAllText(recipePath), RecipeJson.Options)!;
                var host = new RecipeHost(dir);
                var vm = new MainViewModel(VisionService.Instance, host, new FixedCameraService(camera), new NullDialogService(), () => { });
                host.SetCurrentRecipe(loaded);
                try
                {
                    var expectedDir = Path.Combine(dir, "expected");
                    Directory.CreateDirectory(expectedDir);
                    var summary = new List<string> { "step,image,image_verdict,tool,tool_verdict,values,message" };
                    foreach (var (step, stepIdx) in loaded.Steps.Select((s, i) => (s, i + 1)))
                    {
                        vm.SelectedStep = step;
                        await Task.Yield();
                        _out.WriteLine($"=== 스텝 {stepIdx} {step.DisplayName} · Resolution {step.Resolution} · 캘리브레이션 {(VisionService.Instance.EffectiveCalibration?.SourceToolName ?? "없음")}");
                        var runner = new BatchTestRunner(VisionService.Instance);
                        var stepImgDir = g.StepImageDir?.Invoke(stepIdx) is { } sub ? Path.Combine(imgDir, sub) : imgDir;
                        var results = await Task.Run(() => runner.Run(new BatchTestConfig { ImageFolder = stepImgDir, SaveFailureOverlays = false }));
                        var csv = Path.Combine(expectedDir, $"batch_step{stepIdx}_{step.Description.Replace(' ', '_')}.csv");
                        CsvReportWriter.Write(csv, results, VisionService.Instance.Tools);
                        foreach (var r in results)
                        {
                            _out.WriteLine($"{r.FileName,-30} {(r.Success ? "OK" : "NG")} {r.TotalMs,6:F0}ms {r.FailureReason}");
                            foreach (var tool in VisionService.Instance.Tools)
                            {
                                if (!r.ToolResults.TryGetValue(tool.Id, out var tr)) continue;
                                if (!Reported(tool)) continue;
                                string vals = Values(tool, tr);
                                _out.WriteLine($"      {tool.Name,-16} {(tr.Success ? "OK" : "NG")} {vals} | {tr.Message}");
                                summary.Add(string.Join(",", stepIdx, r.FileName, r.Success ? "OK" : "NG", Q(tool.Name), tr.Success ? "OK" : "NG", Q(vals), Q(tr.Message ?? "")));
                            }
                        }
                    }
                    WriteCsv(Path.Combine(expectedDir, "expected_results.csv"), summary);
                }
                finally { VisionService.Instance.ClearTools(); VisionService.Instance.CurrentCalibrationMetadata = null; }
            });
        }

        private static bool Reported(VisionToolBase t) =>
            t is VMS.VisionSetup.VisionTools.DeepLearning.RfdetrSegTool or VMS.VisionSetup.VisionTools.DeepLearning.EnsembleTool or
            VMS.VisionSetup.VisionTools.DeepLearning.DetectionTool or VMS.VisionSetup.VisionTools.DeepLearning.SegmentationTool or VMS.VisionSetup.VisionTools.DeepLearning.AnomalyTool or VMS.VisionSetup.VisionTools.DeepLearning.ClassifyTool or MatchAlignTool or FeatureMatchTool or BlobTool or CaliperTool or CircleFitTool or LineFitTool or GeometryTool or CodeReaderTool or OCRTool or OCVTool or ColorMatchTool or EdgeDetectionTool or ThresholdTool
            or ColorExtractTool or VMS.VisionSetup.VisionTools.Calibration.ImageRectifyTool or VMS.VisionSetup.VisionTools.Result.ResultTool
            or PolarUnwrapTool or VMS.VisionSetup.VisionTools.SurfaceAnalysis.PhotometricStereoTool;

        private static readonly Dictionary<Type, string[]> Keys = new()
        {
            [typeof(BlobTool)] = new[] { "BlobCount", "TotalArea" },
            [typeof(CaliperTool)] = new[] { "Width", "WidthMm" },
            [typeof(CircleFitTool)] = new[] { "CenterX", "CenterY", "Diameter", "DiameterMm", "FitError" },
            [typeof(LineFitTool)] = new[] { "LineAngle", "FitError", "InlierCount" },
            [typeof(GeometryTool)] = new[] { "CenterDistance", "CenterDistanceMm", "Angle", "JudgmentValue", "JudgmentLow", "JudgmentHigh" },
            [typeof(CodeReaderTool)] = new[] { "CodeCount", "DecodedText", "Gs1Formatted" },
            [typeof(OCRTool)] = new[] { "RecognizedText", "Confidence" },
            [typeof(OCVTool)] = new[] { "ReadString", "CharCount", "BadCharCount", "MinScore", "MeanScore" },
            [typeof(ColorMatchTool)] = new[] { "MatchedPixels", "AreaRatio" },
            [typeof(ColorExtractTool)] = new[] { "MatchedPixels", "AreaRatio" },
            [typeof(VMS.VisionSetup.VisionTools.Calibration.ImageRectifyTool)] = new[] { "DidUndistort", "DidHomography", "PixelSizeMm" },
            [typeof(VMS.VisionSetup.VisionTools.Result.ResultTool)] = new[] { "PassCount", "FailCount", "TotalCount" },
            [typeof(PolarUnwrapTool)] = new[] { "OutputWidth", "OutputHeight" },
            [typeof(VMS.VisionSetup.VisionTools.SurfaceAnalysis.PhotometricStereoTool)] = new[] { "LightCount", "OutputType" },
            [typeof(ThresholdTool)] = new[] { "Threshold", "OtsuThreshold", "ThresholdValue" },
            [typeof(EdgeDetectionTool)] = new[] { "EdgePixelCount", "EdgePixels" },
            [typeof(FeatureMatchTool)] = new[] { "Score", "CenterX", "CenterY", "Angle", "Scale" },
            [typeof(MatchAlignTool)] = new[] { "DeltaX", "DeltaY", "DeltaTheta", "JudgmentRadial" },
            [typeof(VMS.VisionSetup.VisionTools.DeepLearning.ClassifyTool)] = new[] { "ClassName", "Confidence" },
            [typeof(VMS.VisionSetup.VisionTools.DeepLearning.AnomalyTool)] = new[] { "AnomalyScore", "Threshold" },
            [typeof(VMS.VisionSetup.VisionTools.DeepLearning.SegmentationTool)] = new[] { "NumClasses", "ForegroundPixels" },
        };

        private static string Values(VisionToolBase tool, VisionResult r)
        {
            // 딥러닝 — 검출 · 인스턴스 · 시맨틱 은 개체별 / 클래스별로 풀어 쓴다 (클래스 · 신뢰도 · 박스 xywh 화소 · 마스크 화소)
            switch (tool)
            {
                case VMS.VisionSetup.VisionTools.DeepLearning.DetectionTool dt when r.Data.TryGetValue("Detections", out var dv)
                                                                                  && dv is IEnumerable<VMS.VisionSetup.VisionTools.DeepLearning.DetectionResult> dets:
                {
                    var names = dt.ClassNames;
                    var detParts = new List<string> { $"DetectionCount={r.Data["DetectionCount"]}" };
                    detParts.AddRange(dets.OrderBy(x => x.X).Select(x =>
                        $"{(x.ClassId < names.Length ? names[x.ClassId] : "class" + x.ClassId)} {Fmt(x.Confidence)} [{x.X},{x.Y},{x.Width},{x.Height}]"));
                    return string.Join("; ", detParts);
                }
                case VMS.VisionSetup.VisionTools.DeepLearning.RfdetrSegTool when r.Data.TryGetValue("InstanceCount", out var ic) && ic is int n:
                {
                    var rows = Enumerable.Range(0, n).Select(i => (
                        x: Convert.ToInt32(r.Data[$"Inst{i}_X"]),
                        s: $"{r.Data[$"Inst{i}_ClassName"]} {Fmt(r.Data[$"Inst{i}_Score"])} [{r.Data[$"Inst{i}_X"]},{r.Data[$"Inst{i}_Y"]},{r.Data[$"Inst{i}_Width"]},{r.Data[$"Inst{i}_Height"]}] mask={r.Data[$"Inst{i}_MaskPixels"]}"));
                    return string.Join("; ", new[] { $"InstanceCount={n}" }.Concat(rows.OrderBy(t => t.x).Select(t => t.s)));
                }
                case VMS.VisionSetup.VisionTools.DeepLearning.SegmentationTool when r.Data.TryGetValue("NumClasses", out var nc) && nc is int c:
                    return string.Join("; ", new[] { $"NumClasses={c}" }.Concat(Enumerable.Range(0, c).Select(i =>
                        $"{r.Data[$"Class{i}_Name"]}={r.Data[$"Class{i}_Pixels"]}px ({Fmt(r.Data[$"Class{i}_AreaRatio"])})")));
                case VMS.VisionSetup.VisionTools.DeepLearning.EnsembleTool:
                    return $"Mode={r.Data.GetValueOrDefault("Mode")}; DetectionCount={r.Data.GetValueOrDefault("DetectionCount")}; AnomalyScore={Fmt(r.Data.GetValueOrDefault("AnomalyScore") ?? "")}";
            }
            if (!Keys.TryGetValue(tool.GetType(), out var keys)) return "";
            var parts = new List<string>();
            foreach (var k in keys)
                if (r.Data.TryGetValue(k, out var v) && v != null)
                    parts.Add($"{k}={Fmt(v)}");
            return string.Join("; ", parts);
        }

        private static string Fmt(object v) => v switch
        {
            double d => d.ToString("0.###", CultureInfo.InvariantCulture),
            float f => f.ToString("0.###", CultureInfo.InvariantCulture),
            string s => s.Replace("\x1D", "<GS>"),
            _ => Convert.ToString(v, CultureInfo.InvariantCulture) ?? "",
        };

        /// <summary>탈색 합성 — CL01 의 채도를 35 % 로 (명도·위치 그대로).</summary>
        private static void MakeFaded(string src, string dst)
        {
            using var img = Cv2.ImRead(src, ImreadModes.Color);
            using var hsv = img.CvtColor(ColorConversionCodes.BGR2HSV);
            var ch = hsv.Split();
            ch[1].ConvertTo(ch[1], MatType.CV_8UC1, 0.35);
            using var merged = new Mat();
            Cv2.Merge(ch, merged);
            using var bgr = merged.CvtColor(ColorConversionCodes.HSV2BGR);
            Cv2.ImWrite(dst, bgr);
            foreach (var c in ch) c.Dispose();
        }

        private static Recipe NewRecipe(string name, string desc, string cameraId, string tag) => new()
        {
            Name = name,
            Description = desc,
            Author = "BODA",
            UsedCameraIds = { cameraId },
            Tags = { "GS", tag },
        };

        private static InspectionStep NewStep(string cameraId, int sequence, string name, double resolution, params (VisionToolBase tool, double x, double y)[] tools)
        {
            var step = new InspectionStep { CameraId = cameraId, Sequence = sequence, Description = name, Resolution = resolution };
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

        private static string Q(string s) => "\"" + s.Replace("\"", "\"\"").Replace("\x1D", "<GS>").Replace("\r", " ").Replace("\n", " ") + "\"";

        // 엑셀에서 한글이 깨지지 않게 BOM 포함
        private static void WriteCsv(string path, List<string> rows)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllLines(path, rows, new UTF8Encoding(true));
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

        #region Fakes

        private sealed class RecipeHost : IRecipeService
        {
            private readonly string _folder;
            public RecipeHost(string folder) => _folder = folder;
            public Recipe? CurrentRecipe { get; set; }
            public string RecipeFolderPath => _folder;
            public event EventHandler<Recipe?>? CurrentRecipeChanged;
            // 제품 RecipeService.CurrentRecipe 와 같이 레시피의 캘리브레이션을 적재한다
            public void SetCurrentRecipe(Recipe? recipe)
            {
                CurrentRecipe = recipe;
                VisionService.Instance.CurrentCalibrationMetadata = recipe?.Calibration;
                CurrentRecipeChanged?.Invoke(this, recipe);
            }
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

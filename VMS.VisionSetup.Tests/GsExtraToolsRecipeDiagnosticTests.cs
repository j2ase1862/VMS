using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VMS.Camera.Models;
using VMS.VisionSetup.Services;
using VMS.VisionSetup.Services.BatchTesting;
using VMS.VisionSetup.ViewModels;
using OpenCvSharp;
using VMS.VisionSetup.Models;
using VMS.VisionSetup.VisionTools.BlobAnalysis;
using VMS.VisionSetup.VisionTools.Calibration;
using VMS.VisionSetup.VisionTools.Color;
using VMS.VisionSetup.VisionTools.Identification;
using VMS.VisionSetup.VisionTools.ImageProcessing;
using VMS.VisionSetup.VisionTools.Measurement;
using VMS.VisionSetup.VisionTools.Result;
using VMS.VisionSetup.VisionTools.SurfaceAnalysis;
using Xunit;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// GS 시험자료 보강(2026-10-23) — 팔레트 40종 중 시험자료가 없던 2D 도구 5종.
    /// Color Extract · Image Rectify · Result 는 기존 실촬영본 재사용, Polar Unwrap · Photometric Stereo 는 합성 이미지
    /// (실물 촬영본이 오면 교체). 환경 의존 — 다른 GS 진단과 같은 취급(CI 는 *Diagnostic* 필터로 제외). 실행: VMS_GS_GEN=1.
    /// </summary>
    public partial class GsRuleBasedRecipeDiagnosticTests
    {
        private static string SynthDir => Path.Combine(OutRoot, "_synth");

        [Fact] public void Diagnostic_Gs_ColorExtract() => RunGroup(ColorExtractGroup());
        [Fact] public void Diagnostic_Gs_ImageRectify() => RunGroup(ImageRectifyGroup());
        [Fact] public void Diagnostic_Gs_Result() => RunGroup(ResultGroup());

        [Fact]
        public void Diagnostic_Gs_PolarUnwrap()
        {
            if (!Gate()) return;
            MakePolarScenes();
            RunGroup(PolarUnwrapGroup());
        }

        [Fact]
        public void Diagnostic_Gs_PhotometricStereo()
        {
            if (!Gate()) return;
            MakePsScenes();
            RunGroup(PhotometricStereoGroup());
        }

        // ── Color Extract (HSV 범위 학습 → Blob 면적) — Color Match 와 같은 CL01~04 ──
        private Group ColorExtractGroup() => new("ColorExtract", "recipe_GS_ColorExtract.json", new[]
        {
            ("CE01_ok_blue_cap_train.png", CapPath("CL01")),
            ("CE02_ok_shift.png", CapPath("CL02")),
            ("CE03_ng_white_fitting.png", CapPath("CL03")),
            ("CE04_ng_faded_synth.png", "synth:faded"),
        }, cameraId =>
        {
            var recipe = NewRecipe("GS Color Extract", "GS 시험자료 — 색상 추출. Color Extract(파란 캡 영역에서 HSV 범위 학습: 평균 ± 2.5σ) 마스크 → " +
                                   "Blob 총면적 판정(CE01 실측 ±25 %). CE03 흰 피팅 · CE04 탈색(합성, 채도 35 %)은 NG.", cameraId, "ColorExtract");
            var ce = new ColorExtractTool { Name = "Cap Extract", ROI = new Rect(1150, 560, 190, 40), UseROI = true, SearchRegion = ColorSearch, UseSearchRegion = true };
            ce.SelectedModel!.Name = "Blue Cap";
            using var train = Cv2.ImRead(CapPath("CL01"), ImreadModes.Color);
            Assert.True(ce.TrainFromImage(train), "Color Extract 학습 실패");
            _out.WriteLine($"[ColorExtract] 학습 HSV = H {ce.HueMin}~{ce.HueMax} · S {ce.SaturationMin}~{ce.SaturationMax} · V {ce.ValueMin}~{ce.ValueMax}");
            var blob = new BlobTool { Name = "Cap Area", SegmentationPolarity = SegmentationPolarity.LightOnDark, MinArea = 2000 };
            using (var mask = ce.Execute(train).OutputImage!)
            {
                var r = blob.Execute(mask);
                double area = Convert.ToDouble(r.Data["TotalArea"]);
                blob.EnableJudgment = true; blob.UseAreaJudgment = true;
                blob.ExpectedArea = Math.Round(area);
                blob.AreaTolerancePlus = blob.AreaToleranceMinus = Math.Round(area * 0.25);
                _out.WriteLine($"[ColorExtract] 기준 캡 면적 CE01 = {area:F0} px² ({r.Data["BlobCount"]}개) → ±25 %");
            }
            var step = NewStep(cameraId, 0, "Color Extract", 0, (ce, 80, 80), (blob, 320, 80));
            Connect(step, ce, blob, "Image");
            recipe.Steps.Add(step);
            return recipe;
        });

        // ── Image Rectify (렌즈 왜곡 보정 → 치수 측정) — Measure 와 같은 MS01~05 · 같은 캘리브레이션 ──
        private Group ImageRectifyGroup() => new("ImageRectify", "recipe_GS_ImageRectify.json", MeasureImages, cameraId =>
        {
            var cal = RunMeasurePlaneCalibration(out var calResult);
            double mmPerPx = cal.PixelSizeMm;
            _out.WriteLine($"[ImageRectify] 캘리브레이션 {calResult.Message} → {mmPerPx:F5} mm/px · k1={cal.DistortionCoeffs![0]:F4}");
            var recipe = NewRecipe("GS Image Rectify", "GS 시험자료 — 캘리브레이션 적용. Image Rectify(레시피에 저장된 체커보드 캘리브레이션의 카메라 행렬 · 왜곡 계수로 " +
                                   "렌즈 왜곡 보정) 출력 영상으로 막대 폭(Caliper 8.00 ±0.3 mm)과 구멍 중심 거리(Circle Fit ×2 → Geometry 20.00 ±0.3 mm)를 잰다. " +
                                   "MS03 막대 폭 · MS04 구멍 거리 NG. 캘리브레이션은 Measure 시험자료와 같다.", cameraId, "ImageRectify");
            recipe.Calibration = cal;
            var rect = new ImageRectifyTool { Name = "Rectify", Undistort = true, ApplyHomography = false };
            var (caliper, holeA, holeB, _, _, pitch, _) = MeasureTools(mmPerPx);
            var step = NewStep(cameraId, 0, "Image Rectify", mmPerPx, (rect, 60, 240), (caliper, 300, 80), (holeA, 300, 240), (holeB, 300, 400), (pitch, 540, 320));
            Connect(step, rect, caliper, "Image"); Connect(step, rect, holeA, "Image"); Connect(step, rect, holeB, "Image");
            Connect(step, holeA, pitch, "Result"); Connect(step, holeB, pitch, "Result");
            recipe.Steps.Add(step);
            return recipe;
        });

        // ── Result (종합 판정 AllPass · AnyPass) — Measure 도구 판정 3개를 모은다 ──
        private Group ResultGroup() => new("Result", "recipe_GS_Result.json", MeasureImages, cameraId =>
        {
            var cal = RunMeasurePlaneCalibration(out _);
            double mmPerPx = cal.PixelSizeMm;
            var recipe = NewRecipe("GS Result", "GS 시험자료 — 종합 판정(Result). 막대 폭(Caliper) · 구멍 중심 거리(Geometry) · 블록 각도(Geometry) 세 판정을 Result 연결로 모아 " +
                                   "All Pass(모두 OK 여야 OK)와 Any Pass(하나라도 OK 면 OK) 두 방식으로 낸다. MS03~05 는 판정 하나만 NG 라 All Pass = NG · Any Pass = OK.", cameraId, "Result");
            recipe.Calibration = cal;
            var (caliper, holeA, holeB, top, left, pitch, angle) = MeasureTools(mmPerPx);
            var all = new ResultTool { Name = "Result All Pass", JudgmentMode = ResultJudgmentMode.AllPass };
            var any = new ResultTool { Name = "Result Any Pass", JudgmentMode = ResultJudgmentMode.AnyPass };
            var step = NewStep(cameraId, 0, "Result", mmPerPx,
                (caliper, 80, 60), (holeA, 80, 180), (holeB, 80, 300), (top, 80, 420), (left, 80, 540), (pitch, 320, 240), (angle, 320, 480), (all, 560, 200), (any, 560, 400));
            Connect(step, holeA, pitch, "Result"); Connect(step, holeB, pitch, "Result");
            Connect(step, top, angle, "Result"); Connect(step, left, angle, "Result");
            foreach (var r in new[] { all, any })
            {
                Connect(step, caliper, r, "Result"); Connect(step, pitch, r, "Result"); Connect(step, angle, r, "Result");
            }
            recipe.Steps.Add(step);
            return recipe;
        });

        private static (string, string)[] MeasureImages => new[]
        {
            ("MS01_ok_nominal.png", CapPath("MS01")),
            ("MS02_ok_within_tol.png", CapPath("MS02")),
            ("MS03_ng_bar_width.png", CapPath("MS03")),
            ("MS04_ng_hole_pitch.png", CapPath("MS04")),
            ("MS05_ng_block_angle.png", CapPath("MS05")),
        };

        /// <summary>Measure 시험자료와 같은 도구 · ROI · 기준값.</summary>
        private static (CaliperTool, CircleFitTool, CircleFitTool, LineFitTool, LineFitTool, GeometryTool, GeometryTool) MeasureTools(double mmPerPx)
        {
            double nominalWidthPx = 8.0 / mmPerPx, tolPx = 0.3 / mmPerPx;
            var caliper = new CaliperTool
            {
                Name = "Bar Width", Mode = CaliperMode.EdgePair, Polarity = EdgePolarity.Any,
                ExpectedWidth = Math.Round(nominalWidthPx, 1), WidthTolerance = Math.Round(tolPx, 1),
                ROI = new Rect(500, 900, 300, 160), UseROI = true,
            };
            var holeA = new CircleFitTool { Name = "Hole A", ROI = new Rect(923, 897, 140, 140), UseROI = true, SearchLength = 80, NumCalipers = 24, FitMethod = CircleFitMethod.RANSAC, RansacThreshold = 2 };
            var holeB = new CircleFitTool { Name = "Hole B", ROI = new Rect(1276, 897, 140, 140), UseROI = true, SearchLength = 80, NumCalipers = 24, FitMethod = CircleFitMethod.RANSAC, RansacThreshold = 2 };
            var top = new LineFitTool { Name = "Block Top Edge", ROI = new Rect(1630, 640, 180, 180), UseROI = true, SearchAxis = LineSearchAxis.AlongHeight, Polarity = EdgePolarity.LightToDark, NumCalipers = 12, FitMethod = LineFitMethod.RANSAC, RansacThreshold = 2 };
            var left = new LineFitTool { Name = "Block Left Edge", ROI = new Rect(1440, 860, 180, 220), UseROI = true, SearchAxis = LineSearchAxis.AlongWidth, Polarity = EdgePolarity.LightToDark, NumCalipers = 12, FitMethod = LineFitMethod.RANSAC, RansacThreshold = 2 };
            var pitch = new GeometryTool { Name = "Hole Pitch", Operation = GeometryOperation.CircleCircleDistance, EnableJudgment = true, JudgmentUnit = GeometryJudgmentUnit.Mm, ExpectedValue = 20.0, ToleranceMinus = 0.3, TolerancePlus = 0.3 };
            var angle = new GeometryTool { Name = "Block Angle", Operation = GeometryOperation.LineLineAngle, EnableJudgment = true, ExpectedValue = 90.0, ToleranceMinus = 0.5, TolerancePlus = 0.5 };
            return (caliper, holeA, holeB, top, left, pitch, angle);
        }

        // ── Polar Unwrap (원형 띠 글자 펼침 → OCR) — 합성 ──
        // 원 중심 (1224, 1024) · 반경 300~400 px → 펼친 띠 2513 × 100 px. 글자 윗부분이 원 중심 쪽(펼친 띠의 위쪽 = 내반경),
        // 원 위에서는 반시계 방향으로 읽힌다 → 도구는 Clockwise 로 펼쳐야 바로 선 글자가 된다.
        private const int PuCx = 1224, PuCy = 1024, PuRin = 300, PuRout = 400;
        private static readonly Rect PuOcrRoi = new(600, 10, 1300, 80);

        private static readonly (string file, string text, double shiftDeg, bool damage)[] PuScenes =
        {
            ("PU01_ok.png", "LOT 260923 A12", 0, false),
            ("PU02_ok_rotated_35deg.png", "LOT 260923 A12", 35, false),
            ("PU03_ng_wrong_lot.png", "LOT 260923 B37", 0, false),
            ("PU04_ng_print_defect.png", "LOT 260923 A12", 0, true),
        };

        private Group PolarUnwrapGroup() => new("PolarUnwrap", "recipe_GS_PolarUnwrap.json",
            PuScenes.Select(s => (s.file, Path.Combine(SynthDir, "PolarUnwrap", s.file))).ToArray(), cameraId =>
            {
                var recipe = NewRecipe("GS Polar Unwrap", $"GS 시험자료 — 원형 펼침. Polar Unwrap(중심 {PuCx},{PuCy} · 반경 {PuRin}~{PuRout} px, 3시 방향 시작 · 시계 방향) 으로 " +
                                       "원 둘레의 로트 번호를 띠로 펼친 뒤 OCR(Tesseract) 형식 검증 ^LOT \\d{6} A\\d{2}$ (하이픈과 영문자 바로 뒤 0 은 피함 — 펼친 띠에서 Tesseract 가 '—-' · 'O' 로 읽는다). PU02 는 글자 위치를 35° 돌린 장면(OK), " +
                                       "PU03 다른 로트 · PU04 인쇄 결손은 NG. 이미지는 합성(실물 촬영본이 오면 교체).", cameraId, "PolarUnwrap");
                var pu = new PolarUnwrapTool { Name = "Ring Unwrap", CenterX = PuCx, CenterY = PuCy, InnerRadius = PuRin, OuterRadius = PuRout, Direction = PolarUnwrapDirection.Clockwise };
                var ocr = new OCRTool { Name = "Ring Lot OCR", EnableVerification = true, UseRegexMatch = true, ExpectedText = @"^LOT \d{6} A\d{2}$", ROI = PuOcrRoi, UseROI = true };
                var step = NewStep(cameraId, 0, "Polar Unwrap", 0, (pu, 80, 80), (ocr, 320, 80));
                Connect(step, pu, ocr, "Image");
                recipe.Steps.Add(step);
                return recipe;
            });

        private void MakePolarScenes()
        {
            var dir = Path.Combine(SynthDir, "PolarUnwrap");
            Directory.CreateDirectory(dir);
            int outW = (int)Math.Round(2 * Math.PI * PuRout), outH = PuRout - PuRin;
            var rng = new Random(2310);
            foreach (var (file, text, shiftDeg, damage) in PuScenes)
            {
                // 펼친 띠(행 = 내→외반경, 열 = 각도)에 글자를 쓰고, 도구와 같은 warpPolar 규약의 역변환으로 원 둘레에 감는다
                using var strip = new Mat(outH, outW, MatType.CV_8UC3, Scalar.All(225));
                int u0 = 900 + (int)Math.Round(shiftDeg / 360.0 * outW);
                Cv2.PutText(strip, text, new Point(u0, 72), HersheyFonts.HersheyDuplex, 2.0, Scalar.All(25), 4, LineTypes.AntiAlias);
                if (damage) Cv2.Rectangle(strip, new Rect(u0 + 150, 10, 75, 80), Scalar.All(225), -1);   // "26" 두 글자 인쇄 누락
                // 도구의 Clockwise 펼침은 좌우 반전으로 끝나므로, 감기 전에 반전해 두면 원 위 글자가 정상(거울상 아님)으로 인쇄된다
                Cv2.Flip(strip, strip, FlipMode.Y);
                using var stripT = new Mat();
                Cv2.Transpose(strip, stripT);                                   // 행 = 각도, 열 = 반경(내반경부터)
                using var polar = new Mat(outW, PuRout, MatType.CV_8UC3, Scalar.All(225));
                stripT.CopyTo(polar[new Rect(PuRin, 0, outH, outW)]);
                using var ring = new Mat();
                Cv2.WarpPolar(polar, ring, new Size(2448, 2048), new Point2f(PuCx, PuCy), PuRout,
                    InterpolationFlags.Linear | InterpolationFlags.WarpInverseMap, WarpPolarMode.Linear);

                using var canvas = new Mat(2048, 2448, MatType.CV_8UC3, Scalar.All(200));
                using var mask = new Mat(2048, 2448, MatType.CV_8UC1, Scalar.All(0));
                Cv2.Circle(mask, new Point(PuCx, PuCy), PuRout - 1, Scalar.All(255), -1);
                ring.CopyTo(canvas, mask);
                Cv2.Circle(canvas, new Point(PuCx, PuCy), PuRout + 12, Scalar.All(70), 6, LineTypes.AntiAlias);   // 라벨 바깥 테두리
                Cv2.Circle(canvas, new Point(PuCx, PuCy), PuRin - 40, Scalar.All(90), -1, LineTypes.AntiAlias);    // 가운데 구멍
                using var noise = new Mat(canvas.Size(), MatType.CV_16SC3);
                Cv2.Randn(noise, Scalar.All(0), Scalar.All(4 + rng.Next(2)));
                using var c16 = new Mat();
                canvas.ConvertTo(c16, MatType.CV_16SC3);
                Cv2.Add(c16, noise, c16);
                c16.ConvertTo(canvas, MatType.CV_8UC3);
                Cv2.GaussianBlur(canvas, canvas, new Size(3, 3), 0);
                Cv2.ImWrite(Path.Combine(dir, file), canvas);
            }
            _out.WriteLine($"[PolarUnwrap] 합성 {PuScenes.Length}장 → {dir}");
        }

        // ── Photometric Stereo (조명 4방향 → 결함 강조 → Threshold → Blob 개수) — 합성 ──
        // 스텝 1 = 정상 장면(인쇄 무늬만), 스텝 2 = 결함 장면(같은 인쇄 + 긁힘 + 찍힘). 조명 이미지는 도구가 경로로 읽는다.
        private static readonly (string tag, double az)[] PsLights = { ("L0_az000", 0), ("L1_az090", 90), ("L2_az180", 180), ("L3_az270", 270) };
        private const double PsElevationDeg = 45;

        private static string PsImagePath(string scene, string tag) => Path.Combine(OutRoot, "PhotometricStereo", "images", scene, $"PS_{scene}_{tag}.png");

        private Group PhotometricStereoGroup() => new("PhotometricStereo", "recipe_GS_PhotometricStereo.json",
            new[] { "OK", "NG" }.SelectMany(scene => PsLights.Select(l => ($@"{scene}\PS_{scene}_{l.tag}.png", Path.Combine(SynthDir, "PhotometricStereo", $"PS_{scene}_{l.tag}.png")))).ToArray(),
            cameraId =>
            {
                var recipe = NewRecipe("GS Photometric Stereo", "GS 시험자료 — 포토메트릭 스테레오. 같은 위치에서 조명만 4방향(방위 0 · 90 · 180 · 270°, 고도 45°)으로 바꿔 찍은 4장으로 " +
                                       "표면 법선을 복원해 결함을 강조(Defect Enhanced) → Threshold → Blob 개수 = 0 이면 OK. 스텝 1 정상 장면(인쇄 무늬는 결함이 아님) OK, " +
                                       "스텝 2 결함 장면(긁힘 + 찍힘) NG. 조명 이미지는 도구 설정의 경로(D:\\GS_TestData\\PhotometricStereo\\images\\…)로 읽는다. 이미지는 합성.", cameraId, "PhotometricStereo");
                int seq = 0;
                foreach (var scene in new[] { "OK", "NG" })
                {
                    var ps = new PhotometricStereoTool { Name = "Surface PS", OutputType = PsOutputType.DefectEnhanced };
                    double el = PsElevationDeg * Math.PI / 180;
                    foreach (var (tag, az) in PsLights)
                    {
                        double a = az * Math.PI / 180;
                        ps.Lights.Add(new LightSample { Lx = Math.Round(Math.Sin(el) * Math.Cos(a), 4), Ly = Math.Round(Math.Sin(el) * Math.Sin(a), 4), Lz = Math.Round(Math.Cos(el), 4), ImagePath = PsImagePath(scene, tag) });
                    }
                    var thr = new ThresholdTool { Name = "Defect Threshold", ThresholdValue = PsThreshold, ThresholdType = ThresholdType.Binary };
                    var blob = new BlobTool
                    {
                        Name = "Defect Blob", UseInternalThreshold = false, SegmentationPolarity = SegmentationPolarity.LightOnDark, MinArea = PsMinArea,
                        EnableJudgment = true, UseCountJudgment = true, CountMode = CountJudgmentMode.Equal, ExpectedCount = 0,
                    };
                    var step = NewStep(cameraId, seq++, scene == "OK" ? "PS Normal Scene" : "PS Defect Scene", 0, (ps, 80, 80), (thr, 300, 80), (blob, 520, 80));
                    Connect(step, ps, thr, "Image"); Connect(step, thr, blob, "Image");
                    recipe.Steps.Add(step);
                }
                return recipe;
            }, stepIdx => stepIdx == 1 ? "OK" : "NG");

        private static readonly double PsThreshold = double.TryParse(Environment.GetEnvironmentVariable("VMS_GS_PS_THR"), out var t) ? t : 220;
        private static readonly double PsMinArea = double.TryParse(Environment.GetEnvironmentVariable("VMS_GS_PS_AREA"), out var a) ? a : 60;

        private void MakePsScenes()
        {
            var dir = Path.Combine(SynthDir, "PhotometricStereo");
            Directory.CreateDirectory(dir);
            const int W = 1024, H = 768;
            // 반사율(인쇄 무늬) — 두 장면 공통
            using var albedo = new Mat(H, W, MatType.CV_32F, Scalar.All(0.75));
            Cv2.PutText(albedo, "BODA 2026", new Point(140, 640), HersheyFonts.HersheyDuplex, 3.0, Scalar.All(0.35), 8, LineTypes.AntiAlias);
            Cv2.Circle(albedo, new Point(820, 560), 70, Scalar.All(0.45), 10, LineTypes.AntiAlias);
            var rng = new Random(2310);
            foreach (var scene in new[] { "OK", "NG" })
            {
                using var h = new Mat(H, W, MatType.CV_32F, Scalar.All(0));
                if (scene == "NG")
                {
                    var hi = h.GetGenericIndexer<float>();
                    var (ax, ay, bx, by) = (200.0, 200.0, 700.0, 470.0);   // 긁힘 (선분, 폭 σ 2.5 px, 깊이 3)
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < W; x++)
                        {
                            double tt = Math.Clamp(((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / ((bx - ax) * (bx - ax) + (by - ay) * (by - ay)), 0, 1);
                            double dx = x - (ax + tt * (bx - ax)), dy = y - (ay + tt * (by - ay));
                            double groove = -3.0 * Math.Exp(-(dx * dx + dy * dy) / (2 * 2.5 * 2.5));
                            double dent = -10.0 * Math.Exp(-((x - 820.0) * (x - 820.0) + (y - 230.0) * (y - 230.0)) / (2 * 10.0 * 10.0));   // 찍힘
                            hi[y, x] = (float)(groove + dent);
                        }
                }
                using var hx = new Mat(); using var hy = new Mat();
                Cv2.Sobel(h, hx, MatType.CV_32F, 1, 0, 3, 1.0 / 8);
                Cv2.Sobel(h, hy, MatType.CV_32F, 0, 1, 3, 1.0 / 8);
                var hxI = hx.GetGenericIndexer<float>(); var hyI = hy.GetGenericIndexer<float>(); var alI = albedo.GetGenericIndexer<float>();
                double el = PsElevationDeg * Math.PI / 180;
                foreach (var (tag, az) in PsLights)
                {
                    double a = az * Math.PI / 180;
                    double lx = Math.Sin(el) * Math.Cos(a), ly = Math.Sin(el) * Math.Sin(a), lz = Math.Cos(el);
                    using var img = new Mat(H, W, MatType.CV_8UC1);
                    var ii = img.GetGenericIndexer<byte>();
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < W; x++)
                        {
                            double nx = -hxI[y, x], ny = -hyI[y, x], nz = 1;
                            double n = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                            double shade = Math.Max(0, (nx * lx + ny * ly + nz * lz) / n);
                            double v = 255 * 1.25 * alI[y, x] * shade + Gauss(rng) * 1.5;
                            ii[y, x] = (byte)Math.Clamp(Math.Round(v), 0, 255);
                        }
                    Cv2.ImWrite(Path.Combine(dir, $"PS_{scene}_{tag}.png"), img);
                }
            }
            _out.WriteLine($"[PhotometricStereo] 합성 장면 2 × 조명 {PsLights.Length}장 → {dir}");
        }

        private static double Gauss(Random r) => Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble());

        /// <summary>
        /// 스텝마다 도구 상자를 예제 템플릿과 같은 층 배치(연결 순서대로 위→아래, 한 층 3개)로 놓는다.
        /// 좌표를 한 줄로 지정하면 Import 했을 때 4번째 도구부터 화면 밖으로 밀려 안 보인다.
        /// </summary>
        internal static void LayoutSteps(Recipe recipe)
        {
            foreach (var step in recipe.Steps)
            {
                var index = step.Tools.Select((t, i) => (t.Id, i)).ToDictionary(p => p.Id, p => p.i);
                var edges = step.Tools.SelectMany(t => t.Connections.Where(c => index.ContainsKey(c.SourceToolId)).Select(c => (index[c.SourceToolId], index[t.Id])));
                var positions = RecipeTemplateCatalog.ComputeInsertPositions(Array.Empty<(double, double)>(), step.Tools.Count, edges);
                for (int i = 0; i < step.Tools.Count; i++)
                    (step.Tools[i].X, step.Tools[i].Y) = positions[i];
            }
        }

        /// <summary>
        /// 이미 만든 시험자료 레시피의 도구 배치만 고친다(VMS_GS_RELAYOUT=1). 좌표 외에는 바꾸지 않도록
        /// 먼저 읽기 → 그대로 쓰기가 원본과 바이트까지 같은지 확인하고, 다르면 그 파일은 건드리지 않는다.
        /// </summary>
        [Fact]
        public void Diagnostic_Gs_RelayoutRecipes()
        {
            if (Environment.GetEnvironmentVariable("VMS_GS_RELAYOUT") != "1") { _out.WriteLine("VMS_GS_RELAYOUT=1 일 때만 — 스킵"); return; }
            var files = Directory.GetFiles(OutRoot, "*.json", SearchOption.AllDirectories)
                .Where(f => Path.GetFileName(Path.GetDirectoryName(f)) == "recipe" && !f.Contains("_backup")).OrderBy(f => f).ToList();
            foreach (var file in files)
            {
                string text = File.ReadAllText(file);
                var recipe = System.Text.Json.JsonSerializer.Deserialize<Recipe>(text, RecipeJson.Options)!;
                string rel = Path.GetRelativePath(OutRoot, file);
                if (System.Text.Json.JsonSerializer.Serialize(recipe, RecipeJson.Options) != text) { _out.WriteLine($"{rel}: 왕복이 원본과 달라 건너뜀"); continue; }
                string before = string.Join(" | ", recipe.Steps.Select(s => string.Join(" ", s.Tools.Select(t => $"({t.X:F0},{t.Y:F0})"))));
                LayoutSteps(recipe);
                string after = string.Join(" | ", recipe.Steps.Select(s => string.Join(" ", s.Tools.Select(t => $"({t.X:F0},{t.Y:F0})"))));
                string updated = System.Text.Json.JsonSerializer.Serialize(recipe, RecipeJson.Options);
                if (updated == text) { _out.WriteLine($"{rel}: 그대로"); continue; }
                File.WriteAllText(file, updated);
                _out.WriteLine($"{rel}: 재배치\n    전 {before}\n    후 {after}");
            }
        }

        /// <summary>
        /// 동결 시험자료 검증 — 파일을 쓰지 않는다. 각 묶음의 recipe\*.json 을 읽어 images\ 로 제품 배치 테스트를 돌리고
        /// expected\expected_results.csv 의 이미지 판정 · 도구 판정과 대조한다. 시험 대상 버전이 정해지면 이것으로 확인.
        /// (Multi-Step Align · 캘리브레이션 · 3D 는 생성기 전용 형식이라 제외)
        /// </summary>
        [Fact]
        public void Diagnostic_Gs_VerifyFrozen()
        {
            if (Environment.GetEnvironmentVariable("VMS_GS_VERIFY") != "1") { _out.WriteLine("VMS_GS_VERIFY=1 일 때만 — 스킵"); return; }
            var folders = Directory.GetDirectories(OutRoot, "recipe", SearchOption.AllDirectories)
                .Select(Path.GetDirectoryName).Where(d => d != null && File.Exists(Path.Combine(d, "expected", "expected_results.csv")) && Directory.Exists(Path.Combine(d, "images")))
                .Select(d => d!).Where(d => !d.Contains("_backup") && !d.Contains("MultiStepAlign") && !d.StartsWith(Path.Combine(OutRoot, "3D"))).OrderBy(d => d).ToList();
            var summary = new List<string>();
            RunSta(async () =>
            {
                var camera = CameraService.Instance.LoadCameraRegistry().FirstOrDefault(c => c.CameraType == CameraType.AreaScan2D)
                             ?? new CameraInfo { Id = "gs-basler-2d", Name = "Camera 1", Manufacturer = "Basler", CameraType = CameraType.AreaScan2D };
                foreach (var dir in folders)
                {
                    var recipeFile = Directory.GetFiles(Path.Combine(dir, "recipe"), "*.json").Single();
                    var lines = File.ReadAllLines(Path.Combine(dir, "expected", "expected_results.csv"));
                    // 형식 두 가지: step,image,image_verdict,tool,tool_verdict,… / (PatternMatch, 09-28) step,tool,image,verdict,… — 이미지 판정 칸 없음
                    bool pmFormat = lines[0].TrimStart('﻿').StartsWith("step,tool,image,verdict");
                    var expected = lines.Skip(1).Select(SplitCsv).Where(a => a.Length >= (pmFormat ? 4 : 5))
                        .Select(a => pmFormat ? new[] { a[0], a[2], "", a[1], a[3] } : a).ToList();
                    var loaded = System.Text.Json.JsonSerializer.Deserialize<Recipe>(File.ReadAllText(recipeFile), RecipeJson.Options)!;
                    foreach (var s in loaded.Steps) s.CameraId = camera.Id;
                    var host = new RecipeHost(dir);
                    var vm = new MainViewModel(VisionService.Instance, host, new FixedCameraService(camera), new NullDialogService(), () => { });
                    host.SetCurrentRecipe(loaded);
                    int checkedCount = 0; var diffs = new List<string>();
                    try
                    {
                        foreach (var (step, stepIdx) in loaded.Steps.Select((s, i) => (s, i + 1)))
                        {
                            vm.SelectedStep = step;
                            await Task.Yield();
                            var imgDir = Path.Combine(dir, "images");
                            if (dir.EndsWith("PhotometricStereo")) imgDir = Path.Combine(imgDir, stepIdx == 1 ? "OK" : "NG");
                            var results = await Task.Run(() => new BatchTestRunner(VisionService.Instance).Run(new BatchTestConfig { ImageFolder = imgDir, SaveFailureOverlays = false }));
                            foreach (var r in results)
                                foreach (var e in expected.Where(e => e[0] == stepIdx.ToString() && e[1] == r.FileName))
                                {
                                    var tool = VisionService.Instance.Tools.FirstOrDefault(t => t.Name == e[3]);
                                    string img = r.Success ? "OK" : "NG";
                                    string tv = tool != null && r.ToolResults.TryGetValue(tool.Id, out var tr) ? (tr.Success ? "OK" : "NG") : "없음";
                                    checkedCount++;
                                    if ((e[2] != "" && img != e[2]) || tv != e[4]) diffs.Add($"스텝{stepIdx} {r.FileName} {e[3]}: 기대 {e[2]}/{e[4]} → 실제 {img}/{tv}");
                                }
                        }
                    }
                    finally { VisionService.Instance.ClearTools(); VisionService.Instance.CurrentCalibrationMetadata = null; }
                    string rel = Path.GetRelativePath(OutRoot, dir);
                    string line = $"{rel,-30} {(diffs.Count == 0 && checkedCount == expected.Count ? "일치" : "불일치")} ({checkedCount}/{expected.Count}행)";
                    summary.Add(line);
                    _out.WriteLine(line);
                    foreach (var d in diffs) _out.WriteLine("    " + d);
                }
            });
            Assert.All(summary, s => Assert.Contains(" 일치 ", s));
        }

        private static string[] SplitCsv(string line)
        {
            var parts = new List<string>(); var sb = new System.Text.StringBuilder(); bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (q) { if (c == '"') { if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = false; } else sb.Append(c); }
                else if (c == '"') q = true;
                else if (c == ',') { parts.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            parts.Add(sb.ToString());
            return parts.ToArray();
        }

        /// <summary>합성 장면의 Photometric Stereo 출력 영상을 저장해 Threshold · Blob 설정값을 정한다 (생성 전 점검용).</summary>
        [Fact]
        public void Diagnostic_Gs_PhotometricStereoProbe()
        {
            if (!Gate()) return;
            MakePsScenes();
            foreach (var scene in new[] { "OK", "NG" })
            {
                var ps = new PhotometricStereoTool { OutputType = PsOutputType.DefectEnhanced };
                double el = PsElevationDeg * Math.PI / 180;
                foreach (var (tag, az) in PsLights)
                {
                    double ar = az * Math.PI / 180;
                    ps.Lights.Add(new LightSample { Lx = Math.Sin(el) * Math.Cos(ar), Ly = Math.Sin(el) * Math.Sin(ar), Lz = Math.Cos(el), ImagePath = Path.Combine(SynthDir, "PhotometricStereo", $"PS_{scene}_{tag}.png") });
                }
                using var dummy = new Mat(768, 1024, MatType.CV_8UC1, Scalar.All(0));
                var r = ps.Execute(dummy);
                Assert.True(r.Success, r.Message);
                Cv2.ImWrite(Path.Combine(SynthDir, "PhotometricStereo", $"_probe_{scene}_out.png"), r.OutputImage!);
                Cv2.MinMaxLoc(r.OutputImage!, out double mn, out double mx);
                var mean = Cv2.Mean(r.OutputImage!);
                foreach (var thr in new[] { 160, 180, 200, 220 })
                {
                    using var bin = r.OutputImage!.Threshold(thr, 255, ThresholdTypes.Binary);
                    using var inv = r.OutputImage!.Threshold(255 - thr, 255, ThresholdTypes.BinaryInv);
                    _out.WriteLine($"{scene} min={mn} max={mx} mean={mean.Val0:F1} | >{thr}: {Cv2.CountNonZero(bin)}px  <{255 - thr}: {Cv2.CountNonZero(inv)}px");
                }
                r.OutputImage!.Dispose();
            }
        }
    }
}

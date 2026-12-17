using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using VMS.Core.Interfaces;
using VMS.Core.Models;
using VMS.Core.Models.ParameterSync;
using VMS.Core.Security;
using VMS.Core.Services;
using VMS.Interfaces;
using VMS.Models;
using VMS.VisionSetup.Interfaces;
using VsConnectionType = VMS.VisionSetup.Models.ConnectionType;
using VisionToolBase = VMS.VisionSetup.Models.VisionToolBase;
using VisionResult = VMS.VisionSetup.Models.VisionResult;
using VMS.VisionSetup.VisionTools.DeepLearning;
using VMS.VisionSetup.VisionTools.Result;
using VMS.VisionSetup.Services;
using VMS.VisionSetup.VisionTools.Measurement;
using VMS.VisionSetup.VisionTools.PatternMatching;
using HeightSlicerTool = VMS.VisionSetup.VisionTools.ImageProcessing.HeightSlicerTool;

namespace VMS.Services
{
    /// <summary>
    /// VMS.VisionSetup의 도구 실행 엔진을 활용하여 레시피 기반 검사를 실행하는 서비스.
    /// 도구 인스턴스를 Step ID별로 캐싱하여 Fixture 기준 좌표(FixtureRef)가
    /// 세션 내에서 유지되도록 함.
    /// </summary>
    public class InspectionService : IInspectionService
    {
        private static InspectionService? _instance;
        public static InspectionService Instance => _instance ??= new InspectionService();

        private readonly Dictionary<string, StepExecutionContext> _stepContexts = new();
        private readonly object _contextLock = new();

        /// <summary>
        /// 실행 중인 레시피 — 스텝 밖 실행 컨텍스트(캘리브레이션) 공급원.
        /// <see cref="SetRecipeContext"/> 로만 바뀐다.
        /// </summary>
        private Recipe? _currentRecipe;

        /// <summary>
        /// 스텝 실행 직렬화. 도구들이 프로세스 전역 싱글톤(VisionService.EffectiveCalibration,
        /// CurrentStepId, StepPoseStore)을 통해 실행 컨텍스트를 읽으므로, 두 카메라가 동시에
        /// 검사하면 서로의 컨텍스트로 판정하게 된다. SequenceEngine 은 검사를 순차로 await
        /// 하므로 (AUTO RUN) 직렬화에 따른 택트 손해는 없다.
        /// </summary>
        private readonly System.Threading.SemaphoreSlim _executeGate = new(1, 1);

        /// <summary>Web 파라미터 동기화 서비스 (외부 주입, nullable)</summary>
        public static IParameterSyncService? ParameterSyncService { get; set; }

        /// <summary>Web 파라미터 적용 서비스 (외부 주입, nullable)</summary>
        public static IParameterApplyService? ParameterApplyService { get; set; }

        /// <summary>
        /// 현재 로컬 레시피 이름 공급자 (외부 주입, nullable). 단독 모드나 Web 미연동
        /// 레시피에서도 Recent Inspections 에 레시피 이름을 남기기 위해 사용 —
        /// Web 연동 레시피면 Web 레시피 이름이 우선한다.
        /// </summary>
        public static Func<string?>? CurrentRecipeNameProvider { get; set; }

        /// <summary>
        /// 로컬 검사 이력 영구 저장소 (외부 주입, nullable — inspectionHistory.enabled=false 면 null).
        /// Recent Inspections 와 같은 지점에서 사이클/검사 1건씩 기록. 큐 push 만 하므로 택트 무관.
        /// </summary>
        public static VMS.Services.LocalHistory.ILocalInspectionHistoryStore? HistoryStore { get; set; }

        // ─── "1사이클 = 1개" 사이클 누적 (AUTO RUN, 2026-08-18) ───
        // 활성 시 검사별 Web 업로드/로컬 이력 push 를 버퍼에 모았다가
        // FlushCycleResultAsync 에서 사이클당 1건으로 업로드한다.
        private static readonly object _cycleLock = new();
        private static bool _cycleAccumulating;
        private static readonly List<ParameterResultDto> _cycleParamResults = new();
        private static readonly List<string> _cycleFailedTools = new();
        private static readonly List<VMS.Services.LocalHistory.LocalToolResult> _cycleToolResults = new();
        private static double _cycleTotalMs;
        private static InspectionFeatureMetrics? _cycleFeatureMetrics;
        private static string? _cycleCorrelationKey;

        /// <summary>AUTO RUN 시작/중지 시 AutoProcessService 가 토글. 전환 시 버퍼는 비운다.</summary>
        public static void SetCycleAccumulation(bool enabled)
        {
            lock (_cycleLock)
            {
                _cycleAccumulating = enabled;
                _cycleParamResults.Clear();
                _cycleFailedTools.Clear();
                _cycleToolResults.Clear();
                _cycleTotalMs = 0;
                _cycleFeatureMetrics = null;
                _cycleCorrelationKey = null;
            }
        }

        /// <summary>
        /// 검사 상관 키 발급. 사이클 누적 모드에서는 **사이클 내 모든 검사가 같은 키를 공유**
        /// — Web 이력이 사이클당 1행이므로, 검사별 고유 키를 쓰면 마지막 검사 외의 이미지가
        /// 전부 매칭 실패(409)로 폐기되고 "사이클 NG + 마지막 검사 OK" 조합에서 NG 이미지가
        /// 구조적으로 소실됐다 (2026-08-19 현장). 키는 FlushCycleResultAsync 가 사이클
        /// 경계에서 초기화하므로 사이클마다 새로 발급된다.
        /// </summary>
        internal static string CreateCorrelationKey()
        {
            lock (_cycleLock)
            {
                if (!_cycleAccumulating)
                    return Guid.NewGuid().ToString("N");
                return _cycleCorrelationKey ??= Guid.NewGuid().ToString("N");
            }
        }

        /// <summary>
        /// 사이클 완료 시 호출 — 로컬 최근 검사 이력에 사이클 1건을 **항상** 남기고,
        /// 버퍼에 쌓인 파라미터 결과(없으면 판정만)를 Web 에 1건으로 업로드한다.
        /// Web 미연동(단독 모드 또는 CurrentRecipeId==0)이면 로컬 이력만 남기고 false 반환
        /// — WO 집계는 Web 연동 레시피 전제.
        /// 로컬 이력 push 가 Web 가드 안쪽에 있어 단독 모드에서 Recent Inspections 가
        /// 항상 비어 있던 문제 수정 (2026-09-04).
        /// </summary>
        public static async Task<bool> FlushCycleResultAsync(bool overallPass)
        {
            List<ParameterResultDto> results;
            List<string> failedTools;
            List<VMS.Services.LocalHistory.LocalToolResult> toolResults;
            double totalMs;
            InspectionFeatureMetrics? metrics;
            string? corrKey;
            lock (_cycleLock)
            {
                results = new List<ParameterResultDto>(_cycleParamResults);
                failedTools = new List<string>(_cycleFailedTools);
                toolResults = new List<VMS.Services.LocalHistory.LocalToolResult>(_cycleToolResults);
                totalMs = _cycleTotalMs;
                metrics = _cycleFeatureMetrics;
                corrKey = _cycleCorrelationKey;
                _cycleParamResults.Clear();
                _cycleFailedTools.Clear();
                _cycleToolResults.Clear();
                _cycleTotalMs = 0;
                _cycleFeatureMetrics = null;
                _cycleCorrelationKey = null;
            }

            var isPass = overallPass && results.All(r => r.Judgment == "OK");
            RecordLocalInspection(isPass, results, failedTools,
                correlationKey: corrKey,
                toolResults: toolResults,
                cycleTimeMs: totalMs > 0 ? (int)Math.Round(totalMs) : null,
                mode: VMS.Services.LocalHistory.LocalInspectionMode.Cycle);

            var syncService = ParameterSyncService;
            if (syncService == null)
            {
                Debug.WriteLine("[InspectionService] cycle upload skipped — 단독 모드 (로컬 이력만 기록)");
                return false;
            }

            metrics = WithCycleTotal(metrics, totalMs);

            try
            {
                // Web ID 를 아직 모른다(기동·레시피 전환 때 Web 이 끊겨 있었다) — 예전에는 여기서 버려
                // Web 이 돌아와도 그 사이 이력 · WO 수량이 빠졌다. 레시피 이름으로 큐에 둔다.
                // Web 에 없는 레시피면 올릴 곳이 없으므로 로컬 이력만 남는다.
                if (syncService.CurrentRecipeId <= 0)
                {
                    var accepted = await syncService.UploadForPendingRecipeAsync(results, metrics, corrKey, overallPass);
                    if (!accepted)
                        Debug.WriteLine("[InspectionService] cycle upload skipped — Web 연동 레시피 아님 (로컬 이력만 기록)");
                    return accepted;
                }

                return await syncService.UploadResultsAsync(
                    syncService.CurrentRecipeId, results, metrics, corrKey, overallPass);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[InspectionService] cycle result upload error: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 업로드 피처의 <c>CycleTimeMs</c> 를 <b>사이클 합계</b>로 바꾼 사본을 돌려준다.
        ///
        /// <para><b>왜.</b> 누적 중에는 스텝마다 <c>_cycleFeatureMetrics</c> 를 마지막 스텝 값으로
        /// 덮어쓴다. 그대로 보내면 Web 이력의 검사 시간과 예측 모델의 "검사 1회 소요 시간" 피처가
        /// 마지막 스텝 시간만 갖게 되어, 같은 사이클의 로컬 이력(택트)과 숫자가 어긋난다.
        /// 택트 분석·OEE·학습 데이터가 전부 이 값을 쓴다.</para>
        ///
        /// <para>이미지 품질 피처(Brightness/Focus 등)는 대표 1장 기준이 맞으므로 그대로 둔다.
        /// 마지막 스텝의 객체를 직접 고치면 다른 소비자(로컬 기록·MLOps 수집)까지 바뀌므로 사본을 만든다.</para>
        /// </summary>
        internal static InspectionFeatureMetrics? WithCycleTotal(InspectionFeatureMetrics? metrics, double totalMs)
        {
            if (metrics == null || totalMs <= 0) return metrics;

            return new InspectionFeatureMetrics
            {
                CycleTimeMs = (int)Math.Round(totalMs),
                Brightness = metrics.Brightness,
                ContrastStd = metrics.ContrastStd,
                FocusScore = metrics.FocusScore,
                BlobCount = metrics.BlobCount,
                MaxBlobAreaPx = metrics.MaxBlobAreaPx,
                DlConfidence = metrics.DlConfidence,
                DlModelVersion = metrics.DlModelVersion,
            };
        }

        /// <summary>
        /// D8: VMS 자체 히스토리(Recent Inspections) 1건 push — Web 연동 여부와 무관하게
        /// 항상 기록. NG 코드는 Web 파라미터 NG 코드가 있으면 그것을, 없으면(단독 모드·
        /// 파라미터 미연결 레시피) 실패한 도구 이름을 남긴다. 레시피 이름은 Web 레시피 →
        /// 로컬 레시피(<see cref="CurrentRecipeNameProvider"/>) 순으로 보강.
        /// </summary>
        internal static InspectionRecord RecordLocalInspection(
            bool isPass,
            IReadOnlyList<ParameterResultDto> paramResults,
            IReadOnlyList<string> failedTools,
            string? correlationKey = null,
            IReadOnlyList<VMS.Services.LocalHistory.LocalToolResult>? toolResults = null,
            int? cycleTimeMs = null,
            VMS.Services.LocalHistory.LocalInspectionMode mode = VMS.Services.LocalHistory.LocalInspectionMode.Manual)
        {
            var ngCodes = paramResults.Where(r => r.Judgment == "NG")
                                      .Select(r => r.ParamCode.ToString())
                                      .Distinct()
                                      .ToList();
            if (ngCodes.Count == 0 && !isPass)
                ngCodes = failedTools.Distinct().ToList();

            var syncService = ParameterSyncService;
            var webLinked = syncService != null && syncService.CurrentRecipeId > 0;
            string? recipeName = null;
            if (webLinked)
                recipeName = syncService!.Recipes
                    .FirstOrDefault(r => r.Id == syncService.CurrentRecipeId)?.Name;
            if (string.IsNullOrEmpty(recipeName))
            {
                try { recipeName = CurrentRecipeNameProvider?.Invoke(); }
                catch (Exception ex) { Debug.WriteLine($"[InspectionService] recipe name provider error: {ex.Message}"); }
            }

            var record = new InspectionRecord
            {
                IsPass = isPass,
                NgCodes = ngCodes,
                RecipeId = webLinked ? syncService!.CurrentRecipeId : 0,
                RecipeName = recipeName,
                WorkOrderId = webLinked ? syncService!.WorkOrderId : null,
                LotId = webLinked ? syncService!.LotId : null,
                SerialNumber = webLinked ? syncService!.SerialNumber : null
            };
            RecentInspectionsService.Instance.Add(record);

            // 영구 로컬 이력 — 큐 push 만 (택트 무관). 실패는 검사 흐름과 무관하게 삼킨다.
            var store = HistoryStore;
            if (store != null)
            {
                try
                {
                    store.Record(new VMS.Services.LocalHistory.LocalInspectionEntry
                    {
                        InspectedAtUtc = record.Timestamp.ToUniversalTime(),
                        IsPass = record.IsPass,
                        RecipeId = record.RecipeId,
                        RecipeName = record.RecipeName,
                        NgCodes = new List<string>(record.NgCodes),
                        ToolResults = toolResults != null
                            ? new List<VMS.Services.LocalHistory.LocalToolResult>(toolResults)
                            : new List<VMS.Services.LocalHistory.LocalToolResult>(),
                        CorrelationKey = correlationKey,
                        WorkOrderId = record.WorkOrderId,
                        LotId = record.LotId,
                        SerialNumber = record.SerialNumber,
                        CycleTimeMs = cycleTimeMs,
                        Mode = mode
                    });
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[InspectionService] local history record error: {ex.Message}");
                }
            }
            return record;
        }

        /// <summary>도구 결과 → 로컬 이력용 요약 (Data 사전은 제외, 실패 시에만 메시지 보존).</summary>
        private static List<VMS.Services.LocalHistory.LocalToolResult> ToLocalToolResults(
            IEnumerable<ToolInspectionResult> toolResults)
        {
            var list = new List<VMS.Services.LocalHistory.LocalToolResult>();
            foreach (var t in toolResults)
            {
                list.Add(new VMS.Services.LocalHistory.LocalToolResult
                {
                    ToolName = t.ToolName,
                    ToolType = t.ToolType,
                    Success = t.Success,
                    ExecutionTimeMs = Math.Round(t.ExecutionTimeMs, 1),
                    Message = t.Success || string.IsNullOrEmpty(t.Message) ? null : t.Message
                });
            }
            return list;
        }

        /// <summary>
        /// internal — VMS.Tests 통합 테스트에서 격리된 인스턴스를 만들 때만 호출.
        /// 운영 코드는 반드시 <see cref="Instance"/> 싱글톤 사용.
        /// </summary>
        internal InspectionService() { }

        /// <summary>
        /// Step ID별 캐싱된 도구/연결/정렬 데이터
        /// </summary>
        private class StepExecutionContext
        {
            public List<VisionToolBase> Tools { get; set; } = new();
            public Dictionary<string, VisionToolBase> ToolById { get; set; } = new();
            public List<ConnectionInfo> Connections { get; set; } = new();
            public List<VisionToolBase> SortedTools { get; set; } = new();
        }

        public void ClearCache()
        {
            lock (_contextLock)
            {
                _stepContexts.Clear();
            }
        }

        /// <inheritdoc/>
        public void SetRecipeContext(Recipe? recipe) => _currentRecipe = recipe;

        /// <summary>
        /// internal — 스텝의 ToolConfig 가 실행 도구로 어떻게 옮겨졌는지 검증하는 테스트용 시임.
        /// 레시피 필드가 실행 경로에서 유실되는 결함(ROI 각도 등)은 결과만 봐서는 드러나지
        /// 않아 실제 도구 인스턴스를 확인해야 한다.
        /// </summary>
        internal IReadOnlyList<VisionToolBase> GetToolsForTest(InspectionStep step)
            => GetOrCreateContext(step).Tools;

        /// <summary>
        /// Step에 대한 도구 컨텍스트를 캐시에서 가져오거나 새로 생성.
        /// 캐싱을 통해 도구 인스턴스가 유지되므로 FixtureRef 기준점이
        /// 첫 실행에서 설정된 후 이후 실행에서 delta 오프셋이 올바르게 적용됨.
        /// </summary>
        private StepExecutionContext GetOrCreateContext(InspectionStep step)
        {
            lock (_contextLock)
            {
                if (_stepContexts.TryGetValue(step.Id, out var existing))
                    return existing;

                var tools = new List<VisionToolBase>();
                var toolById = new Dictionary<string, VisionToolBase>();

                // step.Tools 를 그대로 넘긴다 — 종전에는 VMS 전용 ToolConfig 사본으로
                // 한 번 옮겨 담았고, 그 사본에 없던 ROIAngle/ROICenterX/ROICenterY 와
                // PlcMappings.DeviceId 가 매번 버려졌다 (회전 ROI 가 0° 로 실행됨).
                foreach (var config in step.Tools)
                {
                    var tool = VMS.VisionSetup.Services.ToolSerializer.DeserializeTool(config);
                    if (tool != null)
                    {
                        tools.Add(tool);
                        toolById[tool.Id] = tool;
                    }
                }

                var connections = BuildConnections(step.Tools, toolById);
                var sorted = TopologicalSort(tools, connections);

                var ctx = new StepExecutionContext
                {
                    Tools = tools,
                    ToolById = toolById,
                    Connections = connections,
                    SortedTools = sorted
                };

                _stepContexts[step.Id] = ctx;
                return ctx;
            }
        }

        public async Task<StepInspectionResult> ExecuteStepAsync(InspectionStep step, Mat inputImage,
            VMS.Camera.Models.PointCloudData? pointCloud = null, bool recordOutcome = true)
        {
            // 실행 컨텍스트가 프로세스 전역이라 스텝 실행은 한 번에 하나씩 (_executeGate 참고).
            await _executeGate.WaitAsync().ConfigureAwait(false);
            try
            {
                return await Task.Run(() => ExecuteStep(step, inputImage, pointCloud, recordOutcome)).ConfigureAwait(false);
            }
            finally
            {
                _executeGate.Release();
            }
        }

        /// <summary>3D 실행 환경(점군·깊이맵·높이맵 메타데이터)이 필요한 도구.</summary>
        private static bool Uses3DData(VisionToolBase tool) => tool
            is HeightSlicerTool or PlaneFitTool or Geometry3DTool
            or VMS.VisionSetup.VisionTools.PointCloud.PointCloudFilterTool
            or VMS.VisionSetup.VisionTools.PointCloud.PointCloudMaskCropTool
            or VMS.VisionSetup.VisionTools.PointCloud.PointCloudClusterTool
            or VMS.VisionSetup.VisionTools.PointCloud.PointCloudRegistrationTool
            or VMS.VisionSetup.VisionTools.PointCloud.PointCloudDeviationTool
            or VMS.VisionSetup.VisionTools.PointCloud.PointCloudLineFitTool;

        private StepInspectionResult ExecuteStep(InspectionStep step, Mat inputImage,
            VMS.Camera.Models.PointCloudData? pointCloud = null, bool recordOutcome = true)
        {
            VMS.Camera.Models.PointCloudData? stepCloud = null;
            var sw = Stopwatch.StartNew();
            var result = new StepInspectionResult
            {
                // 결과 업로드와 이미지 업로드가 공유할 상관 키.
                CorrelationKey = CreateCorrelationKey()
            };

            try
            {
                if (step.Tools == null || step.Tools.Count == 0)
                {
                    result.Success = true;
                    result.Message = "No tools to execute";
                    sw.Stop();
                    result.ExecutionTimeMs = sw.Elapsed.TotalMilliseconds;
                    return result;
                }

                // VisionSetup(MainViewModel.LoadStepToWorkspace)이 스텝을 워크스페이스에
                // 올릴 때 세우는 것과 같은 실행 컨텍스트를 여기서도 세운다.
                //
                // 이게 없으면 측정 도구의 mm 변환에 쓰이는 VisionService.EffectiveCalibration
                // 이 항상 null 이라, JudgmentUnit=Mm 로 설정된 GeometryTool 이 "mm 변환 불가"
                // 로 무조건 실패했다 — 같은 레시피가 VisionSetup Run All 에서는 Pass 인데
                // VMS Inspect 에서는 NG 가 나던 원인 (2026-09-22 현장).
                // StepPoseStore 의 mm 좌표(다중 스텝 얼라인)도 같은 값에 의존한다.
                var visionService = VMS.VisionSetup.Services.VisionService.Instance;
                visionService.CurrentCalibrationMetadata = _currentRecipe?.Calibration;
                visionService.CurrentStepResolutionMmPerPx = step.Resolution;
                visionService.CurrentStepId = step.Id;

                // 캐싱된 도구 컨텍스트 사용 (도구 인스턴스 재활용 → FixtureRef 유지)
                var ctx = GetOrCreateContext(step);

                if (ctx.Tools.Count == 0)
                {
                    result.Success = false;
                    result.Message = "No tools could be deserialized";
                    sw.Stop();
                    result.ExecutionTimeMs = sw.Elapsed.TotalMilliseconds;
                    return result;
                }

                // 3D 실행 환경 — VisionSetup 이 점군을 열 때 세우는 것과 같다. 종전에는 2D 영상만 넘겨
                // 3D 레시피가 전 도구 NG 였다(Height Slicer "CV_8UC3 미지원" · Mask Crop "No point cloud" ·
                // Plane Fit "HeightMapMetadata 필요" — 2026-09-28 현장 레시피 재현). 스텝마다 원본의 복제본에서
                // 시작해 앞 스텝의 크롭이 뒤 스텝으로 새지 않게 하고, 3D 도구가 없는 스텝은 건드리지 않는다.
                if (pointCloud != null && ctx.Tools.Any(t => t.IsEnabled && Uses3DData(t)))
                {
                    stepCloud = pointCloud.Clone();
                    visionService.Set3DInput(stepCloud, _currentRecipe?.HeightSlicing);
                }

                // 실행
                var resultMap = new Dictionary<string, VisionResult>();
                bool allSuccess = true;
                using var compositeBuilder = new VMS.VisionSetup.Services.CompositeOverlayBuilder();

                foreach (var tool in ctx.SortedTools)
                {
                    if (!tool.IsEnabled)
                        continue;

                    var toolSw = Stopwatch.StartNew();

                    // Result 연결 확인 — 실패 정보를 수집하는 집계 도구는 스킵 우회.
                    // 우회 목록은 VisionService.ExecuteAll 과 같아야 한다. 종전에는 이쪽만
                    // ResultTool 하나였고, 그 탓에 캘리퍼 하나가 실패하면 VisionSetup 은
                    // Geometry 를 실행하는데 VMS 는 "건너뜀=실패"로 처리해 판정이 갈렸다.
                    bool bypassesSkip = tool is ResultTool or GeometryTool or Geometry3DTool or EnsembleTool;

                    if (!bypassesSkip && ShouldSkipByResultConnection(tool, ctx.Connections, resultMap))
                    {
                        RecordSkippedTool(result, resultMap, tool, toolSw,
                            $"연결된 도구의 결과가 실패하여 건너뜀: {tool.Name}");
                        allSuccess = false;
                        continue;
                    }

                    // Web 파라미터 적용 (LinkedParamCodes → 도구 프로퍼티)
                    ParameterApplyService?.ApplyParameters(tool);

                    // Coordinates 연결 적용 (Fixture offset) — 기준 좌표를 못 받으면 실행하지 않는다.
                    // 실행하면 ROI 가 직전 사이클 위치에 남아 엉뚱한 자리를 측정한다.
                    if (!TryApplyCoordinatesConnection(tool, ctx.Connections, resultMap, ctx.ToolById, out var fixtureFailure)
                        && !bypassesSkip)
                    {
                        RecordSkippedTool(result, resultMap, tool, toolSw, fixtureFailure);
                        allSuccess = false;
                        continue;
                    }

                    // Image 연결 해소
                    Mat toolInput;
                    var connectedImage = GetConnectedInputImage(tool, ctx.Connections, resultMap);
                    bool usesBaseImage = connectedImage == null;
                    var depthMap = visionService.CurrentDepthMap32F;
                    if (connectedImage != null)
                        toolInput = connectedImage;
                    else if (tool is HeightSlicerTool && stepCloud != null && depthMap != null && !depthMap.IsDisposed)
                        toolInput = depthMap.Clone();   // VisionService 와 같은 규칙: 연결 없는 Height Slicer 는 mm 깊이맵
                    else
                        toolInput = inputImage.Clone();

                    // 오버레이 베이스 이미지 주입
                    tool.OverlayBaseImage = inputImage;

                    try
                    {
                        // 소스 소비 도구 주입 — 규칙은 ToolSourceInjector 한 곳에만 둔다
                        // (VisionSetup 의 VisionService 가 같은 함수를 부른다). 엔진마다
                        // 인라인으로 들고 있던 시절 Geometry/MatchAlign 이 이쪽에만 빠져
                        // AUTO RUN 에서 소스가 비는 채로 실행됐고 (2026-08-27),
                        // Ensemble/Geometry3D 는 그 뒤로도 빠져 있었다 (2026-09-22).
                        InjectSources(tool, ctx, resultMap);

                        var toolResult = tool.Execute(toolInput);
                        tool.LastResult = toolResult;
                        resultMap[tool.Id] = toolResult;

                        // 다중 스텝 얼라인용 포즈 기록 — MultiStepAlignTool 이
                        // (스텝 Id, 툴 Id) 키로 다른 스텝의 매칭 포즈를 참조한다
                        StepPoseStore.Record(step.Id, tool, toolResult);

                        if (!toolResult.Success)
                            allSuccess = false;

                        // 오버레이 합성 — 머리표는 쌓고 판정 테두리는 스텝 판정으로 (CompositeOverlayBuilder)
                        compositeBuilder.Add(toolResult, inputImage);

                        toolSw.Stop();
                        result.ToolResults.Add(new ToolInspectionResult
                        {
                            ToolName = tool.Name,
                            ToolType = tool.ToolType,
                            Success = toolResult.Success,
                            Message = toolResult.Message,
                            ExecutionTimeMs = toolSw.Elapsed.TotalMilliseconds,
                            Data = toolResult.Data ?? new Dictionary<string, object>(),
                            PlcMappings = tool.PlcMappings.Select(m => new VMS.Models.PlcResultMapping
                            {
                                ResultKey = m.ResultKey,
                                DeviceId = string.IsNullOrWhiteSpace(m.DeviceId) ? "MainPLC" : m.DeviceId,
                                PlcAddress = m.PlcAddress,
                                DataType = m.DataType
                            }).ToList()
                        });
                    }
                    finally
                    {
                        tool.OverlayBaseImage = null;
                        if (usesBaseImage)
                            toolInput.Dispose();
                    }
                }

                // ResultTool이 존재하면 최종 판정은 ResultTool의 Success로 결정
                var resultToolInstance = ctx.SortedTools.OfType<ResultTool>().FirstOrDefault();
                bool finalSuccess = resultToolInstance != null
                    ? resultMap.TryGetValue(resultToolInstance.Id, out var rtResult) && rtResult.Success
                    : allSuccess;

                result.Success = finalSuccess;
                result.Message = finalSuccess ? "All tools passed" : "One or more tools failed";
                result.OverlayImage = compositeBuilder.Build(finalSuccess);

                // 실패한 도구 이름 — 감사 로그 + 로컬 이력(NG 코드 대체)에 사용.
                var failedTools = result.ToolResults
                    .Where(t => !t.Success)
                    .Select(t => t.ToolName)
                    .ToArray();

                // 감사 로그 — NG (검사 실패) 만 기록. OK 는 빈도가 높아 jsonl 폭증을 막기 위해 제외.
                // 실패한 도구 이름을 함께 기록하여 사후 추적 가능.
                if (!finalSuccess)
                {
                    AuditLogger.Instance.Log(
                        AuditCategory.Inspection, "InspectionNG", AuditOutcome.Failure,
                        source: nameof(InspectionService),
                        details: $"StepId={step.Id}, FailedTools=[{string.Join(", ", failedTools)}]");
                }

                // Predictive_DefectRate_Plan §5.1 — 예측 모델용 피처 산출.
                // CycleTime 은 ToolResults 합산 후/업로드 직전에 캡처해야 의미가 있음
                // (도구 실행 시간을 모두 포함해야 함).
                sw.Stop();
                result.ExecutionTimeMs = sw.Elapsed.TotalMilliseconds;

                var imgMetrics = VMS.Core.Services.ImageQualityMetrics.Compute(inputImage);
                var (dlConfidence, dlModelVersion) = ExtractDlSignal(ctx, resultMap);
                var featureMetrics = new InspectionFeatureMetrics
                {
                    CycleTimeMs = (int)Math.Round(result.ExecutionTimeMs),
                    Brightness = imgMetrics.Brightness,
                    ContrastStd = imgMetrics.ContrastStd,
                    FocusScore = imgMetrics.FocusScore,
                    BlobCount = imgMetrics.BlobCount,
                    MaxBlobAreaPx = imgMetrics.MaxBlobAreaPx,
                    DlConfidence = dlConfidence,
                    DlModelVersion = dlModelVersion
                };
                // 사진 업로드(MLOps 수집)도 같은 식별자를 싣는다 — 이력과 사진이 같은 모델 버전을 가리켜야 한다
                result.DlModelVersion = dlModelVersion;

                // 로컬 이력 기록 + Web 파라미터 결과 수집·업로드 (피처 + 이미지와 공유할 상관 키 동봉).
                // 수동 검사(recordOutcome=false)는 생산 기록이 아니므로 남기지 않는다.
                if (recordOutcome)
                {
                    var paramResults = CollectParameterResults(ctx, resultMap);
                    RecordInspectionOutcome(finalSuccess, failedTools, paramResults, featureMetrics, result.CorrelationKey,
                        ToLocalToolResults(result.ToolResults));
                }

                // 사이클 임시 Mat 즉시 해제 — 툴 결과의 OutputImage/OverlayImage 는 프레임
                // 크기 네이티브 메모리라 GC 통계에 잡히지 않고 파이널라이저까지 떠 있는다.
                // 방치하면 AUTO RUN 사이클마다 수십 MB 씩 쌓였다 지연 회수되는 톱니형
                // 증가가 되고(실증 PC 2026-08-29), LastResult 로 캐시 툴에 남는 직전
                // 사이클 1세트는 상시 상주했다. 표시용 오버레이는 위에서 합성본
                // (CompositeOverlayBuilder 합성본)으로 분리됐고, 이 엔진은 사이클 간에 결과
                // 이미지를 참조하지 않으므로(판정/Data 만 사용) 여기서 안전하다.
                // ReleaseMats 는 idempotent 이며 Data/Message 는 보존한다.
                foreach (var vr in resultMap.Values)
                    vr.ReleaseMats();

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = $"Inspection error: {ex.Message}";
                if (sw.IsRunning) sw.Stop();
                result.ExecutionTimeMs = sw.Elapsed.TotalMilliseconds;
                AuditLogger.Instance.Log(
                    AuditCategory.Inspection, "InspectionException", AuditOutcome.Failure,
                    source: nameof(InspectionService),
                    details: $"StepId={step.Id}, {ex.GetType().Name}: {ex.Message}");
                return result;
            }
            finally
            {
                // 3D 입력 해제 — 점군 도구가 만든 중간 점군·깊이맵(각 수십 MB)을 사이클마다 돌려준다
                if (stepCloud != null)
                {
                    VMS.VisionSetup.Services.VisionService.Instance.Clear3DInput(stepCloud);
                    stepCloud.Dispose();
                }
            }
        }

        /// <summary>
        /// Predictive_DefectRate_Plan §5.1 (V3) — DL 도구의 신뢰도와 모델 버전을 추출.
        /// 의미 통일: DlConfidence ∈ [0,1], **높을수록 OK 일 확신**.
        /// 도구별 매핑:
        ///   • ClassifyTool : Data["Confidence"] 직접
        ///   • DetectionTool: Data["Det{i}_Confidence"] 의 **최소값** (가장 위험한 검출)
        ///   • YoloSegTool · RfdetrSegTool : Data["Inst{i}_Score"] 의 최소값
        ///   • AnomalyTool  : Data["AnomalyScore"] 는 **반대 의미**(높을수록 NG) →
        ///                    pseudo = clamp(1 - score / threshold, 0, 1) 로 변환
        ///   • OCRTool      : PP-OCR ONNX 엔진에 커스텀 인식 모델(CustomRecModelPath)을 지정했을 때만.
        ///                    Data["MinConfidence"](0~100, 가장 자신 없는 줄) / 100
        ///   • 그 외        : 없음 (null)
        /// 복수 DL 도구가 있으면 전체에서 최소 confidence 를 픽 → 그 도구의 모델 식별자를 함께 반환.
        ///
        /// <para>
        /// <b>모델 식별자는 신뢰도가 없어도 싣는다.</b> 예전에는 신뢰도를 낸 도구가 있을 때만 식별자가 실려,
        /// 결함 검출에서 "아무것도 안 잡힘 = 양품" 인 사이클은 모델과 이어지지 않았다. 그러면 MLOps 모니터링은
        /// 그 모델의 불량률을 <b>무언가 잡힌 사이클만으로</b> 세어 언제나 100% 에 가깝게 보고, 양품이 쌓여도 분모가 늘지 않는다.
        /// 신뢰도를 내지 않는 도구(SegmentationTool)의 모델은 아예 나타나지 않았다.
        /// 신뢰도는 종전대로 값이 있을 때만 싣는다 — 운영 웹은 신뢰도 표본 수를 따로 센다.
        /// </para>
        /// </summary>
        private static (double? Confidence, string? ModelVersion) ExtractDlSignal(
            StepExecutionContext ctx, Dictionary<string, VisionResult> resultMap) =>
            ExtractDlSignal(ctx.SortedTools, resultMap, ModelReferenceResolver.Current);

        internal static (double? Confidence, string? ModelVersion) ExtractDlSignal(
            IEnumerable<VisionToolBase> tools, Dictionary<string, VisionResult> resultMap, ModelReferenceResolver? resolver)
        {
            double? minConfidence = null;
            string? minConfidenceModel = null;
            // 신뢰도를 낸 도구가 하나도 없을 때 이 사이클을 이을 모델 — 실행 순서로 처음 만난, 모델을 가진 도구.
            // 검사 이력 한 줄에 식별자 칸이 하나뿐이라 한 스텝에서 모델 하나만 이을 수 있다.
            string? firstModel = null;

            foreach (var tool in tools)
            {
                if (!resultMap.TryGetValue(tool.Id, out var vr) || vr.Data == null)
                    continue;

                var c = ExtractToolConfidence(tool, vr.Data);
                if (!c.HasValue)
                {
                    firstModel ??= TryGetModelVersion(tool, resolver);
                    continue;
                }

                if (!minConfidence.HasValue || c.Value < minConfidence.Value)
                {
                    minConfidence = c.Value;
                    minConfidenceModel = TryGetModelVersion(tool, resolver);
                }
            }

            return (minConfidence, minConfidence.HasValue ? minConfidenceModel : firstModel);
        }

        internal static double? ExtractToolConfidence(VisionToolBase tool, Dictionary<string, object> data)
        {
            switch (tool.ToolType)
            {
                case "OCRTool":
                {
                    // 내장 모델·Tesseract 는 우리가 학습한 모델이 아니다 — 넣으면 신뢰도 최소값을 가져가
                    // 같은 스텝의 실제 DL 모델 신호를 가리고, 이어 붙일 모델 식별자도 없다.
                    if (MonitoredModelPath(tool) is null) return null;
                    // 한 글자도 못 읽었으면(Words 0) 값이 없다 — 검출의 "0건" 처럼 신뢰도 표본이 아니다.
                    // 못 읽은 것은 그 도구의 불합격으로 불량률에 잡힌다.
                    var min = TryToDouble(data, "MinConfidence");
                    return min.HasValue ? Math.Clamp(min.Value / 100.0, 0.0, 1.0) : null;
                }

                case "ClassifyTool":
                    return TryToDouble(data, "Confidence");

                case "DetectionTool":
                {
                    double? min = null;
                    int i = 0;
                    while (data.ContainsKey($"Det{i}_Confidence"))
                    {
                        var v = TryToDouble(data, $"Det{i}_Confidence");
                        if (v.HasValue && (!min.HasValue || v.Value < min.Value))
                            min = v.Value;
                        i++;
                    }
                    return min;
                }

                case "YoloSegTool":
                case "RfdetrSegTool":   // 같은 결과 키(Inst{i}_Score)를 낸다. 빠져 있던 동안 RF-DETR 분할 모델은 신뢰도가 집계되지 않았다
                {
                    double? min = null;
                    int i = 0;
                    while (data.ContainsKey($"Inst{i}_Score"))
                    {
                        var v = TryToDouble(data, $"Inst{i}_Score");
                        if (v.HasValue && (!min.HasValue || v.Value < min.Value))
                            min = v.Value;
                        i++;
                    }
                    return min;
                }

                case "AnomalyTool":
                case "EnsembleTool":
                {
                    // AnomalyScore 는 높을수록 NG. Threshold(있다면)를 기준으로 의사 신뢰도 산출.
                    var score = TryToDouble(data, "AnomalyScore");
                    if (!score.HasValue) return null;
                    var threshold = TryToDouble(data, "Threshold") ?? 1.0;
                    if (threshold <= 0) threshold = 1.0;
                    var pseudo = 1.0 - (score.Value / threshold);
                    return Math.Clamp(pseudo, 0.0, 1.0);
                }

                default:
                    return null; // 비 DL 도구
            }
        }

        private static double? TryToDouble(Dictionary<string, object> data, string key)
        {
            if (!data.TryGetValue(key, out var obj) || obj == null) return null;
            try { return Convert.ToDouble(obj); }
            catch { return null; }
        }

        /// <summary>
        /// 이 판정을 한 모델의 식별자. 모든 DL 도구는 public string ModelPath 속성을 가지므로
        /// reflection 으로 일관 추출한다 (전용 interface 신설은 V3 범위 밖 — 추후 IDlTool 도입 시 교체).
        /// 운영 웹의 DlModelVersion 은 50자까지만 받고, 넘기면 업로드 전체가 400 으로 거절돼
        /// 그 사이클의 측정값이 통째로 사라진다. 규칙은 <see cref="VMS.Core.Services.DlModelIdentity"/> 한 곳에 있다.
        /// </summary>
        internal static string? TryGetModelVersion(VisionToolBase tool, ModelReferenceResolver? resolver)
        {
            try
            {
                var path = MonitoredModelPath(tool);
                if (string.IsNullOrWhiteSpace(path)) return null;

                // 참조를 실제로 푼 뒤라면 그 버전 id 가 답이다 — MLOps 가 이 값으로 모델별
                // 불량률을 집계한다. 파일 경로로는 어느 버전인지 이을 수 없다.
                var versionId = resolver?.TryGetModelVersionId(path);
                if (versionId is { } id) return VMS.Core.Services.DlModelIdentity.ForVersion(id);

                return VMS.Core.Services.DlModelIdentity.ForPath(tool.ToolType, path);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 이 도구의 판정을 낸 모델 파일(또는 <c>model://</c> 참조). DL 도구는 <c>ModelPath</c> 이고,
        /// OCR 도구는 PP-OCR ONNX 엔진의 커스텀 인식 모델이다 — MLOps 가 학습해 내보내는 것이 인식 모델뿐이라서다.
        /// 검출 모델은 내장을 쓰는 것이 기본이고, 신뢰도도 인식 쪽에서 나온다. 모델이 없으면 null.
        /// </summary>
        private static string? MonitoredModelPath(VisionToolBase tool)
        {
            if (tool is VMS.VisionSetup.VisionTools.Identification.OCRTool ocr)
            {
                return ocr.OcrEngine == VMS.VisionSetup.VisionTools.Identification.OcrEngineType.PPOcrOnnx
                       && !string.IsNullOrWhiteSpace(ocr.CustomRecModelPath)
                    ? ocr.CustomRecModelPath
                    : null;
            }
            return tool.GetType().GetProperty("ModelPath")?.GetValue(tool) as string;
        }

        #region Web Parameter Result Collection

        /// <summary>
        /// Web 파라미터에 연결된 도구 결과를 측정값 목록으로 수집. Web 미연동(단독 모드 또는
        /// CurrentRecipeId==0)이면 빈 목록 — 로컬 이력은 그래도 남아야 하므로 호출자가
        /// <see cref="RecordInspectionOutcome"/> 로 이어간다.
        /// </summary>
        private static List<ParameterResultDto> CollectParameterResults(
            StepExecutionContext ctx,
            Dictionary<string, VisionResult> resultMap)
        {
            var paramResults = new List<ParameterResultDto>();

            var syncService = ParameterSyncService;
            if (syncService == null || syncService.CurrentRecipeId <= 0)
                return paramResults;

            foreach (var tool in ctx.SortedTools)
            {
                if (tool.LinkedParamCodes == null || tool.LinkedParamCodes.Count == 0)
                    continue;

                if (!resultMap.TryGetValue(tool.Id, out var toolResult) || toolResult.Data == null)
                    continue;

                foreach (var (propertyName, paramCode) in tool.LinkedParamCodes)
                {
                    // 결과 데이터에서 해당 프로퍼티 이름의 측정값 탐색
                    if (toolResult.Data.TryGetValue(propertyName, out var measuredObj))
                    {
                        try
                        {
                            var measuredValue = Convert.ToDouble(measuredObj);
                            paramResults.Add(new ParameterResultDto
                            {
                                ParamCode = paramCode,
                                MeasuredValue = measuredValue,
                                Judgment = toolResult.Success ? "OK" : "NG",
                                Timestamp = DateTime.UtcNow
                            });
                        }
                        catch
                        {
                            // 숫자 변환 실패 시 스킵
                        }
                    }
                }
            }

            return paramResults;
        }

        /// <summary>
        /// 검사 1건의 판정을 처리 — 사이클 누적 모드면 버퍼에 모으고(사이클 완료 시
        /// <see cref="FlushCycleResultAsync"/> 가 1건으로 처리, "1사이클 = 1개"), 아니면
        /// 로컬 이력에 즉시 push 하고 Web 연동 레시피면 파라미터 결과를 업로드한다.
        /// 로컬 이력은 단독 모드에서도 남는다 (D8: Web 끊겨도 사이드 패널에서 즉시 확인).
        /// </summary>
        internal static void RecordInspectionOutcome(
            bool finalSuccess,
            IReadOnlyList<string> failedTools,
            List<ParameterResultDto> paramResults,
            InspectionFeatureMetrics? featureMetrics = null,
            string? correlationKey = null,
            IReadOnlyList<VMS.Services.LocalHistory.LocalToolResult>? toolResults = null)
        {
            lock (_cycleLock)
            {
                if (_cycleAccumulating)
                {
                    _cycleParamResults.AddRange(paramResults);
                    _cycleFailedTools.AddRange(failedTools);
                    if (toolResults != null) _cycleToolResults.AddRange(toolResults);
                    if (featureMetrics?.CycleTimeMs is int stepMs) _cycleTotalMs += stepMs;
                    if (featureMetrics != null) _cycleFeatureMetrics = featureMetrics;
                    if (correlationKey != null) _cycleCorrelationKey = correlationKey;
                    return;
                }
            }

            // 업로드 전에 푸시 — 네트워크 상태와 무관하게 항상 기록.
            var isPass = finalSuccess && paramResults.All(r => r.Judgment == "OK");
            RecordLocalInspection(isPass, paramResults, failedTools,
                correlationKey: correlationKey,
                toolResults: toolResults,
                cycleTimeMs: featureMetrics?.CycleTimeMs,
                mode: VMS.Services.LocalHistory.LocalInspectionMode.Manual);

            var syncService = ParameterSyncService;
            if (syncService == null || syncService.CurrentRecipeId <= 0 || paramResults.Count == 0)
                return;

            _ = Task.Run(async () =>
            {
                try
                {
                    await syncService.UploadResultsAsync(syncService.CurrentRecipeId, paramResults, featureMetrics, correlationKey);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[InspectionService] Parameter result upload error: {ex.Message}");
                }
            });
        }

        #endregion

        #region Connection Management

        private class ConnectionInfo
        {
            public string SourceId { get; set; } = string.Empty;
            public string TargetId { get; set; } = string.Empty;
            public VsConnectionType Type { get; set; }
        }

        /// <summary>
        /// 소스 소비 도구(Result/Ensemble/Geometry/Geometry3D/MatchAlign)에 Result 연결
        /// 소스를 주입한다 — 규칙의 단일 정의처는 <see cref="ToolSourceInjector"/> 이고
        /// VisionSetup 의 VisionService 도 같은 함수를 부른다. 새 소스 소비 도구는
        /// 반드시 양쪽 dispatcher 에 추가할 것.
        /// </summary>
        private static void InjectSources(
            VisionToolBase tool, StepExecutionContext ctx, Dictionary<string, VisionResult> resultMap)
        {
            switch (tool)
            {
                case ResultTool rt:
                    ToolSourceInjector.InjectResult(rt, EnumerateResultSources(rt, ctx, resultMap));
                    break;
                case EnsembleTool et:
                    ToolSourceInjector.InjectEnsemble(et, EnumerateResultSources(et, ctx, resultMap));
                    break;
                case GeometryTool gt:
                    ToolSourceInjector.InjectGeometry(gt, EnumerateResultSources(gt, ctx, resultMap));
                    break;
                case Geometry3DTool g3:
                    ToolSourceInjector.InjectGeometry3D(g3, EnumerateResultSources(g3, ctx, resultMap));
                    break;
                case MatchAlignTool mat:
                    ToolSourceInjector.InjectMatchAlign(mat, EnumerateResultSources(mat, ctx, resultMap));
                    break;
            }
        }

        /// <summary>대상 도구를 향한 Result 연결 소스를 연결 순서대로 열거 (주입 공용 로직용).</summary>
        private static IEnumerable<ToolSourceInjector.ResultSource> EnumerateResultSources(
            VisionToolBase tool, StepExecutionContext ctx, Dictionary<string, VisionResult> resultMap)
        {
            foreach (var conn in ctx.Connections
                .Where(c => c.TargetId == tool.Id && c.Type == VsConnectionType.Result))
            {
                if (resultMap.TryGetValue(conn.SourceId, out var srcResult))
                {
                    ctx.ToolById.TryGetValue(conn.SourceId, out var srcTool);
                    yield return new ToolSourceInjector.ResultSource(
                        conn.SourceId, srcResult,
                        srcTool?.Name ?? conn.SourceId, srcTool?.ToolType ?? string.Empty);
                }
            }
        }

        private static List<ConnectionInfo> BuildConnections(
            List<ToolConfig> vmsConfigs, Dictionary<string, VisionToolBase> toolById)
        {
            var connections = new List<ConnectionInfo>();

            foreach (var config in vmsConfigs)
            {
                if (config.Connections == null) continue;

                foreach (var conn in config.Connections)
                {
                    if (string.IsNullOrEmpty(conn.SourceToolId)) continue;
                    if (!toolById.ContainsKey(conn.SourceToolId)) continue;
                    if (!toolById.ContainsKey(config.Id)) continue;

                    var connType = conn.ConnectionType switch
                    {
                        "Image" => VsConnectionType.Image,
                        "Coordinates" => VsConnectionType.Coordinates,
                        "Result" => VsConnectionType.Result,
                        _ => VsConnectionType.Image
                    };

                    connections.Add(new ConnectionInfo
                    {
                        SourceId = conn.SourceToolId,
                        TargetId = config.Id,
                        Type = connType
                    });
                }
            }

            return connections;
        }

        private static Mat? GetConnectedInputImage(
            VisionToolBase tool, List<ConnectionInfo> connections, Dictionary<string, VisionResult> resultMap)
        {
            var imageConnection = connections
                .FirstOrDefault(c => c.TargetId == tool.Id && c.Type == VsConnectionType.Image);

            if (imageConnection != null && resultMap.TryGetValue(imageConnection.SourceId, out var sourceResult))
            {
                if (sourceResult.OutputImage != null && !sourceResult.OutputImage.Empty())
                    return sourceResult.OutputImage;
            }

            return null;
        }

        private static bool ShouldSkipByResultConnection(
            VisionToolBase tool, List<ConnectionInfo> connections, Dictionary<string, VisionResult> resultMap)
        {
            var resultConnections = connections
                .Where(c => c.TargetId == tool.Id && c.Type == VsConnectionType.Result)
                .ToList();

            foreach (var conn in resultConnections)
            {
                if (resultMap.TryGetValue(conn.SourceId, out var sourceResult))
                {
                    if (!sourceResult.Success)
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 건너뛴 도구를 실패로 기록 — Result 연결 실패와 Fixture 좌표 미수신이 같은 모양으로
        /// 남아야 화면·PLC·이력에서 사유만 다르고 취급은 동일하다.
        /// </summary>
        private static void RecordSkippedTool(
            StepInspectionResult result, Dictionary<string, VisionResult> resultMap,
            VisionToolBase tool, Stopwatch toolSw, string message)
        {
            resultMap[tool.Id] = new VisionResult { Success = false, Message = message };

            toolSw.Stop();
            result.ToolResults.Add(new ToolInspectionResult
            {
                ToolName = tool.Name,
                ToolType = tool.ToolType,
                Success = false,
                Message = message,
                ExecutionTimeMs = toolSw.Elapsed.TotalMilliseconds,
                PlcMappings = tool.PlcMappings.Select(m => new VMS.Models.PlcResultMapping
                {
                    ResultKey = m.ResultKey,
                    DeviceId = string.IsNullOrWhiteSpace(m.DeviceId) ? "MainPLC" : m.DeviceId,
                    PlcAddress = m.PlcAddress,
                    DataType = m.DataType
                }).ToList()
            });
        }

        /// <summary>
        /// Coordinates 연결(Fixture) 적용 — 변환 계산은 ToolSourceInjector 한 곳에만 둔다.
        ///
        /// <para>예전에는 이 메서드가 VisionService 의 계산을 복사해 들고 있었고, 그 사이
        /// SearchRegion 시프트가 VisionSetup 에만 들어가 AUTO RUN 에서는 ShapeMatch/Color/OCV 의
        /// 탐색 영역이 안 따라가는 상태로 갈라져 있었다. 공용 호출로 바꿔 재발을 막는다.</para>
        ///
        /// <para>기준 좌표를 받지 못하면 <paramref name="failureReason"/> 을 채우고 false 를
        /// 반환한다 — 호출부는 그 도구를 실행하지 말아야 한다. 실행하면 ROI 가 직전 사이클
        /// 위치에 남아 엉뚱한 자리를 측정한다 (<see cref="ToolSourceInjector"/> 게이트 주석).</para>
        /// </summary>
        private static bool TryApplyCoordinatesConnection(
            VisionToolBase tool, List<ConnectionInfo> connections, Dictionary<string, VisionResult> resultMap,
            Dictionary<string, VisionToolBase> toolById, out string failureReason)
        {
            failureReason = string.Empty;

            var coordConnections = connections
                .Where(c => c.TargetId == tool.Id && c.Type == VsConnectionType.Coordinates)
                .ToList();

            tool.IsFixtureTransformActive = true;
            try
            {
                foreach (var conn in coordConnections)
                {
                    // 소스가 아직 안 돌았거나 비활성이면 종전처럼 통과 — 고정 ROI 운용이다.
                    if (!resultMap.TryGetValue(conn.SourceId, out var sourceResult) || sourceResult.Data == null)
                        continue;

                    var sourceName = toolById.TryGetValue(conn.SourceId, out var src) ? src.Name : conn.SourceId;

                    if (!sourceResult.Success)
                    {
                        failureReason = ToolSourceInjector.FixtureSourceFailedMessage(tool.Name, sourceName);
                        return false;
                    }

                    if (!ToolSourceInjector.ApplyFixtureTransform(tool, sourceResult.Data))
                    {
                        failureReason = ToolSourceInjector.FixtureNoCoordinatesMessage(tool.Name, sourceName);
                        return false;
                    }
                }
            }
            finally
            {
                tool.IsFixtureTransformActive = false;
            }

            return true;
        }

        #endregion

        #region Topological Sort

        private static List<VisionToolBase> TopologicalSort(
            List<VisionToolBase> tools, List<ConnectionInfo> connections)
        {
            var toolById = tools.ToDictionary(t => t.Id);
            var dependents = new Dictionary<string, List<string>>();
            var inDegree = new Dictionary<string, int>();

            foreach (var t in tools)
            {
                dependents[t.Id] = new List<string>();
                inDegree[t.Id] = 0;
            }

            foreach (var conn in connections)
            {
                if (toolById.ContainsKey(conn.SourceId) && toolById.ContainsKey(conn.TargetId))
                {
                    dependents[conn.SourceId].Add(conn.TargetId);
                    inDegree[conn.TargetId]++;
                }
            }

            var queue = new Queue<string>();
            foreach (var t in tools)
                if (inDegree[t.Id] == 0)
                    queue.Enqueue(t.Id);

            var sorted = new List<VisionToolBase>();
            while (queue.Count > 0)
            {
                string id = queue.Dequeue();
                sorted.Add(toolById[id]);
                foreach (var depId in dependents[id])
                {
                    inDegree[depId]--;
                    if (inDegree[depId] == 0)
                        queue.Enqueue(depId);
                }
            }

            if (sorted.Count < tools.Count)
            {
                var sortedIds = new HashSet<string>(sorted.Select(t => t.Id));
                foreach (var t in tools)
                    if (!sortedIds.Contains(t.Id))
                        sorted.Add(t);
            }

            return sorted;
        }

        #endregion

    }
}

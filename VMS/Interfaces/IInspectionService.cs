using OpenCvSharp;
using System.Collections.Generic;
using System.Threading.Tasks;
using VMS.Models;

namespace VMS.Interfaces
{
    public class StepInspectionResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public Mat? OverlayImage { get; set; }
        public double ExecutionTimeMs { get; set; }
        /// <summary>이 검사의 상관 키 — 결과 업로드와 이미지 업로드가 공유(Web 매칭용).</summary>
        public string? CorrelationKey { get; set; }
        /// <summary>
        /// 이 스텝을 판정한 딥러닝 모델의 식별자 (<c>DlModelIdentity</c> — 레지스트리 버전이면 <c>mv:{32자}</c>). 모델 도구가 없으면 null.
        /// 검사 이력에 싣는 것과 같은 값이다. MLOps 로 올리는 사진에도 함께 실어, 그 사진을 사람이 라벨링했을 때
        /// "이 판정을 어느 모델 버전이 했는가" 로 나눠 볼 수 있게 한다.
        /// </summary>
        public string? DlModelVersion { get; set; }
        public List<ToolInspectionResult> ToolResults { get; set; } = new();
    }

    public class ToolInspectionResult
    {
        public string ToolName { get; set; } = string.Empty;
        public string ToolType { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public double ExecutionTimeMs { get; set; }
        public Dictionary<string, object> Data { get; set; } = new();

        // PLC result output mappings (1:N)
        public List<Models.PlcResultMapping> PlcMappings { get; set; } = new();
    }

    public interface IInspectionService
    {
        /// <param name="pointCloud">
        /// 3D 카메라 점군 (없으면 null). 스텝에 3D 도구가 있으면 이 점군으로 3D 실행 환경을 세운다 —
        /// 엔진이 스텝마다 복제해 쓰므로 호출자가 소유·해제한다.
        /// </param>
        /// <param name="recordOutcome">
        /// false 면 판정만 돌려주고 검사 이력(Recent Inspections · 로컬 이력) · 사이클 누적 · Web 결과 업로드를
        /// 하지 않는다 — 작업자의 수동 [Inspect] 처럼 생산 기록이 아닌 검사용.
        /// </param>
        Task<StepInspectionResult> ExecuteStepAsync(InspectionStep step, Mat inputImage,
            VMS.Camera.Models.PointCloudData? pointCloud = null, bool recordOutcome = true);

        /// <summary>
        /// 현재 레시피를 실행 엔진에 알린다 (레시피 전환 시마다 호출).
        /// 스텝 밖에 있는 실행 컨텍스트 — 지금은 캘리브레이션 — 를 공급하는 용도.
        /// 이게 없으면 mm 판정 도구가 "변환 불가"로 무조건 NG 가 된다.
        /// </summary>
        void SetRecipeContext(Recipe? recipe);

        /// <summary>
        /// 레시피 변경 시 캐싱된 도구 인스턴스를 초기화
        /// </summary>
        void ClearCache();
    }
}

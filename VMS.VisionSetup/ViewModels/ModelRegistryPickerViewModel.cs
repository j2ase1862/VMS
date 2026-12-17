using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VMS.Core.DeepLearning;
using VMS.Core.Services;

namespace VMS.VisionSetup.ViewModels
{
    /// <summary>레지스트리 모델 계열 한 줄 (목록 표시용)</summary>
    public sealed class RegistryModelRow
    {
        public RegistryModelRow(RegistryModel model) { Model = model; }
        public RegistryModel Model { get; }
        public string Name => Model.Name;
        public string Summary
        {
            get
            {
                var classes = Model.Classes.Length == 0
                    ? "클래스 없음"
                    : string.Join(", ", Model.Classes.Take(4)) + (Model.Classes.Length > 4 ? " …" : "");
                return $"{Model.TaskType} · {classes}";
            }
        }
    }

    /// <summary>모델 한 계열의 버전 한 줄</summary>
    public sealed class RegistryVersionRow
    {
        public RegistryVersionRow(RegistryModelVersion version) { Version = version; }
        public RegistryModelVersion Version { get; }
        public string Summary =>
            $"v{Version.Number} · {StageText(Version.Stage)}{(Deployable ? "" : " (라인에 못 내림)")} · " +
            $"{Version.SizeBytes / 1024 / 1024}MB · {Version.CreatedAt.ToLocalTime():yyyy-MM-dd}";

        /// <summary>
        /// 레지스트리가 라인에 내주는 단계인가 — 스테이징·운영뿐이다. 후보·폐기 버전을 번호로 고정해도
        /// 서버가 409 <c>NotDeployable</c> 로 거절하므로, 고르는 자리에서 먼저 알려 준다.
        /// </summary>
        public bool Deployable => Version.Stage?.ToLowerInvariant() is "production" or "staging";

        public static string StageText(string? stage) => stage?.ToLowerInvariant() switch
        {
            "production" => "운영",
            "staging" => "테스트",
            "candidate" => "후보",
            "retired" => "폐기",
            _ => stage ?? "",
        };
    }

    /// <summary>단계 선택 콤보 항목</summary>
    public sealed record RegistryStageOption(string Tag, string Label);

    /// <summary>
    /// MLOps 모델 레지스트리에서 참조(<c>model://…</c>)를 고르는 창의 ViewModel.
    /// HTTP 조회는 생성자로 받은 델리게이트가 하므로 화면 코드(code-behind)에는 로직이 없고,
    /// 테스트는 가짜 델리게이트로 목록·미리보기·확정 조건을 검증한다.
    /// </summary>
    public partial class ModelRegistryPickerViewModel : ObservableObject
    {
        public delegate Task<IReadOnlyList<RegistryModel>> ListModelsFunc(string? taskType, CancellationToken ct);
        public delegate Task<IReadOnlyList<RegistryModelVersion>> ListVersionsFunc(Guid modelId, CancellationToken ct);

        private readonly ListModelsFunc _listModels;
        private readonly ListVersionsFunc _listVersions;
        private readonly string? _taskType;

        public ModelRegistryPickerViewModel(ListModelsFunc listModels, ListVersionsFunc listVersions, string? taskType)
        {
            _listModels = listModels ?? throw new ArgumentNullException(nameof(listModels));
            _listVersions = listVersions ?? throw new ArgumentNullException(nameof(listVersions));
            _taskType = taskType;
            SelectedStage = Stages[0].Tag;
        }

        /// <summary>실제 레지스트리 클라이언트로 동작하는 인스턴스 — 호출마다 클라이언트를 만들고 닫는다.</summary>
        public static ModelRegistryPickerViewModel ForClient(Func<ModelRegistryClient> clientFactory, string? taskType)
        {
            if (clientFactory is null) throw new ArgumentNullException(nameof(clientFactory));
            return new ModelRegistryPickerViewModel(
                async (type, ct) => { using var c = clientFactory(); return await c.ListModelsAsync(type, ct).ConfigureAwait(false); },
                async (id, ct) => { using var c = clientFactory(); return await c.ListVersionsAsync(id, ct).ConfigureAwait(false); },
                taskType);
        }

        public ObservableCollection<RegistryModelRow> Models { get; } = new();
        public ObservableCollection<RegistryVersionRow> Versions { get; } = new();

        /// <summary>
        /// 따라갈 수 있는 단계. 후보(candidate)는 없다 — 학습이 끝나면 사람 없이 생기는 단계라, 그것을 따라가면
        /// 아무도 승격하지 않은 모델이 라인에 실린다. 레지스트리도 라인에는 스테이징·운영 버전만 내준다.
        /// </summary>
        public IReadOnlyList<RegistryStageOption> Stages { get; } = new[]
        {
            new RegistryStageOption("production", "production (운영)"),
            new RegistryStageOption("staging", "staging (테스트 라인)"),
        };

        [ObservableProperty] private RegistryModelRow? _selectedModel;
        [ObservableProperty] private RegistryVersionRow? _selectedVersion;
        [ObservableProperty] private string _selectedStage = "production";
        [ObservableProperty] private bool _pinVersion;
        [ObservableProperty] private string _status = string.Empty;
        [ObservableProperty] private bool _isBusy;

        /// <summary>"지금 운영 중인 버전" 라디오 — PinVersion 의 반대. 두 라디오를 한 값에 묶기 위한 것.</summary>
        public bool UseStage
        {
            get => !PinVersion;
            set { if (PinVersion == value) PinVersion = !value; }
        }

        /// <summary>[선택] 을 누르면 저장될 참조 문자열. 조건이 안 맞으면 null.</summary>
        public string? SelectedReference { get; private set; }

        public string PreviewText => SelectedReference ?? "—";

        /// <summary>창을 닫아 달라는 요청 (true = 선택 확정, false = 취소)</summary>
        public event EventHandler<bool>? CloseRequested;

        /// <summary>
        /// [선택] 때 고른 참조의 모델 파일을 미리 받아 두는 함수 (null 이면 받지 않고 닫는다).
        /// 받아 두지 않으면 고른 직후 실행이 "아직 내려받지 못했습니다" 로 실패한다 — 종전에는
        /// 레시피를 저장하고 다시 열어야 받아 왔다 (VS-33).
        /// </summary>
        public Func<string, CancellationToken, Task>? PrepareReference { get; set; }

        /// <summary>테스트가 버전 목록 로드 완료를 기다릴 때 쓴다.</summary>
        public Task? PendingVersionsLoad { get; private set; }

        [RelayCommand]
        private async Task LoadModelsAsync(CancellationToken ct)
        {
            IsBusy = true;
            Status = "레지스트리에서 모델 목록을 받는 중…";
            try
            {
                var models = await _listModels(_taskType, ct);
                Models.Clear();
                foreach (var m in models) Models.Add(new RegistryModelRow(m));
                Status = Models.Count == 0 ? "등록된 모델이 없습니다." : $"모델 {Models.Count}개";
                if (Models.Count > 0) SelectedModel = Models[0];
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Status = ex.Message;
            }
            finally { IsBusy = false; }
        }

        partial void OnSelectedModelChanged(RegistryModelRow? value)
        {
            Versions.Clear();
            SelectedVersion = null;
            Refresh();
            if (value is null) return;
            PendingVersionsLoad = LoadVersionsAsync(value);
        }

        private async Task LoadVersionsAsync(RegistryModelRow row)
        {
            try
            {
                var versions = await _listVersions(row.Model.Id, CancellationToken.None);
                if (!ReferenceEquals(SelectedModel, row)) return; // 그 사이 다른 모델을 골랐다
                Versions.Clear();
                foreach (var v in versions.OrderByDescending(v => v.Number)) Versions.Add(new RegistryVersionRow(v));
            }
            catch (Exception ex)
            {
                Status = ex.Message;
            }
            Refresh();
        }

        partial void OnSelectedVersionChanged(RegistryVersionRow? value) => Refresh();
        partial void OnSelectedStageChanged(string value) => Refresh();
        partial void OnPinVersionChanged(bool value)
        {
            OnPropertyChanged(nameof(UseStage));
            Refresh();
        }

        private void Refresh()
        {
            SelectedReference = BuildReference();
            OnPropertyChanged(nameof(SelectedReference));
            OnPropertyChanged(nameof(PreviewText));
            ConfirmCommand.NotifyCanExecuteChanged();
            ShowWhyBlocked();
        }

        // 고정할 수 없는 버전을 골랐을 때 띄운 안내. 다른 것을 고르면 그 안내만 걷어 낸다 (목록·오류 메시지는 건드리지 않는다).
        private string? _blockedStatus;

        private void ShowWhyBlocked()
        {
            var blocked = PinVersion && SelectedVersion is { Deployable: false } v
                ? $"v{v.Version.Number} 은 {RegistryVersionRow.StageText(v.Version.Stage)} 단계라 라인에 내려가지 않습니다 — MLOps 에서 스테이징으로 올린 뒤 고르세요."
                : null;
            if (blocked is not null) Status = blocked;
            else if (_blockedStatus is not null && Status == _blockedStatus)
                Status = Models.Count == 0 ? string.Empty : $"모델 {Models.Count}개";
            _blockedStatus = blocked;
        }

        private string? BuildReference()
        {
            if (SelectedModel is null) return null;
            if (PinVersion)
            {
                // 후보·폐기 버전은 고정해도 서버가 내주지 않는다 — [선택] 을 눌러 내려받기에서 막히게 두지 않는다
                return SelectedVersion is not { Deployable: true }
                    ? null
                    : ModelReference.ForVersion(SelectedModel.Model.Id, SelectedVersion.Version.Number).ToString();
            }
            var stage = string.IsNullOrWhiteSpace(SelectedStage) ? "production" : SelectedStage;
            return ModelReference.ForStage(SelectedModel.Model.Id, stage).ToString();
        }

        private bool CanConfirm() => SelectedReference is not null;

        [RelayCommand(CanExecute = nameof(CanConfirm))]
        private async Task ConfirmAsync(CancellationToken ct)
        {
            var reference = SelectedReference;
            if (reference is null) return;

            if (PrepareReference is not null)
            {
                IsBusy = true;
                Status = "선택한 모델을 내려받는 중…";
                try
                {
                    await PrepareReference(reference, ct);
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex)
                {
                    // 창은 열어 둔다 — 다시 [선택] 하거나 [취소] 할 수 있게
                    Status = $"모델을 내려받지 못했습니다: {ex.Message}";
                    return;
                }
                finally { IsBusy = false; }
            }

            CloseRequested?.Invoke(this, true);
        }

        [RelayCommand]
        private void Cancel() => CloseRequested?.Invoke(this, false);
    }
}

using VMS.Core;
using VMS.AppSetup.Interfaces;
using VMS.AppSetup.Models;
using VMS.AppSetup.Services;
using VMS.Core.Security.Licensing;
using VMS.Core.Services;
using VMS.Camera.Models;
using VMS.PLC.Models;
using EulerConvention = VMS.Camera.Models.EulerConvention;
using RobotProtocolMode = VMS.Camera.Models.RobotProtocolMode;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace VMS.AppSetup.ViewModels
{
    public partial class SetupViewModel : ObservableObject
    {
        // Phase 2b — Page 6 (IO 보드) 추가로 5 → 6
        // Page 7 (보안 모드) 추가로 6 → 7 — RELEASE VMS 의 RequireExplicit 부팅 정책 대응
        private const int TotalPages = 7;
        private const int PlcPage = 4;   // PLC 연동 확장 옵션이 없으면 건너뛴다
        private const int RobotPage = 5; // 로봇 확장 옵션이 없으면 건너뛴다

        private readonly IConfigurationService _configService;
        private readonly IDialogService _dialogService;
        private readonly Action _shutdownAction;
        // null 허용: 테스트/캡처 경로에서 미주입 시 카드는 "미설치" 상태로만 동작
        private readonly IWebServerSetupService? _webServerSetup;
        // null 허용: 미주입 시 라이선스 카드는 "확인 불가" 상태로만 동작
        private readonly ILicenseSetupService? _licenseSetup;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(DisplayStepNumber))]
        private int _currentPage = 1;

        // 머리글 "Step N of M" — PLC · 로봇 단계를 건너뛰는 라이선스에서는 번호를 당겨 빈 번호가 보이지 않게 한다
        public int DisplayStepNumber => CurrentPage - SkippedPagesBefore(CurrentPage);
        public int DisplayStepTotal => TotalPages - SkippedPagesBefore(TotalPages + 1);

        private bool IsPageSkipped(int page) =>
            (page == PlcPage && !IsPlcOptionEnabled) || (page == RobotPage && !IsRobotOptionEnabled);

        private int SkippedPagesBefore(int page) => Enumerable.Range(1, page - 1).Count(IsPageSkipped);

        [ObservableProperty]
        private string _pageTitle = "Welcome";

        [ObservableProperty]
        private string _pageDescription = string.Empty;

        // Page 2: Application Settings
        [ObservableProperty]
        private string _applicationName = ProductInfo.Name;

        /// <summary>환영 화면의 제품명 · 버전 (예: BODA VMS v1.48.0).</summary>
        public string ProductDisplayName => ProductInfo.DisplayName;

        [ObservableProperty]
        private string _systemIpAddress = "192.168.0.1";

        // Page 2: Web Server Integration
        [ObservableProperty]
        private int _clientIndex = 1;

        [ObservableProperty]
        private string _webServerUrl = "http://localhost:5292";

        // ── 단독(Standalone) 모드 — Web 서버 미사용 ──
        // 체크 시 webServerUrl 을 빈 값으로 저장한다 (빈 URL = VMS/VisionSetup 이 웹
        // 연동 서비스를 만들지 않는 규약). 해제 시 마지막 입력 URL(비면 기본값) 복원.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebFieldsEnabled))]
        private bool _isStandaloneMode;

        public bool IsWebFieldsEnabled => !IsStandaloneMode;

        // ── 생산 관리 — Web 연동 라인에서 작업자 로그인 · 작업지시를 운전 조건으로 요구할지 (둘 다 기본 켬) ──
        // WO 목록은 작업자 로그인으로 조회하므로 로그인을 끄면 WO 필수도 끈다.
        [ObservableProperty]
        private bool _requireOperatorLogin = true;

        [ObservableProperty]
        private bool _requireWorkOrder = true;

        partial void OnRequireOperatorLoginChanged(bool value)
        {
            if (!value) RequireWorkOrder = false;
        }

        [ObservableProperty]
        private string _visionServerUrl = "http://localhost:5000";

        // GS 인증: Web 서버 X-API-Key (BODA.VMS.Web PR #10). 빈 값이면 헤더 미송신.
        [ObservableProperty]
        private string _clientApiKey = string.Empty;

        // MLOps 모델 레지스트리 주소·라인 토큰 (Phase 1 §6). 고급 설정 안에 둔다 — 레지스트리를 쓰는 현장만 채운다.
        [ObservableProperty]
        private string _mlopsServerUrl = string.Empty;

        [ObservableProperty]
        private string _mlopsLineToken = string.Empty;

        // "고급 설정" 접이식 노출 — 일반 현장은 API Key 를 비워 두므로 기본은 접힘.
        // 저장된 키가 있으면 LoadConfiguration 이 펼쳐서 기존 값을 바로 확인할 수 있게 한다.
        [ObservableProperty]
        private bool _isAdvancedWebSettingsVisible;

        // SSO Migration Plan §2.2 (SSO PR4 모델 + PR5 UI):
        // Web SSO 활성 여부. true 면 LoginViewModel 이 Admin/Manager 인증을 Web 으로 위임.
        [ObservableProperty]
        private bool _webSsoEnabled;

        // C3 (Option C, 2026-06-04): 두 PasswordBox 와 짝 — code-behind 가 Save 직전 set 후
        // SaveConfiguration 이 UserService.SeedInitialAdmin / SetLocalFallbackPassword 호출.
        // ViewModel 자체에 평문 보관 시간을 최소화 (Save 후 빈 문자열로 즉시 폐기).
        public string InitialAdminPassword { get; set; } = string.Empty;
        public string LocalFallbackAdminPassword { get; set; } = string.Empty;

        // SSO 활성 시 admin 로그인은 Web 계정으로 위임되어 로컬 admin 비밀번호가 사용되지
        // 않음 — View 가 입력란을 비활성화하지만, VM 쪽 평문도 즉시 폐기 (이중 방어).
        partial void OnWebSsoEnabledChanged(bool value)
        {
            if (value) InitialAdminPassword = string.Empty;
        }

        // ── Page 2: Web 서버 초기 구성 (MSI 동봉 로컬 서버) ──
        // MSI 는 파일 + 서비스(demand, 미시작)만 깔고, admin 시드·Jwt:Key 생성·서비스
        // 기동은 이 카드가 담당 (msi_build_guide §13). 원격 Web 구성이면 카드는 안내만 표시.

        [ObservableProperty]
        private bool _isWebServerInstalled;

        [ObservableProperty]
        private bool _isWebServerConfigured;

        [ObservableProperty]
        private string _webServerServiceStatus = string.Empty;

        // 상태 3(구성 완료) 카드의 [서비스 시작] 버튼 노출 제어 — Running 이면 숨김
        [ObservableProperty]
        private bool _isWebServerServiceRunning;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfigureWebServerCommand))]
        private bool _isConfiguringWebServer;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(StartWebServerCommand))]
        private bool _isStartingWebServer;

        // PasswordBox 짝 (code-behind 가 PasswordChanged 로 전달) — 구성 직후 즉시 폐기
        public string WebServerAdminPassword { get; set; } = string.Empty;
        public string WebServerAdminPasswordConfirm { get; set; } = string.Empty;

        [RelayCommand]
        private void RefreshWebServerStatus()
        {
            var status = _webServerSetup?.GetStatus();
            IsWebServerInstalled = status != null && status.State != WebServerInstallState.NotInstalled;
            IsWebServerConfigured = status?.State == WebServerInstallState.Configured;
            IsWebServerServiceRunning = status?.ServiceStatus == "Running";
            WebServerServiceStatus = status?.ServiceStatus switch
            {
                null when IsWebServerInstalled => "서비스 미등록 — MSI 재설치(복구)가 필요합니다.",
                null => string.Empty,
                "Running" => "서비스 실행 중 (Running)",
                var s => $"서비스 상태: {s} — 아래 [서비스 시작]으로 시작할 수 있습니다.",
            };
        }

        private bool CanConfigureWebServer() => !IsConfiguringWebServer;

        [RelayCommand(CanExecute = nameof(CanConfigureWebServer))]
        private async Task ConfigureWebServerAsync()
        {
            if (_webServerSetup == null) return;

            if (!VMS.Core.Security.PasswordPolicy.IsComplexEnough(WebServerAdminPassword))
            {
                _dialogService.ShowError("Web admin " + VMS.Core.Security.PasswordPolicy.Rule,
                    "Web 서버 초기 구성");
                return;
            }
            if (WebServerAdminPassword != WebServerAdminPasswordConfirm)
            {
                _dialogService.ShowError("비밀번호와 확인 입력이 일치하지 않습니다.", "Web 서버 초기 구성");
                return;
            }

            IsConfiguringWebServer = true;
            try
            {
                var result = await _webServerSetup.ConfigureAsync(WebServerAdminPassword);
                if (!result.Success)
                {
                    _dialogService.ShowError($"구성을 적용하지 못했습니다.\n\n{result.Error}",
                        "Web 서버 초기 구성");
                    return;
                }

                WebServerAdminPassword = string.Empty;
                WebServerAdminPasswordConfirm = string.Empty;

                var healthy = await _webServerSetup.SmokeTestAsync();
                RefreshWebServerStatus();
                if (healthy)
                {
                    _dialogService.ShowInformation(
                        "Web 서버 구성 완료 — 서비스가 시작되었고 /health 응답을 확인했습니다.\n" +
                        "admin 비밀번호는 첫 로그인 후 Web 관리 화면에서 변경할 수 있습니다.",
                        "Web 서버 초기 구성");
                }
                else
                {
                    _dialogService.ShowError(
                        "구성은 적용됐지만 서비스가 응답하지 않습니다.\n" +
                        "이벤트 뷰어 → Windows 로그 → Application 에서 '.NET Runtime' 소스를 확인하세요.",
                        "Web 서버 초기 구성");
                }
            }
            finally
            {
                IsConfiguringWebServer = false;
            }
        }

        private bool CanStartWebServer() => !IsStartingWebServer;

        // 현장 사례(2026-08-10): 마이그레이션(§13.4)으로 설정 파일만 이어받았거나 구성 후
        // 서비스가 내려간 PC — 카드가 "구성 완료 + Stopped" 로 남는다. 수동 sc 명령 없이
        // 카드에서 바로 시작 (auto 전환 포함, UAC 승인 필요).
        [RelayCommand(CanExecute = nameof(CanStartWebServer))]
        private async Task StartWebServerAsync()
        {
            if (_webServerSetup == null) return;

            IsStartingWebServer = true;
            try
            {
                var result = await _webServerSetup.StartServiceAsync();
                if (!result.Success)
                {
                    RefreshWebServerStatus();
                    _dialogService.ShowError($"서비스를 시작하지 못했습니다.\n\n{result.Error}",
                        "Web 서버 서비스 시작");
                    return;
                }

                var healthy = await _webServerSetup.SmokeTestAsync();
                RefreshWebServerStatus();
                if (healthy)
                {
                    _dialogService.ShowInformation(
                        "서비스가 시작되었고 /health 응답을 확인했습니다.\n" +
                        $"브라우저에서 http://localhost:{WebServerSetupService.Port} 로 접속할 수 있습니다.",
                        "Web 서버 서비스 시작");
                }
                else
                {
                    _dialogService.ShowError(
                        "서비스는 시작됐지만 응답하지 않습니다.\n" +
                        "이벤트 뷰어 → Windows 로그 → Application 에서 '.NET Runtime' 소스를 확인하세요.",
                        "Web 서버 서비스 시작");
                }
            }
            finally
            {
                IsStartingWebServer = false;
            }
        }

        // ── Page 7: SW 라이선스 활성화 (docs/design/license-spec.md §6) ──
        // 지문 코드를 본사에 전달해 발급받은 license.lic 를 USB 로 반입 → 여기서 가져오기.
        // 전환기 호환 모드: 미설치여도 VMS 는 경고만 하고 동작한다 (spec §9).

        [ObservableProperty]
        private string _machineFingerprintCode = string.Empty;

        [ObservableProperty]
        private string _licenseStatusText = string.Empty;

        // 상태색 트리거용: "Ok"(초록) / "Warn"(노랑) / "Error"(빨강)
        [ObservableProperty]
        private string _licenseStatusLevel = "Warn";

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ImportLicenseCommand))]
        private bool _isImportingLicense;

        // 확장 옵션 — 라이선스가 options 를 지정한 경우에만 끈다 (없음 · 옛 발급분 = 전부 켬).
        // 꺼진 옵션의 설정 화면은 숨기되, 이미 저장된 설정값은 건드리지 않는다.
        [ObservableProperty]
        private string _licenseOptionsText = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CameraManufacturers), nameof(CameraTypes))]
        private bool _isCamera3DOptionEnabled = true;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(DisplayStepNumber), nameof(DisplayStepTotal))]
        private bool _isRobotOptionEnabled = true;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AdvancedWebSettingsHeader))]
        private bool _isMLOpsOptionEnabled = true;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(DisplayStepNumber), nameof(DisplayStepTotal))]
        private bool _isPlcOptionEnabled = true;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CameraTypes))]
        private bool _isLineScanOptionEnabled = true;

        // 시작 화면 목록 · IO 보드 단계 설명이 켜진 옵션을 따라가도록 다시 쓴다
        partial void OnIsRobotOptionEnabledChanged(bool value) => UpdatePageInfo();
        partial void OnIsPlcOptionEnabledChanged(bool value) => UpdatePageInfo();

        public string AdvancedWebSettingsHeader => IsMLOpsOptionEnabled
            ? "고급 설정 — Web Client API Key · MLOps 모델 레지스트리 (해당 현장만)"
            : "고급 설정 — Web Client API Key (해당 현장만)";

        private void ApplyLicenseOptions(LicenseOptions options)
        {
            LicenseOptionsText = options.Describe();
            IsCamera3DOptionEnabled = options.Camera3D;
            IsRobotOptionEnabled = options.Robot;
            IsMLOpsOptionEnabled = options.MLOps;
            IsPlcOptionEnabled = options.Plc;
            IsLineScanOptionEnabled = options.LineScan;
        }

        [RelayCommand]
        private void RefreshLicenseStatus()
        {
            if (_licenseSetup == null)
            {
                LicenseStatusText = "확인 불가 (라이선스 서비스 미주입)";
                LicenseStatusLevel = "Warn";
                ApplyLicenseOptions(LicenseOptions.AllEnabled);
                return;
            }

            MachineFingerprintCode = _licenseSetup.GetMachineFingerprint();
            var eval = _licenseSetup.GetStatus();
            ApplyLicenseOptions(LicenseOptions.From(eval));
            LicenseStatusText = $"{StatusLabel(eval.Status)} — {eval.Message}";
            LicenseStatusLevel = eval.Status switch
            {
                LicenseStatus.Valid => "Ok",
                LicenseStatus.Invalid or LicenseStatus.FingerprintMismatch or LicenseStatus.Expired => "Error",
                _ => "Warn",  // Missing / 만료 임박 / 유예 / 유지보수 만료
            };
        }

        private static string StatusLabel(LicenseStatus status) => status switch
        {
            LicenseStatus.Valid => "정상",
            LicenseStatus.Missing => "미설치",
            LicenseStatus.Invalid => "유효하지 않음",
            LicenseStatus.FingerprintMismatch => "지문 불일치",
            LicenseStatus.Expiring => "만료 임박",
            LicenseStatus.ExpiredGrace => "만료 (유예 중)",
            LicenseStatus.Expired => "만료",
            LicenseStatus.MaintenanceExpiring => "유지보수 만료 임박",
            LicenseStatus.MaintenanceExpired => "유지보수 만료",
            _ => status.ToString(),
        };

        [RelayCommand]
        private void CopyFingerprint()
        {
            if (string.IsNullOrEmpty(MachineFingerprintCode)) return;
            try
            {
                System.Windows.Clipboard.SetText(MachineFingerprintCode);
            }
            catch (Exception)
            {
                // 클립보드 점유 충돌 (다른 앱이 잠근 경우) — 코드는 화면에 보이므로 무해
            }
        }

        private bool CanImportLicense() => !IsImportingLicense;

        [RelayCommand(CanExecute = nameof(CanImportLicense))]
        private async Task ImportLicenseAsync()
        {
            if (_licenseSetup == null) return;

            var path = _dialogService.ShowOpenFileDialog(
                "라이선스 파일 선택", "라이선스 파일 (*.lic)|*.lic|모든 파일 (*.*)|*.*");
            if (path == null) return;

            var eval = _licenseSetup.ValidateCandidate(path);
            if (eval.Status == LicenseStatus.Invalid)
            {
                _dialogService.ShowError($"라이선스 파일이 유효하지 않습니다.\n\n{eval.Message}", "라이선스 설치");
                return;
            }
            if (eval.Status == LicenseStatus.FingerprintMismatch)
            {
                _dialogService.ShowError(
                    $"이 PC 용으로 발급된 라이선스가 아닙니다.\n\n{eval.Message}\n\n" +
                    $"본사에 이 PC 의 지문 코드를 전달해 재발급을 요청하세요:\n{MachineFingerprintCode}",
                    "라이선스 설치");
                return;
            }

            IsImportingLicense = true;
            try
            {
                var result = await _licenseSetup.ImportAsync(path);
                RefreshLicenseStatus();
                if (!result.Success)
                {
                    _dialogService.ShowError($"라이선스를 설치하지 못했습니다.\n\n{result.Error}", "라이선스 설치");
                    return;
                }

                var caution = eval.NeedsAttention ? $"\n\n⚠ 상태 확인 필요: {eval.Message}" : string.Empty;
                _dialogService.ShowInformation($"라이선스 설치 완료.\n\n{eval.Message}{caution}", "라이선스 설치");
            }
            finally
            {
                IsImportingLicense = false;
            }
        }

        // Page 7: Security Mode — system_config.json:securityMode 로 저장.
        // 기본 Production: 현장 PC 에서 미선택 저장 시에도 RELEASE VMS 가 부팅 가능 + 보안 다운그레이드 없음.
        [ObservableProperty]
        private SecurityMode _securityMode = SecurityMode.Production;

        // Page 3: Camera Settings
        [ObservableProperty]
        private CameraMode _cameraMode = CameraMode.Virtual;

        [ObservableProperty]
        private ObservableCollection<CameraConfiguration> _cameras = new();

        [ObservableProperty]
        private int _virtualCameraCount = 1;

        // Page 4: PLC Settings — Vendor & Communication
        [ObservableProperty]
        private PlcVendor _selectedPlcVendor = PlcVendor.None;

        // VO-06 · VO-07: Communication Type · 시리얼 항목 · Polling Interval · Heartbeat · Write Mode 는
        // PLC 연결 코드(VMS.PLC — 제조사별 TCP 연결)가 읽지 않아 화면에서 뺐다. 이미 저장된 값은
        // 읽고 그대로 다시 저장만 한다(기존 설정 파일 보존). 연결은 늘 이더넷(IP · 포트).
        [ObservableProperty]
        private PlcCommunicationType _selectedCommunicationType = PlcCommunicationType.Ethernet;

        [ObservableProperty]
        private string _plcIpAddress = "192.168.0.100";

        [ObservableProperty]
        private int _plcPort = 502;

        // Page 4: Modbus
        [ObservableProperty]
        private byte _modbusUnitId = 255;

        // Page 4: Serial
        [ObservableProperty]
        private string _serialPortName = "COM1";

        [ObservableProperty]
        private int _baudRate = 115200;

        [ObservableProperty]
        private int _dataBits = 8;

        [ObservableProperty]
        private PlcSerialParity _parity = PlcSerialParity.None;

        [ObservableProperty]
        private PlcSerialStopBits _stopBits = PlcSerialStopBits.One;

        // Page 4: Performance & Stability
        [ObservableProperty]
        private int _pollingIntervalMs = 20;

        [ObservableProperty]
        private bool _useHeartbeat;

        [ObservableProperty]
        private string _heartbeatAddress = string.Empty;

        [ObservableProperty]
        private bool _autoReconnect = true;

        // Page 4: Data Synchronization
        [ObservableProperty]
        private PlcWriteMode _writeMode = PlcWriteMode.Handshake;

        [ObservableProperty]
        private PlcEndianMode _endianMode = PlcEndianMode.LittleEndian;

        // Page 5: Robot Settings
        [ObservableProperty]
        private bool _isRobotEnabled;

        [ObservableProperty]
        private RobotVendor _selectedRobotVendor = RobotVendor.None;

        [ObservableProperty]
        private string _robotIpAddress = "192.168.0.200";

        [ObservableProperty]
        private int _robotPort = 30003;

        [ObservableProperty]
        private EulerConvention _selectedEulerConvention = EulerConvention.UR_RotationVector;

        [ObservableProperty]
        private RobotProtocolMode _selectedRobotProtocolMode = RobotProtocolMode.VendorNative;

        [ObservableProperty]
        private byte _robotModbusUnitId = 1;

        [ObservableProperty]
        private ushort _robotModbusPoseRegister = 270;

        // Dynamic visibility
        public bool IsModbusVendor => SelectedPlcVendor == PlcVendor.Modbus;
        public bool IsRobotVendorSelected => SelectedRobotVendor != RobotVendor.None;
        public bool IsRobotModbusMode => SelectedRobotProtocolMode == RobotProtocolMode.ModbusTcp;
        public bool ShowRobotModbusOption => SelectedRobotVendor == RobotVendor.Doosan;

        // Navigation
        [ObservableProperty]
        private bool _canGoBack;

        [ObservableProperty]
        private bool _canGoNext = true;

        [ObservableProperty]
        private bool _isLastPage;

        [ObservableProperty]
        private string _nextButtonText = "Next";

        // Enum values for binding
        // 3D 카메라 확장 옵션이 없으면 3D 종류 · Mech-Mind 를 고를 수 없게 한다 (이미 저장된 항목은 보존)
        public Array CameraManufacturers => IsCamera3DOptionEnabled
            ? Enum.GetValues(typeof(CameraManufacturer))
            : Enum.GetValues<CameraManufacturer>().Where(m => m != CameraManufacturer.Mech_Mind).ToArray();
        public Array CameraTypes => Enum.GetValues<CameraType>()
            .Where(t => IsCamera3DOptionEnabled || t is not (CameraType.AreaScan3D or CameraType.LineScan3D))
            .Where(t => IsLineScanOptionEnabled || t is not (CameraType.LineScan2D or CameraType.LineScan3D))
            .ToArray();
        public Array TriggerSources => Enum.GetValues(typeof(TriggerSource));
        public Array PlcVendors => Enum.GetValues(typeof(PlcVendor));
        public Array CameraModes => Enum.GetValues(typeof(CameraMode));
        public Array EndianModes => Enum.GetValues(typeof(PlcEndianMode));
        public Array RobotVendors => Enum.GetValues(typeof(RobotVendor));
        public Array EulerConventions => Enum.GetValues(typeof(EulerConvention));
        public Array RobotProtocolModes => Enum.GetValues(typeof(RobotProtocolMode));

        // ── 다중 인스턴스 배지 — 어느 인스턴스를 설정 중인지 헤더에 표시 ──
        // (한 PC 두 라인 운용 시 잘못된 인스턴스에 저장하는 실수 방지)
        public string InstanceName => VMS.Camera.Configuration.AppDataPaths.InstanceName;
        public bool IsNamedInstance => !VMS.Camera.Configuration.AppDataPaths.IsDefaultInstance;

        public SetupViewModel(IConfigurationService configService, IDialogService dialogService, Action shutdownAction,
            IWebServerSetupService? webServerSetup = null, ILicenseSetupService? licenseSetup = null)
        {
            _configService = configService;
            _dialogService = dialogService;
            _shutdownAction = shutdownAction;
            _webServerSetup = webServerSetup;
            _licenseSetup = licenseSetup;

            RefreshLicenseStatus();
            UpdatePageInfo();
            LoadExistingConfiguration();
            RefreshWebServerStatus();
        }

        private void LoadExistingConfiguration()
        {
            var config = _configService.LoadConfiguration();

            // 파싱 실패 무통보 방지 — 기본값으로 뜬 wizard 를 그대로 저장하면 기존 설정이
            // 통째로 덮어써지므로, 실패 사실 + 원인 + 원본 보존 위치를 반드시 알린다.
            if (config == null && _configService.LastLoadError != null)
            {
                _dialogService.ShowError(
                    "기존 설정 파일을 읽지 못해 모든 항목이 기본값으로 시작합니다.\n\n" +
                    $"원인: {_configService.LastLoadError}\n\n" +
                    $"원본 파일 보존 위치:\n{_configService.InvalidBackupPath}\n\n" +
                    "⚠ 이 상태로 저장하면 기존 설정이 기본값으로 덮어써집니다.\n" +
                    "저장 전 각 페이지의 값을 반드시 확인하세요.",
                    "설정 로드 실패");
            }

            if (config != null)
            {
                // 옛 기본값(제품명 변경 전)은 현재 제품명으로 바꿔 저장되게 한다 — 사용자가 바꾼 이름은 그대로
                ApplicationName = ProductInfo.NormalizeApplicationName(config.ApplicationName);
                SystemIpAddress = config.SystemIpAddress;
                ClientIndex = config.ClientIndex;
                // 빈 URL = 단독 모드로 저장된 구성 — 체크박스 상태로 복원하고,
                // 입력란에는 기본값을 남겨 해제 시 바로 재사용할 수 있게 한다.
                IsStandaloneMode = string.IsNullOrWhiteSpace(config.WebServerUrl);
                WebServerUrl = IsStandaloneMode ? WebServerUrl : config.WebServerUrl;
                VisionServerUrl = config.VisionServerUrl;
                ClientApiKey = config.ClientApiKey;
                RequireOperatorLogin = config.RequireOperatorLogin;
                RequireWorkOrder = config.RequireOperatorLogin && config.RequireWorkOrder;
                MlopsServerUrl = config.MlopsServerUrl ?? string.Empty;
                MlopsLineToken = config.MlopsLineToken ?? string.Empty;
                IsAdvancedWebSettingsVisible = !string.IsNullOrWhiteSpace(config.ClientApiKey)
                    || IsMLOpsOptionEnabled && (!string.IsNullOrWhiteSpace(config.MlopsServerUrl)
                                                || !string.IsNullOrWhiteSpace(config.MlopsLineToken));
                WebSsoEnabled = config.WebSso?.Enabled ?? false;
                SecurityMode = config.SecurityMode;
                CameraMode = config.CameraMode;

                // PLC Vendor & Communication
                SelectedPlcVendor = config.PlcVendor;
                SelectedCommunicationType = config.CommunicationType;
                PlcIpAddress = config.PlcIpAddress;
                PlcPort = config.PlcPort;

                // Modbus
                ModbusUnitId = config.ModbusUnitId;

                // Serial
                SerialPortName = config.SerialPortName;
                BaudRate = config.BaudRate;
                DataBits = config.DataBits;
                Parity = config.Parity;
                StopBits = config.StopBits;

                // Performance & Stability
                PollingIntervalMs = config.PollingIntervalMs;
                UseHeartbeat = config.UseHeartbeat;
                HeartbeatAddress = config.HeartbeatAddress;
                AutoReconnect = config.AutoReconnect;

                // Data Synchronization
                WriteMode = config.WriteMode;
                EndianMode = config.EndianMode;

                // Robot — 순서 주의: SelectedRobotVendor / SelectedRobotProtocolMode 의
                // OnChanged 핸들러는 사용자 조작용 자동 매핑이라 포트·EulerConvention·프로토콜을
                // 기본값으로 리셋한다. side-effect 있는 프로퍼티를 먼저 설정하고, 저장값
                // 복원(RobotPort 등)은 반드시 그 뒤에 — 아니면 로드 때마다 저장 포트가 유실됨.
                IsRobotEnabled = config.IsRobotEnabled;
                SelectedRobotVendor = config.RobotVendor;             // 포트/컨벤션/프로토콜 리셋 발화
                SelectedRobotProtocolMode = config.RobotProtocolMode; // 포트 리셋 발화 (Modbus=502 등)
                RobotIpAddress = config.RobotIpAddress;
                RobotPort = config.RobotPort;                         // 저장값이 최종 승자
                SelectedEulerConvention = config.EulerConvention;
                RobotModbusUnitId = config.RobotModbusUnitId;
                RobotModbusPoseRegister = config.RobotModbusPoseRegister;

                foreach (var cam in config.Cameras)
                {
                    Cameras.Add(cam);
                }

                // Phase 2b — IO 보드 로드
                IoBoardItems.Clear();
                foreach (var board in config.IoBoards)
                {
                    IoBoardItems.Add(board);
                }
                if (IoBoardItems.Count > 0)
                    SelectedIoBoard = IoBoardItems[0];
            }
        }

        #region Phase 2b — IO 보드 (Page 6)

        /// <summary>IO 보드 목록 — Page 6 의 리스트와 양방향 바인딩.</summary>
        public ObservableCollection<IoDeviceConfig> IoBoardItems { get; } = new();

        /// <summary>현재 편집 중인 IO 보드 — 폼이 이 객체의 properties 에 직접 바인딩.</summary>
        [ObservableProperty]
        private IoDeviceConfig? _selectedIoBoard;

        /// <summary>Vendor 콤보 옵션 (None / AdLink / Advantech).</summary>
        public Array IoBoardVendorValues => Enum.GetValues(typeof(IoBoardVendor));

        [RelayCommand]
        private void AddIoBoard()
        {
            // 새 보드의 DeviceId 는 충돌 방지를 위해 인덱스 기반 자동 명명.
            int idx = IoBoardItems.Count + 1;
            var board = new IoDeviceConfig
            {
                DeviceId = $"IoBoard_{idx}",
                Vendor = IoBoardVendor.AdLink,
                Model = "PCI-7432",
                BoardId = 0,
                InputChannelCount = 16,
                OutputChannelCount = 16,
                IsEnabled = true,
                Description = string.Empty,
            };
            IoBoardItems.Add(board);
            SelectedIoBoard = board;
        }

        [RelayCommand]
        private void RemoveIoBoard()
        {
            if (SelectedIoBoard is null) return;
            var idx = IoBoardItems.IndexOf(SelectedIoBoard);
            IoBoardItems.Remove(SelectedIoBoard);
            // 다음 항목(또는 직전 항목) 자동 선택 — 폼이 비지 않게.
            SelectedIoBoard = IoBoardItems.Count == 0
                ? null
                : IoBoardItems[Math.Min(idx, IoBoardItems.Count - 1)];
        }

        #endregion

        partial void OnCurrentPageChanged(int value)
        {
            UpdatePageInfo();
        }

        partial void OnCameraModeChanged(CameraMode value)
        {
        }

        partial void OnVirtualCameraCountChanged(int value)
        {
            if (CameraMode == CameraMode.Virtual)
            {
                UpdateVirtualCameras();
            }
        }

        partial void OnSelectedPlcVendorChanged(PlcVendor value)
        {
            OnPropertyChanged(nameof(IsModbusVendor));
        }

        partial void OnSelectedRobotVendorChanged(RobotVendor value)
        {
            OnPropertyChanged(nameof(IsRobotVendorSelected));

            // 제조사별 기본 EulerConvention 및 포트 자동 매핑
            (SelectedEulerConvention, RobotPort) = value switch
            {
                RobotVendor.UR => (EulerConvention.UR_RotationVector, 30003),
                RobotVendor.Doosan => (EulerConvention.Doosan_ZYX, 12345),
                RobotVendor.Jaka => (EulerConvention.Jaka_XYZ, 10001),
                RobotVendor.ABB => (EulerConvention.ABB_Quaternion, 6511),
                RobotVendor.Fanuc => (EulerConvention.Fanuc_WPR, 18735),
                _ => (SelectedEulerConvention, RobotPort)
            };

            // 프로토콜 모드 기본값 리셋 + 설명/옵션 갱신
            SelectedRobotProtocolMode = RobotProtocolMode.VendorNative;
            OnPropertyChanged(nameof(ShowRobotModbusOption));
            OnPropertyChanged(nameof(RobotProtocolDescription));
        }

        partial void OnSelectedRobotProtocolModeChanged(RobotProtocolMode oldValue, RobotProtocolMode newValue)
        {
            OnPropertyChanged(nameof(RobotProtocolDescription));
            OnPropertyChanged(nameof(IsRobotModbusMode));

            // 프로토콜을 바꾸면 포트를 새 프로토콜의 기본 포트로 — 단, 지금 포트가 이전 프로토콜의
            // 기본 포트일 때만(= 사용자가 직접 바꾸지 않았을 때만). 직접 넣은 포트는 그대로 둔다.
            // (VO-09: 예전엔 Custom Socket 분기가 없어 Modbus-TCP 의 502 가 남았다.)
            var oldDefault = GetDefaultRobotPort(SelectedRobotVendor, oldValue);
            var newDefault = GetDefaultRobotPort(SelectedRobotVendor, newValue);
            if (newDefault is int port && (oldDefault is null || RobotPort == oldDefault))
            {
                RobotPort = port;
            }
        }

        /// <summary>
        /// 제조사 · 프로토콜 조합의 기본 포트. Modbus-TCP 는 502, 제조사 프로토콜 · Custom Socket 은
        /// 제조사 기본 포트(Custom Socket 은 정해진 포트가 없어 제조사 기본에서 시작). 제조사 미선택이면 null.
        /// </summary>
        internal static int? GetDefaultRobotPort(RobotVendor vendor, RobotProtocolMode mode)
        {
            if (vendor == RobotVendor.None)
                return null;
            if (mode == RobotProtocolMode.ModbusTcp)
                return 502;

            return vendor switch
            {
                RobotVendor.UR => 30003,
                RobotVendor.Doosan => 12345,
                RobotVendor.Jaka => 10001,
                RobotVendor.ABB => 6511,
                RobotVendor.Fanuc => 18735,
                _ => null
            };
        }

        /// <summary>
        /// 현재 선택된 Vendor + Protocol 조합에 대한 설명 텍스트
        /// </summary>
        public string RobotProtocolDescription => (SelectedRobotVendor, SelectedRobotProtocolMode) switch
        {
            (RobotVendor.UR, RobotProtocolMode.VendorNative) =>
                "UR Real-Time Interface (포트 30003): 125Hz 바이너리 패킷에서 TCP 포즈를 자동으로 읽습니다.",
            (RobotVendor.Doosan, RobotProtocolMode.VendorNative) =>
                "Doosan DRL JSON Protocol: {\"cmd\":\"get_current_posx\"} 형식으로 JSON 포즈 데이터를 수신합니다.",
            (RobotVendor.Doosan, RobotProtocolMode.ModbusTcp) =>
                "Doosan Modbus-TCP (포트 502): DRL 프로그램 없이 Holding Register에서 실시간 TCP 포즈를 읽습니다. " +
                "레지스터 6개(X/Y/Z/Rx/Ry/Rz)를 32-bit float으로 파싱합니다.",
            (RobotVendor.Jaka, RobotProtocolMode.VendorNative) =>
                "Jaka SDK JSON Protocol: {\"cmdName\":\"get_tcp_pos\"} 형식으로 JSON 포즈 데이터를 수신합니다.",
            (RobotVendor.ABB, RobotProtocolMode.VendorNative) =>
                "ABB RAPID Socket: [x,y,z],[q1,q2,q3,q4] robtarget 형식으로 쿼터니언 포즈를 수신합니다.",
            (RobotVendor.Fanuc, RobotProtocolMode.VendorNative) =>
                "Fanuc KAREL/TP Socket: CURPOS X:.. Y:.. Z:.. W:.. P:.. R:.. 형식으로 WPR 포즈를 수신합니다.",
            (_, RobotProtocolMode.CustomSocket) =>
                "Custom Socket Server: 사용자 로봇 프로그램의 소켓 서버에 텍스트 명령을 전송하고 CSV 응답(x,y,z,rx,ry,rz)을 파싱합니다.",
            _ => "로봇 제조사를 선택하세요."
        };

        partial void OnIsRobotEnabledChanged(bool value)
        {
            if (value && SelectedRobotVendor == RobotVendor.None)
            {
                SelectedRobotVendor = RobotVendor.UR;
            }
        }

        private void UpdatePageInfo()
        {
            CanGoBack = CurrentPage > 1;
            IsLastPage = CurrentPage == TotalPages;
            NextButtonText = IsLastPage ? "Finish" : "Next";

            switch (CurrentPage)
            {
                case 1:
                    PageTitle = $"Welcome to {ProductInfo.Name} Setup";
                    PageDescription = "This wizard will help you configure the machine vision system.\n\n" +
                        "You will set up:\n" +
                        "• Application settings and network configuration\n" +
                        "• Camera connections and manufacturers\n" +
                        (IsPlcOptionEnabled ? "• PLC communication interface\n" : "") +
                        "• Digital IO boards\n" +
                        (IsRobotOptionEnabled ? "• Robot integration (optional)\n" : "") +
                        "• Security mode (Production / Development)\n\n" +
                        "Click 'Next' to begin the setup process.";
                    break;
                case 2:
                    PageTitle = "Application Settings";
                    PageDescription = "Configure the basic application settings and network configuration.";
                    break;
                case 3:
                    PageTitle = "Camera Configuration";
                    PageDescription = "Configure the cameras for the vision system.\n" +
                        "Choose Live mode to detect connected cameras or Virtual mode to manually configure.";
                    break;
                case 4:
                    PageTitle = "PLC Communication";
                    PageDescription = "Configure the PLC vendor and communication interface.";
                    break;
                case 5:
                    PageTitle = "Robot Configuration";
                    PageDescription = "Configure robot integration for multi-view 3D scanning.\n" +
                        "Enable this if your system uses a robot for camera positioning.";
                    break;
                case 6:
                    PageTitle = "IO Board Configuration";
                    PageDescription = IsPlcOptionEnabled
                        ? "Configure digital IO boards (ADLink / Advantech) used alongside the PLC."
                        : "Configure digital IO boards (ADLink / Advantech) for trigger input and result output.";
                    break;
                case 7:
                    PageTitle = "Security & License";
                    PageDescription = "Choose the security mode written to system_config.json, " +
                        "and install the SW license issued for this PC.\n" +
                        "Production is required on field PCs — VMS refuses to start without an explicit mode.";
                    break;
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            if (CurrentPage > 1)
            {
                CurrentPage--;
                while (CurrentPage > 1 && IsPageSkipped(CurrentPage)) CurrentPage--;
            }
        }

        [RelayCommand]
        private void GoNext()
        {
            if (!ValidateCurrentPage()) return;

            if (IsLastPage)
            {
                SaveConfiguration();
            }
            else if (CurrentPage < TotalPages)
            {
                CurrentPage++;
                while (CurrentPage < TotalPages && IsPageSkipped(CurrentPage)) CurrentPage++;
            }
        }

        /// <summary>
        /// 다음 단계로 넘어가기 전에 이 페이지의 값이 Web 계약을 만족하는지 본다.
        ///
        /// <para>라인 번호가 범위를 벗어나면 Web 자가 등록이 <b>영구히 400</b> 이 된다. 그런데
        /// 하트비트는 통과하므로 현장에서는 "Web 연결 끊김" 으로만 보이고, 등록되지 않는 동안
        /// 올라간 검사 결과는 전부 폐기된다. 저장하기 전에 여기서 막는 편이 훨씬 싸다.</para>
        /// </summary>
        private bool ValidateCurrentPage()
        {
            // 2페이지 = Application Settings (Web 연동: 라인 번호·서버 주소)
            if (CurrentPage == 2 && !IsStandaloneMode && !WebClientIndex.IsValid(ClientIndex))
            {
                _dialogService.ShowError(
                    $"{WebClientIndex.RangeMessage}\n\n" +
                    "이 범위를 벗어나면 Web 서버가 이 라인을 등록하지 못해, 검사 결과가 Web 에 쌓이지 않습니다.",
                    "라인 번호 확인");
                return false;
            }

            return true;
        }

        [RelayCommand]
        private void AddCamera()
        {
            var index = Cameras.Count + 1;
            Cameras.Add(new CameraConfiguration
            {
                Name = $"Camera {index}",
                IpAddress = $"192.168.0.{100 + index}",
                Manufacturer = CameraManufacturer.HIK,
                IsEnabled = true
            });
        }

        [RelayCommand]
        private void RemoveCamera(CameraConfiguration camera)
        {
            if (camera != null)
            {
                Cameras.Remove(camera);
            }
        }

        [ObservableProperty] private bool _isScanning;

        [RelayCommand(CanExecute = nameof(CanScan))]
        private async Task ScanForCamerasAsync()
        {
            IsScanning = true;
            try
            {
                // GigE Vision 표준 discovery (UDP 3956 broadcast)
                var found = await GigEVisionDiscovery.DiscoverAsync(timeoutMs: 2000);

                if (found.Count == 0)
                {
                    _dialogService.ShowInformation(
                        "GigE 카메라를 찾지 못했습니다.\n\n" +
                        "• 카메라가 같은 서브넷에 있는지 확인하세요.\n" +
                        "• 방화벽이 UDP 3956 포트를 차단하지 않는지 확인하세요.\n" +
                        "• USB 카메라는 자동 스캔되지 않습니다 (수동 추가 사용).",
                        "Camera Scan");
                    return;
                }

                // 중복 IP 제외하고 자동 추가
                int added = 0;
                foreach (var dev in found)
                {
                    if (Cameras.Any(c => string.Equals(c.IpAddress, dev.IpAddress, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    if (!IsCamera3DOptionEnabled && ResolveManufacturer(dev.Manufacturer) == CameraManufacturer.Mech_Mind)
                        continue;

                    Cameras.Add(new CameraConfiguration
                    {
                        Name = string.IsNullOrEmpty(dev.UserDefinedName)
                            ? $"{dev.Manufacturer} {dev.Model}".Trim()
                            : dev.UserDefinedName,
                        IpAddress = dev.IpAddress,
                        Manufacturer = ResolveManufacturer(dev.Manufacturer),
                        IsEnabled = true
                    });
                    added++;
                }

                var summary = string.Join("\n", found.Select(d => $"  • {d}"));
                _dialogService.ShowInformation(
                    $"{found.Count}개 카메라 발견 — {added}개 추가됨 (기존 IP는 제외).\n\n{summary}",
                    "Camera Scan");
            }
            catch (Exception ex)
            {
                _dialogService.ShowInformation(
                    $"카메라 스캔 중 오류 발생:\n{ex.Message}",
                    "Camera Scan Error");
            }
            finally
            {
                IsScanning = false;
            }
        }

        private bool CanScan() => !IsScanning;

        /// <summary>제조사 문자열 → CameraManufacturer 매핑 (case-insensitive).</summary>
        private static CameraManufacturer ResolveManufacturer(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return CameraManufacturer.Other;
            var s = raw.ToLowerInvariant();
            if (s.Contains("hik")) return CameraManufacturer.HIK;
            if (s.Contains("basler")) return CameraManufacturer.Basler;
            if (s.Contains("ids") || s.Contains("imaging development")) return CameraManufacturer.IDS;
            if (s.Contains("mech") || s.Contains("mind")) return CameraManufacturer.Mech_Mind;
            if (s.Contains("baumer")) return CameraManufacturer.Baumer;
            if (s.Contains("allied")) return CameraManufacturer.Allied_Vision;
            if (s.Contains("flir")) return CameraManufacturer.FLIR;
            if (s.Contains("jai")) return CameraManufacturer.JAI;
            if (s.Contains("cognex")) return CameraManufacturer.Cognex;
            if (s.Contains("keyence")) return CameraManufacturer.Keyence;
            if (s.Contains("matrox")) return CameraManufacturer.Matrox;
            if (s.Contains("dalsa") || s.Contains("teledyne")) return CameraManufacturer.Dalsa;
            return CameraManufacturer.Other;
        }

        private void UpdateVirtualCameras()
        {
            // Adjust camera count
            while (Cameras.Count < VirtualCameraCount)
            {
                var index = Cameras.Count + 1;
                Cameras.Add(new CameraConfiguration
                {
                    Name = $"Camera {index}",
                    IpAddress = $"192.168.0.{100 + index}",
                    Manufacturer = CameraManufacturer.HIK,
                    IsEnabled = true
                });
            }

            while (Cameras.Count > VirtualCameraCount)
            {
                Cameras.RemoveAt(Cameras.Count - 1);
            }
        }

        private void SaveConfiguration()
        {
            var config = new SetupConfiguration
            {
                ApplicationName = ApplicationName,
                SystemIpAddress = SystemIpAddress,
                ClientIndex = ClientIndex,
                // 단독 모드 = 빈 URL 저장 (VMS/VisionSetup 이 웹 연동 서비스를 만들지 않음)
                WebServerUrl = IsStandaloneMode ? string.Empty : WebServerUrl,
                VisionServerUrl = VisionServerUrl,
                ClientApiKey = ClientApiKey,
                RequireOperatorLogin = RequireOperatorLogin,
                RequireWorkOrder = RequireOperatorLogin && RequireWorkOrder,
                MlopsServerUrl = (MlopsServerUrl ?? string.Empty).Trim(),
                MlopsLineToken = (MlopsLineToken ?? string.Empty).Trim(),
                WebSso = new WebSsoSettings
                {
                    Enabled = WebSsoEnabled && !IsStandaloneMode,
                    WebServerUrl = WebSsoEnabled && !IsStandaloneMode ? WebServerUrl : string.Empty
                },
                SecurityMode = SecurityMode,
                CameraMode = CameraMode,
                Cameras = Cameras.ToList(),

                // PLC Vendor & Communication
                PlcVendor = SelectedPlcVendor,
                CommunicationType = SelectedCommunicationType,
                PlcIpAddress = PlcIpAddress,
                PlcPort = PlcPort,

                // Modbus
                ModbusUnitId = ModbusUnitId,

                // Serial
                SerialPortName = SerialPortName,
                BaudRate = BaudRate,
                DataBits = DataBits,
                Parity = Parity,
                StopBits = StopBits,

                // Performance & Stability
                PollingIntervalMs = PollingIntervalMs,
                UseHeartbeat = UseHeartbeat,
                HeartbeatAddress = HeartbeatAddress,
                AutoReconnect = AutoReconnect,

                // Data Synchronization
                WriteMode = WriteMode,
                EndianMode = EndianMode,

                // Robot
                IsRobotEnabled = IsRobotEnabled,
                RobotVendor = SelectedRobotVendor,
                RobotIpAddress = RobotIpAddress,
                RobotPort = RobotPort,
                EulerConvention = SelectedEulerConvention,
                RobotProtocolMode = SelectedRobotProtocolMode,
                RobotModbusUnitId = RobotModbusUnitId,
                RobotModbusPoseRegister = RobotModbusPoseRegister,

                // Phase 2b — IO 보드
                IoBoards = IoBoardItems.ToList()
            };

            // 비밀번호 규칙은 저장하기 전에 본다 — 저장 뒤에 알리면 설정만 저장되고 계정은 안 만들어진 채 끝난다
            var passwordProblem = DescribePasswordRuleViolation(
                !WebSsoEnabled ? InitialAdminPassword : string.Empty, LocalFallbackAdminPassword);
            if (passwordProblem != null)
            {
                _dialogService.ShowError(passwordProblem, "비밀번호 규칙");
                return;
            }

            if (_configService.SaveConfiguration(config))
            {
                // C3: PasswordBox 입력값 BCrypt 해시로 DB 시드 — system_config.json 저장 후 즉시 실행.
                // 비어 있으면 무동작 (기존 비밀번호 보존).
                var seededAdmin = false;
                var updatedLocalAdmin = false;
                var adminAlreadyExists = false;
                // SSO 활성이면 admin 은 Web 계정으로 로그인하므로 로컬 시드 자체를 건너뜀
                // (View 에서 입력란 비활성 + 입력값 폐기 — 여기는 마지막 방어선).
                var adminInputGiven = !WebSsoEnabled && !string.IsNullOrWhiteSpace(InitialAdminPassword);
                var localInputGiven = !string.IsNullOrWhiteSpace(LocalFallbackAdminPassword);
                try
                {
                    if (adminInputGiven)
                    {
                        // admin 은 최초 시드 전용 — 재실행에서 이미 존재하면 입력값이 적용되지
                        // 않으므로 8자 미만 실패와 구분해 명시적으로 안내 (착각 방지).
                        adminAlreadyExists = Services.InitialAdminSeeder.AdminExists();
                        if (!adminAlreadyExists)
                            seededAdmin = Services.InitialAdminSeeder.SeedAdminIfMissing(InitialAdminPassword);
                    }
                    if (localInputGiven)
                        updatedLocalAdmin = Services.InitialAdminSeeder.SetLocalFallbackPassword(LocalFallbackAdminPassword);
                }
                finally
                {
                    // 평문 비밀번호 즉시 폐기 — 메모리 transit 최소화
                    InitialAdminPassword = string.Empty;
                    LocalFallbackAdminPassword = string.Empty;
                }

                // 비밀번호를 비워 둔 채 저장했는데 admin 계정이 아직 없으면(신규 설치) 알려 준다 —
                // 매뉴얼 3.3 "신규 설치 시 필수". 종전에는 아무 안내 없이 admin 없는 상태로 끝났다.
                // 조회만 하며(DB 파일이 없으면 만들지 않음), 실패해도 저장 완료 안내는 그대로 낸다.
                var adminMissingWithoutInput = false;
                if (!WebSsoEnabled && !adminInputGiven)
                {
                    try { adminMissingWithoutInput = !Services.InitialAdminSeeder.AdminExists(); }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[Setup] admin 계정 확인 실패: {ex.Message}"); }
                }

                // local-admin 비밀번호를 정하지 않았고 아직 정해진 적도 없으면 비상 계정을 쓸 수 없다고 알린다
                var localAdminUnset = false;
                if (!updatedLocalAdmin)
                {
                    try { localAdminUnset = Services.InitialAdminSeeder.LocalFallbackNeedsPassword(); }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[Setup] local-admin 확인 실패: {ex.Message}"); }
                }

                var msg = $"설정이 저장되었습니다.\n\n저장 위치: {_configService.ConfigFilePath}"
                          + DescribeAdminSeedOutcome(seededAdmin, adminAlreadyExists, adminInputGiven,
                                                     adminMissingWithoutInput, updatedLocalAdmin, localInputGiven,
                                                     localAdminUnset);

                _dialogService.ShowInformation(msg, "Setup Complete");

                // Close the application
                _shutdownAction();
            }
            else
            {
                _dialogService.ShowError(
                    "설정 저장에 실패했습니다.",
                    "Error");
            }
        }

        /// <summary>
        /// 저장 완료 창에 붙이는 관리자 계정 처리 결과. 해당 사항이 없으면 빈 문자열.
        /// </summary>
        /// <param name="adminMissingWithoutInput">VMS Admin 비밀번호를 비워 뒀고 admin 계정도 아직 없음(신규 설치)</param>
        /// <param name="localAdminUnset">비상 계정 local-admin 의 비밀번호가 정해지지 않았거나 예전 초기 비밀번호 그대로</param>
        internal static string DescribeAdminSeedOutcome(
            bool seededAdmin, bool adminAlreadyExists, bool adminInputGiven,
            bool adminMissingWithoutInput, bool updatedLocalAdmin, bool localInputGiven,
            bool localAdminUnset = false)
        {
            var msg = string.Empty;
            if (seededAdmin)
                msg += "\n\n✓ admin 계정 생성 완료.";
            else if (adminAlreadyExists)
                msg += "\n\n⚠ admin 계정이 이미 존재하여 입력한 비밀번호는 적용되지 않았습니다." +
                       "\n   비밀번호 변경은 VMS 로그인 후 [사용자 관리]에서," +
                       "\n   Web 연동(SSO) 환경에서는 Web 관리 화면에서 하세요.";
            else if (adminInputGiven)
                msg += "\n\n⚠ admin 비밀번호가 비밀번호 규칙에 맞지 않아 계정이 생성되지 않았습니다.";
            else if (adminMissingWithoutInput)
                msg += "\n\n⚠ VMS Admin 비밀번호를 입력하지 않아 admin 계정이 아직 없습니다." +
                       "\n   설정 마법사를 다시 실행해 2 단계에서 비밀번호를 입력하세요" +
                       "\n   (3종을 섞으면 8자 이상, 2종이면 10자 이상).";
            if (updatedLocalAdmin)
                msg += "\n✓ local-admin 비밀번호 변경 완료.";
            else if (localInputGiven)
                msg += "\n⚠ local-admin 비밀번호가 비밀번호 규칙에 맞지 않아 변경되지 않았습니다.";
            else if (localAdminUnset)
                msg += "\n⚠ 비상 계정 local-admin 의 비밀번호가 정해지지 않아 그 계정으로는 로그인할 수 없습니다." +
                       "\n   쓰려면 설정 마법사 2 단계에서 local-admin 비밀번호를 정하세요.";
            return msg;
        }

        /// <summary>
        /// 입력한 비밀번호가 규칙에 맞지 않으면 그 안내, 맞거나 비워 두었으면 null. 저장 전에 본다.
        /// </summary>
        internal static string? DescribePasswordRuleViolation(string adminPassword, string localAdminPassword)
        {
            if (!string.IsNullOrWhiteSpace(adminPassword) && !VMS.Core.Security.PasswordPolicy.IsComplexEnough(adminPassword))
                return "VMS Admin " + VMS.Core.Security.PasswordPolicy.Rule;
            if (!string.IsNullOrWhiteSpace(localAdminPassword))
            {
                if (!VMS.Core.Security.PasswordPolicy.IsComplexEnough(localAdminPassword))
                    return "local-admin " + VMS.Core.Security.PasswordPolicy.Rule;
                if (localAdminPassword == Services.InitialAdminSeeder.LegacyLocalFallbackPassword)
                    return "local-admin 비밀번호로 예전 초기 비밀번호는 쓸 수 없습니다. 다른 비밀번호를 정하세요.";
            }
            return null;
        }
    }
}

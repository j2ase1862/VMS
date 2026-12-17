using System;
using System.IO;
using System.Threading.Tasks;
using VMS.Camera.Interfaces;
using VMS.Camera.Models;
using VMS.Interfaces;
using VMS.Models;
using VMS.PLC.Models;
using VMS.ViewModels;
using Xunit;

namespace VMS.Tests.ViewModels
{
    /// <summary>
    /// GrabOnceAsync / ManualInspect 의 grab 실패 전달 검증 —
    /// 현장 사고(2026-08-19) 회귀: Auto Run grabFunc 가 무조건 true 를 반환해
    /// 카메라 케이블이 뽑힌 상태에서도 직전 프레임으로 검사가 계속되고,
    /// 이미지가 아예 없으면 OK 판정까지 나갔다.
    /// </summary>
    public class CameraViewModelGrabFailureTests
    {
        private sealed class StubConfigService : IConfigurationService
        {
            public string ConfigDirectory => Path.GetTempPath();
            public SystemConfiguration LoadSystemConfiguration() => new();
            public bool SaveSystemConfiguration(SystemConfiguration config) => true;
            public LayoutConfiguration LoadLayoutConfiguration() => new();
            public bool SaveLayoutConfiguration(LayoutConfiguration config) => true;
            public PlcSignalConfiguration LoadPlcSignalConfiguration() => new();
            public bool SavePlcSignalConfiguration(PlcSignalConfiguration config) => true;
        }

        private sealed class NoopDialogService : IDialogService
        {
            public string? ShowSaveFileDialog(string filter, string defaultExt, string? fileName = null) => null;
            public string? ShowOpenFileDialog(string filter, string defaultExt) => null;
            public void ShowInformation(string message, string title) { }
            public void ShowWarning(string message, string title) { }
            public void ShowError(string message, string title) { }
            public bool ShowConfirmation(string message, string title) => false;
            public bool ShowLoginDialog(IUserService userService) => false;
        }

        private sealed class FakeAcquisition : ICameraAcquisition
        {
            public bool IsConnected { get; set; }
            public bool ConnectResult { get; set; }
            public AcquisitionResult AcquireResult { get; set; } = new() { Success = false };
            public int AcquireCallCount { get; private set; }
            public int ConnectCallCount { get; private set; }

            public event EventHandler<string>? ConnectionLost;

            public void RaiseConnectionLost(string reason)
            {
                IsConnected = false;
                ConnectionLost?.Invoke(this, reason);
            }

            public Task<bool> ConnectAsync(CameraInfo camera)
            {
                ConnectCallCount++;
                IsConnected = ConnectResult;
                return Task.FromResult(ConnectResult);
            }

            public Task DisconnectAsync() => Task.CompletedTask;

            public Task<AcquisitionResult> AcquireAsync(int timeoutMs = 5000)
            {
                AcquireCallCount++;
                return Task.FromResult(AcquireResult);
            }

            public void Dispose() { }
        }

        private static CameraViewModel MakeVm(FakeAcquisition acquisition)
        {
            var vm = new CameraViewModel(new NoopDialogService(), new StubConfigService())
            {
                Id = "cam-1",
                Name = "Cam1"
            };
            vm.SetAcquisitionForTest(acquisition);
            return vm;
        }

        [Fact]
        public async Task GrabOnce_AcquireFails_ReturnsFalse()
        {
            var acq = new FakeAcquisition
            {
                IsConnected = true,
                AcquireResult = new AcquisitionResult { Success = false, Message = "획득 오류: 케이블 분리" }
            };
            var vm = MakeVm(acq);

            var ok = await vm.GrabOnceAsync();

            Assert.False(ok);
            Assert.Equal(1, acq.AcquireCallCount);
            Assert.Contains("케이블", vm.ResultMessage);
        }

        [Fact]
        public async Task GrabOnce_ConnectFails_ReturnsFalse()
        {
            var acq = new FakeAcquisition { IsConnected = false, ConnectResult = false };
            var vm = MakeVm(acq);

            var ok = await vm.GrabOnceAsync();

            Assert.False(ok);
            Assert.Equal(0, acq.AcquireCallCount);
            Assert.False(vm.IsConnected);
        }

        [Fact]
        public async Task GrabOnce_AcquireSucceeds_ReturnsTrue()
        {
            // Image2D/PointCloud 없이 Success 만 — 변환 경로 없이 반환값만 검증
            var acq = new FakeAcquisition
            {
                IsConnected = true,
                AcquireResult = new AcquisitionResult { Success = true }
            };
            var vm = MakeVm(acq);

            var ok = await vm.GrabOnceAsync();

            Assert.True(ok);
        }

        [Fact]
        public async Task GrabOnce_DisposesAcquiredMat()
        {
            // 메모리 누수 회귀 (실증 PC 2026-08-28): 표시용 BitmapSource 변환 후 Mat 을
            // Dispose 하지 않아 AUTO RUN 사이클마다 5MP BGR 15MB 네이티브 메모리가
            // 누적됐다 — GC 는 이 메모리를 보지 못해 회수가 영영 일어나지 않는다.
            var mat = new OpenCvSharp.Mat(8, 8, OpenCvSharp.MatType.CV_8UC3,
                OpenCvSharp.Scalar.All(0));
            var acq = new FakeAcquisition
            {
                IsConnected = true,
                AcquireResult = new AcquisitionResult { Success = true, Image2D = mat }
            };
            var vm = MakeVm(acq);

            var ok = await vm.GrabOnceAsync();

            Assert.True(ok);
            Assert.True(mat.IsDisposed);
            Assert.NotNull(vm.CurrentImage);
        }

        [Fact]
        public async Task ConnectionLost_DropsIsConnected_AndNextGrabReconnects()
        {
            // 현장 사고(2026-08-19) 회귀: 케이블이 뽑혀도 IsConnected 가 true 로 남아
            // GrabAsync 의 재연결 분기(!IsConnected)에 영원히 진입하지 못했다.
            var acq = new FakeAcquisition
            {
                IsConnected = true,
                ConnectResult = true,
                AcquireResult = new AcquisitionResult { Success = true }
            };
            var vm = MakeVm(acq);
            vm.IsConnected = true;

            acq.RaiseConnectionLost("케이블 분리");

            Assert.False(vm.IsConnected);
            Assert.Contains("연결 끊김", vm.ResultMessage);

            // 케이블 재연결 후 다음 grab — 플래그가 내려가 있으므로 자동 재연결되어야 한다
            var ok = await vm.GrabOnceAsync();

            Assert.True(ok);
            Assert.Equal(1, acq.ConnectCallCount);
            Assert.True(vm.IsConnected);
        }

        [Fact]
        public async Task ManualInspect_NoImage_SetsNg()
        {
            // 이미지가 한 번도 획득되지 않은 상태에서 검사 → 과거엔 OK, 이제 NG
            var vm = MakeVm(new FakeAcquisition());

            await vm.ManualInspectCommand.ExecuteAsync(null);

            Assert.False(vm.InspectionOk);
            Assert.True(vm.IsInspected);
            Assert.Equal("No image to inspect", vm.ResultMessage);
        }

        [Fact]
        public void InspectionCompleted_carries_the_model_identity_to_the_uploaders()
        {
            // 사진 업로드(MLOps 수집)가 "이 판정을 어느 모델 버전이 했는가" 를 태그로 싣는다 — 이벤트에서 떨어지면 조용히 빠진다
            var vm = MakeVm(new FakeAcquisition());
            string? seenKey = null, seenModel = "(안 옴)";
            vm.InspectionCompleted += (_, _, _, _, _, key, model) => { seenKey = key; seenModel = model; };

            vm.SetInspectionResult(false, "corr-1", "mv:0f8fad5bd9cb469fa16570867728950e");
            Assert.Equal("corr-1", seenKey);
            Assert.Equal("mv:0f8fad5bd9cb469fa16570867728950e", seenModel);

            // 모델 도구가 없는 스텝 · PLC 가 준 판정은 식별자가 없다
            vm.SetInspectionResult(true);
            Assert.Null(seenModel);
        }

        [Fact]
        public async Task ManualInspect_DoesNotCountAsProduction()
        {
            // 수동 [Inspect] 는 레시피 확인용 — 판정 배지는 바뀌지만 검사 수 · 생산 집계 이벤트는 없어야 한다
            var vm = MakeVm(new FakeAcquisition());
            int production = 0, manual = 0;
            vm.InspectionCompleted += (_, _, _, _, _, _, _) => production++;
            vm.ManualInspectionCompleted += (_, _) => manual++;

            await vm.ManualInspectCommand.ExecuteAsync(null);

            Assert.True(vm.IsInspected);
            Assert.Equal(0, vm.InspectionCount);
            Assert.Equal(0, vm.FailCount);
            Assert.Equal(0, production);
            Assert.Equal(1, manual);
        }

        [Fact]
        public async Task InspectForProduction_CountsAndRaisesInspectionCompleted()
        {
            // AUTO RUN 경로 — 판정이 검사 수와 생산 집계 이벤트로 이어져야 한다
            var vm = MakeVm(new FakeAcquisition());
            int production = 0, manual = 0;
            vm.InspectionCompleted += (_, _, _, _, _, _, _) => production++;
            vm.ManualInspectionCompleted += (_, _) => manual++;

            await vm.InspectForProductionAsync();

            Assert.False(vm.InspectionOk);
            Assert.Equal(1, vm.InspectionCount);
            Assert.Equal(1, vm.FailCount);
            Assert.Equal(1, production);
            Assert.Equal(0, manual);
        }
    }
}

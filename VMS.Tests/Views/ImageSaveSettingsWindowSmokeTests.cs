using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using VMS.Camera.Configuration;
using VMS.Core.Imaging;
using VMS.ViewModels;
using VMS.Views;
using Xunit;

namespace VMS.Tests.Views
{
    /// <summary>
    /// 이미지 저장 설정 창 스모크 — 실제 XAML 을 그려 "저장할 이미지" 콤보가 VM 과 양방향으로 묶이는지,
    /// 바인딩 오류가 없는지 본다. 설정 파일은 테스트 전용 인스턴스 폴더로 격리한다.
    /// VMS_SMOKE_RENDER_DIR 가 있으면 그린 화면을 PNG 로 남긴다(사람 눈 확인용).
    /// </summary>
    [Collection(WpfAppCollection.Name)]
    public class ImageSaveSettingsWindowSmokeTests : IDisposable
    {
        private readonly string? _origEnvValue;
        private readonly string _root;

        public ImageSaveSettingsWindowSmokeTests()
        {
            _origEnvValue = Environment.GetEnvironmentVariable(AppDataPaths.EnvVarName);
            Environment.SetEnvironmentVariable(AppDataPaths.EnvVarName, "ut-imgsavewin-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            AppDataPaths.ResetForTests();
            _root = AppDataPaths.Root;
            Directory.CreateDirectory(_root);
        }

        public void Dispose()
        {
            try { if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true); } catch { }
            Environment.SetEnvironmentVariable(AppDataPaths.EnvVarName, _origEnvValue);
            AppDataPaths.ResetForTests();
        }

        [Fact]
        public void ImageKind_combo_binds_both_ways_without_binding_errors()
        {
            File.WriteAllText(AppDataPaths.SystemConfigFile,
                "{\"imageSave\":{\"saveNgImages\":true,\"baseDir\":\"D:\\\\Images\",\"imageKind\":\"Original\"}}");

            WpfAppHost.Invoke(() =>
            {
                using var errors = BindingErrorCollector.Start();
                var vm = new ImageSaveSettingsViewModel();
                Assert.Equal(SavedImageKind.Original, vm.ImageKind);

                var w = new ImageSaveSettingsWindow { DataContext = vm };
                var content = (UIElement)w.Content;
                w.Content = null;
                var host = new Border { Child = content, DataContext = vm, Width = w.Width, Height = w.Height };
                foreach (var md in w.Resources.MergedDictionaries) host.Resources.MergedDictionaries.Add(md);
                try
                {
                    Layout(host);
                    var combo = FindAll<ComboBox>(host).Single(c => ReferenceEquals(c.ItemsSource, vm.AvailableImageKinds));
                    Assert.Equal(SavedImageKind.Original, combo.SelectedValue);

                    combo.SelectedIndex = 2;   // 화면 → VM
                    Layout(host);
                    Assert.Equal(SavedImageKind.Both, vm.ImageKind);
                    Assert.Contains(ImageSaveOptions.OriginalFileSuffix, vm.PreviewFileName);

                    vm.ImageKind = SavedImageKind.Result;   // VM → 화면
                    Layout(host);
                    Assert.Equal(0, combo.SelectedIndex);
                    Assert.DoesNotContain(ImageSaveOptions.OriginalFileSuffix, vm.PreviewFileName);

                    vm.ImageKind = SavedImageKind.Both;
                    Layout(host);
                    var dir = Environment.GetEnvironmentVariable("VMS_SMOKE_RENDER_DIR");
                    if (!string.IsNullOrWhiteSpace(dir)) Render(host, Path.Combine(dir, "ImageSaveSettingsWindow.png"));
                }
                finally { w.Close(); }

                // 내용을 Window 에서 떼어 그리므로 "FindAncestor Window" 바인딩(파일명 토큰 위·아래 버튼)은 여기서만 못 찾는다 — 제외.
                var real = errors.Messages.Where(m => !m.Contains("AncestorType='System.Windows.Window'")).ToList();
                Assert.True(real.Count == 0, "바인딩 오류:\n" + string.Join("\n", real));
            });
        }

        private static void Layout(FrameworkElement host)
        {
            var size = new Size(host.Width, host.Height);
            host.Measure(size);
            host.Arrange(new Rect(size));
            host.UpdateLayout();
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
            host.UpdateLayout();
        }

        private static void Render(FrameworkElement host, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var rtb = new RenderTargetBitmap((int)host.Width, (int)host.Height, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(host);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using var fs = File.Create(path);
            enc.Save(fs);
        }

        private static List<T> FindAll<T>(DependencyObject root) where T : DependencyObject
        {
            var list = new List<T>();
            var stack = new Stack<DependencyObject>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var cur = stack.Pop();
                if (cur is T t) list.Add(t);
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(cur); i++)
                    stack.Push(VisualTreeHelper.GetChild(cur, i));
            }
            return list;
        }
    }
}

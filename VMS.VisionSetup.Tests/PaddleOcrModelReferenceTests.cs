using System;
using System.Collections.Generic;
using System.IO;
using VMS.VisionSetup.VisionTools.Identification;
using Xunit;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// MLOps 에서 학습한 PP-OCR 인식 모델을 OCR 도구가 받아 쓰는 길.
    /// ① 문자 사전은 모델 metadata 'character' 에서 읽는다 — MLOps train_ppocr.py 가 새긴다.
    /// ② 커스텀 칸에 넣은 파일·참조가 없으면 기본 모델로 조용히 대신하지 않는다 — 학습한 모델 대신 기본 모델이
    ///    그럴듯한 글자를 읽어 사람이 알아채지 못했다.
    /// 모델 없이 돈다 (엔진 생성은 기본 모델을 받으려 하므로 여기서 만들지 않는다).
    /// </summary>
    public class PaddleOcrModelReferenceTests
    {
        [Fact]
        public void CharacterMetadata_IsReadAsDictionary_InOutputOrder()
        {
            var meta = new Dictionary<string, string> { ["model_format"] = "ppocr", ["character"] = "[\"-\", \"0\", \"A\", \" \"]" };
            Assert.True(PaddleOcrOnnxEngine.TryReadCharacterMetadata(meta, out var chars));
            Assert.Equal(new[] { "-", "0", "A", " " }, chars);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("[]")]
        [InlineData("{\"a\": 1}")]
        public void CharacterMetadata_MissingOrBroken_FallsBackToDictFile(string? raw)
        {
            var meta = new Dictionary<string, string> { ["model_format"] = "ppocr" };
            if (raw != null) meta["character"] = raw;
            Assert.False(PaddleOcrOnnxEngine.TryReadCharacterMetadata(meta, out _));
            Assert.False(PaddleOcrOnnxEngine.TryReadCharacterMetadata(null, out _));
        }

        [Fact]
        public void EmptyField_MeansDefaultModel()
        {
            Assert.Null(OCRTool.ResolveCustomModelPath("", ".onnx", "CustomRecModelPath", _ => throw new InvalidOperationException()));
        }

        [Fact]
        public void Reference_IsResolvedToThePreparedLocalFile()
        {
            var reference = $"model://{Guid.NewGuid()}@production";
            var local = OCRTool.ResolveCustomModelPath(reference, ".onnx", "CustomRecModelPath",
                r => r == reference ? @"C:\cache\abc.onnx" : null);
            Assert.Equal(@"C:\cache\abc.onnx", local);
        }

        [Fact]
        public void Reference_NotYetPrepared_FailsAndSaysWhich()
        {
            var reference = $"model://{Guid.NewGuid()}@production";
            var ex = Assert.Throws<FileNotFoundException>(() =>
                OCRTool.ResolveCustomModelPath(reference, ".onnx", "CustomRecModelPath", _ => null));
            Assert.Contains(reference, ex.Message);
        }

        /// <summary>사전 칸의 참조는 레시피를 열 때 받지 않는다 — "준비되지 않았다" 가 아니라 쓸 수 없는 칸이라고 말해야 한다 (#666 리뷰)</summary>
        [Fact]
        public void Reference_InDictField_IsRefusedAsNotAllowed()
        {
            var reference = $"model://{Guid.NewGuid()}@production";
            var ex = Assert.Throws<ArgumentException>(() =>
                OCRTool.ResolveCustomModelPath(reference, ".txt", "CustomDictPath", _ => @"C:\cache\x.txt"));
            Assert.Contains("CustomDictPath", ex.Message);
            Assert.Contains("쓸 수 없습니다", ex.Message);
        }

        [Fact]
        public void MissingFile_FailsInsteadOfFallingBackToDefaultModel()
        {
            var missing = Path.Combine(Path.GetTempPath(), $"no_such_{Guid.NewGuid():N}.onnx");
            var ex = Assert.Throws<FileNotFoundException>(() =>
                OCRTool.ResolveCustomModelPath(missing, ".onnx", "CustomRecModelPath", _ => null));
            Assert.Contains("CustomRecModelPath", ex.Message);
        }

        [Fact]
        public void ExistingFile_IsUsed_AndExtensionIsStillChecked()
        {
            var file = Path.Combine(Path.GetTempPath(), $"rec_{Guid.NewGuid():N}.onnx");
            File.WriteAllBytes(file, new byte[] { 1 });
            try
            {
                Assert.Equal(file, OCRTool.ResolveCustomModelPath(file, ".onnx", "CustomRecModelPath", _ => null));
                Assert.ThrowsAny<ArgumentException>(() => OCRTool.ResolveCustomModelPath(file, ".txt", "CustomDictPath", _ => null));
            }
            finally { File.Delete(file); }
        }
    }
}

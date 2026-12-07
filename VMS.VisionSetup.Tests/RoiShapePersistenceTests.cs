using System.Linq;
using System.Text.Json;
using OpenCvSharp;
using VMS.VisionSetup.Models;
using VMS.VisionSetup.Services;
using VMS.VisionSetup.VisionTools.BlobAnalysis;
using VMS.VisionSetup.VisionTools.Measurement;
using Xunit;

namespace VMS.VisionSetup.Tests
{
    /// <summary>
    /// VS-38: 원 · 타원 · 다각형 ROI 가 레시피에 저장 · 복원되는지, 복원된 도구가 그린 모양대로 검사하는지.
    /// 종전에는 도형 종류를 저장하지 않아 다시 열면(또는 VMS 운전에서) 외접 사각형 전체를 검사했다.
    /// </summary>
    public class RoiShapePersistenceTests
    {
        // 원: 중심 (250,250) 반지름 100 → 외접 사각형 (150,150) ~ (350,350)
        private const int Cx = 250, Cy = 250, R = 100;
        // 외접 사각형 안 · 원 밖(중심에서 약 120px) 모서리 점
        private static readonly Point CornerDot = new(165, 165);
        private static readonly Point CenterDot = new(Cx, Cy);

        private static Mat MakeImage(int dx = 0, int dy = 0)
        {
            var img = new Mat(600, 600, MatType.CV_8UC1, Scalar.Black);
            Cv2.Circle(img, new Point(CenterDot.X + dx, CenterDot.Y + dy), 8, Scalar.White, -1);
            Cv2.Circle(img, new Point(CornerDot.X + dx, CornerDot.Y + dy), 8, Scalar.White, -1);
            return img;
        }

        private static BlobTool MakeBlob(ROIShape shape)
        {
            var b = shape.GetBoundingRect();
            return new BlobTool
            {
                Name = "Blob1",
                UseROI = true,
                ROI = new Rect(b.X, b.Y, b.Width, b.Height),
                AssociatedROIShape = shape,
                UseInternalThreshold = true,
                ThresholdValue = 128,
                MinArea = 50,
            };
        }

        /// <summary>레시피 파일 저장 · 열기와 같은 길 — ToolConfig 를 JSON 으로 썼다가 다시 읽는다.</summary>
        private static VisionToolBase RoundTrip(VisionToolBase tool)
        {
            var json = JsonSerializer.Serialize(ToolSerializer.SerializeTool(tool));
            var config = JsonSerializer.Deserialize<ToolConfig>(json)!;
            return ToolSerializer.DeserializeTool(config)!;
        }

        [Fact]
        public void Circle_RoundTrip_RestoresShape()
        {
            var tool = RoundTrip(MakeBlob(new CircleROI(Cx, Cy, R)));
            var c = Assert.IsType<CircleROI>(tool.AssociatedROIShape);
            Assert.Equal((Cx, Cy, (double)R), (c.CenterX, c.CenterY, c.Radius));
        }

        [Fact]
        public void Ellipse_RoundTrip_RestoresShape()
        {
            var tool = RoundTrip(MakeBlob(new EllipseROI(300, 200, 120, 60, 25)));
            var e = Assert.IsType<EllipseROI>(tool.AssociatedROIShape);
            Assert.Equal((300.0, 200.0, 120.0, 60.0, 25.0), (e.CenterX, e.CenterY, e.RadiusX, e.RadiusY, e.Angle));
        }

        [Fact]
        public void Polygon_RoundTrip_RestoresPoints()
        {
            var pts = new[] { new System.Windows.Point(100, 100), new System.Windows.Point(300, 120), new System.Windows.Point(200, 280) };
            var tool = RoundTrip(MakeBlob(new PolygonROI(pts)));
            var p = Assert.IsType<PolygonROI>(tool.AssociatedROIShape);
            Assert.Equal(pts, p.Points.ToArray());
        }

        [Fact]
        public void RectangleShapes_KeepExistingRecipeFormat()
        {
            var rect = SerializeWith(new RectangleROI { X = 10, Y = 10, Width = 100, Height = 50 });
            var affine = SerializeWith(new RectangleAffineROI(100, 100, 80, 40, 30));
            Assert.Null(rect.ROIShapeType);
            Assert.Null(affine.ROIShapeType);
            Assert.Null(rect.ROIShapeData);

            static ToolConfig SerializeWith(ROIShape s) => ToolSerializer.SerializeTool(MakeBlob(s));
        }

        [Fact]
        public void OldRecipeWithoutShape_LoadsWithoutShape()
        {
            var config = ToolSerializer.SerializeTool(MakeBlob(new CircleROI(Cx, Cy, R)));
            config.ROIShapeType = null;
            config.ROIShapeData = null;
            Assert.Null(ToolSerializer.DeserializeTool(config)!.AssociatedROIShape);
        }

        [Fact]
        public void CircleFit_KeepsItsOwnCircle_NotWritten()
        {
            var tool = new CircleFitTool { UseROI = true, ROI = new Rect(150, 150, 200, 200), AssociatedROIShape = new CircleROI(Cx, Cy, R) };
            Assert.Null(ToolSerializer.SerializeTool(tool).ROIShapeType);
        }

        [Fact]
        public void Blob_AfterReload_StillInspectsInsideCircleOnly()
        {
            using var img = MakeImage();
            var live = MakeBlob(new CircleROI(Cx, Cy, R));
            Assert.Equal(1, live.Execute(img).Data["BlobCount"]);

            var reloaded = RoundTrip(live);
            var result = reloaded.Execute(img);

            // 종전: 도형이 사라져 외접 사각형 전체 → 모서리 점까지 2 개
            Assert.Equal(1, result.Data["BlobCount"]);
        }

        [Fact]
        public void Blob_FixtureMovedRoi_MaskFollowsRoi()
        {
            const int dx = 60, dy = 40;
            using var img = MakeImage(dx, dy);
            var tool = RoundTrip(MakeBlob(new CircleROI(Cx, Cy, R)));

            // Fixture 가 부품을 따라 ROI 를 옮긴 상태 — 도형은 그린 자리에 남아 있다
            tool.IsFixtureTransformActive = true;
            tool.ROI = new Rect(tool.ROI.X + dx, tool.ROI.Y + dy, tool.ROI.Width, tool.ROI.Height);
            tool.IsFixtureTransformActive = false;

            var result = tool.Execute(img);

            Assert.Equal(1, result.Data["BlobCount"]);
            Assert.True(System.Math.Abs((double)result.Data["CenterX"] - (Cx + dx)) < 3);
            Assert.True(System.Math.Abs((double)result.Data["CenterY"] - (Cy + dy)) < 3);
        }
    }
}

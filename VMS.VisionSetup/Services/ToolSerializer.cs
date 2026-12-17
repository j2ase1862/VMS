using VMS.VisionSetup.Models;
using VMS.VisionSetup.VisionTools.BlobAnalysis;
using VMS.VisionSetup.VisionTools.ImageProcessing;
using VMS.VisionSetup.VisionTools.Measurement;
using VMS.VisionSetup.VisionTools.PatternMatching;
using VMS.VisionSetup.VisionTools.CodeReading;
using VMS.VisionSetup.VisionTools.Identification;
using VMS.VisionSetup.VisionTools.DeepLearning;
using VMS.VisionSetup.VisionTools.Result;
using VMS.PLC.Models;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace VMS.VisionSetup.Services
{
    /// <summary>
    /// VisionTool ↔ ToolConfig 직렬화/역직렬화 서비스
    /// </summary>
    public static class ToolSerializer
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        #region Serialize (VisionToolBase → ToolConfig)

        /// <summary>
        /// VisionToolBase를 직렬화 가능한 ToolConfig로 변환
        /// </summary>
        public static ToolConfig SerializeTool(VisionToolBase tool)
        {
            var config = new ToolConfig
            {
                Id = tool.Id,
                ToolType = tool.ToolType,
                Name = tool.Name,
                IsEnabled = tool.IsEnabled,
                X = tool.X,
                Y = tool.Y,
                UseROI = tool.UseROI,
                ROIX = tool.ROIX,
                ROIY = tool.ROIY,
                ROIWidth = tool.ROIWidth,
                ROIHeight = tool.ROIHeight,
                ROIAngle = tool.ROIAngle,
                ROICenterX = tool.ROICenterX,
                ROICenterY = tool.ROICenterY,
                Parameters = new Dictionary<string, object>(),
                PlcMappings = tool.PlcMappings.Select(m => new PlcResultMapping
                {
                    ResultKey = m.ResultKey,
                    DeviceId = m.DeviceId,
                    PlcAddress = m.PlcAddress,
                    DataType = m.DataType
                }).ToList()
            };

            WriteROIShape(tool, config);

            // 도구 타입별 파라미터 직렬화
            switch (tool)
            {
                case GrayscaleTool:
                    // GrayscaleTool has no additional parameters
                    break;

                case BlurTool blur:
                    config.Parameters["BlurType"] = blur.BlurType.ToString();
                    config.Parameters["KernelSize"] = blur.KernelSize;
                    config.Parameters["SigmaX"] = blur.SigmaX;
                    config.Parameters["SigmaY"] = blur.SigmaY;
                    config.Parameters["SigmaColor"] = blur.SigmaColor;
                    config.Parameters["SigmaSpace"] = blur.SigmaSpace;
                    break;

                case VisionTools.SurfaceAnalysis.PhotometricStereoTool ps:
                    config.Parameters["OutputType"] = ps.OutputType.ToString();
                    config.Parameters["CurvatureGain"] = ps.CurvatureGain;
                    config.Parameters["ShadowThreshold"] = ps.ShadowThreshold;
                    config.Parameters["HighlightThreshold"] = ps.HighlightThreshold;
                    // 조명 목록(방향 + 이미지 경로)은 JSON 문자열로 저장
                    config.Parameters["Lights"] = System.Text.Json.JsonSerializer.Serialize(ps.Lights);
                    break;

                case ThresholdTool threshold:
                    config.Parameters["ThresholdValue"] = threshold.ThresholdValue;
                    config.Parameters["MaxValue"] = threshold.MaxValue;
                    config.Parameters["ThresholdType"] = threshold.ThresholdType.ToString();
                    config.Parameters["UseOtsu"] = threshold.UseOtsu;
                    config.Parameters["UseAdaptive"] = threshold.UseAdaptive;
                    config.Parameters["AdaptiveMethod"] = threshold.AdaptiveMethod.ToString();
                    config.Parameters["BlockSize"] = threshold.BlockSize;
                    config.Parameters["CValue"] = threshold.CValue;
                    break;

                case EdgeDetectionTool edge:
                    config.Parameters["Method"] = edge.Method.ToString();
                    config.Parameters["CannyThreshold1"] = edge.CannyThreshold1;
                    config.Parameters["CannyThreshold2"] = edge.CannyThreshold2;
                    config.Parameters["CannyApertureSize"] = edge.CannyApertureSize;
                    config.Parameters["L2Gradient"] = edge.L2Gradient;
                    config.Parameters["SobelKernelSize"] = edge.SobelKernelSize;
                    config.Parameters["Dx"] = edge.Dx;
                    config.Parameters["Dy"] = edge.Dy;
                    break;

                case MorphologyTool morph:
                    config.Parameters["Operation"] = morph.Operation.ToString();
                    config.Parameters["KernelShape"] = morph.KernelShape.ToString();
                    config.Parameters["KernelWidth"] = morph.KernelWidth;
                    config.Parameters["KernelHeight"] = morph.KernelHeight;
                    config.Parameters["Iterations"] = morph.Iterations;
                    break;

                case HistogramTool hist:
                    config.Parameters["Operation"] = hist.Operation.ToString();
                    config.Parameters["ClipLimit"] = hist.ClipLimit;
                    config.Parameters["TileGridWidth"] = hist.TileGridWidth;
                    config.Parameters["TileGridHeight"] = hist.TileGridHeight;
                    break;

                case FeatureMatchTool match:
                    config.Parameters["CannyLow"] = match.CannyLow;
                    config.Parameters["CannyHigh"] = match.CannyHigh;
                    config.Parameters["AngleStart"] = match.AngleStart;
                    config.Parameters["AngleExtent"] = match.AngleExtent;
                    config.Parameters["AngleStep"] = match.AngleStep;
                    config.Parameters["MinScale"] = match.MinScale;
                    config.Parameters["MaxScale"] = match.MaxScale;
                    config.Parameters["ScaleStep"] = match.ScaleStep;
                    config.Parameters["ScoreThreshold"] = match.ScoreThreshold;
                    config.Parameters["MaxInstances"] = match.MaxInstances;
                    config.Parameters["NmsDistanceFactor"] = match.NmsDistanceFactor;
                    config.Parameters["MinCoverage"] = match.MinCoverage;
                    config.Parameters["UseAngleJudgment"] = match.UseAngleJudgment;
                    config.Parameters["AngleLowerLimit"] = match.AngleLowerLimit;
                    config.Parameters["AngleUpperLimit"] = match.AngleUpperLimit;
                    config.Parameters["UseScaleJudgment"] = match.UseScaleJudgment;
                    config.Parameters["ScaleLowerLimit"] = match.ScaleLowerLimit;
                    config.Parameters["ScaleUpperLimit"] = match.ScaleUpperLimit;
                    config.Parameters["NumLevels"] = match.NumLevels;
                    config.Parameters["Greediness"] = match.Greediness;
                    config.Parameters["MaxModelPoints"] = match.MaxModelPoints;
                    config.Parameters["UseSearchRegion"] = match.UseSearchRegion;
                    config.Parameters["SearchRegionX"] = match.SearchRegionX;
                    config.Parameters["SearchRegionY"] = match.SearchRegionY;
                    config.Parameters["SearchRegionWidth"] = match.SearchRegionWidth;
                    config.Parameters["SearchRegionHeight"] = match.SearchRegionHeight;
                    config.Parameters["UseContrastInvariant"] = match.UseContrastInvariant;
                    config.Parameters["CurvatureWeight"] = match.CurvatureWeight;
                    config.Parameters["IsAutoTuneEnabled"] = match.IsAutoTuneEnabled;
                    if (!string.IsNullOrEmpty(match.ReferenceImagePath))
                        config.Parameters["ReferenceImagePath"] = match.ReferenceImagePath;
                    config.Parameters["RetrainOriginMode"] = match.RetrainOriginMode.ToString();

                    // Serialize trained models (TemplateImage as base64 PNG)
                    var modelsList = new List<Dictionary<string, object>>();
                    foreach (var model in match.Models)
                    {
                        var modelData = new Dictionary<string, object>
                        {
                            ["Name"] = model.Name,
                            ["IsEnabled"] = model.IsEnabled,
                            // 학습 원점 — 복원 시 템플릿 재학습이 "현재 ROI" 로 중심을 재계산하므로
                            // 학습 후 ROI 를 옮겨 저장한 레시피는 원점이 밀린다. 명시 저장으로 고정 (2026-09-04).
                            ["TrainedCenterX"] = model.TrainedCenterX,
                            ["TrainedCenterY"] = model.TrainedCenterY,
                            ["TrainedAngle"] = model.TrainedAngle
                        };

                        if (model.TemplateImage != null && !model.TemplateImage.Empty())
                        {
                            Cv2.ImEncode(".png", model.TemplateImage, out var pngBytes);
                            modelData["TemplateImageBase64"] = Convert.ToBase64String(pngBytes);
                        }

                        // 학습 마스크 (8UC1 비트맵) — 복원 시 템플릿 재학습에 함께 적용
                        if (model.TrainMask != null && !model.TrainMask.Empty())
                        {
                            Cv2.ImEncode(".png", model.TrainMask, out var maskBytes);
                            modelData["TrainMaskBase64"] = Convert.ToBase64String(maskBytes);
                        }

                        modelsList.Add(modelData);
                    }
                    if (modelsList.Count > 0)
                        config.Parameters["Models"] = modelsList;
                    break;

                case BlobTool blob:
                    config.Parameters["UseInternalThreshold"] = blob.UseInternalThreshold;
                    config.Parameters["ThresholdValue"] = blob.ThresholdValue;
                    config.Parameters["SegmentationPolarity"] = blob.SegmentationPolarity.ToString();
                    config.Parameters["MinArea"] = blob.MinArea;
                    config.Parameters["MaxArea"] = blob.MaxArea;
                    config.Parameters["MinPerimeter"] = blob.MinPerimeter;
                    config.Parameters["MaxPerimeter"] = blob.MaxPerimeter;
                    config.Parameters["MinCircularity"] = blob.MinCircularity;
                    config.Parameters["MaxCircularity"] = blob.MaxCircularity;
                    config.Parameters["MinAspectRatio"] = blob.MinAspectRatio;
                    config.Parameters["MaxAspectRatio"] = blob.MaxAspectRatio;
                    config.Parameters["MinConvexity"] = blob.MinConvexity;
                    config.Parameters["MaxBlobCount"] = blob.MaxBlobCount;
                    config.Parameters["SortBy"] = blob.SortBy.ToString();
                    config.Parameters["SortDescending"] = blob.SortDescending;
                    config.Parameters["RetrievalMode"] = blob.RetrievalMode.ToString();
                    config.Parameters["ApproximationMode"] = blob.ApproximationMode.ToString();
                    config.Parameters["DrawContours"] = blob.DrawContours;
                    config.Parameters["DrawBoundingBox"] = blob.DrawBoundingBox;
                    config.Parameters["DrawCenterPoint"] = blob.DrawCenterPoint;
                    config.Parameters["DrawLabels"] = blob.DrawLabels;
                    config.Parameters["EnableJudgment"] = blob.EnableJudgment;
                    config.Parameters["UseAreaJudgment"] = blob.UseAreaJudgment;
                    config.Parameters["ExpectedArea"] = blob.ExpectedArea;
                    config.Parameters["AreaTolerancePlus"] = blob.AreaTolerancePlus;
                    config.Parameters["AreaToleranceMinus"] = blob.AreaToleranceMinus;
                    config.Parameters["UseCountJudgment"] = blob.UseCountJudgment;
                    config.Parameters["CountMode"] = blob.CountMode.ToString();
                    config.Parameters["ExpectedCount"] = blob.ExpectedCount;
                    config.Parameters["ExpectedCountMax"] = blob.ExpectedCountMax;
                    config.Parameters["CountUpperTol"] = blob.CountUpperTol;
                    config.Parameters["CountLowerTol"] = blob.CountLowerTol;
                    break;

                case CaliperTool caliper:
                    config.Parameters["StartPointX"] = caliper.StartPoint.X;
                    config.Parameters["StartPointY"] = caliper.StartPoint.Y;
                    config.Parameters["EndPointX"] = caliper.EndPoint.X;
                    config.Parameters["EndPointY"] = caliper.EndPoint.Y;
                    config.Parameters["SearchWidth"] = caliper.SearchWidth;
                    config.Parameters["Polarity"] = caliper.Polarity.ToString();
                    config.Parameters["EdgeThreshold"] = caliper.EdgeThreshold;
                    config.Parameters["FilterHalfWidth"] = caliper.FilterHalfWidth;
                    config.Parameters["Mode"] = caliper.Mode.ToString();
                    config.Parameters["ExpectedWidth"] = caliper.ExpectedWidth;
                    config.Parameters["WidthTolerance"] = caliper.WidthTolerance;
                    config.Parameters["MaxEdges"] = caliper.MaxEdges;
                    config.Parameters["ScorerMode"] = caliper.ScorerMode.ToString();
                    config.Parameters["ExpectedPosition"] = caliper.ExpectedPosition;
                    config.Parameters["ContrastWeight"] = caliper.ContrastWeight;
                    config.Parameters["PositionWeight"] = caliper.PositionWeight;
                    config.Parameters["PositionSigma"] = caliper.PositionSigma;
                    config.Parameters["PolarityWeight"] = caliper.PolarityWeight;
                    // 아래 7개는 설정 화면에는 있는데 저장되지 않아 레시피를 다시 열면
                    // 기본값으로 되돌아갔다 (현장 보고 2026-09-22 — Edge Selection).
                    config.Parameters["SearchAxis"] = caliper.SearchAxis.ToString();
                    config.Parameters["SelectionMode"] = caliper.SelectionMode.ToString();
                    config.Parameters["ProjectionMode"] = caliper.ProjectionMode.ToString();
                    config.Parameters["SubPixelMethod"] = caliper.SubPixelMethod.ToString();
                    config.Parameters["UseGaussianFilter"] = caliper.UseGaussianFilter;
                    config.Parameters["GaussianSigma"] = caliper.GaussianSigma;
                    config.Parameters["UseNormalizedContrast"] = caliper.UseNormalizedContrast;
                    break;

                case LineFitTool lineFit:
                    config.Parameters["StartPointX"] = lineFit.StartPoint.X;
                    config.Parameters["StartPointY"] = lineFit.StartPoint.Y;
                    config.Parameters["EndPointX"] = lineFit.EndPoint.X;
                    config.Parameters["EndPointY"] = lineFit.EndPoint.Y;
                    config.Parameters["NumCalipers"] = lineFit.NumCalipers;
                    config.Parameters["SearchLength"] = lineFit.SearchLength;
                    config.Parameters["SearchWidth"] = lineFit.SearchWidth;
                    config.Parameters["Polarity"] = lineFit.Polarity.ToString();
                    config.Parameters["EdgeThreshold"] = lineFit.EdgeThreshold;
                    config.Parameters["FilterHalfWidth"] = lineFit.FilterHalfWidth;
                    config.Parameters["FitMethod"] = lineFit.FitMethod.ToString();
                    config.Parameters["RansacThreshold"] = lineFit.RansacThreshold;
                    config.Parameters["MinFoundCalipers"] = lineFit.MinFoundCalipers;
                    config.Parameters["SearchAxis"] = lineFit.SearchAxis.ToString();
                    config.Parameters["SelectionMode"] = lineFit.SelectionMode.ToString();
                    break;

                case CircleFitTool circleFit:
                    config.Parameters["CenterPointX"] = circleFit.CenterPoint.X;
                    config.Parameters["CenterPointY"] = circleFit.CenterPoint.Y;
                    config.Parameters["ExpectedRadius"] = circleFit.ExpectedRadius;
                    config.Parameters["NumCalipers"] = circleFit.NumCalipers;
                    config.Parameters["SearchLength"] = circleFit.SearchLength;
                    config.Parameters["SearchWidth"] = circleFit.SearchWidth;
                    config.Parameters["StartAngle"] = circleFit.StartAngle;
                    config.Parameters["EndAngle"] = circleFit.EndAngle;
                    config.Parameters["Polarity"] = circleFit.Polarity.ToString();
                    config.Parameters["EdgeThreshold"] = circleFit.EdgeThreshold;
                    config.Parameters["FitMethod"] = circleFit.FitMethod.ToString();
                    config.Parameters["RansacThreshold"] = circleFit.RansacThreshold;
                    config.Parameters["MinFoundCalipers"] = circleFit.MinFoundCalipers;
                    // 탐색 방향도 저장 — 빠지면 재로드 시 기본값으로 돌아가고
                    // ROI 화살표(안/바깥) 표시까지 어긋난다.
                    config.Parameters["SearchDirection"] = circleFit.SearchDirection.ToString();
                    break;

                case HeightSlicerTool heightSlicer:
                    config.Parameters["MinZ"] = heightSlicer.MinZ;
                    config.Parameters["MaxZ"] = heightSlicer.MaxZ;
                    break;

                case CodeReaderTool codeReader:
                    config.Parameters["CodeReaderMode"] = codeReader.CodeReaderMode.ToString();
                    config.Parameters["MaxCodeCount"] = codeReader.MaxCodeCount;
                    config.Parameters["TryHarder"] = codeReader.TryHarder;
                    config.Parameters["UseLocalization"] = codeReader.UseLocalization;
                    config.Parameters["EnableVerification"] = codeReader.EnableVerification;
                    config.Parameters["ExpectedText"] = codeReader.ExpectedText;
                    config.Parameters["UseRegexMatch"] = codeReader.UseRegexMatch;
                    config.Parameters["DrawOverlay"] = codeReader.DrawOverlay;
                    config.Parameters["ParseGs1"] = codeReader.ParseGs1;
                    config.Parameters["EnableQualityGrading"] = codeReader.EnableQualityGrading;
                    config.Parameters["MinPassGrade"] = codeReader.MinPassGrade.ToString();
                    break;

                case MatchAlignTool matchAlign:
                    config.Parameters["Mode"] = matchAlign.Mode.ToString();
                    config.Parameters["UseTrainedReference"] = matchAlign.UseTrainedReference;
                    config.Parameters["RefX"] = matchAlign.RefX;
                    config.Parameters["RefY"] = matchAlign.RefY;
                    config.Parameters["RefTheta"] = matchAlign.RefTheta;
                    config.Parameters["RefX2"] = matchAlign.RefX2;
                    config.Parameters["RefY2"] = matchAlign.RefY2;
                    config.Parameters["EnableRobotTransform"] = matchAlign.EnableRobotTransform;
                    config.Parameters["RobotM11"] = matchAlign.RobotM11;
                    config.Parameters["RobotM12"] = matchAlign.RobotM12;
                    config.Parameters["RobotM21"] = matchAlign.RobotM21;
                    config.Parameters["RobotM22"] = matchAlign.RobotM22;
                    config.Parameters["RobotThetaSign"] = matchAlign.RobotThetaSign;
                    config.Parameters["EnableJudgment"] = matchAlign.EnableJudgment;
                    config.Parameters["JudgmentUnit"] = matchAlign.JudgmentUnit.ToString();
                    config.Parameters["MaxDeltaXY"] = matchAlign.MaxDeltaXY;
                    config.Parameters["MaxDeltaTheta"] = matchAlign.MaxDeltaTheta;
                    config.Parameters["DrawOverlay"] = matchAlign.DrawOverlay;
                    break;

                case MultiStepAlignTool msAlign:
                    config.Parameters["SourceStepIdA"] = msAlign.SourceStepIdA;
                    config.Parameters["SourceToolIdA"] = msAlign.SourceToolIdA;
                    config.Parameters["SourceStepIdB"] = msAlign.SourceStepIdB;
                    config.Parameters["SourceToolIdB"] = msAlign.SourceToolIdB;
                    config.Parameters["BaselineX"] = msAlign.BaselineX;
                    config.Parameters["BaselineY"] = msAlign.BaselineY;
                    config.Parameters["RefAX"] = msAlign.RefAX;
                    config.Parameters["RefAY"] = msAlign.RefAY;
                    config.Parameters["RefBX"] = msAlign.RefBX;
                    config.Parameters["RefBY"] = msAlign.RefBY;
                    config.Parameters["HasReference"] = msAlign.HasReference;
                    config.Parameters["ReferenceUnit"] = msAlign.ReferenceUnit;
                    config.Parameters["RequireSameCycle"] = msAlign.RequireSameCycle;
                    config.Parameters["EnableRobotTransform"] = msAlign.EnableRobotTransform;
                    config.Parameters["RobotM11"] = msAlign.RobotM11;
                    config.Parameters["RobotM12"] = msAlign.RobotM12;
                    config.Parameters["RobotM21"] = msAlign.RobotM21;
                    config.Parameters["RobotM22"] = msAlign.RobotM22;
                    config.Parameters["RobotThetaSign"] = msAlign.RobotThetaSign;
                    config.Parameters["EnableJudgment"] = msAlign.EnableJudgment;
                    config.Parameters["MaxDeltaXY"] = msAlign.MaxDeltaXY;
                    config.Parameters["MaxDeltaTheta"] = msAlign.MaxDeltaTheta;
                    config.Parameters["DrawOverlay"] = msAlign.DrawOverlay;
                    break;

                case GeometryTool geom:
                    config.Parameters["Operation"] = geom.Operation.ToString();
                    config.Parameters["EnableJudgment"] = geom.EnableJudgment;
                    config.Parameters["JudgmentUnit"] = geom.JudgmentUnit.ToString();
                    config.Parameters["ExpectedValue"] = geom.ExpectedValue;
                    config.Parameters["ToleranceMinus"] = geom.ToleranceMinus;
                    config.Parameters["TolerancePlus"] = geom.TolerancePlus;
                    break;

                case PlaneFitTool planeFit:
                    config.Parameters["FitMethod"] = planeFit.FitMethod.ToString();
                    config.Parameters["RansacIterations"] = planeFit.RansacIterations;
                    config.Parameters["RansacThreshold"] = planeFit.RansacThreshold;
                    config.Parameters["SampleStride"] = planeFit.SampleStride;
                    config.Parameters["EnableJudgment"] = planeFit.EnableJudgment;
                    config.Parameters["MaxFlatness"] = planeFit.MaxFlatness;
                    break;

                case Geometry3DTool geom3D:
                    config.Parameters["Operation"] = geom3D.Operation.ToString();
                    config.Parameters["UseManualPoints"] = geom3D.UseManualPoints;
                    config.Parameters["PointAX"] = geom3D.PointA.X;
                    config.Parameters["PointAY"] = geom3D.PointA.Y;
                    config.Parameters["PointBX"] = geom3D.PointB.X;
                    config.Parameters["PointBY"] = geom3D.PointB.Y;
                    config.Parameters["SourceAClusterIndex"] = geom3D.SourceAClusterIndex;
                    config.Parameters["SourceBClusterIndex"] = geom3D.SourceBClusterIndex;
                    config.Parameters["EnableJudgment"] = geom3D.EnableJudgment;
                    config.Parameters["ExpectedValue"] = geom3D.ExpectedValue;
                    config.Parameters["ToleranceMinus"] = geom3D.ToleranceMinus;
                    config.Parameters["TolerancePlus"] = geom3D.TolerancePlus;
                    break;

                case OCRTool ocr:
                    config.Parameters["OcrEngine"] = ocr.OcrEngine.ToString();
                    config.Parameters["Language"] = ocr.Language.ToString();
                    config.Parameters["PageSegMode"] = ocr.PageSegMode.ToString();
                    config.Parameters["EngineMode"] = ocr.EngineMode.ToString();
                    config.Parameters["CharacterWhitelist"] = ocr.CharacterWhitelist;
                    config.Parameters["ConfidenceThreshold"] = ocr.ConfidenceThreshold;
                    config.Parameters["AutoPreprocess"] = ocr.AutoPreprocess;
                    config.Parameters["InvertImage"] = ocr.InvertImage;
                    config.Parameters["TargetTextHeight"] = ocr.TargetTextHeight;
                    config.Parameters["DenoiseLevel"] = ocr.DenoiseLevel;
                    config.Parameters["DotMatrixMode"] = ocr.DotMatrixMode;
                    config.Parameters["EnableVerification"] = ocr.EnableVerification;
                    config.Parameters["ExpectedText"] = ocr.ExpectedText;
                    config.Parameters["UseRegexMatch"] = ocr.UseRegexMatch;
                    config.Parameters["DrawOverlay"] = ocr.DrawOverlay;
                    config.Parameters["TessdataPath"] = ocr.TessdataPath;
                    config.Parameters["MaxSideLen"] = ocr.MaxSideLen;
                    config.Parameters["RecognizeWholeRoi"] = ocr.RecognizeWholeRoi;
                    config.Parameters["CustomDetModelPath"] = ocr.CustomDetModelPath;
                    config.Parameters["CustomRecModelPath"] = ocr.CustomRecModelPath;
                    config.Parameters["CustomDictPath"] = ocr.CustomDictPath;
                    config.Parameters["FormatPreset"] = ocr.FormatPreset.ToString();
                    config.Parameters["CustomOutputFormat"] = ocr.CustomOutputFormat;
                    break;

                case VisionTools.ImageProcessing.ImageEnhanceTool enh:
                    config.Parameters["Mode"] = enh.Mode.ToString();
                    config.Parameters["Amount"] = enh.Amount;
                    config.Parameters["BlurKernelSize"] = enh.BlurKernelSize;
                    config.Parameters["Threshold"] = enh.Threshold;
                    break;

                case VisionTools.ImageProcessing.PolarUnwrapTool pol:
                    config.Parameters["CenterX"] = pol.CenterX;
                    config.Parameters["CenterY"] = pol.CenterY;
                    config.Parameters["InnerRadius"] = pol.InnerRadius;
                    config.Parameters["OuterRadius"] = pol.OuterRadius;
                    config.Parameters["StartAngleDeg"] = pol.StartAngleDeg;
                    config.Parameters["Direction"] = pol.Direction.ToString();
                    config.Parameters["OutputWidth"] = pol.OutputWidth;
                    config.Parameters["OutputHeight"] = pol.OutputHeight;
                    break;

                case OCVTool ocv:
                    config.Parameters["MinCharHeight"] = ocv.MinCharHeight;
                    config.Parameters["MaxCharHeight"] = ocv.MaxCharHeight;
                    config.Parameters["MinCharWidth"] = ocv.MinCharWidth;
                    config.Parameters["InvertImage"] = ocv.InvertImage;
                    config.Parameters["MatchThreshold"] = ocv.MatchThreshold;
                    config.Parameters["ExpectedText"] = ocv.ExpectedText;
                    config.Parameters["DrawOverlay"] = ocv.DrawOverlay;
                    config.Parameters["UseSearchRegion"] = ocv.UseSearchRegion;
                    config.Parameters["SearchRegionX"] = ocv.SearchRegionX;
                    config.Parameters["SearchRegionY"] = ocv.SearchRegionY;
                    config.Parameters["SearchRegionWidth"] = ocv.SearchRegionWidth;
                    config.Parameters["SearchRegionHeight"] = ocv.SearchRegionHeight;
                    config.Parameters["FontLibraryJson"] = ocv.FontLibrary.ToJson();
                    break;

                case DetectionTool detection:
                    config.Parameters["ModelPath"] = detection.ModelPath;
                    config.Parameters["InputSize"] = detection.InputSize;
                    config.Parameters["ConfidenceThreshold"] = detection.ConfidenceThreshold;
                    config.Parameters["IouThreshold"] = detection.IouThreshold;
                    config.Parameters["ClassNamesText"] = detection.ClassNamesText;
                    config.Parameters["NgClassesText"] = detection.NgClassesText;
                    config.Parameters["DrawOverlay"] = detection.DrawOverlay;
                    config.Parameters["UseClahe"] = detection.UseClahe;
                    config.Parameters["ClaheClipLimit"] = detection.ClaheClipLimit;
                    config.Parameters["ClaheTileGridSize"] = detection.ClaheTileGridSize;
                    config.Parameters["UsePerClassThresholds"] = detection.UsePerClassThresholds;
                    config.Parameters["UseSahi"] = detection.UseSahi;
                    config.Parameters["SahiTileSize"] = detection.SahiTileSize;
                    config.Parameters["SahiOverlapRatio"] = detection.SahiOverlapRatio;
                    config.Parameters["UseDotAnalysis"] = detection.UseDotAnalysis;
                    config.Parameters["DotDetectionMethod"] = detection.DotDetectionMethod.ToString();
                    config.Parameters["MinDotArea"] = detection.MinDotArea;
                    config.Parameters["MaxDotArea"] = detection.MaxDotArea;
                    config.Parameters["DotCircularityThreshold"] = detection.DotCircularityThreshold;
                    config.Parameters["MinDotDistance"] = detection.MinDotDistance;
                    config.Parameters["DotPatternMetric"] = detection.DotPatternMetric.ToString();
                    config.Parameters["DotPreprocessMode"] = detection.DotPreprocessMode.ToString();
                    config.Parameters["DotClaheClipLimit"] = detection.DotClaheClipLimit;
                    config.Parameters["DotMorphKernelSize"] = detection.DotMorphKernelSize;
                    config.Parameters["DotThresholdMode"] = detection.DotThresholdMode.ToString();
                    config.Parameters["DotAdaptiveBlockSize"] = detection.DotAdaptiveBlockSize;
                    config.Parameters["DotAdaptiveC"] = detection.DotAdaptiveC;
                    // 클래스별 임계값은 "ClassName:threshold" 문자열 리스트로 직렬화
                    config.Parameters["ClassThresholds"] = string.Join(";",
                        detection.ClassThresholds.Select(c =>
                            $"{c.ClassId}|{c.ClassName}|{c.Threshold.ToString(System.Globalization.CultureInfo.InvariantCulture)}"));
                    // Dot 기대값: "ClassId|ClassName|ExpectedCount|CountTolerance|RefAngle|AngleTolerance|CheckAngle"
                    config.Parameters["DotExpectations"] = string.Join(";",
                        detection.DotExpectations.Select(e =>
                        {
                            var inv = System.Globalization.CultureInfo.InvariantCulture;
                            return $"{e.ClassId}|{e.ClassName}|{e.ExpectedCount}|{e.CountTolerance}|" +
                                   $"{e.ReferenceAngle.ToString(inv)}|{e.AngleTolerance.ToString(inv)}|{e.CheckAngle}";
                        }));
                    break;

                case ClassifyTool classify:
                    config.Parameters["ModelPath"] = classify.ModelPath;
                    config.Parameters["InputWidth"] = classify.InputWidth;
                    config.Parameters["InputHeight"] = classify.InputHeight;
                    config.Parameters["ConfidenceThreshold"] = classify.ConfidenceThreshold;
                    config.Parameters["ClassNamesText"] = classify.ClassNamesText;
                    config.Parameters["OkClassesText"] = classify.OkClassesText;
                    config.Parameters["UseImageNetNormalization"] = classify.UseImageNetNormalization;
                    config.Parameters["DrawOverlay"] = classify.DrawOverlay;
                    break;

                case AnomalyTool anomaly:
                    config.Parameters["ModelPath"] = anomaly.ModelPath;
                    config.Parameters["InputSize"] = anomaly.InputSize;
                    config.Parameters["AnomalyThreshold"] = anomaly.AnomalyThreshold;
                    config.Parameters["DrawOverlay"] = anomaly.DrawOverlay;
                    config.Parameters["ShowHeatmap"] = anomaly.ShowHeatmap;
                    config.Parameters["HeatmapOpacity"] = anomaly.HeatmapOpacity;
                    config.Parameters["CalibrationFolder"] = anomaly.CalibrationFolder;
                    config.Parameters["CalibrationSigma"] = anomaly.CalibrationSigma;
                    break;

                case ResultTool resultTool:
                    config.Parameters["JudgmentMode"] = resultTool.JudgmentMode.ToString();
                    break;

                case EnsembleTool ensemble:
                    config.Parameters["Mode"] = ensemble.Mode.ToString();
                    config.Parameters["DetectionWeight"] = ensemble.DetectionWeight;
                    config.Parameters["AnomalyWeight"] = ensemble.AnomalyWeight;
                    config.Parameters["WeightedThreshold"] = ensemble.WeightedThreshold;
                    config.Parameters["DrawOverlay"] = ensemble.DrawOverlay;
                    break;

                case ShapeMatchTool shape:
                    config.Parameters["AngleStep"] = shape.AngleStep;
                    config.Parameters["MinScale"] = shape.MinScale;
                    config.Parameters["MaxScale"] = shape.MaxScale;
                    config.Parameters["ScaleStep"] = shape.ScaleStep;
                    config.Parameters["ScoreThreshold"] = shape.ScoreThreshold;
                    config.Parameters["UseAngleJudgment"] = shape.UseAngleJudgment;
                    config.Parameters["AngleLowerLimit"] = shape.AngleLowerLimit;
                    config.Parameters["AngleUpperLimit"] = shape.AngleUpperLimit;
                    config.Parameters["UseScaleJudgment"] = shape.UseScaleJudgment;
                    config.Parameters["ScaleLowerLimit"] = shape.ScaleLowerLimit;
                    config.Parameters["ScaleUpperLimit"] = shape.ScaleUpperLimit;
                    config.Parameters["NumPyramidLevels"] = shape.NumPyramidLevels;
                    config.Parameters["TopCandidates"] = shape.TopCandidates;
                    config.Parameters["MaxInstances"] = shape.MaxInstances;
                    config.Parameters["NmsDistanceFactor"] = shape.NmsDistanceFactor;
                    config.Parameters["UseSearchRegion"] = shape.UseSearchRegion;
                    config.Parameters["SearchRegionX"] = shape.SearchRegionX;
                    config.Parameters["SearchRegionY"] = shape.SearchRegionY;
                    config.Parameters["SearchRegionWidth"] = shape.SearchRegionWidth;
                    config.Parameters["SearchRegionHeight"] = shape.SearchRegionHeight;
                    if (shape.TemplatePngBytes != null && shape.TemplatePngBytes.Length > 0)
                        config.Parameters["TemplatePngBase64"] = Convert.ToBase64String(shape.TemplatePngBytes);
                    break;

                case SegmentationTool seg:
                    config.Parameters["ModelPath"] = seg.ModelPath;
                    config.Parameters["InputSize"] = seg.InputSize;
                    config.Parameters["UseImageNetNormalization"] = seg.UseImageNetNormalization;
                    config.Parameters["ShowOverlay"] = seg.ShowOverlay;
                    config.Parameters["OverlayOpacity"] = seg.OverlayOpacity;
                    config.Parameters["BackgroundClass"] = seg.BackgroundClass;
                    break;

                case YoloSegTool ys:
                    config.Parameters["ModelPath"] = ys.ModelPath;
                    config.Parameters["InputSize"] = ys.InputSize;
                    config.Parameters["ConfidenceThreshold"] = ys.ConfidenceThreshold;
                    config.Parameters["IouThreshold"] = ys.IouThreshold;
                    config.Parameters["MaskThreshold"] = ys.MaskThreshold;
                    config.Parameters["ShowOverlay"] = ys.ShowOverlay;
                    config.Parameters["OverlayOpacity"] = ys.OverlayOpacity;
                    config.Parameters["DrawBoxes"] = ys.DrawBoxes;
                    config.Parameters["OutputMaskImage"] = ys.OutputMaskImage;
                    break;

                case RfdetrSegTool rs:
                    config.Parameters["ModelPath"] = rs.ModelPath;
                    // InputSize 도 담는다. 모델을 열면 ONNX 값으로 덮이지만, 레시피 로드의
                    // Prefetch 는 모델을 열기 전에 이 값으로 예열한다.
                    config.Parameters["InputSize"] = rs.InputSize;
                    config.Parameters["ConfidenceThreshold"] = rs.ConfidenceThreshold;
                    config.Parameters["MaxInstances"] = rs.MaxInstances;
                    config.Parameters["ShowOverlay"] = rs.ShowOverlay;
                    config.Parameters["OverlayOpacity"] = rs.OverlayOpacity;
                    config.Parameters["DrawBoxes"] = rs.DrawBoxes;
                    config.Parameters["OutputMaskImage"] = rs.OutputMaskImage;
                    break;

                case VisionTools.PointCloud.PointCloudFilterTool pcf:
                    config.Parameters["EnableVoxelGrid"] = pcf.EnableVoxelGrid;
                    config.Parameters["VoxelSize"] = pcf.VoxelSize;
                    config.Parameters["EnableSor"] = pcf.EnableSor;
                    config.Parameters["SorK"] = pcf.SorK;
                    config.Parameters["SorStddev"] = pcf.SorStddev;
                    break;

                case VisionTools.PointCloud.PointCloudRegistrationTool pcr:
                    config.Parameters["ReferencePath"] = pcr.ReferencePath;
                    config.Parameters["MaxIterations"] = pcr.MaxIterations;
                    config.Parameters["Tolerance"] = pcr.Tolerance;
                    config.Parameters["ApplyTransformToSource"] = pcr.ApplyTransformToSource;
                    config.Parameters["EnableCoarseAlignment"] = pcr.EnableCoarseAlignment;
                    config.Parameters["ConfidenceDistanceMm"] = pcr.ConfidenceDistanceMm;
                    config.Parameters["EnableJudgment"] = pcr.EnableJudgment;
                    config.Parameters["MinConfidence"] = pcr.MinConfidence;
                    break;

                case VisionTools.PointCloud.PointCloudDeviationTool pcd:
                    config.Parameters["ReferencePath"] = pcd.ReferencePath;
                    config.Parameters["ToleranceMm"] = pcd.ToleranceMm;
                    config.Parameters["HeatmapRangeMm"] = pcd.HeatmapRangeMm;
                    config.Parameters["MaxDefectRatioPercent"] = pcd.MaxDefectRatioPercent;
                    config.Parameters["OutputMode"] = pcd.OutputMode.ToString();
                    break;

                case VisionTools.PointCloud.PointCloudClusterTool pcc:
                    config.Parameters["Tolerance"] = pcc.Tolerance;
                    config.Parameters["MinPoints"] = pcc.MinPoints;
                    config.Parameters["MaxPoints"] = pcc.MaxPoints;
                    config.Parameters["MaxReportedClusters"] = pcc.MaxReportedClusters;
                    config.Parameters["OutputMode"] = pcc.OutputMode.ToString();
                    config.Parameters["ScaleMode"] = pcc.ScaleMode.ToString();
                    config.Parameters["XyScale"] = pcc.XyScale;
                    config.Parameters["DrawOverlay"] = pcc.DrawOverlay;
                    config.Parameters["EnableJudgment"] = pcc.EnableJudgment;
                    config.Parameters["UseCountJudgment"] = pcc.UseCountJudgment;
                    config.Parameters["CountMode"] = pcc.CountMode.ToString();
                    config.Parameters["ExpectedCount"] = pcc.ExpectedCount;
                    config.Parameters["ExpectedCountMax"] = pcc.ExpectedCountMax;
                    config.Parameters["UseSizeJudgment"] = pcc.UseSizeJudgment;
                    config.Parameters["ExpectedLength"] = pcc.ExpectedLength;
                    config.Parameters["ExpectedWidth"] = pcc.ExpectedWidth;
                    config.Parameters["SizeToleranceMinus"] = pcc.SizeToleranceMinus;
                    config.Parameters["SizeTolerancePlus"] = pcc.SizeTolerancePlus;
                    break;

                case VisionTools.PointCloud.PointCloudLineFitTool pcl:
                    config.Parameters["DistanceThreshold"] = pcl.DistanceThreshold;
                    config.Parameters["Iterations"] = pcl.Iterations;
                    config.Parameters["MinInliers"] = pcl.MinInliers;
                    config.Parameters["DrawOverlay"] = pcl.DrawOverlay;
                    config.Parameters["EnableJudgment"] = pcl.EnableJudgment;
                    config.Parameters["MaxStraightness"] = pcl.MaxStraightness;
                    break;

                case VisionTools.PointCloud.PointCloudMaskCropTool pcm:
                    config.Parameters["InvertMask"] = pcm.InvertMask;
                    config.Parameters["MinMaskValue"] = pcm.MinMaskValue;
                    config.Parameters["DilatePixels"] = pcm.DilatePixels;
                    config.Parameters["SkipInvalidZ"] = pcm.SkipInvalidZ;
                    config.Parameters["CombineMode"] = pcm.CombineMode.ToString();
                    break;

                case VisionTools.Calibration.ImageRectifyTool rectify:
                    config.Parameters["Undistort"] = rectify.Undistort;
                    config.Parameters["ApplyHomography"] = rectify.ApplyHomography;
                    break;

                case VisionTools.Color.ColorMatchTool cmTool:
                    config.Parameters["ColorTolerance"] = cmTool.ColorTolerance;
                    config.Parameters["MorphKernelSize"] = cmTool.MorphKernelSize;
                    config.Parameters["ShowOverlay"] = cmTool.ShowOverlay;
                    config.Parameters["OverlayOpacity"] = cmTool.OverlayOpacity;
                    config.Parameters["UseSearchRegion"] = cmTool.UseSearchRegion;
                    config.Parameters["SearchRegionX"] = cmTool.SearchRegionX;
                    config.Parameters["SearchRegionY"] = cmTool.SearchRegionY;
                    config.Parameters["SearchRegionWidth"] = cmTool.SearchRegionWidth;
                    config.Parameters["SearchRegionHeight"] = cmTool.SearchRegionHeight;
                    var cmModelList = new List<Dictionary<string, object>>();
                    foreach (var m in cmTool.Models)
                    {
                        cmModelList.Add(new Dictionary<string, object>
                        {
                            ["Name"] = m.Name,
                            ["IsEnabled"] = m.IsEnabled,
                            ["MeanL"] = m.MeanL,
                            ["MeanA"] = m.MeanA,
                            ["MeanB"] = m.MeanB
                        });
                    }
                    config.Parameters["Models"] = cmModelList;
                    int cmSelIdx = cmTool.SelectedModel != null ? cmTool.Models.IndexOf(cmTool.SelectedModel) : 0;
                    config.Parameters["SelectedModelIndex"] = cmSelIdx;
                    break;

                case VisionTools.Color.ColorExtractTool cx:
                    config.Parameters["MorphKernelSize"] = cx.MorphKernelSize;
                    config.Parameters["InvertMask"] = cx.InvertMask;
                    config.Parameters["ShowOverlay"] = cx.ShowOverlay;
                    config.Parameters["OverlayOpacity"] = cx.OverlayOpacity;
                    config.Parameters["UseSearchRegion"] = cx.UseSearchRegion;
                    config.Parameters["SearchRegionX"] = cx.SearchRegionX;
                    config.Parameters["SearchRegionY"] = cx.SearchRegionY;
                    config.Parameters["SearchRegionWidth"] = cx.SearchRegionWidth;
                    config.Parameters["SearchRegionHeight"] = cx.SearchRegionHeight;
                    // Models 컬렉션 직렬화 (Dictionary 리스트)
                    var modelList = new List<Dictionary<string, object>>();
                    foreach (var m in cx.Models)
                    {
                        modelList.Add(new Dictionary<string, object>
                        {
                            ["Name"] = m.Name,
                            ["IsEnabled"] = m.IsEnabled,
                            ["HueMin"] = m.HueMin,
                            ["HueMax"] = m.HueMax,
                            ["SaturationMin"] = m.SaturationMin,
                            ["SaturationMax"] = m.SaturationMax,
                            ["ValueMin"] = m.ValueMin,
                            ["ValueMax"] = m.ValueMax
                        });
                    }
                    config.Parameters["Models"] = modelList;
                    int selectedIdx = cx.SelectedModel != null ? cx.Models.IndexOf(cx.SelectedModel) : 0;
                    config.Parameters["SelectedModelIndex"] = selectedIdx;
                    break;

                default:
                    // Unknown tool type - save what we can
                    break;
            }

            // Web 파라미터 연동 (LinkedParamCodes)
            if (tool.LinkedParamCodes != null && tool.LinkedParamCodes.Count > 0)
                config.LinkedParamCodes = new Dictionary<string, int>(tool.LinkedParamCodes);

            // Fixture 기준 좌표 저장 (Coordinates 연결에 의한 ROI 오프셋 기준점)
            if (tool.HasFixtureBaseROI)
            {
                config.Parameters["_FixtureRefX"] = tool.FixtureRefX;
                config.Parameters["_FixtureRefY"] = tool.FixtureRefY;
                config.Parameters["_FixtureRefAngle"] = tool.FixtureRefAngle;
                config.Parameters["_FixtureBaseROIX"] = tool.FixtureBaseROI.X;
                config.Parameters["_FixtureBaseROIY"] = tool.FixtureBaseROI.Y;
                config.Parameters["_FixtureBaseROIW"] = tool.FixtureBaseROI.Width;
                config.Parameters["_FixtureBaseROIH"] = tool.FixtureBaseROI.Height;
                // 기준 기울기도 함께 — 빠지면 재로드 후 Fixture 가 0 에 delta 를 더해
                // 회전 ROI 도구의 각도를 통째로 날린다 (현장 확인 2026-09-22).
                config.Parameters["_FixtureBaseROIAngle"] = tool.FixtureBaseROIAngle;
            }

            return config;
        }

        #endregion

        #region Deserialize (ToolConfig → VisionToolBase)

        /// <summary>
        /// ToolConfig를 VisionToolBase 인스턴스로 복원
        /// </summary>
        public static VisionToolBase? DeserializeTool(ToolConfig config)
        {
            VisionToolBase? tool = config.ToolType switch
            {
                "GrayscaleTool" => DeserializeGrayscaleTool(config),
                "BlurTool" => DeserializeBlurTool(config),
                "ThresholdTool" => DeserializeThresholdTool(config),
                "EdgeDetectionTool" => DeserializeEdgeDetectionTool(config),
                "MorphologyTool" => DeserializeMorphologyTool(config),
                "HistogramTool" => DeserializeHistogramTool(config),
                "FeatureMatchTool" => DeserializeFeatureMatchTool(config),
                "BlobTool" => DeserializeBlobTool(config),
                "CaliperTool" => DeserializeCaliperTool(config),
                "LineFitTool" => DeserializeLineFitTool(config),
                "CircleFitTool" => DeserializeCircleFitTool(config),
                "HeightSlicerTool" => DeserializeHeightSlicerTool(config),
                "CodeReaderTool" => DeserializeCodeReaderTool(config),
                "MatchAlignTool" => DeserializeMatchAlignTool(config),
                "MultiStepAlignTool" => DeserializeMultiStepAlignTool(config),
                "GeometryTool" => DeserializeGeometryTool(config),
                "PlaneFitTool" => DeserializePlaneFitTool(config),
                "Geometry3DTool" => DeserializeGeometry3DTool(config),
                "OCRTool" => DeserializeOCRTool(config),
                "OCVTool" => DeserializeOCVTool(config),
                "ImageEnhanceTool" => DeserializeImageEnhanceTool(config),
                "PolarUnwrapTool" => DeserializePolarUnwrapTool(config),
                "DetectionTool" => DeserializeDetectionTool(config),
                "ClassifyTool" => DeserializeClassifyTool(config),
                "AnomalyTool" => DeserializeAnomalyTool(config),
                "EnsembleTool" => DeserializeEnsembleTool(config),
                "ResultTool" => DeserializeResultTool(config),
                "ShapeMatchTool" => DeserializeShapeMatchTool(config),
                "SegmentationTool" => DeserializeSegmentationTool(config),
                "YoloSegTool" => DeserializeYoloSegTool(config),
                "RfdetrSegTool" => DeserializeRfdetrSegTool(config),
                "ImageRectifyTool" => DeserializeImageRectifyTool(config),
                "PointCloudFilterTool" => DeserializePointCloudFilterTool(config),
                "PointCloudRegistrationTool" => DeserializePointCloudRegistrationTool(config),
                "PointCloudClusterTool" => DeserializePointCloudClusterTool(config),
                "PointCloudLineFitTool" => DeserializePointCloudLineFitTool(config),
                "PointCloudDeviationTool" => DeserializePointCloudDeviationTool(config),
                "PointCloudMaskCropTool" => DeserializePointCloudMaskCropTool(config),
                "ColorExtractTool" => DeserializeColorExtractTool(config),
                "ColorMatchTool" => DeserializeColorMatchTool(config),
                "PhotometricStereoTool" => DeserializePhotometricStereoTool(config),
                _ => null
            };

            if (tool != null)
            {
                ApplyBaseProperties(tool, config);
            }

            return tool;
        }

        private static void ApplyBaseProperties(VisionToolBase tool, ToolConfig config)
        {
            tool.Id = config.Id;
            tool.Name = config.Name;
            tool.IsEnabled = config.IsEnabled;
            tool.X = config.X;
            tool.Y = config.Y;
            tool.UseROI = config.UseROI;
            tool.ROI = new Rect(config.ROIX, config.ROIY, config.ROIWidth, config.ROIHeight);
            tool.ROIAngle = config.ROIAngle;
            tool.ROICenterX = config.ROICenterX;
            tool.ROICenterY = config.ROICenterY;
            tool.AssociatedROIShape = ReadROIShape(tool, config);

            // FeatureMatch 구 레시피: 학습 원점이 없던 모델을 이제 확정된 ROI 로 재계산 (2026-09-04)
            if (tool is FeatureMatchTool legacyFm)
                legacyFm.FixLegacyTrainedOrigins();

            // PLC 매핑 복원 (1:N)
            if (config.PlcMappings != null && config.PlcMappings.Count > 0)
            {
                foreach (var m in config.PlcMappings)
                {
                    tool.PlcMappings.Add(new PlcResultMapping
                    {
                        ResultKey = m.ResultKey,
                        // Phase B — DeviceId 누락(기존 레시피) 시 기본 "MainPLC" 로 폴백.
                        DeviceId = string.IsNullOrWhiteSpace(m.DeviceId) ? "MainPLC" : m.DeviceId,
                        PlcAddress = m.PlcAddress,
                        DataType = m.DataType
                    });
                }
            }
            else if (!string.IsNullOrEmpty(config.ResultPlcAddress))
            {
                // 레거시 단일 매핑 → 1항목 마이그레이션
                tool.PlcMappings.Add(new PlcResultMapping
                {
                    ResultKey = config.ResultDataKey ?? "Success",
                    DeviceId = "MainPLC",
                    PlcAddress = config.ResultPlcAddress,
                    DataType = config.ResultDataType
                });
            }

            // Web 파라미터 연동 복원 (LinkedParamCodes)
            if (config.LinkedParamCodes != null && config.LinkedParamCodes.Count > 0)
            {
                tool.LinkedParamCodes = new Dictionary<string, int>(config.LinkedParamCodes);

                // 레거시 정리: BlobTool 의 MinArea/MaxArea 는 필터 파라미터라 Web 연동 대상이
                // 아니다 — 연동 대상은 판정 기준값(ExpectedArea/Tolerance). 과거 UI 에서 걸어둔
                // 링크가 레시피에 남아 있으면 매 동기화마다 필터값을 덮어쓰므로 로드 시 제거.
                if (tool is VisionTools.BlobAnalysis.BlobTool)
                {
                    tool.LinkedParamCodes.Remove("MinArea");
                    tool.LinkedParamCodes.Remove("MaxArea");
                }
            }

            // Fixture 기준 좌표 복원 (레시피에 저장된 경우)
            if (config.Parameters.TryGetValue("_FixtureRefX", out var frx))
            {
                tool.HasFixtureBaseROI = true;
                tool.FixtureRefX = GetDouble(frx);
                if (config.Parameters.TryGetValue("_FixtureRefY", out var fry))
                    tool.FixtureRefY = GetDouble(fry);
                if (config.Parameters.TryGetValue("_FixtureRefAngle", out var fra))
                    tool.FixtureRefAngle = GetDouble(fra);
                if (config.Parameters.TryGetValue("_FixtureBaseROIX", out var brx) &&
                    config.Parameters.TryGetValue("_FixtureBaseROIY", out var bry) &&
                    config.Parameters.TryGetValue("_FixtureBaseROIW", out var brw) &&
                    config.Parameters.TryGetValue("_FixtureBaseROIH", out var brh))
                {
                    tool.FixtureBaseROI = new Rect(GetInt(brx), GetInt(bry), GetInt(brw), GetInt(brh));
                }
                else
                {
                    // fallback: 현재 ROI를 base로 사용
                    tool.FixtureBaseROI = tool.ROI;
                }

                // 기준 기울기. 이 키가 없는 기존 레시피는 저장된 ROIAngle 이 곧 기준각이다
                // (Fixture 가 적용되기 전 사용자가 세팅한 각도). 0 으로 두면 재로드 직후
                // 첫 실행에서 회전 ROI 가 축정렬로 펴져 캘리퍼가 반대 방향을 훑는다.
                tool.FixtureBaseROIAngle =
                    config.Parameters.TryGetValue("_FixtureBaseROIAngle", out var bra)
                        ? GetDouble(bra)
                        : tool.ROIAngle;
            }
        }

        private static GrayscaleTool DeserializeGrayscaleTool(ToolConfig config)
        {
            return new GrayscaleTool();
        }

        private static BlurTool DeserializeBlurTool(ToolConfig config)
        {
            var tool = new BlurTool();
            var p = config.Parameters;

            if (p.TryGetValue("BlurType", out var blurType))
                tool.BlurType = Enum.Parse<BlurType>(GetString(blurType));
            if (p.TryGetValue("KernelSize", out var kernelSize))
                tool.KernelSize = GetInt(kernelSize);
            if (p.TryGetValue("SigmaX", out var sigmaX))
                tool.SigmaX = GetDouble(sigmaX);
            if (p.TryGetValue("SigmaY", out var sigmaY))
                tool.SigmaY = GetDouble(sigmaY);
            if (p.TryGetValue("SigmaColor", out var sigmaColor))
                tool.SigmaColor = GetDouble(sigmaColor);
            if (p.TryGetValue("SigmaSpace", out var sigmaSpace))
                tool.SigmaSpace = GetDouble(sigmaSpace);

            return tool;
        }

        private static VisionTools.SurfaceAnalysis.PhotometricStereoTool DeserializePhotometricStereoTool(ToolConfig config)
        {
            var tool = new VisionTools.SurfaceAnalysis.PhotometricStereoTool();
            var p = config.Parameters;

            if (p.TryGetValue("OutputType", out var outputType))
                tool.OutputType = Enum.Parse<VisionTools.SurfaceAnalysis.PsOutputType>(GetString(outputType));
            if (p.TryGetValue("CurvatureGain", out var curvatureGain))
                tool.CurvatureGain = GetDouble(curvatureGain);
            if (p.TryGetValue("ShadowThreshold", out var shadowThreshold))
                tool.ShadowThreshold = GetInt(shadowThreshold);
            if (p.TryGetValue("HighlightThreshold", out var highlightThreshold))
                tool.HighlightThreshold = GetInt(highlightThreshold);

            if (p.TryGetValue("Lights", out var lights))
            {
                var json = GetString(lights);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    var list = System.Text.Json.JsonSerializer
                        .Deserialize<List<VisionTools.SurfaceAnalysis.LightSample>>(json);
                    if (list != null)
                    {
                        tool.Lights.Clear();
                        foreach (var l in list) tool.Lights.Add(l);
                    }
                }
            }

            return tool;
        }

        private static ThresholdTool DeserializeThresholdTool(ToolConfig config)
        {
            var tool = new ThresholdTool();
            var p = config.Parameters;

            if (p.TryGetValue("ThresholdValue", out var thresholdValue))
                tool.ThresholdValue = GetDouble(thresholdValue);
            if (p.TryGetValue("MaxValue", out var maxValue))
                tool.MaxValue = GetDouble(maxValue);
            if (p.TryGetValue("ThresholdType", out var thresholdType))
                tool.ThresholdType = Enum.Parse<ThresholdType>(GetString(thresholdType));
            if (p.TryGetValue("UseOtsu", out var useOtsu))
                tool.UseOtsu = GetBool(useOtsu);
            if (p.TryGetValue("UseAdaptive", out var useAdaptive))
                tool.UseAdaptive = GetBool(useAdaptive);
            if (p.TryGetValue("AdaptiveMethod", out var adaptiveMethod))
                tool.AdaptiveMethod = Enum.Parse<AdaptiveThresholdTypes>(GetString(adaptiveMethod));
            if (p.TryGetValue("BlockSize", out var blockSize))
                tool.BlockSize = GetInt(blockSize);
            if (p.TryGetValue("CValue", out var cValue))
                tool.CValue = GetDouble(cValue);

            return tool;
        }

        private static EdgeDetectionTool DeserializeEdgeDetectionTool(ToolConfig config)
        {
            var tool = new EdgeDetectionTool();
            var p = config.Parameters;

            if (p.TryGetValue("Method", out var method))
                tool.Method = Enum.Parse<EdgeDetectionMethod>(GetString(method));
            if (p.TryGetValue("CannyThreshold1", out var ct1))
                tool.CannyThreshold1 = GetDouble(ct1);
            if (p.TryGetValue("CannyThreshold2", out var ct2))
                tool.CannyThreshold2 = GetDouble(ct2);
            if (p.TryGetValue("CannyApertureSize", out var cas))
                tool.CannyApertureSize = GetInt(cas);
            if (p.TryGetValue("L2Gradient", out var l2))
                tool.L2Gradient = GetBool(l2);
            if (p.TryGetValue("SobelKernelSize", out var sks))
                tool.SobelKernelSize = GetInt(sks);
            if (p.TryGetValue("Dx", out var dx))
                tool.Dx = GetInt(dx);
            if (p.TryGetValue("Dy", out var dy))
                tool.Dy = GetInt(dy);

            return tool;
        }

        private static MorphologyTool DeserializeMorphologyTool(ToolConfig config)
        {
            var tool = new MorphologyTool();
            var p = config.Parameters;

            if (p.TryGetValue("Operation", out var operation))
                tool.Operation = Enum.Parse<MorphologyOperation>(GetString(operation));
            if (p.TryGetValue("KernelShape", out var kernelShape))
                tool.KernelShape = Enum.Parse<MorphShapes>(GetString(kernelShape));
            if (p.TryGetValue("KernelWidth", out var kw))
                tool.KernelWidth = GetInt(kw);
            if (p.TryGetValue("KernelHeight", out var kh))
                tool.KernelHeight = GetInt(kh);
            if (p.TryGetValue("Iterations", out var iter))
                tool.Iterations = GetInt(iter);

            return tool;
        }

        private static HistogramTool DeserializeHistogramTool(ToolConfig config)
        {
            var tool = new HistogramTool();
            var p = config.Parameters;

            if (p.TryGetValue("Operation", out var operation))
                tool.Operation = Enum.Parse<HistogramOperation>(GetString(operation));
            if (p.TryGetValue("ClipLimit", out var clipLimit))
                tool.ClipLimit = GetDouble(clipLimit);
            if (p.TryGetValue("TileGridWidth", out var tgw))
                tool.TileGridWidth = GetInt(tgw);
            if (p.TryGetValue("TileGridHeight", out var tgh))
                tool.TileGridHeight = GetInt(tgh);

            return tool;
        }

        private static FeatureMatchTool DeserializeFeatureMatchTool(ToolConfig config)
        {
            var tool = new FeatureMatchTool();
            var p = config.Parameters;

            if (p.TryGetValue("CannyLow", out var cannyLow))
                tool.CannyLow = GetDouble(cannyLow);
            if (p.TryGetValue("CannyHigh", out var cannyHigh))
                tool.CannyHigh = GetDouble(cannyHigh);
            if (p.TryGetValue("AngleStart", out var angleStart))
                tool.AngleStart = GetDouble(angleStart);
            if (p.TryGetValue("AngleExtent", out var angleExtent))
                tool.AngleExtent = GetDouble(angleExtent);
            if (p.TryGetValue("AngleStep", out var angleStep))
                tool.AngleStep = GetDouble(angleStep);
            if (p.TryGetValue("MinScale", out var minScale))
                tool.MinScale = GetDouble(minScale);
            if (p.TryGetValue("MaxScale", out var maxScale))
                tool.MaxScale = GetDouble(maxScale);
            if (p.TryGetValue("ScaleStep", out var scaleStep))
                tool.ScaleStep = GetDouble(scaleStep);
            if (p.TryGetValue("ScoreThreshold", out var scoreThreshold))
                tool.ScoreThreshold = GetDouble(scoreThreshold);
            if (p.TryGetValue("MaxInstances", out var maxInst))
                tool.MaxInstances = GetInt(maxInst);
            if (p.TryGetValue("NmsDistanceFactor", out var nmsDist))
                tool.NmsDistanceFactor = GetDouble(nmsDist);
            if (p.TryGetValue("MinCoverage", out var minCov))
                tool.MinCoverage = GetDouble(minCov);
            if (p.TryGetValue("UseAngleJudgment", out var uaj))
                tool.UseAngleJudgment = GetBool(uaj);
            if (p.TryGetValue("AngleLowerLimit", out var all2))
                tool.AngleLowerLimit = GetDouble(all2);
            if (p.TryGetValue("AngleUpperLimit", out var aul))
                tool.AngleUpperLimit = GetDouble(aul);
            if (p.TryGetValue("UseScaleJudgment", out var usj))
                tool.UseScaleJudgment = GetBool(usj);
            if (p.TryGetValue("ScaleLowerLimit", out var sll))
                tool.ScaleLowerLimit = GetDouble(sll);
            if (p.TryGetValue("ScaleUpperLimit", out var sul))
                tool.ScaleUpperLimit = GetDouble(sul);
            if (p.TryGetValue("NumLevels", out var numLevels))
                tool.NumLevels = GetInt(numLevels);
            if (p.TryGetValue("Greediness", out var greediness))
                tool.Greediness = GetDouble(greediness);
            if (p.TryGetValue("MaxModelPoints", out var maxModelPoints))
                tool.MaxModelPoints = GetInt(maxModelPoints);
            if (p.TryGetValue("UseSearchRegion", out var useSearchRegion))
                tool.UseSearchRegion = GetBool(useSearchRegion);
            if (p.TryGetValue("SearchRegionX", out var srx))
                tool.SearchRegionX = GetInt(srx);
            if (p.TryGetValue("SearchRegionY", out var sry))
                tool.SearchRegionY = GetInt(sry);
            if (p.TryGetValue("SearchRegionWidth", out var srw))
                tool.SearchRegionWidth = GetInt(srw);
            if (p.TryGetValue("SearchRegionHeight", out var srh))
                tool.SearchRegionHeight = GetInt(srh);
            if (p.TryGetValue("UseContrastInvariant", out var uci))
                tool.UseContrastInvariant = GetBool(uci);
            if (p.TryGetValue("CurvatureWeight", out var cw))
                tool.CurvatureWeight = GetDouble(cw);
            if (p.TryGetValue("IsAutoTuneEnabled", out var iate))
                tool.IsAutoTuneEnabled = GetBool(iate);
            if (p.TryGetValue("ReferenceImagePath", out var rip))
            {
                var refPath = GetString(rip);
                if (!string.IsNullOrEmpty(refPath))
                    tool.ReferenceImagePath = refPath;
            }

            if (p.TryGetValue("RetrainOriginMode", out var rom) &&
                Enum.TryParse<VisionTools.PatternMatching.RetrainOriginMode>(GetString(rom), out var romVal))
                tool.RetrainOriginMode = romVal;

            // Restore trained models from serialized data
            if (p.TryGetValue("Models", out var modelsObj))
            {
                var modelEntries = GetModelList(modelsObj);
                foreach (var entry in modelEntries)
                {
                    string modelName = "";
                    bool modelEnabled = true;
                    Mat? templateImage = null;
                    Mat? trainMask = null;

                    if (entry.TryGetValue("Name", out var nameVal))
                        modelName = GetString(nameVal);
                    if (entry.TryGetValue("IsEnabled", out var enabledVal))
                        modelEnabled = GetBool(enabledVal);

                    if (entry.TryGetValue("TemplateImageBase64", out var b64Val))
                    {
                        var b64 = GetString(b64Val);
                        if (!string.IsNullOrEmpty(b64))
                        {
                            var pngBytes = Convert.FromBase64String(b64);
                            templateImage = Cv2.ImDecode(pngBytes, ImreadModes.Unchanged);
                        }
                    }

                    // 학습 마스크 — 재학습(TrainPattern)에 함께 넘겨야 마스크 적용 모델로 복원됨
                    if (entry.TryGetValue("TrainMaskBase64", out var maskB64Val))
                    {
                        var maskB64 = GetString(maskB64Val);
                        if (!string.IsNullOrEmpty(maskB64))
                        {
                            var maskBytes = Convert.FromBase64String(maskB64);
                            trainMask = Cv2.ImDecode(maskBytes, ImreadModes.Grayscale);
                        }
                    }

                    if (templateImage != null && !templateImage.Empty())
                    {
                        tool.TrainPattern(templateImage, null, trainMask);
                        templateImage.Dispose();
                        var lastModel = tool.Models.LastOrDefault();
                        if (lastModel != null)
                        {
                            lastModel.Name = modelName;
                            lastModel.IsEnabled = modelEnabled;
                            // 저장된 학습 원점이 있으면 재학습이 재계산한 값 대신 그대로 복원
                            if (entry.TryGetValue("TrainedCenterX", out var tcx) &&
                                entry.TryGetValue("TrainedCenterY", out var tcy))
                            {
                                lastModel.TrainedCenterX = GetDouble(tcx);
                                lastModel.TrainedCenterY = GetDouble(tcy);
                            }
                            else
                            {
                                // 구 레시피 — ROI 는 ApplyBaseProperties 에서 나중에 들어오므로 그때 재계산
                                lastModel.NeedsLegacyOriginFix = true;
                            }
                            if (entry.TryGetValue("TrainedAngle", out var tang))
                                lastModel.TrainedAngle = GetDouble(tang);
                        }
                    }
                    trainMask?.Dispose();
                }
            }

            return tool;
        }

        private static BlobTool DeserializeBlobTool(ToolConfig config)
        {
            var tool = new BlobTool();
            var p = config.Parameters;

            if (p.TryGetValue("UseInternalThreshold", out var uit))
                tool.UseInternalThreshold = GetBool(uit);
            if (p.TryGetValue("ThresholdValue", out var tv))
                tool.ThresholdValue = GetDouble(tv);
            if (p.TryGetValue("SegmentationPolarity", out var sp))
                tool.SegmentationPolarity = Enum.Parse<SegmentationPolarity>(GetString(sp));
            else if (p.TryGetValue("InvertPolarity", out var ip))
                tool.SegmentationPolarity = GetBool(ip)
                    ? SegmentationPolarity.DarkOnLight
                    : SegmentationPolarity.LightOnDark;
            if (p.TryGetValue("MinArea", out var minArea))
                tool.MinArea = GetDouble(minArea);
            if (p.TryGetValue("MaxArea", out var maxArea))
                tool.MaxArea = GetDouble(maxArea);
            if (p.TryGetValue("MinPerimeter", out var minPerimeter))
                tool.MinPerimeter = GetDouble(minPerimeter);
            if (p.TryGetValue("MaxPerimeter", out var maxPerimeter))
                tool.MaxPerimeter = GetDouble(maxPerimeter);
            if (p.TryGetValue("MinCircularity", out var minCirc))
                tool.MinCircularity = GetDouble(minCirc);
            if (p.TryGetValue("MaxCircularity", out var maxCirc))
                tool.MaxCircularity = GetDouble(maxCirc);
            if (p.TryGetValue("MinAspectRatio", out var minAr))
                tool.MinAspectRatio = GetDouble(minAr);
            if (p.TryGetValue("MaxAspectRatio", out var maxAr))
                tool.MaxAspectRatio = GetDouble(maxAr);
            if (p.TryGetValue("MinConvexity", out var minConv))
                tool.MinConvexity = GetDouble(minConv);
            if (p.TryGetValue("MaxBlobCount", out var maxBlobCount))
                tool.MaxBlobCount = GetInt(maxBlobCount);
            if (p.TryGetValue("SortBy", out var sortBy))
                tool.SortBy = Enum.Parse<BlobSortBy>(GetString(sortBy));
            if (p.TryGetValue("SortDescending", out var sortDesc))
                tool.SortDescending = GetBool(sortDesc);
            if (p.TryGetValue("RetrievalMode", out var retrievalMode))
                tool.RetrievalMode = Enum.Parse<RetrievalModes>(GetString(retrievalMode));
            if (p.TryGetValue("ApproximationMode", out var approxMode))
                tool.ApproximationMode = Enum.Parse<ContourApproximationModes>(GetString(approxMode));
            if (p.TryGetValue("DrawContours", out var dc))
                tool.DrawContours = GetBool(dc);
            if (p.TryGetValue("DrawBoundingBox", out var dbb))
                tool.DrawBoundingBox = GetBool(dbb);
            if (p.TryGetValue("DrawCenterPoint", out var dcp))
                tool.DrawCenterPoint = GetBool(dcp);
            if (p.TryGetValue("DrawLabels", out var dl))
                tool.DrawLabels = GetBool(dl);
            if (p.TryGetValue("EnableJudgment", out var ej))
                tool.EnableJudgment = GetBool(ej);
            if (p.TryGetValue("UseAreaJudgment", out var uaj))
                tool.UseAreaJudgment = GetBool(uaj);
            if (p.TryGetValue("ExpectedArea", out var ea))
                tool.ExpectedArea = GetDouble(ea);
            if (p.TryGetValue("AreaTolerancePlus", out var atp))
                tool.AreaTolerancePlus = GetDouble(atp);
            else if (p.TryGetValue("AreaTolerance", out var at))
                tool.AreaTolerancePlus = GetDouble(at);
            if (p.TryGetValue("AreaToleranceMinus", out var atm))
                tool.AreaToleranceMinus = GetDouble(atm);
            else if (p.TryGetValue("AreaTolerance", out var at2))
                tool.AreaToleranceMinus = GetDouble(at2);
            if (p.TryGetValue("UseCountJudgment", out var ucj))
                tool.UseCountJudgment = GetBool(ucj);
            if (p.TryGetValue("CountMode", out var cm))
                tool.CountMode = Enum.Parse<CountJudgmentMode>(GetString(cm));
            if (p.TryGetValue("ExpectedCount", out var ec))
                tool.ExpectedCount = GetInt(ec);
            if (p.TryGetValue("ExpectedCountMax", out var ecm))
                tool.ExpectedCountMax = GetInt(ecm);
            if (p.TryGetValue("CountUpperTol", out var cut))
                tool.CountUpperTol = GetInt(cut);
            if (p.TryGetValue("CountLowerTol", out var clt))
                tool.CountLowerTol = GetInt(clt);

            return tool;
        }

        private static CaliperTool DeserializeCaliperTool(ToolConfig config)
        {
            var tool = new CaliperTool();
            var p = config.Parameters;

            double spx = 0, spy = 0, epx = 100, epy = 0;
            if (p.TryGetValue("StartPointX", out var spxVal)) spx = GetDouble(spxVal);
            if (p.TryGetValue("StartPointY", out var spyVal)) spy = GetDouble(spyVal);
            if (p.TryGetValue("EndPointX", out var epxVal)) epx = GetDouble(epxVal);
            if (p.TryGetValue("EndPointY", out var epyVal)) epy = GetDouble(epyVal);
            tool.StartPoint = new Point2d(spx, spy);
            tool.EndPoint = new Point2d(epx, epy);

            if (p.TryGetValue("SearchWidth", out var sw))
                tool.SearchWidth = GetDouble(sw);
            if (p.TryGetValue("Polarity", out var polarity))
                tool.Polarity = Enum.Parse<EdgePolarity>(GetString(polarity));
            if (p.TryGetValue("EdgeThreshold", out var et))
                tool.EdgeThreshold = GetDouble(et);
            if (p.TryGetValue("FilterHalfWidth", out var fhw))
                tool.FilterHalfWidth = GetInt(fhw);
            if (p.TryGetValue("Mode", out var mode))
                tool.Mode = Enum.Parse<CaliperMode>(GetString(mode));
            if (p.TryGetValue("ExpectedWidth", out var ew))
                tool.ExpectedWidth = GetDouble(ew);
            if (p.TryGetValue("WidthTolerance", out var wt))
                tool.WidthTolerance = GetDouble(wt);
            if (p.TryGetValue("MaxEdges", out var me))
                tool.MaxEdges = GetInt(me);
            if (p.TryGetValue("ScorerMode", out var sm))
                tool.ScorerMode = Enum.Parse<ScorerMode>(GetString(sm));
            if (p.TryGetValue("ExpectedPosition", out var ep))
                tool.ExpectedPosition = GetDouble(ep);
            if (p.TryGetValue("ContrastWeight", out var cw))
                tool.ContrastWeight = GetDouble(cw);
            if (p.TryGetValue("PositionWeight", out var pw))
                tool.PositionWeight = GetDouble(pw);
            if (p.TryGetValue("PositionSigma", out var ps))
                tool.PositionSigma = GetDouble(ps);
            if (p.TryGetValue("PolarityWeight", out var polW))
                tool.PolarityWeight = GetDouble(polW);
            if (p.TryGetValue("SearchAxis", out var sa))
                tool.SearchAxis = Enum.Parse<CaliperSearchAxis>(GetString(sa));
            if (p.TryGetValue("SelectionMode", out var selMode))
                tool.SelectionMode = Enum.Parse<EdgeSelectionMode>(GetString(selMode));
            if (p.TryGetValue("ProjectionMode", out var pm))
                tool.ProjectionMode = Enum.Parse<ProjectionMode>(GetString(pm));
            if (p.TryGetValue("SubPixelMethod", out var spm))
                tool.SubPixelMethod = Enum.Parse<SubPixelMethod>(GetString(spm));
            if (p.TryGetValue("UseGaussianFilter", out var ugf))
                tool.UseGaussianFilter = GetBool(ugf);
            if (p.TryGetValue("GaussianSigma", out var gs))
                tool.GaussianSigma = GetDouble(gs);
            if (p.TryGetValue("UseNormalizedContrast", out var unc))
                tool.UseNormalizedContrast = GetBool(unc);

            return tool;
        }

        private static LineFitTool DeserializeLineFitTool(ToolConfig config)
        {
            var tool = new LineFitTool();
            var p = config.Parameters;

            double spx = 0, spy = 100, epx = 200, epy = 100;
            if (p.TryGetValue("StartPointX", out var spxVal)) spx = GetDouble(spxVal);
            if (p.TryGetValue("StartPointY", out var spyVal)) spy = GetDouble(spyVal);
            if (p.TryGetValue("EndPointX", out var epxVal)) epx = GetDouble(epxVal);
            if (p.TryGetValue("EndPointY", out var epyVal)) epy = GetDouble(epyVal);
            tool.StartPoint = new Point2d(spx, spy);
            tool.EndPoint = new Point2d(epx, epy);

            if (p.TryGetValue("NumCalipers", out var nc))
                tool.NumCalipers = GetInt(nc);
            if (p.TryGetValue("SearchLength", out var sl))
                tool.SearchLength = GetDouble(sl);
            if (p.TryGetValue("SearchWidth", out var sw))
                tool.SearchWidth = GetDouble(sw);
            if (p.TryGetValue("Polarity", out var polarity))
                tool.Polarity = Enum.Parse<EdgePolarity>(GetString(polarity));
            if (p.TryGetValue("EdgeThreshold", out var et))
                tool.EdgeThreshold = GetDouble(et);
            if (p.TryGetValue("FilterHalfWidth", out var fhw))
                tool.FilterHalfWidth = GetInt(fhw);
            if (p.TryGetValue("FitMethod", out var fm))
                tool.FitMethod = Enum.Parse<LineFitMethod>(GetString(fm));
            if (p.TryGetValue("RansacThreshold", out var rt))
                tool.RansacThreshold = GetDouble(rt);
            if (p.TryGetValue("MinFoundCalipers", out var mfc))
                tool.MinFoundCalipers = GetInt(mfc);

            // 이 두 설정이 없던 레시피는 구버전 동작으로 읽는다 — 새 기본값(화살표 방향 탐색,
            // First 엣지)을 소급 적용하면 기존 레시피의 측정값이 조용히 달라진다.
            tool.SearchAxis = p.TryGetValue("SearchAxis", out var lsa)
                ? Enum.Parse<LineSearchAxis>(GetString(lsa))
                : LineSearchAxis.LongerSide;
            tool.SelectionMode = p.TryGetValue("SelectionMode", out var lsm)
                ? Enum.Parse<LineEdgeSelectionMode>(GetString(lsm))
                : LineEdgeSelectionMode.ClosestToCenter;

            return tool;
        }

        private static CircleFitTool DeserializeCircleFitTool(ToolConfig config)
        {
            var tool = new CircleFitTool();
            var p = config.Parameters;

            double cpx = 200, cpy = 200;
            if (p.TryGetValue("CenterPointX", out var cpxVal)) cpx = GetDouble(cpxVal);
            if (p.TryGetValue("CenterPointY", out var cpyVal)) cpy = GetDouble(cpyVal);
            tool.CenterPoint = new Point2d(cpx, cpy);

            if (p.TryGetValue("ExpectedRadius", out var er))
                tool.ExpectedRadius = GetDouble(er);
            if (p.TryGetValue("NumCalipers", out var nc))
                tool.NumCalipers = GetInt(nc);
            if (p.TryGetValue("SearchLength", out var sl))
                tool.SearchLength = GetDouble(sl);
            if (p.TryGetValue("SearchWidth", out var sw))
                tool.SearchWidth = GetDouble(sw);
            if (p.TryGetValue("StartAngle", out var sa))
                tool.StartAngle = GetDouble(sa);
            if (p.TryGetValue("EndAngle", out var ea))
                tool.EndAngle = GetDouble(ea);
            if (p.TryGetValue("Polarity", out var polarity))
                tool.Polarity = Enum.Parse<EdgePolarity>(GetString(polarity));
            if (p.TryGetValue("EdgeThreshold", out var et))
                tool.EdgeThreshold = GetDouble(et);
            if (p.TryGetValue("FitMethod", out var fm))
                tool.FitMethod = Enum.Parse<CircleFitMethod>(GetString(fm));
            if (p.TryGetValue("RansacThreshold", out var rt))
                tool.RansacThreshold = GetDouble(rt);
            if (p.TryGetValue("MinFoundCalipers", out var mfc))
                tool.MinFoundCalipers = GetInt(mfc);
            if (p.TryGetValue("SearchDirection", out var sd))
                tool.SearchDirection = Enum.Parse<CircleSearchDirection>(GetString(sd));

            return tool;
        }

        private static HeightSlicerTool DeserializeHeightSlicerTool(ToolConfig config)
        {
            var tool = new HeightSlicerTool();
            var p = config.Parameters;

            if (p.TryGetValue("MinZ", out var minZ))
                tool.MinZ = (float)GetDouble(minZ);
            if (p.TryGetValue("MaxZ", out var maxZ))
                tool.MaxZ = (float)GetDouble(maxZ);

            return tool;
        }

        private static CodeReaderTool DeserializeCodeReaderTool(ToolConfig config)
        {
            var tool = new CodeReaderTool();
            var p = config.Parameters;

            if (p.TryGetValue("CodeReaderMode", out var crm))
                tool.CodeReaderMode = Enum.Parse<CodeReaderMode>(GetString(crm));
            if (p.TryGetValue("MaxCodeCount", out var mcc))
                tool.MaxCodeCount = GetInt(mcc);
            if (p.TryGetValue("TryHarder", out var th))
                tool.TryHarder = GetBool(th);
            if (p.TryGetValue("UseLocalization", out var ulc))
                tool.UseLocalization = GetBool(ulc);
            if (p.TryGetValue("EnableVerification", out var ev))
                tool.EnableVerification = GetBool(ev);
            if (p.TryGetValue("ExpectedText", out var et))
                tool.ExpectedText = GetString(et);
            if (p.TryGetValue("UseRegexMatch", out var urm))
                tool.UseRegexMatch = GetBool(urm);
            if (p.TryGetValue("DrawOverlay", out var dov))
                tool.DrawOverlay = GetBool(dov);
            if (p.TryGetValue("ParseGs1", out var pgs))
                tool.ParseGs1 = GetBool(pgs);
            if (p.TryGetValue("EnableQualityGrading", out var eqg))
                tool.EnableQualityGrading = GetBool(eqg);
            if (p.TryGetValue("MinPassGrade", out var mpg) &&
                Enum.TryParse<CodeQualityGrade>(GetString(mpg), true, out var grade))
                tool.MinPassGrade = grade;

            return tool;
        }

        private static MatchAlignTool DeserializeMatchAlignTool(ToolConfig config)
        {
            var tool = new MatchAlignTool();
            var p = config.Parameters;

            if (p.TryGetValue("Mode", out var mode))
                tool.Mode = Enum.Parse<MatchAlignMode>(GetString(mode));
            if (p.TryGetValue("UseTrainedReference", out var utr))
                tool.UseTrainedReference = GetBool(utr);
            if (p.TryGetValue("RefX", out var rx))
                tool.RefX = GetDouble(rx);
            if (p.TryGetValue("RefY", out var ry))
                tool.RefY = GetDouble(ry);
            if (p.TryGetValue("RefTheta", out var rt))
                tool.RefTheta = GetDouble(rt);
            if (p.TryGetValue("RefX2", out var rx2))
                tool.RefX2 = GetDouble(rx2);
            if (p.TryGetValue("RefY2", out var ry2))
                tool.RefY2 = GetDouble(ry2);
            if (p.TryGetValue("EnableRobotTransform", out var ert))
                tool.EnableRobotTransform = GetBool(ert);
            if (p.TryGetValue("RobotM11", out var m11))
                tool.RobotM11 = GetDouble(m11);
            if (p.TryGetValue("RobotM12", out var m12))
                tool.RobotM12 = GetDouble(m12);
            if (p.TryGetValue("RobotM21", out var m21))
                tool.RobotM21 = GetDouble(m21);
            if (p.TryGetValue("RobotM22", out var m22))
                tool.RobotM22 = GetDouble(m22);
            if (p.TryGetValue("RobotThetaSign", out var ts))
                tool.RobotThetaSign = GetDouble(ts);
            if (p.TryGetValue("EnableJudgment", out var ej))
                tool.EnableJudgment = GetBool(ej);
            if (p.TryGetValue("JudgmentUnit", out var ju))
                tool.JudgmentUnit = Enum.Parse<GeometryJudgmentUnit>(GetString(ju));
            if (p.TryGetValue("MaxDeltaXY", out var mdxy))
                tool.MaxDeltaXY = GetDouble(mdxy);
            if (p.TryGetValue("MaxDeltaTheta", out var mdt))
                tool.MaxDeltaTheta = GetDouble(mdt);
            if (p.TryGetValue("DrawOverlay", out var dov))
                tool.DrawOverlay = GetBool(dov);

            return tool;
        }

        private static MultiStepAlignTool DeserializeMultiStepAlignTool(ToolConfig config)
        {
            var tool = new MultiStepAlignTool();
            var p = config.Parameters;

            if (p.TryGetValue("SourceStepIdA", out var ssa)) tool.SourceStepIdA = GetString(ssa);
            if (p.TryGetValue("SourceToolIdA", out var sta)) tool.SourceToolIdA = GetString(sta);
            if (p.TryGetValue("SourceStepIdB", out var ssb)) tool.SourceStepIdB = GetString(ssb);
            if (p.TryGetValue("SourceToolIdB", out var stb)) tool.SourceToolIdB = GetString(stb);
            if (p.TryGetValue("BaselineX", out var blx)) tool.BaselineX = GetDouble(blx);
            if (p.TryGetValue("BaselineY", out var bly)) tool.BaselineY = GetDouble(bly);
            if (p.TryGetValue("RefAX", out var rax)) tool.RefAX = GetDouble(rax);
            if (p.TryGetValue("RefAY", out var ray)) tool.RefAY = GetDouble(ray);
            if (p.TryGetValue("RefBX", out var rbx)) tool.RefBX = GetDouble(rbx);
            if (p.TryGetValue("RefBY", out var rby)) tool.RefBY = GetDouble(rby);
            if (p.TryGetValue("HasReference", out var hr)) tool.HasReference = GetBool(hr);
            // 없으면 빈 값 — 단위 기록이 없는 옛 레시피는 예전처럼 동작한다
            if (p.TryGetValue("ReferenceUnit", out var ru)) tool.ReferenceUnit = GetString(ru);
            if (p.TryGetValue("RequireSameCycle", out var rsc)) tool.RequireSameCycle = GetBool(rsc);
            if (p.TryGetValue("EnableRobotTransform", out var ert)) tool.EnableRobotTransform = GetBool(ert);
            if (p.TryGetValue("RobotM11", out var m11)) tool.RobotM11 = GetDouble(m11);
            if (p.TryGetValue("RobotM12", out var m12)) tool.RobotM12 = GetDouble(m12);
            if (p.TryGetValue("RobotM21", out var m21)) tool.RobotM21 = GetDouble(m21);
            if (p.TryGetValue("RobotM22", out var m22)) tool.RobotM22 = GetDouble(m22);
            if (p.TryGetValue("RobotThetaSign", out var ts)) tool.RobotThetaSign = GetDouble(ts);
            if (p.TryGetValue("EnableJudgment", out var ej)) tool.EnableJudgment = GetBool(ej);
            if (p.TryGetValue("MaxDeltaXY", out var mdxy)) tool.MaxDeltaXY = GetDouble(mdxy);
            if (p.TryGetValue("MaxDeltaTheta", out var mdt)) tool.MaxDeltaTheta = GetDouble(mdt);
            if (p.TryGetValue("DrawOverlay", out var dov)) tool.DrawOverlay = GetBool(dov);

            return tool;
        }

        private static GeometryTool DeserializeGeometryTool(ToolConfig config)
        {
            var tool = new GeometryTool();
            var p = config.Parameters;

            if (p.TryGetValue("Operation", out var op))
                tool.Operation = Enum.Parse<GeometryOperation>(GetString(op));
            if (p.TryGetValue("EnableJudgment", out var ej))
                tool.EnableJudgment = GetBool(ej);
            if (p.TryGetValue("JudgmentUnit", out var ju))
                tool.JudgmentUnit = Enum.Parse<GeometryJudgmentUnit>(GetString(ju));
            if (p.TryGetValue("ExpectedValue", out var ev))
                tool.ExpectedValue = GetDouble(ev);
            if (p.TryGetValue("ToleranceMinus", out var tm))
                tool.ToleranceMinus = GetDouble(tm);
            if (p.TryGetValue("TolerancePlus", out var tp))
                tool.TolerancePlus = GetDouble(tp);

            return tool;
        }

        private static PlaneFitTool DeserializePlaneFitTool(ToolConfig config)
        {
            var tool = new PlaneFitTool();
            var p = config.Parameters;

            if (p.TryGetValue("FitMethod", out var fm))
                tool.FitMethod = Enum.Parse<PlaneFitMethod>(GetString(fm));
            if (p.TryGetValue("RansacIterations", out var ri))
                tool.RansacIterations = GetInt(ri);
            if (p.TryGetValue("RansacThreshold", out var rt))
                tool.RansacThreshold = GetDouble(rt);
            if (p.TryGetValue("SampleStride", out var ss))
                tool.SampleStride = GetInt(ss);
            if (p.TryGetValue("EnableJudgment", out var ej))
                tool.EnableJudgment = GetBool(ej);
            if (p.TryGetValue("MaxFlatness", out var mf))
                tool.MaxFlatness = GetDouble(mf);

            return tool;
        }

        private static Geometry3DTool DeserializeGeometry3DTool(ToolConfig config)
        {
            var tool = new Geometry3DTool();
            var p = config.Parameters;

            if (p.TryGetValue("Operation", out var op))
                tool.Operation = Enum.Parse<Geometry3DOperation>(GetString(op));
            if (p.TryGetValue("UseManualPoints", out var ump))
                tool.UseManualPoints = GetBool(ump);
            if (p.TryGetValue("PointAX", out var pax) && p.TryGetValue("PointAY", out var pay))
                tool.PointA = new OpenCvSharp.Point2d(GetDouble(pax), GetDouble(pay));
            if (p.TryGetValue("PointBX", out var pbx) && p.TryGetValue("PointBY", out var pby))
                tool.PointB = new OpenCvSharp.Point2d(GetDouble(pbx), GetDouble(pby));
            if (p.TryGetValue("SourceAClusterIndex", out var sai))
                tool.SourceAClusterIndex = GetInt(sai);
            if (p.TryGetValue("SourceBClusterIndex", out var sbi))
                tool.SourceBClusterIndex = GetInt(sbi);
            if (p.TryGetValue("EnableJudgment", out var ej))
                tool.EnableJudgment = GetBool(ej);
            if (p.TryGetValue("ExpectedValue", out var ev))
                tool.ExpectedValue = GetDouble(ev);
            if (p.TryGetValue("ToleranceMinus", out var tm))
                tool.ToleranceMinus = GetDouble(tm);
            if (p.TryGetValue("TolerancePlus", out var tp))
                tool.TolerancePlus = GetDouble(tp);

            return tool;
        }

        private static OCRTool DeserializeOCRTool(ToolConfig config)
        {
            var tool = new OCRTool();
            var p = config.Parameters;

            if (p.TryGetValue("OcrEngine", out var oe))
            {
                string engineStr = GetString(oe);
                // 하위 호환: 기존 레시피의 "PaddleOCR" → "PPOcrOnnx"
                if (engineStr == "PaddleOCR") engineStr = "PPOcrOnnx";
                tool.OcrEngine = Enum.Parse<OcrEngineType>(engineStr);
            }
            if (p.TryGetValue("Language", out var lang))
                tool.Language = Enum.Parse<OcrLanguage>(GetString(lang));
            if (p.TryGetValue("PageSegMode", out var psm))
                tool.PageSegMode = Enum.Parse<OcrPageSegMode>(GetString(psm));
            if (p.TryGetValue("EngineMode", out var em))
                tool.EngineMode = Enum.Parse<OcrEngineMode>(GetString(em));
            if (p.TryGetValue("CharacterWhitelist", out var cw))
                tool.CharacterWhitelist = GetString(cw);
            if (p.TryGetValue("ConfidenceThreshold", out var ct))
                tool.ConfidenceThreshold = GetDouble(ct);
            if (p.TryGetValue("AutoPreprocess", out var ap))
                tool.AutoPreprocess = GetBool(ap);
            if (p.TryGetValue("InvertImage", out var inv))
                tool.InvertImage = GetBool(inv);
            if (p.TryGetValue("TargetTextHeight", out var tth))
                tool.TargetTextHeight = GetInt(tth);
            if (p.TryGetValue("DenoiseLevel", out var dnl))
                tool.DenoiseLevel = GetInt(dnl);
            if (p.TryGetValue("DotMatrixMode", out var dmm))
                tool.DotMatrixMode = GetBool(dmm);
            if (p.TryGetValue("EnableVerification", out var ev))
                tool.EnableVerification = GetBool(ev);
            if (p.TryGetValue("ExpectedText", out var et))
                tool.ExpectedText = GetString(et);
            if (p.TryGetValue("UseRegexMatch", out var urm))
                tool.UseRegexMatch = GetBool(urm);
            if (p.TryGetValue("DrawOverlay", out var dov))
                tool.DrawOverlay = GetBool(dov);
            if (p.TryGetValue("TessdataPath", out var tp))
                tool.TessdataPath = GetString(tp);
            if (p.TryGetValue("MaxSideLen", out var msl))
                tool.MaxSideLen = GetInt(msl);
            // 없으면(이 옵션 전 레시피) 종전대로 검출 → 인식
            if (p.TryGetValue("RecognizeWholeRoi", out var rwr))
                tool.RecognizeWholeRoi = GetBool(rwr);
            if (p.TryGetValue("CustomDetModelPath", out var cdm))
                tool.CustomDetModelPath = GetString(cdm);
            if (p.TryGetValue("CustomRecModelPath", out var crm))
                tool.CustomRecModelPath = GetString(crm);
            if (p.TryGetValue("CustomDictPath", out var cdp))
                tool.CustomDictPath = GetString(cdp);
            if (p.TryGetValue("FormatPreset", out var fp) &&
                Enum.TryParse<OcrOutputFormatPreset>(GetString(fp), true, out var preset))
                tool.FormatPreset = preset;
            if (p.TryGetValue("CustomOutputFormat", out var cof))
                tool.CustomOutputFormat = GetString(cof);

            return tool;
        }

        private static VisionTools.ImageProcessing.ImageEnhanceTool DeserializeImageEnhanceTool(ToolConfig config)
        {
            var tool = new VisionTools.ImageProcessing.ImageEnhanceTool();
            var p = config.Parameters;
            if (p.TryGetValue("Mode", out var m) &&
                Enum.TryParse<VisionTools.ImageProcessing.ImageEnhanceMode>(GetString(m), true, out var mode))
                tool.Mode = mode;
            if (p.TryGetValue("Amount", out var a)) tool.Amount = GetDouble(a);
            if (p.TryGetValue("BlurKernelSize", out var bk)) tool.BlurKernelSize = GetInt(bk);
            if (p.TryGetValue("Threshold", out var th)) tool.Threshold = GetInt(th);
            return tool;
        }

        private static VisionTools.ImageProcessing.PolarUnwrapTool DeserializePolarUnwrapTool(ToolConfig config)
        {
            var tool = new VisionTools.ImageProcessing.PolarUnwrapTool();
            var p = config.Parameters;
            if (p.TryGetValue("CenterX", out var cx)) tool.CenterX = GetDouble(cx);
            if (p.TryGetValue("CenterY", out var cy)) tool.CenterY = GetDouble(cy);
            if (p.TryGetValue("InnerRadius", out var ir)) tool.InnerRadius = GetDouble(ir);
            if (p.TryGetValue("OuterRadius", out var or)) tool.OuterRadius = GetDouble(or);
            if (p.TryGetValue("StartAngleDeg", out var sa)) tool.StartAngleDeg = GetDouble(sa);
            if (p.TryGetValue("Direction", out var d) &&
                Enum.TryParse<VisionTools.ImageProcessing.PolarUnwrapDirection>(GetString(d), true, out var dir))
                tool.Direction = dir;
            if (p.TryGetValue("OutputWidth", out var ow)) tool.OutputWidth = GetInt(ow);
            if (p.TryGetValue("OutputHeight", out var oh)) tool.OutputHeight = GetInt(oh);
            // 레시피의 반지름은 직접 넣은 값으로 본다 — Circle Fit 연결 시 자동 설정 대상에서 뺀다.
            tool.MarkRadiiExplicit();
            return tool;
        }

        private static OCVTool DeserializeOCVTool(ToolConfig config)
        {
            var tool = new OCVTool();
            var p = config.Parameters;

            if (p.TryGetValue("MinCharHeight", out var mnh)) tool.MinCharHeight = GetInt(mnh);
            if (p.TryGetValue("MaxCharHeight", out var mxh)) tool.MaxCharHeight = GetInt(mxh);
            if (p.TryGetValue("MinCharWidth", out var mnw)) tool.MinCharWidth = GetInt(mnw);
            if (p.TryGetValue("InvertImage", out var inv)) tool.InvertImage = GetBool(inv);
            if (p.TryGetValue("MatchThreshold", out var mt)) tool.MatchThreshold = GetDouble(mt);
            if (p.TryGetValue("ExpectedText", out var et)) tool.ExpectedText = GetString(et);
            if (p.TryGetValue("DrawOverlay", out var dov)) tool.DrawOverlay = GetBool(dov);
            if (p.TryGetValue("UseSearchRegion", out var usr)) tool.UseSearchRegion = GetBool(usr);
            int sx = p.TryGetValue("SearchRegionX", out var srx) ? GetInt(srx) : 0;
            int sy = p.TryGetValue("SearchRegionY", out var sry) ? GetInt(sry) : 0;
            int sw = p.TryGetValue("SearchRegionWidth", out var srw) ? GetInt(srw) : 0;
            int sh = p.TryGetValue("SearchRegionHeight", out var srh) ? GetInt(srh) : 0;
            tool.SearchRegion = new Rect(sx, sy, sw, sh);
            if (p.TryGetValue("FontLibraryJson", out var fl))
            {
                var loaded = FontLibrary.FromJson(GetString(fl));
                foreach (var t in loaded.Templates)
                    if (t.TemplatePng != null) tool.FontLibrary.Add(t.Char, t.TemplatePng);
            }
            return tool;
        }

        private static DetectionTool DeserializeDetectionTool(ToolConfig config)
        {
            var tool = new DetectionTool();
            var p = config.Parameters;

            if (p.TryGetValue("ModelPath", out var mp))
                tool.ModelPath = GetString(mp);
            if (p.TryGetValue("InputSize", out var isz))
                tool.InputSize = GetInt(isz);
            if (p.TryGetValue("ConfidenceThreshold", out var ct))
                tool.ConfidenceThreshold = GetDouble(ct);
            if (p.TryGetValue("IouThreshold", out var iou))
                tool.IouThreshold = GetDouble(iou);
            if (p.TryGetValue("ClassNamesText", out var cn))
                tool.ClassNamesText = GetString(cn);
            if (p.TryGetValue("NgClassesText", out var ngc))
                tool.NgClassesText = GetString(ngc);
            if (p.TryGetValue("DrawOverlay", out var dov))
                tool.DrawOverlay = GetBool(dov);
            if (p.TryGetValue("UseClahe", out var uc))
                tool.UseClahe = GetBool(uc);
            if (p.TryGetValue("ClaheClipLimit", out var ccl))
                tool.ClaheClipLimit = GetDouble(ccl);
            if (p.TryGetValue("ClaheTileGridSize", out var ctg))
                tool.ClaheTileGridSize = GetInt(ctg);
            if (p.TryGetValue("UsePerClassThresholds", out var upc))
                tool.UsePerClassThresholds = GetBool(upc);
            if (p.TryGetValue("UseSahi", out var us))
                tool.UseSahi = GetBool(us);
            if (p.TryGetValue("SahiTileSize", out var sts))
                tool.SahiTileSize = GetInt(sts);
            if (p.TryGetValue("SahiOverlapRatio", out var sor))
                tool.SahiOverlapRatio = GetDouble(sor);
            if (p.TryGetValue("ClassThresholds", out var cthStr))
            {
                var s = GetString(cthStr);
                if (!string.IsNullOrEmpty(s))
                {
                    // ClassThresholds는 ModelPath 설정 시 모델 메타데이터에서 자동 채워지므로
                    // 저장된 값으로 덮어쓴다 (사용자 커스텀 임계값 복원).
                    tool.ClassThresholds.Clear();
                    foreach (var entry in s.Split(';', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var parts = entry.Split('|');
                        if (parts.Length == 3 &&
                            int.TryParse(parts[0], out int cid) &&
                            double.TryParse(parts[2], System.Globalization.NumberStyles.Any,
                                System.Globalization.CultureInfo.InvariantCulture, out double th))
                        {
                            tool.ClassThresholds.Add(new VisionTools.DeepLearning.ClassThresholdEntry
                            {
                                ClassId = cid,
                                ClassName = parts[1],
                                Threshold = th
                            });
                        }
                    }
                }
            }

            // Dot Cluster Analysis
            if (p.TryGetValue("UseDotAnalysis", out var uda)) tool.UseDotAnalysis = GetBool(uda);
            if (p.TryGetValue("DotDetectionMethod", out var ddm) &&
                Enum.TryParse<VisionTools.DeepLearning.DotDetectionMethod>(GetString(ddm), true, out var m))
                tool.DotDetectionMethod = m;
            if (p.TryGetValue("MinDotArea", out var mna)) tool.MinDotArea = GetInt(mna);
            if (p.TryGetValue("MaxDotArea", out var mxa)) tool.MaxDotArea = GetInt(mxa);
            if (p.TryGetValue("DotCircularityThreshold", out var dct)) tool.DotCircularityThreshold = GetDouble(dct);
            if (p.TryGetValue("MinDotDistance", out var mnd)) tool.MinDotDistance = GetInt(mnd);
            if (p.TryGetValue("DotPatternMetric", out var dpm) &&
                Enum.TryParse<VisionTools.DeepLearning.DotPatternMetric>(GetString(dpm), true, out var pm))
                tool.DotPatternMetric = pm;
            if (p.TryGetValue("DotPreprocessMode", out var dpp) &&
                Enum.TryParse<VisionTools.DeepLearning.DotPreprocessMode>(GetString(dpp), true, out var pp))
                tool.DotPreprocessMode = pp;
            if (p.TryGetValue("DotClaheClipLimit", out var dccl)) tool.DotClaheClipLimit = GetDouble(dccl);
            if (p.TryGetValue("DotMorphKernelSize", out var dmk)) tool.DotMorphKernelSize = GetInt(dmk);
            if (p.TryGetValue("DotThresholdMode", out var dtm) &&
                Enum.TryParse<VisionTools.DeepLearning.DotThresholdMode>(GetString(dtm), true, out var tm))
                tool.DotThresholdMode = tm;
            if (p.TryGetValue("DotAdaptiveBlockSize", out var dabs)) tool.DotAdaptiveBlockSize = GetInt(dabs);
            if (p.TryGetValue("DotAdaptiveC", out var dac)) tool.DotAdaptiveC = GetDouble(dac);
            if (p.TryGetValue("DotExpectations", out var deStr))
            {
                var s = GetString(deStr);
                if (!string.IsNullOrEmpty(s))
                {
                    tool.DotExpectations.Clear();
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    foreach (var entry in s.Split(';', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var parts = entry.Split('|');
                        if (parts.Length == 7 &&
                            int.TryParse(parts[0], out int cid) &&
                            int.TryParse(parts[2], out int exp) &&
                            int.TryParse(parts[3], out int ctol) &&
                            double.TryParse(parts[4], System.Globalization.NumberStyles.Any, inv, out double refAng) &&
                            double.TryParse(parts[5], System.Globalization.NumberStyles.Any, inv, out double angTol) &&
                            bool.TryParse(parts[6], out bool checkAng))
                        {
                            tool.DotExpectations.Add(new VisionTools.DeepLearning.DotClusterExpectation
                            {
                                ClassId = cid,
                                ClassName = parts[1],
                                ExpectedCount = exp,
                                CountTolerance = ctol,
                                ReferenceAngle = refAng,
                                AngleTolerance = angTol,
                                CheckAngle = checkAng
                            });
                        }
                    }
                }
            }

            return tool;
        }

        private static ClassifyTool DeserializeClassifyTool(ToolConfig config)
        {
            var tool = new ClassifyTool();
            var p = config.Parameters;

            if (p.TryGetValue("ModelPath", out var mp))
                tool.ModelPath = GetString(mp);
            if (p.TryGetValue("InputWidth", out var iw))
                tool.InputWidth = GetInt(iw);
            if (p.TryGetValue("InputHeight", out var ih))
                tool.InputHeight = GetInt(ih);
            if (p.TryGetValue("ConfidenceThreshold", out var ct))
                tool.ConfidenceThreshold = GetDouble(ct);
            if (p.TryGetValue("ClassNamesText", out var cn))
                tool.ClassNamesText = GetString(cn);
            if (p.TryGetValue("OkClassesText", out var okc))
                tool.OkClassesText = GetString(okc);
            if (p.TryGetValue("UseImageNetNormalization", out var uin))
                tool.UseImageNetNormalization = GetBool(uin);
            if (p.TryGetValue("DrawOverlay", out var dov))
                tool.DrawOverlay = GetBool(dov);

            return tool;
        }

        private static AnomalyTool DeserializeAnomalyTool(ToolConfig config)
        {
            var tool = new AnomalyTool();
            var p = config.Parameters;

            if (p.TryGetValue("ModelPath", out var mp))
                tool.ModelPath = GetString(mp);
            if (p.TryGetValue("InputSize", out var isz))
                tool.InputSize = GetInt(isz);
            if (p.TryGetValue("AnomalyThreshold", out var at))
                tool.AnomalyThreshold = GetDouble(at);
            if (p.TryGetValue("DrawOverlay", out var dov))
                tool.DrawOverlay = GetBool(dov);
            if (p.TryGetValue("ShowHeatmap", out var sh))
                tool.ShowHeatmap = GetBool(sh);
            if (p.TryGetValue("HeatmapOpacity", out var ho))
                tool.HeatmapOpacity = GetDouble(ho);
            if (p.TryGetValue("CalibrationFolder", out var cf))
                tool.CalibrationFolder = GetString(cf);
            if (p.TryGetValue("CalibrationSigma", out var cs))
                tool.CalibrationSigma = GetDouble(cs);

            return tool;
        }

        private static ResultTool DeserializeResultTool(ToolConfig config)
        {
            var tool = new ResultTool();
            var p = config.Parameters;

            if (p.TryGetValue("JudgmentMode", out var jm))
                tool.JudgmentMode = Enum.Parse<ResultJudgmentMode>(GetString(jm));

            return tool;
        }

        private static EnsembleTool DeserializeEnsembleTool(ToolConfig config)
        {
            var tool = new EnsembleTool();
            var p = config.Parameters;

            if (p.TryGetValue("Mode", out var mode))
                tool.Mode = Enum.Parse<EnsembleMode>(GetString(mode));
            if (p.TryGetValue("DetectionWeight", out var dw))
                tool.DetectionWeight = GetDouble(dw);
            if (p.TryGetValue("AnomalyWeight", out var aw))
                tool.AnomalyWeight = GetDouble(aw);
            if (p.TryGetValue("WeightedThreshold", out var wt))
                tool.WeightedThreshold = GetDouble(wt);
            if (p.TryGetValue("DrawOverlay", out var dov))
                tool.DrawOverlay = GetBool(dov);

            return tool;
        }

        private static ShapeMatchTool DeserializeShapeMatchTool(ToolConfig config)
        {
            var tool = new ShapeMatchTool();
            var p = config.Parameters;

            if (p.TryGetValue("AngleStep", out var astep)) tool.AngleStep = GetDouble(astep);
            if (p.TryGetValue("MinScale", out var mns)) tool.MinScale = GetDouble(mns);
            if (p.TryGetValue("MaxScale", out var mxs)) tool.MaxScale = GetDouble(mxs);
            if (p.TryGetValue("ScaleStep", out var sstep)) tool.ScaleStep = GetDouble(sstep);
            if (p.TryGetValue("ScoreThreshold", out var st)) tool.ScoreThreshold = GetDouble(st);
            if (p.TryGetValue("UseAngleJudgment", out var uaj)) tool.UseAngleJudgment = GetBool(uaj);
            if (p.TryGetValue("AngleLowerLimit", out var all2)) tool.AngleLowerLimit = GetDouble(all2);
            if (p.TryGetValue("AngleUpperLimit", out var aul)) tool.AngleUpperLimit = GetDouble(aul);
            if (p.TryGetValue("UseScaleJudgment", out var usj)) tool.UseScaleJudgment = GetBool(usj);
            if (p.TryGetValue("ScaleLowerLimit", out var sll)) tool.ScaleLowerLimit = GetDouble(sll);
            if (p.TryGetValue("ScaleUpperLimit", out var sul)) tool.ScaleUpperLimit = GetDouble(sul);
            if (p.TryGetValue("NumPyramidLevels", out var npl)) tool.NumPyramidLevels = GetInt(npl);
            if (p.TryGetValue("TopCandidates", out var tc)) tool.TopCandidates = GetInt(tc);
            if (p.TryGetValue("MaxInstances", out var mi)) tool.MaxInstances = GetInt(mi);
            if (p.TryGetValue("NmsDistanceFactor", out var ndf)) tool.NmsDistanceFactor = GetDouble(ndf);
            if (p.TryGetValue("UseSearchRegion", out var usr)) tool.UseSearchRegion = GetBool(usr);
            int sx = p.TryGetValue("SearchRegionX", out var srx) ? GetInt(srx) : 0;
            int sy = p.TryGetValue("SearchRegionY", out var sry) ? GetInt(sry) : 0;
            int sw = p.TryGetValue("SearchRegionWidth", out var srw) ? GetInt(srw) : 0;
            int sh = p.TryGetValue("SearchRegionHeight", out var srh) ? GetInt(srh) : 0;
            tool.SearchRegion = new Rect(sx, sy, sw, sh);

            if (p.TryGetValue("TemplatePngBase64", out var b64))
            {
                try
                {
                    var s = GetString(b64);
                    if (!string.IsNullOrEmpty(s))
                        tool.TemplatePngBytes = Convert.FromBase64String(s);
                }
                catch { /* corrupt template — ignore, user can retrain */ }
            }
            return tool;
        }

        private static YoloSegTool DeserializeYoloSegTool(ToolConfig config)
        {
            var tool = new YoloSegTool();
            var p = config.Parameters;
            if (p.TryGetValue("ModelPath", out var mp)) tool.ModelPath = GetString(mp);
            if (p.TryGetValue("InputSize", out var ins)) tool.InputSize = GetInt(ins);
            if (p.TryGetValue("ConfidenceThreshold", out var ct)) tool.ConfidenceThreshold = (float)GetDouble(ct);
            if (p.TryGetValue("IouThreshold", out var iou)) tool.IouThreshold = (float)GetDouble(iou);
            if (p.TryGetValue("MaskThreshold", out var mt)) tool.MaskThreshold = (float)GetDouble(mt);
            if (p.TryGetValue("ShowOverlay", out var sho)) tool.ShowOverlay = GetBool(sho);
            if (p.TryGetValue("OverlayOpacity", out var oo)) tool.OverlayOpacity = GetDouble(oo);
            if (p.TryGetValue("DrawBoxes", out var db)) tool.DrawBoxes = GetBool(db);
            // 직렬화는 담는데 여기서 되읽지 않아, 레시피를 다시 열면 마스크 출력이 꺼져 있었다.
            if (p.TryGetValue("OutputMaskImage", out var omi)) tool.OutputMaskImage = GetBool(omi);
            return tool;
        }

        private static RfdetrSegTool DeserializeRfdetrSegTool(ToolConfig config)
        {
            var tool = new RfdetrSegTool();
            var p = config.Parameters;
            if (p.TryGetValue("ModelPath", out var mp)) tool.ModelPath = GetString(mp);
            if (p.TryGetValue("InputSize", out var ins)) tool.InputSize = GetInt(ins);
            if (p.TryGetValue("ConfidenceThreshold", out var ct)) tool.ConfidenceThreshold = (float)GetDouble(ct);
            if (p.TryGetValue("MaxInstances", out var mi)) tool.MaxInstances = GetInt(mi);
            if (p.TryGetValue("ShowOverlay", out var sho)) tool.ShowOverlay = GetBool(sho);
            if (p.TryGetValue("OverlayOpacity", out var oo)) tool.OverlayOpacity = GetDouble(oo);
            if (p.TryGetValue("DrawBoxes", out var db)) tool.DrawBoxes = GetBool(db);
            if (p.TryGetValue("OutputMaskImage", out var omi)) tool.OutputMaskImage = GetBool(omi);
            return tool;
        }

        private static SegmentationTool DeserializeSegmentationTool(ToolConfig config)
        {
            var tool = new SegmentationTool();
            var p = config.Parameters;
            if (p.TryGetValue("ModelPath", out var mp)) tool.ModelPath = GetString(mp);
            if (p.TryGetValue("InputSize", out var ins)) tool.InputSize = GetInt(ins);
            if (p.TryGetValue("UseImageNetNormalization", out var uin)) tool.UseImageNetNormalization = GetBool(uin);
            if (p.TryGetValue("ShowOverlay", out var sho)) tool.ShowOverlay = GetBool(sho);
            if (p.TryGetValue("OverlayOpacity", out var oo)) tool.OverlayOpacity = GetDouble(oo);
            if (p.TryGetValue("BackgroundClass", out var bc)) tool.BackgroundClass = GetInt(bc);
            return tool;
        }

        private static VisionTools.Calibration.ImageRectifyTool DeserializeImageRectifyTool(ToolConfig config)
        {
            var tool = new VisionTools.Calibration.ImageRectifyTool();
            var p = config.Parameters;
            if (p.TryGetValue("Undistort", out var u)) tool.Undistort = GetBool(u);
            if (p.TryGetValue("ApplyHomography", out var ah)) tool.ApplyHomography = GetBool(ah);
            return tool;
        }

        private static VisionTools.PointCloud.PointCloudFilterTool DeserializePointCloudFilterTool(ToolConfig config)
        {
            var tool = new VisionTools.PointCloud.PointCloudFilterTool();
            var p = config.Parameters;
            if (p.TryGetValue("EnableVoxelGrid", out var ev)) tool.EnableVoxelGrid = GetBool(ev);
            if (p.TryGetValue("VoxelSize", out var vs)) tool.VoxelSize = (float)GetDouble(vs);
            if (p.TryGetValue("EnableSor", out var es)) tool.EnableSor = GetBool(es);
            if (p.TryGetValue("SorK", out var sk)) tool.SorK = GetInt(sk);
            if (p.TryGetValue("SorStddev", out var ss)) tool.SorStddev = GetDouble(ss);
            return tool;
        }

        private static VisionTools.PointCloud.PointCloudRegistrationTool DeserializePointCloudRegistrationTool(ToolConfig config)
        {
            var tool = new VisionTools.PointCloud.PointCloudRegistrationTool();
            var p = config.Parameters;
            if (p.TryGetValue("ReferencePath", out var rp)) tool.ReferencePath = GetString(rp);
            if (p.TryGetValue("MaxIterations", out var mi)) tool.MaxIterations = GetInt(mi);
            if (p.TryGetValue("Tolerance", out var tol)) tool.Tolerance = (float)GetDouble(tol);
            if (p.TryGetValue("ApplyTransformToSource", out var atts)) tool.ApplyTransformToSource = GetBool(atts);
            if (p.TryGetValue("EnableCoarseAlignment", out var eca)) tool.EnableCoarseAlignment = GetBool(eca);
            if (p.TryGetValue("ConfidenceDistanceMm", out var cdm)) tool.ConfidenceDistanceMm = (float)GetDouble(cdm);
            if (p.TryGetValue("EnableJudgment", out var ej)) tool.EnableJudgment = GetBool(ej);
            if (p.TryGetValue("MinConfidence", out var mc)) tool.MinConfidence = GetDouble(mc);
            return tool;
        }

        private static VisionTools.PointCloud.PointCloudDeviationTool DeserializePointCloudDeviationTool(ToolConfig config)
        {
            var tool = new VisionTools.PointCloud.PointCloudDeviationTool();
            var p = config.Parameters;
            if (p.TryGetValue("ReferencePath", out var rp)) tool.ReferencePath = GetString(rp);
            if (p.TryGetValue("ToleranceMm", out var tol)) tool.ToleranceMm = (float)GetDouble(tol);
            if (p.TryGetValue("HeatmapRangeMm", out var hr)) tool.HeatmapRangeMm = (float)GetDouble(hr);
            if (p.TryGetValue("MaxDefectRatioPercent", out var mdr)) tool.MaxDefectRatioPercent = (float)GetDouble(mdr);
            if (p.TryGetValue("OutputMode", out var om))
                tool.OutputMode = Enum.Parse<VisionTools.PointCloud.PointCloudDeviationTool.DeviationOutputMode>(GetString(om));
            return tool;
        }

        private static VisionTools.PointCloud.PointCloudClusterTool DeserializePointCloudClusterTool(ToolConfig config)
        {
            var tool = new VisionTools.PointCloud.PointCloudClusterTool();
            var p = config.Parameters;
            if (p.TryGetValue("Tolerance", out var tol)) tool.Tolerance = (float)GetDouble(tol);
            if (p.TryGetValue("MinPoints", out var mn)) tool.MinPoints = GetInt(mn);
            if (p.TryGetValue("MaxPoints", out var mx)) tool.MaxPoints = GetInt(mx);
            if (p.TryGetValue("MaxReportedClusters", out var mrc)) tool.MaxReportedClusters = GetInt(mrc);
            if (p.TryGetValue("OutputMode", out var om))
                tool.OutputMode = Enum.Parse<VisionTools.PointCloud.PointCloudClusterTool.ClusterOutputMode>(GetString(om));
            if (p.TryGetValue("ScaleMode", out var sm))
                tool.ScaleMode = Enum.Parse<VisionTools.PointCloud.PointCloudClusterTool.DimensionScaleMode>(GetString(sm));
            if (p.TryGetValue("XyScale", out var xs)) tool.XyScale = (float)GetDouble(xs);
            if (p.TryGetValue("DrawOverlay", out var dov)) tool.DrawOverlay = GetBool(dov);
            if (p.TryGetValue("EnableJudgment", out var ej)) tool.EnableJudgment = GetBool(ej);
            if (p.TryGetValue("UseCountJudgment", out var ucj)) tool.UseCountJudgment = GetBool(ucj);
            if (p.TryGetValue("CountMode", out var cm))
                tool.CountMode = Enum.Parse<VisionTools.PointCloud.PointCloudClusterTool.ClusterCountMode>(GetString(cm));
            if (p.TryGetValue("ExpectedCount", out var ec)) tool.ExpectedCount = GetInt(ec);
            if (p.TryGetValue("ExpectedCountMax", out var ecm)) tool.ExpectedCountMax = GetInt(ecm);
            if (p.TryGetValue("UseSizeJudgment", out var usj)) tool.UseSizeJudgment = GetBool(usj);
            if (p.TryGetValue("ExpectedLength", out var el)) tool.ExpectedLength = GetDouble(el);
            if (p.TryGetValue("ExpectedWidth", out var ew)) tool.ExpectedWidth = GetDouble(ew);
            if (p.TryGetValue("SizeToleranceMinus", out var stm)) tool.SizeToleranceMinus = GetDouble(stm);
            if (p.TryGetValue("SizeTolerancePlus", out var stp)) tool.SizeTolerancePlus = GetDouble(stp);
            return tool;
        }

        private static VisionTools.PointCloud.PointCloudLineFitTool DeserializePointCloudLineFitTool(ToolConfig config)
        {
            var tool = new VisionTools.PointCloud.PointCloudLineFitTool();
            var p = config.Parameters;
            if (p.TryGetValue("DistanceThreshold", out var dt)) tool.DistanceThreshold = (float)GetDouble(dt);
            if (p.TryGetValue("Iterations", out var it)) tool.Iterations = GetInt(it);
            if (p.TryGetValue("MinInliers", out var mi)) tool.MinInliers = GetInt(mi);
            if (p.TryGetValue("DrawOverlay", out var dov)) tool.DrawOverlay = GetBool(dov);
            if (p.TryGetValue("EnableJudgment", out var ej)) tool.EnableJudgment = GetBool(ej);
            if (p.TryGetValue("MaxStraightness", out var ms)) tool.MaxStraightness = GetDouble(ms);
            return tool;
        }

        private static VisionTools.PointCloud.PointCloudMaskCropTool DeserializePointCloudMaskCropTool(ToolConfig config)
        {
            var tool = new VisionTools.PointCloud.PointCloudMaskCropTool();
            var p = config.Parameters;
            if (p.TryGetValue("InvertMask", out var im)) tool.InvertMask = GetBool(im);
            if (p.TryGetValue("MinMaskValue", out var mv)) tool.MinMaskValue = GetInt(mv);
            if (p.TryGetValue("DilatePixels", out var dp)) tool.DilatePixels = GetInt(dp);
            if (p.TryGetValue("SkipInvalidZ", out var sz)) tool.SkipInvalidZ = GetBool(sz);
            if (p.TryGetValue("CombineMode", out var cm))
                tool.CombineMode = Enum.Parse<VisionTools.PointCloud.PointCloudMaskCropTool.CropCombineMode>(GetString(cm));
            return tool;
        }

        private static VisionTools.Color.ColorMatchTool DeserializeColorMatchTool(ToolConfig config)
        {
            var tool = new VisionTools.Color.ColorMatchTool();
            var p = config.Parameters;
            if (p.TryGetValue("ColorTolerance", out var ct)) tool.ColorTolerance = GetDouble(ct);
            if (p.TryGetValue("MorphKernelSize", out var mk)) tool.MorphKernelSize = GetInt(mk);
            if (p.TryGetValue("ShowOverlay", out var sho)) tool.ShowOverlay = GetBool(sho);
            if (p.TryGetValue("OverlayOpacity", out var oo)) tool.OverlayOpacity = GetDouble(oo);
            if (p.TryGetValue("UseSearchRegion", out var usr)) tool.UseSearchRegion = GetBool(usr);
            int sx = p.TryGetValue("SearchRegionX", out var srx) ? GetInt(srx) : 0;
            int sy = p.TryGetValue("SearchRegionY", out var sry) ? GetInt(sry) : 0;
            int sw = p.TryGetValue("SearchRegionWidth", out var srw) ? GetInt(srw) : 0;
            int sh = p.TryGetValue("SearchRegionHeight", out var srh) ? GetInt(srh) : 0;
            tool.SearchRegion = new Rect(sx, sy, sw, sh);

            if (p.TryGetValue("Models", out var modelsObj))
            {
                var loaded = new List<VisionTools.Color.ColorMatchModel>();
                if (modelsObj is JsonElement je && je.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in je.EnumerateArray())
                    {
                        loaded.Add(new VisionTools.Color.ColorMatchModel
                        {
                            Name = item.TryGetProperty("Name", out var n) ? n.GetString() ?? "Model" : "Model",
                            IsEnabled = !item.TryGetProperty("IsEnabled", out var ie) || ie.GetBoolean(),
                            MeanL = item.TryGetProperty("MeanL", out var ml) ? ml.GetInt32() : 0,
                            MeanA = item.TryGetProperty("MeanA", out var ma) ? ma.GetInt32() : 128,
                            MeanB = item.TryGetProperty("MeanB", out var mb) ? mb.GetInt32() : 128
                        });
                    }
                }
                if (loaded.Count > 0)
                {
                    tool.Models.Clear();
                    foreach (var m in loaded) tool.Models.Add(m);
                    int selIdx = p.TryGetValue("SelectedModelIndex", out var sid) ? GetInt(sid) : 0;
                    tool.SelectedModel = tool.Models[Math.Clamp(selIdx, 0, tool.Models.Count - 1)];
                }
            }
            return tool;
        }

        private static VisionTools.Color.ColorExtractTool DeserializeColorExtractTool(ToolConfig config)
        {
            var tool = new VisionTools.Color.ColorExtractTool();
            var p = config.Parameters;
            if (p.TryGetValue("MorphKernelSize", out var mk)) tool.MorphKernelSize = GetInt(mk);
            if (p.TryGetValue("InvertMask", out var inv)) tool.InvertMask = GetBool(inv);
            if (p.TryGetValue("ShowOverlay", out var sho)) tool.ShowOverlay = GetBool(sho);
            if (p.TryGetValue("OverlayOpacity", out var oo)) tool.OverlayOpacity = GetDouble(oo);
            if (p.TryGetValue("UseSearchRegion", out var usr)) tool.UseSearchRegion = GetBool(usr);
            int sx = p.TryGetValue("SearchRegionX", out var srx) ? GetInt(srx) : 0;
            int sy = p.TryGetValue("SearchRegionY", out var sry) ? GetInt(sry) : 0;
            int sw = p.TryGetValue("SearchRegionWidth", out var srw) ? GetInt(srw) : 0;
            int sh = p.TryGetValue("SearchRegionHeight", out var srh) ? GetInt(srh) : 0;
            tool.SearchRegion = new Rect(sx, sy, sw, sh);

            // Models 컬렉션 복원
            if (p.TryGetValue("Models", out var modelsObj))
            {
                var loaded = new List<VisionTools.Color.ColorModel>();
                if (modelsObj is JsonElement je && je.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in je.EnumerateArray())
                    {
                        loaded.Add(new VisionTools.Color.ColorModel
                        {
                            Name = item.TryGetProperty("Name", out var n) ? n.GetString() ?? "Model" : "Model",
                            IsEnabled = !item.TryGetProperty("IsEnabled", out var ie) || ie.GetBoolean(),
                            HueMin = item.TryGetProperty("HueMin", out var hmn) ? hmn.GetInt32() : 0,
                            HueMax = item.TryGetProperty("HueMax", out var hmx) ? hmx.GetInt32() : 179,
                            SaturationMin = item.TryGetProperty("SaturationMin", out var smn) ? smn.GetInt32() : 50,
                            SaturationMax = item.TryGetProperty("SaturationMax", out var smx) ? smx.GetInt32() : 255,
                            ValueMin = item.TryGetProperty("ValueMin", out var vmn) ? vmn.GetInt32() : 50,
                            ValueMax = item.TryGetProperty("ValueMax", out var vmx) ? vmx.GetInt32() : 255
                        });
                    }
                }
                if (loaded.Count > 0)
                {
                    tool.Models.Clear();
                    foreach (var m in loaded) tool.Models.Add(m);
                    int selIdx = p.TryGetValue("SelectedModelIndex", out var sid) ? GetInt(sid) : 0;
                    tool.SelectedModel = tool.Models[Math.Clamp(selIdx, 0, tool.Models.Count - 1)];
                }
            }
            else
            {
                // 구버전 호환 — 단일 HSV 필드만 있는 경우
                if (p.TryGetValue("HueMin", out var hmn)) tool.HueMin = GetInt(hmn);
                if (p.TryGetValue("HueMax", out var hmx)) tool.HueMax = GetInt(hmx);
                if (p.TryGetValue("SaturationMin", out var smn)) tool.SaturationMin = GetInt(smn);
                if (p.TryGetValue("SaturationMax", out var smx)) tool.SaturationMax = GetInt(smx);
                if (p.TryGetValue("ValueMin", out var vmn)) tool.ValueMin = GetInt(vmn);
                if (p.TryGetValue("ValueMax", out var vmx)) tool.ValueMax = GetInt(vmx);
            }
            return tool;
        }

        #endregion

        #region ROI Shape (Circle / Ellipse / Polygon)

        // 원 · 타원 · 다각형 ROI 는 ROI 사각형(외접 사각형)만으로는 모양을 되살릴 수 없어 따로 저장한다.
        // 저장하지 않던 시절에는 레시피를 다시 열거나 VMS 에서 운전하면 모양 마스크가 사라져
        // 외접 사각형 전체를 검사했다(VS-38). 사각형 · 회전 사각형은 ROI · ROIAngle · ROICenter 로
        // 충분하므로 쓰지 않는다(기존 레시피와 같은 모양). Circle Fit · Polar Unwrap 은 원 · 고리를
        // 도구 자체 파라미터(중심 · 반지름)로 갖고 있어 제외한다.
        private static bool KeepsOwnShape(VisionToolBase tool) => tool is CircleFitTool or PolarUnwrapTool;

        private static void WriteROIShape(VisionToolBase tool, ToolConfig config)
        {
            if (!tool.UseROI || KeepsOwnShape(tool)) return;

            switch (tool.AssociatedROIShape)
            {
                case CircleROI c when c.Radius > 0:
                    config.ROIShapeType = nameof(ROIShapeType.Circle);
                    config.ROIShapeData = new Dictionary<string, object>
                    {
                        ["CenterX"] = c.CenterX, ["CenterY"] = c.CenterY, ["Radius"] = c.Radius,
                    };
                    break;
                case EllipseROI e when e.RadiusX > 0 && e.RadiusY > 0:
                    config.ROIShapeType = nameof(ROIShapeType.Ellipse);
                    config.ROIShapeData = new Dictionary<string, object>
                    {
                        ["CenterX"] = e.CenterX, ["CenterY"] = e.CenterY,
                        ["RadiusX"] = e.RadiusX, ["RadiusY"] = e.RadiusY, ["Angle"] = e.Angle,
                    };
                    break;
                case PolygonROI p when p.Points.Count >= 3:
                    config.ROIShapeType = nameof(ROIShapeType.Polygon);
                    config.ROIShapeData = new Dictionary<string, object>
                    {
                        // [x0, y0, x1, y1, …]
                        ["Points"] = p.Points.SelectMany(pt => new[] { pt.X, pt.Y }).ToList(),
                    };
                    break;
            }
        }

        private static ROIShape? ReadROIShape(VisionToolBase tool, ToolConfig config)
        {
            if (!config.UseROI || KeepsOwnShape(tool) || config.ROIShapeType == null || config.ROIShapeData == null)
                return null;

            var d = config.ROIShapeData;
            double Num(string key) => d.TryGetValue(key, out var v) && v != null ? GetDouble(v) : 0.0;
            string name = $"{config.Name} ROI";

            switch (config.ROIShapeType)
            {
                case nameof(ROIShapeType.Circle):
                    return Num("Radius") > 0
                        ? new CircleROI(Num("CenterX"), Num("CenterY"), Num("Radius")) { Name = name }
                        : null;
                case nameof(ROIShapeType.Ellipse):
                    return Num("RadiusX") > 0 && Num("RadiusY") > 0
                        ? new EllipseROI(Num("CenterX"), Num("CenterY"), Num("RadiusX"), Num("RadiusY"), Num("Angle")) { Name = name }
                        : null;
                case nameof(ROIShapeType.Polygon):
                    if (!d.TryGetValue("Points", out var raw) || raw == null) return null;
                    var flat = ReadDoubleList(raw);
                    if (flat.Count < 6 || flat.Count % 2 != 0) return null;
                    var pts = new List<System.Windows.Point>(flat.Count / 2);
                    for (int i = 0; i < flat.Count; i += 2)
                        pts.Add(new System.Windows.Point(flat[i], flat[i + 1]));
                    return new PolygonROI(pts) { Name = name };
                default:
                    return null;
            }
        }

        /// <summary>파일에서 읽은 JsonElement 배열 · 메모리의 숫자 목록 모두 받는다.</summary>
        private static List<double> ReadDoubleList(object value)
        {
            if (value is JsonElement je)
            {
                if (je.ValueKind != JsonValueKind.Array) return new List<double>();
                return je.EnumerateArray().Select(x => GetDouble(x)).ToList();
            }
            if (value is System.Collections.IEnumerable seq and not string)
                return seq.Cast<object>().Select(GetDouble).ToList();
            return new List<double>();
        }

        #endregion

        #region Helper Methods

        private static string GetString(object value)
        {
            if (value is JsonElement je)
                return je.GetString() ?? string.Empty;
            return value?.ToString() ?? string.Empty;
        }

        private static int GetInt(object value)
        {
            if (value is JsonElement je)
            {
                if (je.ValueKind == JsonValueKind.Number)
                    return je.GetInt32();
                if (je.ValueKind == JsonValueKind.String && int.TryParse(je.GetString(), out var result))
                    return result;
            }
            if (value is int i) return i;
            if (value is long l) return (int)l;
            if (value is double d) return (int)d;
            if (int.TryParse(value?.ToString(), out var parsed))
                return parsed;
            return 0;
        }

        private static double GetDouble(object value)
        {
            if (value is JsonElement je)
            {
                if (je.ValueKind == JsonValueKind.Number)
                    return je.GetDouble();
                if (je.ValueKind == JsonValueKind.String && double.TryParse(je.GetString(), out var result))
                    return result;
            }
            if (value is double d) return d;
            if (value is int i) return i;
            if (value is long l) return l;
            if (value is float f) return f;
            if (double.TryParse(value?.ToString(), out var parsed))
                return parsed;
            return 0.0;
        }

        private static bool GetBool(object value)
        {
            if (value is JsonElement je)
            {
                if (je.ValueKind == JsonValueKind.True) return true;
                if (je.ValueKind == JsonValueKind.False) return false;
                if (je.ValueKind == JsonValueKind.String && bool.TryParse(je.GetString(), out var result))
                    return result;
            }
            if (value is bool b) return b;
            if (bool.TryParse(value?.ToString(), out var parsed))
                return parsed;
            return false;
        }

        /// <summary>
        /// Extracts a list of dictionaries from a serialized Models array.
        /// Handles both JsonElement (from file) and List&lt;Dictionary&gt; (from memory).
        /// </summary>
        private static List<Dictionary<string, object>> GetModelList(object value)
        {
            var result = new List<Dictionary<string, object>>();

            if (value is JsonElement je && je.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in je.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                    {
                        var dict = new Dictionary<string, object>();
                        foreach (var prop in item.EnumerateObject())
                        {
                            dict[prop.Name] = prop.Value;
                        }
                        result.Add(dict);
                    }
                }
            }
            else if (value is List<Dictionary<string, object>> list)
            {
                result = list;
            }

            return result;
        }

        #endregion
    }
}

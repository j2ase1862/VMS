using System;
using System.Collections.Generic;

namespace VMS.VisionSetup.Models
{
    /// <summary>
    /// 도구 및 파라미터 도움말 정보
    /// </summary>
    public static class HelpContent
    {
        #region Tool Descriptions

        private static readonly Dictionary<string, ToolHelp> _toolHelp = new()
        {
            // Image Processing
            ["GrayscaleTool"] = new ToolHelp
            {
                Name = "Grayscale",
                Description = "컬러 이미지를 그레이스케일(흑백)로 변환합니다.",
                Usage = "이미지 전처리의 첫 단계로 자주 사용됩니다. 대부분의 비전 알고리즘은 그레이스케일 이미지에서 더 빠르고 효과적으로 동작합니다.",
                CognexEquivalent = "CogImageConvertTool (Gray conversion)"
            },

            ["BlurTool"] = new ToolHelp
            {
                Name = "Blur (블러)",
                Description = "이미지에 블러(흐림) 효과를 적용하여 노이즈를 줄입니다.",
                Usage = "노이즈 제거, 엣지 검출 전 전처리, 이미지 스무딩에 사용됩니다.",
                CognexEquivalent = "CogIPOneImageTool (Gaussian filter)",
                Parameters = new Dictionary<string, string>
                {
                    ["BlurType"] = "블러 알고리즘 선택:\n• Average: 평균 필터 (단순 평균)\n• Gaussian: 가우시안 블러 (자연스러운 흐림)\n• Median: 미디언 필터 (소금-후추 노이즈에 효과적)\n• Bilateral: 양방향 필터 (엣지 보존)",
                    ["KernelSize"] = "커널(필터) 크기. 홀수만 가능 (3, 5, 7...). 클수록 더 강한 블러 효과.",
                    ["SigmaX"] = "X방향 표준편차 (Gaussian에서 사용). 0이면 커널 크기로 자동 계산.",
                    ["SigmaY"] = "Y방향 표준편차 (Gaussian에서 사용). 0이면 SigmaX와 동일."
                }
            },

            ["ThresholdTool"] = new ToolHelp
            {
                Name = "Threshold (이진화)",
                Description = "이미지를 임계값을 기준으로 흑백(0 또는 255)으로 변환합니다.",
                Usage = "객체와 배경 분리, Blob 분석 전처리, 문서 스캔 이미지 처리에 사용됩니다.",
                CognexEquivalent = "CogIPOneImageTool (Threshold)",
                Parameters = new Dictionary<string, string>
                {
                    ["ThresholdValue"] = "임계값 (0-255). 이 값보다 작으면 0, 크거나 같으면 MaxValue로 설정.",
                    ["MaxValue"] = "임계값 이상인 픽셀에 적용할 값 (보통 255).",
                    ["ThresholdType"] = "이진화 방식:\n• Binary: 임계값보다 밝으면 MaxValue, 아니면 0\n• BinaryInv: 반대 — 어두운 대상을 흰색으로 만들 때\n• Trunc: 임계값보다 밝은 값을 임계값으로 자름\n• ToZero: 임계값 이하를 0으로\n• ToZeroInv: 임계값보다 밝은 값을 0으로",
                    ["UseOtsu"] = "Otsu 알고리즘으로 최적 임계값 자동 계산. 바이모달 히스토그램에 효과적.",
                    ["UseAdaptive"] = "적응형 이진화 사용. 조명이 불균일한 이미지에 효과적.",
                    ["BlockSize"] = "적응형 이진화의 블록 크기. 홀수만 가능.",
                    ["CValue"] = "적응형 이진화에서 계산된 평균에서 뺄 상수값."
                }
            },

            ["EdgeDetectionTool"] = new ToolHelp
            {
                Name = "Edge Detection (엣지 검출)",
                Description = "이미지에서 엣지(경계선)를 검출합니다.",
                Usage = "객체 윤곽 검출, 형상 분석, 라인 피팅 전처리에 사용됩니다.",
                CognexEquivalent = "CogSobelEdgeTool, CogCannyEdgeTool",
                Parameters = new Dictionary<string, string>
                {
                    ["Method"] = "엣지 검출 알고리즘:\n• Canny: 가장 널리 사용되는 다단계 엣지 검출\n• Sobel: 1차 미분 기반, 방향성 엣지 검출\n• Laplacian: 2차 미분 기반\n• Scharr: Sobel의 개선 버전",
                    ["CannyThreshold1"] = "Canny의 낮은 임계값. 엣지 연결에 사용.",
                    ["CannyThreshold2"] = "Canny의 높은 임계값. 강한 엣지 검출에 사용.",
                    ["CannyApertureSize"] = "Sobel 연산자의 커널 크기 (3, 5, 7).",
                    ["L2Gradient"] = "L2 norm 사용 여부. 더 정확하지만 느림."
                }
            },

            ["MorphologyTool"] = new ToolHelp
            {
                Name = "Morphology (형태학적 연산)",
                Description = "이진 또는 그레이스케일 이미지에 형태학적 연산을 적용합니다.",
                Usage = "노이즈 제거, 객체 분리/연결, 홀 채우기, 엣지 추출에 사용됩니다.",
                CognexEquivalent = "CogIPOneImageTool (Morphology operations)",
                Parameters = new Dictionary<string, string>
                {
                    ["Operation"] = "형태학적 연산 종류:\n• Erode: 침식 - 객체 축소, 작은 노이즈 제거\n• Dilate: 팽창 - 객체 확대, 홀 채우기\n• Open: 열기 (침식→팽창) - 작은 노이즈 제거\n• Close: 닫기 (팽창→침식) - 작은 홀 채우기\n• Gradient: 팽창-침식, 윤곽선 추출\n• TopHat: 원본-열기, 밝은 영역 강조\n• BlackHat: 닫기-원본, 어두운 영역 강조",
                    ["KernelWidth"] = "구조 요소(커널)의 너비.",
                    ["KernelHeight"] = "구조 요소(커널)의 높이.",
                    ["Iterations"] = "연산 반복 횟수. 클수록 효과 강함."
                }
            },

            ["HistogramTool"] = new ToolHelp
            {
                Name = "Histogram (히스토그램)",
                Description = "이미지의 히스토그램 분석 및 평활화를 수행합니다.",
                Usage = "이미지 대비 개선, 조명 보정, 이미지 품질 분석에 사용됩니다.",
                CognexEquivalent = "CogHistogramTool",
                Parameters = new Dictionary<string, string>
                {
                    ["Operation"] = "히스토그램 연산:\n• Equalize: 히스토그램 평활화 - 대비 개선\n• CLAHE: 적응형 평활화 - 로컬 대비 개선\n• Analyze: 히스토그램 분석만 수행",
                    ["ClipLimit"] = "CLAHE의 대비 제한값. 클수록 대비 강함.",
                    ["TileGridWidth"] = "CLAHE 타일 그리드 너비.",
                    ["TileGridHeight"] = "CLAHE 타일 그리드 높이."
                }
            },

            // Pattern Matching
            ["FeatureMatchTool"] = new ToolHelp
            {
                Name = "Feature Match (에지 기반 기하학적 패턴 매칭)",
                Description = "에지 기반 Generalized Hough Voting과 그래디언트 내적 스코어링을 사용하여 학습된 패턴을 검출합니다.\n1단계: 검색 이미지의 에지 포인트가 후보 중심 위치에 투표 (Hough Voting)\n2단계: 투표 결과 주변에서 그래디언트 내적 점수로 정밀 보정",
                Usage = "부품 위치 검출, 정렬, 회전/스케일 변화가 있는 패턴 검출에 사용됩니다. ROI로 패턴을 학습하고, Search Region으로 검색 범위를 제한하면 속도가 더욱 향상됩니다.\n그림자·가변 각인(날짜/시리얼)·정반사처럼 이미지마다 달라지는 요소가 학습 영역에 찍히는 경우 Train Mask로 학습에서 제외하세요 — 제외하지 않으면 객체가 이동/회전할 때 중심 좌표가 끌려갈 수 있습니다.",
                CognexEquivalent = "CogPMAlignTool (PatMax)",
                Parameters = new Dictionary<string, string>
                {
                    ["RetrainOriginMode"] = "기존 모델을 [Train Selected] 로 다시 학습할 때 원점(학습 중심·기준 각도·기준 이미지) 처리.\n• UseCurrentImage(기본): 원점을 현재 ROI 의 중심·각도로 다시 계산하고 기준 이미지 PNG 도 현재 장면으로 교체합니다. 부품을 옮겨 놓고 그 위치를 새 기준으로 삼을 때.\n• KeepReference: 원 학습의 원점·각도·기준 이미지를 그대로 두고 템플릿 특징만 갱신합니다. 다른 장면으로 특징을 보강하되 Match Align 마스터 포즈는 유지할 때. ROI 크기를 바꾸면 템플릿 중심 정의가 달라져 미세 오프셋이 생길 수 있습니다.\n[Add Model] 로 만드는 새 모델은 항상 현재 이미지 기준입니다. 재학습 후 연결된 Match Align 이 학습 기준을 쓰면 상태줄에 원점 갱신/유지가 표시되고, 수동 기준을 쓰면 [현재 매칭을 기준으로 등록] 재등록 안내 창이 뜹니다.",
                    ["ReferenceImagePath"] = "기준(원본) 이미지 — [Train] 성공 시 학습에 쓴 전체 장면 이미지가 레시피 폴더 옆 RefImages/에 PNG로 자동 저장됩니다.\n레시피에는 ROI로 잘라낸 템플릿만 남기 때문에, 나중에 ROI를 조정하거나 재학습하려면 [기준 이미지 불러오기] 버튼으로 그 장면을 메인 화면에 다시 띄운 뒤 작업하세요.\n재학습하면 같은 파일을 덮어써 최신 학습 장면이 유지됩니다.",
                    ["TrainMask"] = "학습 마스크 (don't-care 영역) — 학습에서 뺄 영역을 칠해 둡니다.\n[Edit Mask...]로 선택 모델의 템플릿 위에 제외 영역을 칠합니다 (모델별 별도 저장):\n• 브러시: 본체 윤곽에 붙는 반사·가변 각인을 정밀하게\n• 사각형: 그림자·배경 무늬처럼 넓은 영역을 빠르게\n• 지우개: 잘못 칠한 부분 되돌리기\n저장 시 즉시 재학습되어 특징 이미지의 반투명 빨간 영역으로 확인할 수 있습니다 — 빨간 영역에 초록 점(모델 에지)이 없어야 정상.\n편집기의 '엣지 미리보기'(기본 켬)가 학습과 같은 조건의 에지를 겹쳐 보여줍니다 — 초록=학습에 남는 에지, 주황=마스크로 제외되는 에지. 객체 윤곽의 초록 선이 주황으로 바뀌면 경계까지 과칠된 것이니 해제(UnMask) 브러시로 윤곽을 되돌리세요 (객체-그림자 경계는 객체 자신의 실루엣이라 남기는 것이 매칭에 유리).\n마스크는 여유 있게 크게 잡는 것이 안전합니다 — 에지가 남으면 객체 이동/회전 시 중심이 끌려갑니다.\n학습 ROI 크기를 바꾸고 재학습하면 크기가 안 맞는 마스크는 적용되지 않으니 다시 칠해주세요. [Clear Mask]로 해제.",
                    ["안정특징정제"] = "[안정 특징 정제 (샘플 이미지)...] — 같은 대상이 찍힌 현장 이미지 여러 장(2장 이상 권장)을 선택하면, 각 이미지에서 패턴을 찾아 학습 에지 하나하나가 실제로 일관되게 나타나는지 검증합니다.\n이미지마다 흔들리는 에지(그림자 외곽·정반사·가변 각인)는 자동으로 학습 마스크에 추가되어 재학습됩니다 — 수작업 마스킹 없이 안정적인 특징만 남습니다.\n객체 자신의 윤곽(그림자와 맞닿은 경계 포함)은 객체와 함께 움직여 매 이미지 일치하므로 유지됩니다.\n결과는 기존 마스크와 합쳐지며 [Edit Mask...]에서 확인/수정할 수 있습니다. 조명·구도가 실제 운전 조건과 같은 샘플을 쓰세요.",
                    ["CannyLow"] = "Canny 에지 검출의 낮은 임계값. 약한 에지 연결에 사용됩니다. 낮출수록 더 많은 에지가 검출됩니다.",
                    ["CannyHigh"] = "Canny 에지 검출의 높은 임계값. 강한 에지 판정에 사용됩니다. 높일수록 확실한 에지만 검출됩니다.",
                    ["MaxModelPoints"] = "학습 시 사용할 최대 모델 에지 포인트 수. 클수록 정확하지만 속도가 느려집니다.\n• 권장: 100~500 (큰 템플릿·긴 윤곽일수록 크게)\n• Auto Tune 사용 시 검출된 에지 수 기준으로 자동 설정됩니다 (에지 8px당 1점, 100~500 범위).\n특징 이미지의 초록 점이 윤곽을 따라 듬성듬성하면 이 값을 올려 재학습하세요.",
                    ["AngleStart"] = "검색할 회전 각도 범위의 시작 (도).\n예: -45이면 반시계 방향 45°부터 검색.",
                    ["AngleExtent"] = "검색할 회전 각도 범위의 크기 (도).\n예: AngleStart=-45, AngleExtent=90이면 -45°~+45° 검색.",
                    ["AngleStep"] = "각도 검색 간격 (도). 작을수록 정밀하지만 느려집니다.\n• Hough Voting 단계에서는 max(AngleStep, 2°) 사용\n• 보정 단계에서는 AngleStep/2 사용",
                    ["MinScale"] = "검색할 최소 스케일. 0.9 = 90% 크기.",
                    ["MaxScale"] = "검색할 최대 스케일. 1.1 = 110% 크기.",
                    ["ScaleStep"] = "스케일 검색 간격. 작을수록 정밀하지만 보정 단계에서 계산량 증가.",
                    ["ScoreThreshold"] = "최종 그래디언트 내적 점수 임계값 (0~1). 이 값 이상이면 매칭 성공.\n• 0.5: 느슨한 매칭\n• 0.7: 일반적\n• 0.85: 엄격한 매칭",
                    ["MaxInstances"] = "찾을 최대 인스턴스 수.\n• 1: 단일 매칭 (기존 동작)\n• 2 이상: 같은 이미지에 학습 객체가 여러 개 있을 때 점수 상위 N개를 모두 찾습니다 (트레이 부품 계수 등).\n찾은 개수는 결과의 MatchCount, 각 인스턴스는 Match0_·Match1_… 키로 출력됩니다.\n대표(최고 점수) 인스턴스는 기존 Score/CenterX/CenterY 키에 그대로 실려 Fixture·Align 연결과 호환됩니다.",
                    ["MinCoverage"] = "최소 커버리지 판정 (0~1, 0=비활성). 커버리지 = 학습 특징점 중 실제 이미지와 일치한 비율.\n점수(Score)는 모델 절반만 맞아도 ~0.5가 나와, 중심이 어긋난 '반쪽 매칭'이 통과할 수 있습니다 — 특히 학습 특징점이 적을 때.\n커버리지는 반쪽 매칭에서 ~0.5에 묶이므로 이 판정으로 기각할 수 있습니다.\n• 0.6~0.75: 권장 (부분 가림 허용 정도에 따라 조절)\n• 부품이 자주 일부 가려지는 공정이면 낮게 설정하세요.",
                    ["NmsDistanceFactor"] = "인스턴스 분리 거리 = 템플릿 짧은 변 × 이 값. 이보다 가까운 두 매칭은 같은 인스턴스로 보고 낮은 점수를 억제합니다.\n• 0.3: 좁게 (겹친 부품도 분리)\n• 0.5: 기본\n• 1.0 이상: 템플릿 크기만큼 떨어져야 별개 인스턴스",
                    ["UseAngleJudgment"] = "각도 판정 활성화. 찾은 매칭의 회전 각도가 하한~상한을 벗어나면 NG 처리합니다.\n검색 범위(Angle Start/Extent)와 별개 — 검색은 넓게 하되 판정만 좁힐 수 있습니다.\nWeb 파라미터(패턴 프리셋의 Angle Lower/Upper Limit)와 연동 가능합니다.",
                    ["AngleLowerLimit"] = "허용 각도 하한 (도). 매칭 각도가 이 값보다 작으면 NG.",
                    ["AngleUpperLimit"] = "허용 각도 상한 (도). 매칭 각도가 이 값보다 크면 NG.",
                    ["UseScaleJudgment"] = "스케일 판정 활성화. 찾은 매칭의 크기 배율이 하한~상한을 벗어나면 NG 처리합니다.\nWeb 파라미터(패턴 프리셋의 Scale Lower/Upper Limit)와 연동 가능합니다.",
                    ["ScaleLowerLimit"] = "허용 스케일 하한. 매칭 스케일이 이 값보다 작으면 NG (0.9 = 90% 크기).",
                    ["ScaleUpperLimit"] = "허용 스케일 상한. 매칭 스케일이 이 값보다 크면 NG (1.1 = 110% 크기).",
                    ["UseContrastInvariant"] = "대비 불변 매칭 활성화. 활성화하면 조명 변화로 인한 대비 차이에 강건해집니다.\n그래디언트 방향만 비교하여 밝기 변화에 영향을 덜 받습니다.",
                    ["IsAutoTuneEnabled"] = "자동 튜닝 활성화. 활성화하면 매칭 실행 시 파라미터를 자동으로 최적화합니다.\n초기 설정이 어려운 경우 활성화하면 도움이 됩니다.",
                    ["CurvatureWeight"] = "곡률 가중치 (0~1). 에지 포인트 샘플링 시 곡률이 높은 부분(코너, 곡선)에 가중치를 부여합니다.\n• 0: 균일 샘플링\n• 0.5: 곡률 부분 가중 (권장)\n• 1.0: 곡률 부분만 집중",
                    ["NumLevels"] = "이미지 피라미드 레벨 수 (1~5). 투표(위치 탐색)는 최상위(가장 축소된) 레벨에서 수행됩니다.\n• 클수록 빠르지만 위치 양자화 오차가 커집니다\n• 작은 이미지(≤100px)는 2, 일반 3, 큰 이미지 4 권장 (Auto Tune이 자동 설정)",
                    ["Greediness"] = "조기 종료 탐욕도 (0~1). 높을수록 빠르지만 놓칠 가능성 증가.\n• 0: 모든 포인트 평가 (정확)\n• 0.8: 기본값 (속도/정확도 균형)\n• 1.0: 가장 빠름 (놓칠 위험)",
                    ["UseSearchRegion"] = "Search Region 사용 여부. 활성화하면 지정된 영역 내에서만 패턴을 검색합니다.",
                    ["SearchRegionX"] = "Search Region의 X 좌표 (픽셀).",
                    ["SearchRegionY"] = "Search Region의 Y 좌표 (픽셀).",
                    ["SearchRegionWidth"] = "Search Region의 너비 (픽셀).",
                    ["SearchRegionHeight"] = "Search Region의 높이 (픽셀)."
                }
            },

            ["YoloSegTool"] = new ToolHelp
            {
                Name = "YOLOv8-seg (인스턴스 분할)",
                Description = "YOLOv8/v11 인스턴스 분할 ONNX 추론. 한 이미지에서 객체마다 박스 + 클래스 + 픽셀 마스크를 동시 출력.\n새로 만드는 검사에는 RF-DETR-seg 를 권장합니다 — 이 도구는 기존 YOLOv8/v11 규약 ONNX 를 쓰던 레시피 호환용입니다.\n출력 두 텐서: output0(detections + 32 mask coefs) + output1(32 prototype masks). 후처리: NMS → coef×prototypes → sigmoid → threshold.",
                Usage = "1) 학습한 모델을 YOLOv8/v11 표준 규약(.onnx)으로 내보냅니다. 2) Model Path 지정. 3) Confidence / IoU / Mask Threshold 조정. 4) Run → 결과 Data의 Inst{i}_* 키로 각 인스턴스 정보 확인.",
                CognexEquivalent = "ViDi Blue Locate (인스턴스 모드) / Red Supervised",
                Parameters = new Dictionary<string, string>
                {
                    ["ModelPath"] = "YOLOv8-seg ONNX 모델 파일 경로 (.onnx). YOLOv8/v11 표준 export 규약.",
                    ["InputSize"] = "추론 입력 크기. 학습 시 사용한 imgsz와 일치 권장.\n• 320: 빠름, 정확도 ↓\n• 640: 기본\n• 1280: 정밀, 느림",
                    ["ConfidenceThreshold"] = "객체 confidence 임계값. 이하 박스는 버림.\n• 0.1~0.2: 많이 검출 (오탐 ↑)\n• 0.25: 기본\n• 0.5+: 보수적 (놓침 ↑)",
                    ["IouThreshold"] = "NMS IoU 임계값. 같은 클래스의 중복 박스 억제 기준.\n• 0.3: 엄격 (가까운 객체도 분리)\n• 0.45: 기본\n• 0.7+: 관대 (중복 잘 허용)",
                    ["MaskThreshold"] = "인스턴스 마스크 sigmoid 후 binary 임계값.\n• 0.3: 마스크가 객체보다 약간 크게\n• 0.5: 기본\n• 0.7: 마스크가 객체보다 약간 작게 (코어 영역만)",
                    ["ShowOverlay"] = "각 인스턴스 마스크를 컬러 반투명 오버레이로 표시.",
                    ["OverlayOpacity"] = "마스크 오버레이 투명도 (0~1).",
                    ["DrawBoxes"] = "박스 + 클래스명 + 점수 라벨 표시 여부.",
                    ["OutputMaskImage"] = "true: 다음 도구로 전달되는 출력 이미지를 인스턴스 합집합 이진 마스크(CV_8UC1, 255=인스턴스)로 교체.\nPointCloud Mask Crop 등 마스크 소비 도구와 Image 연결할 때 켭니다. 화면 오버레이 표시는 유지."
                }
            },

            ["RfdetrSegTool"] = new ToolHelp
            {
                Name = "RF-DETR-seg (인스턴스 분할)",
                Description = "RF-DETR 인스턴스 분할 ONNX 추론. 한 이미지에서 객체마다 박스 + 클래스 + 픽셀 마스크를 동시 출력.\n"
                            + "출력 세 텐서: dets(정규화 cxcywh) + labels(클래스 로짓, 마지막 열이 배경) + masks(질의마다 온전한 마스크 로짓).\n"
                            + "후처리: 시그모이드 → 배경 열 제외 → (질의×클래스) 상위 선택 → 마스크 확대 → 0 에서 자름. NMS 를 쓰지 않습니다.",
                Usage = "1) MLOps 웹에서 세그멘테이션 데이터셋으로 학습해 레지스트리에 등록. "
                      + "2) Model Path 에 .onnx 지정 — [레지스트리…] 로 model:// 참조를 고를 수도 있습니다. "
                      + "3) Confidence 조정. 4) Run → 결과 Data 의 Inst{i}_* 키로 각 인스턴스 확인.",
                CognexEquivalent = "ViDi Blue Locate (인스턴스 모드) / Red Supervised",
                Parameters = new Dictionary<string, string>
                {
                    ["ModelPath"] = "RF-DETR-seg ONNX 모델 파일 경로 (.onnx). model:// 참조도 됩니다.",
                    ["InputSize"] = "추론 입력 크기. 모델을 열면 ONNX 가 말해 주는 값으로 덮이고 이 칸은 잠깁니다.\n"
                                  + "RF-DETR 은 받는 변이 모델마다 다른 배수여야 합니다(patch_size × num_windows: nano 12, preview 56). "
                                  + "손으로 맞추면 틀린 값에도 오류 없이 점수만 조용히 낮아지므로 모델에게 맡깁니다.",
                    ["ConfidenceThreshold"] = "클래스 점수(시그모이드) 임계값. 이하 인스턴스는 버립니다.\n"
                                            + "• 0.3: 많이 검출 (오탐 ↑)\n• 0.5: 기본\n• 0.7+: 보수적 (놓침 ↑)",
                    ["MaxInstances"] = "점수 순으로 남길 인스턴스 개수 상한. 질의 수가 수천인 모델도 있어 상한이 없으면 그 수만큼 마스크를 키우게 됩니다.\n"
                                     + "• 10~50: 검사 대상이 몇 개뿐일 때\n• 100: 기본\n• 300+: 작은 객체가 많을 때",
                    ["ShowOverlay"] = "각 인스턴스 마스크를 컬러 반투명 오버레이로 표시.",
                    ["OverlayOpacity"] = "마스크 오버레이 투명도 (0~1).",
                    ["DrawBoxes"] = "박스 + 클래스명 + 점수 라벨 표시 여부.",
                    ["OutputMaskImage"] = "true: 다음 도구로 전달되는 출력 이미지를 인스턴스 합집합 이진 마스크(CV_8UC1, 255=인스턴스)로 교체.\n"
                                        + "PointCloud Mask Crop 등 마스크 소비 도구와 Image 연결할 때 켭니다. 화면 오버레이 표시는 유지."
                }
            },

            ["ColorExtractTool"] = new ToolHelp
            {
                Name = "Color Extract (HSV 다중 모델 추출)",
                Description = "입력 컬러 이미지를 HSV로 변환한 후, 학습된 컬러 모델들의 inRange 결과를 OR로 합산해 마스크를 생성.\n같은 색의 미묘한 변종(조명·그라데이션·질감)을 여러 모델로 등록해 견고하게 추출.\n특정 컬러 객체 검출 / 결함 영역 분할 / 후속 BlobTool 입력에 사용.",
                Usage = "1) Models에서 모델 선택(기본 'Model 1' 자동 생성). 2) 'Use Training Region' 체크 + ROI를 색 영역에 그림. 3) 'Train Selected Model' 클릭하면 H/S/V 범위 자동 설정. 4) 변종이 있으면 '+ Add'로 새 모델 추가 후 다른 영역 학습. 5) 결과 마스크를 BlobTool 등에 연결.",
                CognexEquivalent = "CogColorExtractorTool",
                Parameters = new Dictionary<string, string>
                {
                    ["HueMin"] = "선택된 모델의 색상(Hue) 최소값 (0-179, OpenCV HSV 기준).\n• 빨강: 0~10 / 160~179 (Min>Max로 입력해 두 구간 자동 합산)\n• 주황: 10~20\n• 노랑: 20~30\n• 초록: 35~85\n• 파랑: 100~130\n• 보라: 130~160",
                    ["HueMax"] = "선택된 모델의 색상(Hue) 최대값 (0-179).\nHueMin > HueMax 면 빨간색처럼 원형 구간(예: 170→10)을 자동으로 두 번 inRange 합니다.",
                    ["SaturationMin"] = "채도 최소값 (0-255). 낮으면 옅은 색·회색까지 포함. 산업 영상에서는 보통 50 이상 권장.",
                    ["SaturationMax"] = "채도 최대값 (0-255). 보통 255.",
                    ["ValueMin"] = "명도 최소값 (0-255). 너무 어두운 영역 제외용. 보통 50 이상.",
                    ["ValueMax"] = "명도 최대값 (0-255). 너무 밝은 반사·할레이션 제외용. 보통 255.",
                    ["MorphKernelSize"] = "후처리 모폴로지 커널 크기 (0이면 비활성).\n• 0: 처리 안 함 (가장 빠름)\n• 3~5: 작은 노이즈 제거 (Open) + 작은 구멍 채우기 (Close)\n• 7+: 강한 후처리, 결과 형상이 부풀어 보일 수 있음",
                    ["InvertMask"] = "마스크 반전. true면 범위 밖 픽셀이 추출됨 (배경 추출용).",
                    ["ShowOverlay"] = "결과 오버레이에 마스크 영역을 자홍색 반투명으로 표시.",
                    ["OverlayOpacity"] = "오버레이 투명도 (0~1).",
                    ["UseSearchRegion"] = "Search Region 사용 여부. 활성화하면 지정된 영역 안에서만 컬러 추출 → 속도 향상 + 외부 노이즈 차단.\n주의: Training Region(UseROI)과 별개. UseROI는 학습용, UseSearchRegion은 Execute 검색용.",
                    ["SearchRegionX"] = "Search Region의 X 좌표 (픽셀).",
                    ["SearchRegionY"] = "Search Region의 Y 좌표 (픽셀).",
                    ["SearchRegionWidth"] = "Search Region의 너비 (픽셀).",
                    ["SearchRegionHeight"] = "Search Region의 높이 (픽셀)."
                }
            },

            ["PointCloudRegistrationTool"] = new ToolHelp
            {
                Name = "PointCloud Registration (ICP 정합)",
                Description = "기준으로 저장해 둔 3D 데이터와 지금 찍은 3D 데이터를 겹쳐 맞추는(정렬하는) 도구입니다.\n\n[언제 쓰나요]\n• 부품이 매번 조금씩 다른 위치·각도로 놓일 때 — 기준 대비 얼마나 이동/회전됐는지 측정\n• 뒤에 오는 측정 도구가 항상 같은 자세의 점군을 받도록 자세를 맞춰줄 때\n• 로봇으로 여러 방향에서 찍은 스캔을 하나로 합칠 때\n\n정렬은 2단계로 진행됩니다 — ①PCA 거친 정렬(Enable Coarse Alignment): 두 점군의 중심과 주성분 축을 먼저 맞춰 큰 자세 차이를 해소 ②ICP(Iterative Closest Point) 정밀 정합: 가까운 점끼리 짝지어 오차가 줄어들 때까지 반복. 산출된 4x4 변환 행렬은 ApplyTransformToSource가 켜져 있으면 현재 점군에 적용됩니다.",
                Usage = "1) 기준 자세에서 점군을 획득 → 'Save Current as Reference'로 .vpc 파일에 저장. 2) 이후 새 점군 획득 시 이 도구를 Run하면 ICP가 정합 변환을 계산 → 정합된 점군은 후속 3D 도구가 사용.\n\n[결과 보는 법] MeanError(mm)가 작고 Converged=True면 잘 맞은 것. MeanError가 크면 기준과 현재가 너무 다르거나(다른 부품/큰 자세 차이) 반복 횟수가 부족한 것.",
                CognexEquivalent = "(PCL/Open3D ICP)",
                Results = new Dictionary<string, string>
                {
                    ["MeanError"] = "정합 품질 (mm). 맞춘 뒤 두 점군 사이의 평균 거리 — 작을수록 잘 맞은 것. Tolerance 근처까지 내려갔으면 성공.",
                    ["Confidence"] = "정합 신뢰도 (0~1). 정합 후 Confidence Distance 이내로 기준에 붙은 점의 비율. 0.9 이상이면 잘 맞은 것, 0.5 이하면 다른 부품이거나 정합 실패 의심.",
                    ["Iterations"] = "실제 수행한 반복 횟수. MaxIterations에 닿았다면 수렴 전에 중단된 것.",
                    ["Converged"] = "True = Tolerance 이내로 수렴 (성공). False = 반복 소진 — MaxIterations를 늘리거나 기준·현재 점군이 같은 대상인지 확인.",
                    ["CoarseApplied"] = "PCA 거친 정렬이 수행됐는지 (Enable Coarse Alignment 체크 상태 반영).",
                    ["TranslationX/Y/Z"] = "기준 대비 이동량 (mm, 축별).",
                    ["TranslationNorm"] = "이동량의 총 크기 (mm). '기준 위치에서 얼마나 밀려 있었나'.",
                    ["RotationX/Y/Z"] = "기준 대비 회전량 (도, 축별).",
                    ["RefPoints / SrcPoints"] = "기준 점군 / 현재 점군의 점 개수.",
                    ["M11~M44"] = "4x4 변환 행렬 원소 (계산용 원자료). 일반적으로는 위의 이동/회전 값만 보면 됩니다.",
                    ["JudgmentPass"] = "판정 결과 (Enable Judgment 시). Confidence ≥ Min Confidence 면 True. JudgmentValue = Confidence, JudgmentLow = Min Confidence."
                },
                Parameters = new Dictionary<string, string>
                {
                    ["ReferencePath"] = "기준 파일 경로 — .vpc(스캔 점군) 또는 .stl(CAD 메시).\n• 'Save Current as Reference': 현재 점군을 .vpc 로 저장해 기준으로 설정\n• 'Load...': 기존 .vpc 또는 CAD .stl 선택 — STL 은 실행 시 표면을 점군으로 샘플링(약 20만 점)해 사용.",
                    ["EnableCoarseAlignment"] = "ICP 앞에 거친 정렬을 수행합니다 (기본 켬).\n부품이 기준과 크게 다른 각도로 놓여도 정합되게 해줍니다. 회전 없이 맞춘 자세와 주축을 맞춘 자세 4개를 함께 맞춰 보고 신뢰도가 가장 높은 결과를 쓰므로, 켜도 끈 것보다 나빠지지 않습니다. 사각 프레임처럼 180도 돌려도 모양이 비슷한 부품은 신뢰도가 비슷하면 덜 돌린 쪽을 고릅니다.\n주의: 정합 시간이 2~4배 늘어납니다(3만 점 원본 기준 약 3초). 사이클 시간이 빠듯하면 앞에 PointCloud Filter(VoxelGrid)를 두어 점 수를 줄이세요. 구/정육면체처럼 완전 대칭인 물체는 자세를 가를 수 없습니다.",
                    ["ConfidenceDistanceMm"] = "Confidence(신뢰도) 판정 거리 (mm). 정합 후 이 거리 이내로 기준에 붙은 점을 '맞은 점'으로 집계.\n• 표면 정밀도 좋은 부품: 0.5~1.0\n• 일반: 1.0 (기본)\n• 거친 스캔: 2.0~5.0",
                    ["MaxIterations"] = "ICP 반복 최대 횟수. 수렴 안 되어도 이 횟수에서 중단.\n• 20~30: 빠름, 거친 정합\n• 50: 기본 (균형)\n• 100~200: 정밀, 느림",
                    ["Tolerance"] = "수렴 임계 (mm). 반복 간 변환 변화량이 이 값보다 작으면 수렴 판정 후 종료.\n• 0.001~0.005: 매우 정밀\n• 0.01: 기본\n• 0.05~0.1: 빠른 수렴, 정밀도 ↓",
                    ["ApplyTransformToSource"] = "true: 산출된 변환을 Source에 적용하고 현재 점군을 정합된 점군으로 바꿉니다 (후속 도구가 정합된 점군 사용).\nfalse: 변환 행렬만 산출, Source는 그대로 유지.",
                    ["EnableJudgment"] = "정합 품질 판정 사용. 켜면 Confidence 가 Min Confidence 미만일 때 NG.\n꺼 두면 정합이 틀려도 성공(OK)으로 끝납니다 — 현장에서 Confidence 0.13 인 실패 정합이 OK 로 표시된 적이 있습니다.",
                    ["MinConfidence"] = "Confidence 하한 (0~1). 정합 후 Confidence Distance 이내로 기준에 붙은 점의 비율이 이 값보다 작으면 정합 실패.\n• 0.3: 현장 3D 카메라(측정 잡음 수 mm) 기준 — 제대로 맞으면 0.65 이상, 실패하면 0.3 아래\n• 0.5: 기본\n• 0.8~0.9: 정밀 스캔"
                }
            },

            ["PointCloudClusterTool"] = new ToolHelp
            {
                Name = "PointCloud Cluster (유클리드 클러스터링)",
                Description = "한 화면의 점군을 덩어리(물체)별로 나누는 도구입니다. 서로 가까운 점들을 같은 물체로 묶습니다.\n\n[언제 쓰나요]\n• 트레이 위 부품이 몇 개인지 세고 싶을 때\n• 여러 물체 중 가장 큰 것 하나만 남기고 싶을 때\n• 작은 부스러기(노이즈 덩어리)를 걸러내고 싶을 때\n\n알고리즘은 유클리드 클러스터링 — Tolerance(mm) 이내로 가까운 점들을 연결해 하나의 덩어리로 만듭니다.",
                Usage = "1) Tolerance를 '같은 물체로 볼 점 사이 거리'로 설정. 2) Min/MaxPoints로 너무 작은 덩어리(노이즈)/너무 큰 덩어리(배경) 제외. 3) OutputMode 선택: LargestOnly(가장 큰 물체만 남김), AllMerged(노이즈만 제거하고 전부 유지), KeepOriginal(점군은 그대로, 개수·위치만 측정).",
                CognexEquivalent = "(PCL EuclideanClusterExtraction)",
                Results = new Dictionary<string, string>
                {
                    ["ClusterCount"] = "찾은 덩어리(물체) 개수. 부품 카운트가 목적이면 이 값을 판정에 사용.",
                    ["LargestPoints"] = "가장 큰 덩어리의 점 개수.",
                    ["Cluster{i}_Points"] = "i번째 덩어리의 점 개수 (큰 것부터 순서대로, MaxReportedClusters 개까지 표시).",
                    ["Cluster{i}_CenterX/Y/Z"] = "i번째 덩어리의 중심 위치. 3D 카메라 grab 점군은 X/Y가 픽셀, Z는 mm.",
                    ["Cluster{i}_CenterXMm/YMm"] = "mm 환산 중심 (AutoFromCamera: 핀홀 역투영, Manual: XyScale 배율). Geometry 3D의 점 소스로 사용됨.",
                    ["Cluster{i}_{j}_DistanceMm"] = "i번째-j번째 덩어리 중심 간 3D 거리 (mm 환산 좌표 기준). 예: Cluster0_1_DistanceMm = 가장 큰 두 덩어리 간 거리. XyScale=1(Manual)이면 픽셀 혼합 단위 주의.",
                    ["Cluster{i}_SizeX/Y/Z"] = "i번째 덩어리의 축 정렬 크기 (X/Y 폭·높이, Z 높이차). X/Y는 XyScale 적용, Z는 mm 그대로.",
                    ["Cluster{i}_Length/Width"] = "XY 평면 최소 외접 사각형(OBB)의 긴 변/짧은 변 — 비스듬히 놓인 부품의 실제 길이·폭 (환산 배율 적용).",
                    ["Cluster{i}_Angle"] = "OBB 긴 변의 각도 (도, -90~90). 부품이 놓인 방향.",
                    ["Cluster{i}_MmPerPx"] = "이 덩어리 치수에 실제 적용된 mm/px 배율. AutoFromCamera면 덩어리 높이에 따라 달라지고, Manual이면 XyScale 그대로.",
                    ["TotalClusteredPoints"] = "모든 덩어리 점 수 합계 (노이즈로 걸러진 점 제외).",
                    ["JudgmentPass"] = "판정 결과 (Enable Judgment 시) — 켜진 개수·치수 판정이 모두 합격이면 True.",
                    ["CountJudgmentPass / SizeJudgmentPass"] = "개수 판정 / 치수 판정 각각의 결과.",
                    ["SizeJudgmentFailIndex"] = "치수 판정에서 처음 벗어난 덩어리 번호 (모두 합격이면 -1)."
                },
                Parameters = new Dictionary<string, string>
                {
                    ["Tolerance"] = "동일 클러스터 판정 거리 (mm). 두 점이 이 거리 이내면 같은 클러스터.\n• 1~3: 매우 가까운 점만 (조밀한 객체)\n• 5: 기본\n• 10~20: 느슨한 묶음 (희소 점군)",
                    ["MinPoints"] = "클러스터 최소 점 수. 이하면 노이즈로 간주하고 무시.\n• 20~50: 작은 객체 검출\n• 100: 기본\n• 500+: 큰 객체만",
                    ["MaxPoints"] = "클러스터 최대 점 수. 이상이면 배경/큰 덩어리로 간주하고 무시.\n• 점군 전체 크기 - 1 (큰 값): 사실상 제한 없음\n• 점군의 50%: 배경 제외",
                    ["MaxReportedClusters"] = "결과 Data에 노출할 상위 클러스터 수 (실제로는 모두 처리, 표시 제한만).",
                    ["OutputMode"] = "결과 처리 모드:\n• LargestOnly: 현재 점군을 가장 큰 클러스터로 교체 (객체 분리용)\n• AllMerged: 활성 클러스터들을 모두 합산 (작은 노이즈 제거)\n• KeepOriginal: 현재 점군은 그대로 두고 측정값만 계산",
                    ["ScaleMode"] = "치수 환산 방식:\n• Manual: 아래 XyScale 값 사용 (기본, 기존 호환)\n• AutoFromCamera (권장): 카메라 depth 내부 파라미터(fx/fy)와 덩어리의 실측 높이 Z로 mm/px = Z/fx 를 자동 계산 — 작동 거리가 바뀌어도 정확. 카메라에서 바로 받은 점군이나 카메라 정보가 함께 저장된 .vpc 에서 가능하며, 카메라 정보가 없으면 XyScale로 폴백(메시지에 ⚠ 표시).",
                    ["XyScale"] = "Manual 모드의 치수(SizeX/Y, Length/Width) X/Y 환산 배율 (mm/pixel). 3D 카메라 grab 점군은 X/Y가 픽셀 단위라(Z만 mm) 실측 mm 치수가 필요하면 mm/pixel을 입력.\n• 1.0: 원 단위 그대로 (기본)\n구하는 법: 치수를 아는 물체를 한 번 측정해 실제 치수(mm) ÷ 측정된 픽셀 수로 계산합니다.\n※ CenterX/Y에는 적용되지 않음 (기존 레시피 호환).",
                    ["EnableJudgment"] = "판정 사용. 켜면 아래 개수·치수 판정 결과로 OK/NG 를 냅니다.\n꺼 두면 덩어리를 하나라도 찾으면 성공입니다 (개수가 모자라거나 치수가 틀려도 OK).",
                    ["UseCountJudgment"] = "개수 판정. 찾은 덩어리 수를 Count Mode 로 판정합니다.\n켜 두면 덩어리가 0개여도 판정합니다 — Count Mode=LessOrEqual, Expected Count=0 이면 '이물 없음' 검사.",
                    ["CountMode"] = "개수 판정 방식:\n• Equal: 정확히 Expected Count 개\n• GreaterOrEqual: Expected Count 개 이상\n• LessOrEqual: Expected Count 개 이하\n• Range: Expected Count ~ Expected Count Max 개",
                    ["ExpectedCount"] = "기준 개수 (Range 모드에서는 최소 개수).",
                    ["ExpectedCountMax"] = "Range 모드의 최대 개수. 다른 모드에서는 쓰지 않습니다.",
                    ["UseSizeJudgment"] = "치수 판정. 결과에 보고되는 모든 덩어리(Max Reported Clusters 까지)의 길이·폭이 기준 ± 공차 안이어야 OK.\n하나라도 벗어나면 NG — 결과 SizeJudgmentFailIndex 가 벗어난 덩어리 번호.",
                    ["ExpectedLength"] = "기준 길이 — 덩어리 외접 사각형의 긴 변 (Cluster{i}_Length).\n단위는 Scale Mode 를 따릅니다: AutoFromCamera 면 mm, Manual 이면 XY Scale 적용값.",
                    ["ExpectedWidth"] = "기준 폭 — 외접 사각형의 짧은 변 (Cluster{i}_Width). 단위는 길이와 같습니다.",
                    ["SizeToleranceMinus"] = "치수 하한 공차 — 길이·폭 공통. 기준 − 이 값까지 합격.\n3D 카메라 측정 잡음(수 mm)을 고려해 너무 좁히지 마세요.",
                    ["SizeTolerancePlus"] = "치수 상한 공차 — 길이·폭 공통. 기준 + 이 값까지 합격.",
                    ["DrawOverlay"] = "찾은 덩어리를 2D 이미지 뷰어에 표시 (기본 켬). 덩어리별 색상 점 + 외접 사각형 + 중심 십자 + 라벨(#번호, 점 수, 길이x폭). 라벨 단위는 mm 환산 적용 시 mm, 아니면 px. 점군이 픽셀 좌표계가 아니면(변환된 mm 점군 등) 해당 덩어리는 그리지 않습니다."
                }
            },

            ["PointCloudMaskCropTool"] = new ToolHelp
            {
                Name = "PointCloud Mask Crop (2D 마스크로 점군 잘라내기)",
                Description = "2D 마스크 이미지로 3D 점군을 잘라내는 도구 — 2D 딥러닝 검출과 3D 분석을 잇는 다리입니다.\n\n[언제 쓰나요]\n• RF-DETR-seg가 찾은 객체의 점군만 남겨 개수/치수를 재고 싶을 때\n• Threshold/Height Slicer 마스크로 관심 영역의 점군만 추리고 싶을 때\n\n마스크에서 0이 아닌 픽셀 위치의 점만 남기고, 남은 점군은 후속 점군 도구(Cluster, Registration 등)가 사용합니다. 마스크와 점군의 해상도가 달라도 자동으로 비율을 맞춥니다.",
                Usage = "[자동 마스크] 1) 마스크를 만드는 도구(RF-DETR-seg의 Output Mask Image 켬, Threshold, Height Slicer 등)를 앞에 배치. 2) 그 도구 → 이 도구로 Image 연결. 3) Run → 마스크 안의 점만 남음. 4) 뒤에 PointCloud Cluster를 연결(Result 연결로 순서 보장)하면 객체 개수·치수 측정 완성.\n\n[수동 ROI] 마스크 도구 없이 2D 이미지를 그대로 연결하고, 이 도구를 선택한 뒤 이미지 뷰어에서 ROI(사각형·원·다각형)를 그리면 그 영역의 점군만 남습니다 — 결과는 3D 뷰어에서 확인.",
                CognexEquivalent = "(Mech-Vision의 '마스크로 점군 추출' 스텝 대응)",
                Results = new Dictionary<string, string>
                {
                    ["InputPoints"] = "잘라내기 전의 점 개수.",
                    ["OutputPoints"] = "마스크 안에 남은 점 개수. 0이면 실패 처리되고 점군은 바뀌지 않음.",
                    ["KeptRatio"] = "남은 비율 (0~1).",
                    ["MaskCoveragePercent"] = "마스크에서 0이 아닌 픽셀의 비율 (%). 값이 100에 가까우면 마스크가 아니라 일반 이미지를 연결했을 가능성이 큼.",
                    ["MergedPoints"] = "이 도구 실행 후 CurrentPointCloud의 총 점 수. Union 모드면 기존 점군 + 이번 크롭 합계."
                },
                Parameters = new Dictionary<string, string>
                {
                    ["MinMaskValue"] = "포함 판정 최소 픽셀값 (1~255). 이진 마스크(0/255)는 기본값 1이면 충분. 그레이 마스크에서 확신 높은 영역만 쓰려면 올리세요.",
                    ["DilatePixels"] = "마스크 팽창 (px). 세그멘테이션 마스크가 객체 가장자리를 살짝 못 덮을 때 2~5px 정도 넓혀 경계 점까지 포함.",
                    ["InvertMask"] = "true: 마스크 바깥의 점을 남김 (객체를 제거하고 배경만 남길 때).",
                    ["SkipInvalidZ"] = "Z=0 점 제외 (기본 켬). 3D 카메라가 측정 실패한 픽셀은 Z=0으로 저장되므로, 켜두면 무효 점이 후속 클러스터/치수에 섞이지 않습니다.",
                    ["(도구 ROI)"] = "이 도구에 ROI를 그리면 ROI 밖 픽셀은 마스크에서 제외됩니다. 마스크 이미지와 조합하면 'ROI 안에서 검출된 객체만' 크롭할 수도 있습니다.",
                    ["CombineMode"] = "여러 Mask Crop을 함께 쓸 때의 합성 방식:\n• Replace (기본): 현재 남아 있는 점군에서 잘라 교체 — 크롭 하나만 쓰거나 직렬로 점점 좁힐 때\n• Union: Run 시작 시점 점군에서 잘라 기존 결과에 합침 — 같은 이미지에 ROI가 다른 Mask Crop을 나란히 연결할 때 두 번째부터 Union 선택. 전부 Replace면 첫 크롭이 점군을 이미 좁혀 두 번째가 'No point inside mask'로 실패합니다.\n※ ROI가 겹치면 겹친 점이 중복될 수 있음."
                }
            },

            ["PointCloudFilterTool"] = new ToolHelp
            {
                Name = "PointCloud Filter (점군 필터링)",
                Description = "레시피 처리 단계에서 점군을 가공하는 도구입니다. 점이 너무 많으면 솎아내고(VoxelGrid 다운샘플), 표면에서 튄 점(노이즈)은 지웁니다(SOR).\n\n[언제 쓰나요]\n• Registration/Deviation 같은 뒤 단계가 느릴 때 → VoxelGrid로 솎아내기\n• 저장된 .vpc 파일을 불러와 작업할 때(카메라 없음) → SOR로 보정\n\n[촬영 노이즈 제거는 카메라 쪽에서]\n실카메라 촬영 노이즈(표면 스무딩·이상점 제거)는 이 도구가 아니라 스텝 선택 시 우측 Camera Settings 패널의 '포인트 클라우드 후처리'로 설정하세요. 촬영 시점에 카메라 안에서 정리되므로 Depth Map·점군·모든 후속 툴이 일관되게 깨끗한 데이터를 받습니다.\n\n가공된 점군은 후속 점군 도구(Registration, Deviation, Cluster, PlaneFit 등)가 그대로 사용합니다. 단, Grab 시 이미 만들어진 Depth Map(HeightSlicer 입력)에는 반영되지 않습니다.",
                Usage = "Registration/Deviation 앞에 배치해 VoxelGrid로 점 수를 줄이는 것이 주 용도입니다(속도 향상). SOR은 저장된 .vpc 보정 등 카메라 후처리를 쓸 수 없는 경우에 — 점군이 클수록 오래 걸리므로 VoxelGrid로 먼저 솎아낸 뒤 적용하세요.",
                CognexEquivalent = "(PCL VoxelGrid + StatisticalOutlierRemoval)",
                Results = new Dictionary<string, string>
                {
                    ["InputPoints"] = "필터를 거치기 전의 점 개수.",
                    ["OutputPoints"] = "필터 후 남은 점 개수.",
                    ["ReductionRatio"] = "줄어든 비율 (0~1). 0.3이면 30%가 제거됐다는 뜻. 너무 크면(예: 0.9↑) VoxelSize가 과한지 확인.",
                    ["AppliedVoxel / AppliedSor"] = "각 필터가 실제로 실행됐는지 (체크 상태 반영)."
                },
                Parameters = new Dictionary<string, string>
                {
                    ["EnableVoxelGrid"] = "VoxelGrid 다운샘플 활성화. 같은 voxel 안의 모든 점을 1개로 합쳐 점 수를 크게 줄임.",
                    ["VoxelSize"] = "Voxel 한 변의 길이 (mm). 작을수록 정밀도 ↑, 점 수 ↑, 속도 ↓.\n• 0.1~0.5: 정밀 (작은 부품 측정)\n• 1.0: 기본 (일반)\n• 2.0~5.0: 거친 다운샘플 (속도 우선)",
                    ["EnableSor"] = "Statistical Outlier Removal 활성화. 통계적 outlier(노이즈/스파이크) 제거. KNN 검색이라 큰 점군에서는 시간 비용이 큼.",
                    ["SorK"] = "이웃 점 개수 (K-Nearest Neighbors). 각 점의 K개 이웃과의 평균 거리를 계산해 통계 분포 산출.\n• 10~20: 빠름, 거친 판정\n• 30: 기본 (균형)\n• 50~100: 정밀, 느림",
                    ["SorStddev"] = "표준편차 배수. 평균거리 ± 이 값 × σ 밖의 점은 outlier로 제거.\n• 1.0: 엄격 (많이 제거)\n• 2.0: 기본 (균형)\n• 3.0~5.0: 느슨 (강한 outlier만 제거)"
                }
            },

            ["PointCloudLineFitTool"] = new ToolHelp
            {
                Name = "PointCloud Line Fit (3D 직선 피팅)",
                Description = "현재 점군에 3D 직선을 맞추는 도구입니다. 레일·모서리·봉처럼 곧은 부위의 방향·길이·직진도를 재고, 3D Geometry 의 '점-직선 거리'에 직선을 넘겨줍니다.\n\n[언제 쓰나요]\n• 레일·프레임 변이 얼마나 곧은지(직진도) 볼 때\n• 부품 중심이 기준 모서리에서 얼마나 떨어져 있는지 잴 때 (Cluster 중심 → 3D Geometry 점-직선 거리)\n• 봉·파이프가 기울어진 각도를 볼 때\n\n알고리즘: RANSAC(두 점으로 후보 직선 → 가까운 점이 가장 많은 직선 선택) 후, 직선 위 점들의 주성분(PCA)으로 방향을 다듬습니다.",
                Usage = "1) Height Slicer → Mask Crop 으로 직선 부위만 남긴다 (Mask Crop 에 ROI 를 그려 한 변만 남겨도 된다). 2) Mask Crop → 이 도구를 Result 로 연결. 3) Run → 길이·직진도 확인. 4) 점-직선 거리를 재려면 이 도구와 PointCloud Cluster 를 3D Geometry 에 Result 로 연결하고 Operation = PointToLineDistance3D, 연결 소스 모드.\n\n[좌표] 점군 원좌표 — 3D 카메라 grab 점군은 X/Y 가 화소, Z 가 mm (Plane Fit 과 같은 공간). 작동 거리 1.8m 에서는 1화소 ≈ 1mm.",
                CognexEquivalent = "(3D Line Fit — PCL SACMODEL_LINE)",
                Results = new Dictionary<string, string>
                {
                    ["LinePointX/Y/Z"] = "직선 위 한 점 (직선 위 점들의 중심).",
                    ["LineDirX/Y/Z"] = "직선 방향 단위 벡터 (+X 쪽을 향하도록 부호 고정).",
                    ["Length"] = "직선 위 점들이 걸친 길이 (끝점 End1 ~ End2).",
                    ["Straightness"] = "직진도 (mm) — 직선 위 점의 99% 가 직선에서 떨어진 거리 이내 (상위 1% 제외). 3D 카메라의 튄 점 한두 개가 값을 정하지 않게 판정은 이 값으로 합니다.",
                    ["MaxDeviation"] = "직선 위 점이 직선에서 떨어진 최대 거리 (mm) — 튄 점 하나에도 커지므로 참고용.",
                    ["RmsDeviation"] = "직선까지 거리의 RMS — 표면 거칠기·측정 잡음 수준.",
                    ["InlierCount / TotalPoints / InlierRatio"] = "직선 위 점 수 / 전체 유효 점 수 / 비율. 비율이 낮으면 직선이 아닌 점이 많이 섞인 것.",
                    ["AngleXY"] = "XY 평면에서의 방향 (도, −90~90).",
                    ["Elevation"] = "XY 평면에 대한 기울기 (도). 0 이면 수평.",
                    ["End1X~End2Z"] = "직선 양 끝점.",
                    ["JudgmentPass"] = "판정 결과 (Enable Judgment 시) — Straightness ≤ Max Straightness 면 True."
                },
                Parameters = new Dictionary<string, string>
                {
                    ["DistanceThreshold"] = "직선에서 이 거리(mm) 안의 점을 '직선 위의 점'으로 봅니다. 나머지는 잡음·다른 부위로 버립니다.\n• 0.5~1: 정밀 스캔\n• 2: 기본 (3D 카메라 측정 잡음 수 mm 기준)\n• 5~10: 폭이 있는 레일 전체를 한 직선으로 볼 때\n너무 작으면 직선을 못 찾고, 너무 크면 옆 부위까지 섞여 방향이 틀어집니다.",
                    ["Iterations"] = "후보 직선을 몇 번 시도할지. 클수록 정확하지만 느립니다. 직선 부위가 전체 점의 일부뿐일수록 올립니다. 보통 300.",
                    ["MinInliers"] = "직선 위 점이 이보다 적으면 '직선 없음'으로 실패합니다. 잡음 몇 점에 직선이 맞는 것을 막습니다.",
                    ["DrawOverlay"] = "찾은 직선(양 끝점)을 2D 이미지 뷰어에 표시. 점군 X/Y 가 화소 좌표일 때만 그려집니다.",
                    ["EnableJudgment"] = "직진도 판정 사용. 켜면 Straightness(상위 1% 제외) 가 Max Straightness 이하일 때 OK, 넘으면 NG.\n판정이 NG 여도 직선 자체는 3D Geometry 의 점-직선 거리에 계속 쓰입니다.",
                    ["MaxStraightness"] = "직진도 상한 (mm) — 직선 위 점의 99% 가 이 거리 안이어야 합격.\n3D 카메라 측정 잡음(수 mm)보다 작게 두면 곧은 부품도 NG 가 납니다.\n⚠ Distance Threshold 를 이 값보다 크게 두세요 — 작으면 휜 부분이 직선 밖 점으로 빠져 직진도가 실제보다 작게 나옵니다 (결과 메시지에 경고, InlierRatio 확인)."
                }
            },

            ["PointCloudDeviationTool"] = new ToolHelp
            {
                Name = "PointCloud Deviation (3D 편차 검사)",
                Description = "기준(양품) 3D 데이터와 지금 찍은 3D 데이터를 점 단위로 비교해서, 어느 부위가 얼마나 어긋났는지(변형/수축/이물) 색으로 보여주는 검사 도구입니다.\n\n[언제 쓰나요]\n• 양품 대비 변형·수축·돌출을 부위별로 확인하고 싶을 때 (CAD Compare 검사)\n• 허용 오차(예: ±0.5mm)를 벗어난 영역이 있는지 자동 판정하고 싶을 때\n• 불량 부위의 개수·크기·위치까지 측정하고 싶을 때 (DefectsOnly → Cluster 연결)\n\n색 규칙: 초록 = 기준과 일치, 노랑 = 어긋나기 시작, 빨강 = Heatmap Range 이상 어긋남.",
                Usage = "1) 양품을 스캔해 'Save Current as Reference'로 기준 저장. 2) 검사 대상 스캔 → Registration으로 자세를 맞춘 뒤 이 도구를 Run. 3) 3D 뷰에서 히트맵 확인, 결과의 DefectRatio로 OK/NG.\n\n[주의] 자세가 안 맞은 상태로 실행하면 전체가 빨갛게 나옵니다 — 반드시 Registration(Coarse Alignment 켬)을 앞단에 두세요.",
                CognexEquivalent = "(CAD Compare / GOM Inspect 계열)",
                Results = new Dictionary<string, string>
                {
                    ["MeanDeviation"] = "전체 점의 평균 편차 (mm). 전반적으로 얼마나 어긋났는지.",
                    ["MaxDeviation"] = "가장 크게 어긋난 점의 편차 (mm). 탐색 반경을 넘으면 메시지에 '+' 와 함께 반경값으로 표시됩니다.",
                    ["DefectPoints"] = "Tolerance를 벗어난 점 개수.",
                    ["DefectRatio"] = "불량 점 비율 (0~1). 이 값 × 100이 Max Defect Ratio(%) 이하면 OK.",
                    ["CheckedPoints"] = "검사한 전체 점 개수."
                },
                Parameters = new Dictionary<string, string>
                {
                    ["ReferencePath"] = "기준 파일 경로 — .vpc(양품 스캔) 또는 .stl(CAD 메시).\n• 'Save Current as Reference': 현재 점군을 .vpc 로 저장해 기준으로 설정\n• 'Load...': 기존 .vpc 또는 CAD .stl 선택 — STL 은 실행 시 표면을 점군으로 샘플링(약 20만 점). CAD 대비 실물 편차 검사(CAD Compare)가 가능해집니다.",
                    ["ToleranceMm"] = "허용 편차 (mm). 이보다 멀리 어긋난 점은 불량으로 집계.\n• 0.1~0.3: 정밀 부품\n• 0.5: 기본\n• 1.0~2.0: 거친 스캔/큰 부품",
                    ["HeatmapRangeMm"] = "히트맵 색 스케일 상한 (mm). 이 값 이상 어긋나면 완전한 빨강.\n보통 Tolerance의 2배 정도로 두면 불량 경계가 노랑~빨강 사이에 보입니다.",
                    ["MaxDefectRatioPercent"] = "합격 기준 — 불량 점 비율(%)이 이 값 이하면 OK.\n• 0: 한 점이라도 벗어나면 NG (가장 엄격 — 노이즈 오검 주의)\n• 0.5: 기본 (측정 노이즈 허용)\n• 1~5: 느슨",
                    ["OutputMode"] = "결과 처리:\n• ColorizeAll: 전체 점을 히트맵으로 색칠 (검토용, 기본)\n• DefectsOnly: 불량 점만 남김 — 뒤에 PointCloud Cluster를 연결하면 불량 영역별 개수·크기·중심 좌표 자동 측정\n• KeepOriginal: 점군은 그대로, 수치만 측정"
                }
            },

            ["ColorMatchTool"] = new ToolHelp
            {
                Name = "Color Match (Lab ΔE 거리 매칭)",
                Description = "BGR을 Lab 색공간으로 변환한 후, 학습된 컬러 패치의 평균 Lab과 픽셀별 ΔE76 거리(유클리드)를 계산.\n거리가 Tolerance 이내인 픽셀을 매칭으로 표시. 활성 모델들의 매칭 결과는 OR로 합산.\nLab는 인지 균일 색공간이라 HSV inRange보다 조명 변화에 강건.",
                Usage = "1) Models에서 모델 선택(기본 'Model 1' 자동 생성). 2) 'Use Training Region' 체크 + ROI를 학습 색 영역에 그림. 3) 'Train Selected Model' 클릭 — 평균 Lab(L, a, b) 자동 계산. 4) ColorTolerance(ΔE 임계)로 매칭 영역 조정. 5) 변종이 있으면 '+ Add'로 새 모델 추가 후 학습.",
                CognexEquivalent = "CogColorMatchTool",
                Parameters = new Dictionary<string, string>
                {
                    ["MeanL"] = "선택 모델의 학습 평균 L (밝기 채널, OpenCV 8-bit Lab 0-255).\n• 어두운 색: 50 이하\n• 중간 밝기: 100~180\n• 밝은 색/흰색: 200 이상",
                    ["MeanA"] = "선택 모델의 학습 평균 a (적-녹 축, OpenCV 8-bit 0-255, 중성=128).\n• 128 미만: 녹 계열\n• 128 초과: 적 계열",
                    ["MeanB"] = "선택 모델의 학습 평균 b (황-청 축, OpenCV 8-bit 0-255, 중성=128).\n• 128 미만: 청 계열\n• 128 초과: 황 계열",
                    ["ColorTolerance"] = "ΔE76 거리 임계값. 픽셀의 Lab가 모델 평균에서 이 거리 이내면 매칭.\n• 5~10: 매우 엄격 (정밀한 색 일치)\n• 15~25: 일반 (기본 25, 권장)\n• 30~50: 느슨 (조명 변동 큰 환경)\n• 50+: 매우 느슨 (다른 색까지 잡힐 수 있음)",
                    ["MorphKernelSize"] = "후처리 모폴로지 커널 크기 (0이면 비활성).\n• 0: 처리 안 함 (가장 빠름)\n• 3~5: 작은 노이즈 제거 (Open) + 작은 구멍 채우기 (Close)\n• 7+: 강한 후처리",
                    ["ShowOverlay"] = "결과 오버레이에 매칭 영역을 초록색 반투명으로 표시.",
                    ["OverlayOpacity"] = "오버레이 투명도 (0~1).",
                    ["UseSearchRegion"] = "Search Region 사용 여부. 활성화하면 지정된 영역 안에서만 매칭 → 속도 향상 + 외부 노이즈 차단.\n주의: Training Region(UseROI)과 별개. UseROI는 학습용, UseSearchRegion은 Execute 검색용.",
                    ["SearchRegionX"] = "Search Region의 X 좌표 (픽셀).",
                    ["SearchRegionY"] = "Search Region의 Y 좌표 (픽셀).",
                    ["SearchRegionWidth"] = "Search Region의 너비 (픽셀).",
                    ["SearchRegionHeight"] = "Search Region의 높이 (픽셀)."
                }
            },

            ["MatchAlignTool"] = new ToolHelp
            {
                Name = "Match Align (2D 매치 기반 얼라인)",
                Description = "Feature Match 가 찾은 현재 포즈(중심 X/Y, 각도)를 기준(Origin/Master) 포즈와 비교해 " +
                              "변위량 ΔX/ΔY/Δθ 를 계산합니다.\n캘리브레이션(또는 스텝 Resolution)이 있으면 mm 변위도 함께 " +
                              "산출하고, 핸드아이 행렬(상위 2x2)로 로봇/스테이지 좌표계 변위로 변환할 수 있습니다.\n" +
                              "산출된 Delta 는 결과 데이터(DeltaX/DeltaY/DeltaTheta, RobotDX/DY/DTheta)로 노출되어 " +
                              "로봇 피드백·보정에 사용합니다.",
                Usage = "카메라 1대로 부품 전체(또는 대표 영역)를 보는 표준 2D 얼라인 구성입니다.\n" +
                        "1) Feature Match 에서 기준 부품의 패턴을 학습합니다 (학습 중심 = 기준 포즈, 기준 각도 = 학습 ROI 각도 — 축 정렬이면 0°).\n" +
                        "2) Feature Match 를 이 도구에 Result 로 연결하고 Run 하면 Δ가 계산됩니다.\n" +
                        "3) 기준을 학습 시점과 다르게 잡으려면 기준 부품을 놓고 Run 후 [현재 매칭을 기준으로 등록]을 누르세요.\n" +
                        "4) 로봇 전송은 Robot Transform 을 켜고 핸드아이 캘리브레이션의 상위 2x2 행렬을 입력하면 " +
                        "RobotDX/DY/DTheta 로 출력됩니다.",
                CognexEquivalent = "CogPMAlignTool + CogFixtureTool (얼라인/픽스처 보정 흐름)",
                Parameters = new Dictionary<string, string>
                {
                    ["Mode"] = "얼라인 계산 방식.\n• SinglePoint(기본): 매칭 1개의 중심·각도를 기준과 비교합니다. Δθ = 매칭이 보고한 각도 차.\n• TwoPoint: Feature Match 2개를 Result 로 연결해 두 점의 중심으로 회전·이동을 계산합니다. Δθ = 두 점을 잇는 벡터의 회전 — 기저선이 길수록 1점 방식보다 각도 정밀도가 높아 부품 양단의 특징 2개가 한 화면에 보일 때 권장합니다.\n연결한 순서가 1번/2번 포인트가 됩니다. ScaleRatio(현재 점 간 거리 ÷ 기준 점 간 거리)가 1.0 에서 벗어나면 오검출·배율 변화를 의심하세요.",
                    ["UseTrainedReference"] = "기준 포즈 선택.\n• 켬(기본): Feature Match 학습 시점의 패턴 중심을 기준(X_ref, Y_ref)으로, 기준 각도는 학습 ROI 각도(TrainedAngle, 축 정렬 ROI 면 0°)로 사용합니다 — 별도 등록 없이 학습만 하면 동작합니다. Feature Match 를 재학습하면 기준도 함께 바뀌거나(현재 이미지 기준) 유지되므로(기준 유지) 재학습 원점 설정을 확인하세요. TwoPoint 모드에서는 두 소스의 학습 중심이 각각 1번/2번 기준점이 됩니다.\n• 끔: 아래 Ref 값(수동 입력 또는 [현재 매칭을 기준으로 등록]으로 캡처)을 기준으로 사용합니다.",
                    ["RefX"] = "수동 기준 X 좌표 (px). [현재 매칭을 기준으로 등록] 버튼으로 자동 입력할 수 있습니다.",
                    ["RefY"] = "수동 기준 Y 좌표 (px).",
                    ["RefTheta"] = "수동 기준 각도 (°). SinglePoint 모드 전용 — TwoPoint 는 두 점의 벡터가 각도를 정의합니다.",
                    ["RefX2"] = "수동 기준 X — 2번 포인트 (px, TwoPoint 모드 전용).",
                    ["RefY2"] = "수동 기준 Y — 2번 포인트 (px, TwoPoint 모드 전용).",
                    ["EnableJudgment"] = "변위가 허용 범위 이내인지 판정합니다.\n합격 조건: √(ΔX²+ΔY²) ≤ Max ΔXY 그리고 |Δθ| ≤ Max Δθ.\n판정 결과는 Success 에 반영되어 Result 도구로 집계됩니다.",
                    ["JudgmentUnit"] = "위치 변위 판정 단위.\n• Mm: 캘리브레이션 또는 스텝 Resolution(mm/px) 필요 — 변환 불가 시 명확히 실패 처리됩니다.\n• Px: 픽셀 값 그대로 판정.\n각도는 단위와 무관하게 항상 °로 판정합니다.",
                    ["MaxDeltaXY"] = "위치 변위 허용 반경 (단위는 Unit 설정). 기준 대비 √(ΔX²+ΔY²)가 이 값을 넘으면 NG.",
                    ["MaxDeltaTheta"] = "각도 변위 허용값 (°). |Δθ|가 이 값을 넘으면 NG.",
                    ["EnableRobotTransform"] = "켜면 Δ(mm 변위가 있으면 mm, 없으면 px)에 2x2 행렬을 적용해 로봇/스테이지 좌표계 변위(RobotDX/DY)를 출력합니다.",
                    ["RobotM11"] = "핸드아이 행렬 상위 2x2 의 (1,1) 성분. 변위(Δ)는 벡터라 병진 성분이 소거되므로 회전·스케일·반전을 담은 선형부만 필요합니다.\n항등(1,0/0,1)이면 비전 좌표계 그대로 출력합니다.",
                    ["RobotM12"] = "핸드아이 행렬 상위 2x2 의 (1,2) 성분.",
                    ["RobotM21"] = "핸드아이 행렬 상위 2x2 의 (2,1) 성분.",
                    ["RobotM22"] = "핸드아이 행렬 상위 2x2 의 (2,2) 성분.",
                    ["RobotThetaSign"] = "로봇 좌표계의 회전 방향 부호 (+1 또는 −1).\n이미지 좌표(Y 아래 방향)와 로봇 좌표의 회전 방향이 반대면 −1 을 입력합니다.",
                    ["DrawOverlay"] = "기준(노란 십자) → 현재(원) 변위 화살표와 수치를 이미지 위에 표시합니다.\n• 초록: 합격(또는 판정 꺼짐)\n• 빨강: 판정 NG"
                }
            },

            ["MultiStepAlignTool"] = new ToolHelp
            {
                Name = "Multi-Step Align (2-스텝 얼라인)",
                Description = "카메라 1대가 이동(로봇/스테이지)하며 두 스텝에서 부품 양단의 특징을 하나씩 매칭할 때, " +
                              "두 스텝의 포즈를 하나의 좌표계로 합쳐 기준 대비 ΔX/ΔY/Δθ 를 계산합니다.\n" +
                              "부품이 한 FOV 에 다 들어오지 않는 대형 부품(패널·프레임) 얼라인의 표준 구성입니다.\n" +
                              "좌표 합성: 점A = A스텝 좌표, 점B = B스텝 좌표 + Baseline(두 촬영 위치 간 오프셋). " +
                              "카메라 이동이 반복 정밀하다는 전제가 필요합니다.",
                Usage = "1) A/B 스텝에 각각 Feature Match 를 배치하고 패턴을 학습합니다.\n" +
                        "2) 이 도구를 마지막(B) 스텝에 놓고, 설정에서 A/B 소스(스텝+툴)를 선택합니다.\n" +
                        "3) Baseline(B 촬영 위치 − A 촬영 위치, mm 권장)을 입력합니다.\n" +
                        "4) 기준 부품으로 A → B 스텝을 Run 한 뒤 [현재 두 점을 기준으로 등록]을 누릅니다.\n" +
                        "5) 이후 Run 마다 Δ가 계산되고, Robot Transform 을 켜면 로봇 좌표 변위로 출력됩니다.\n" +
                        "※ 두 스텝 모두 캘리브레이션(또는 스텝 Resolution)이 있으면 mm, 없으면 px 로 계산됩니다. " +
                        "기준을 등록할 때의 단위가 함께 기록되어, 나중에 캘리브레이션을 넣거나 빼서 단위가 바뀌면 '단위 불일치' 로 실패합니다 — " +
                        "Baseline · Max ΔXY 를 새 단위로 맞추고 기준을 다시 등록하세요.",
                CognexEquivalent = "2-카메라(2-FOV) 얼라인 구성 — CogPMAlign ×2 + 커스텀 합산 로직 대응",
                Parameters = new Dictionary<string, string>
                {
                    ["SourceStepIdA"] = "1번 포인트(A)를 매칭하는 스텝 — 설정 패널 콤보에서 선택합니다.",
                    ["SourceToolIdA"] = "A 스텝 안에서 포즈를 출력하는 툴(Feature Match 등) — 콤보에서 선택합니다.",
                    ["SourceStepIdB"] = "2번 포인트(B)를 매칭하는 스텝.",
                    ["SourceToolIdB"] = "B 스텝 안의 포즈 출력 툴.",
                    ["BaselineX"] = "B 촬영 위치의 A 대비 X 오프셋 (로봇/스테이지 이동량). 두 스텝 모두 캘리브레이션이 있으면 mm, 없으면 px 로 해석됩니다 — mm 권장.",
                    ["BaselineY"] = "B 촬영 위치의 A 대비 Y 오프셋.",
                    ["RefAX"] = "기준 A 점 X (합성 좌표계) — [현재 두 점을 기준으로 등록]으로 자동 입력됩니다.",
                    ["RefAY"] = "기준 A 점 Y.",
                    ["RefBX"] = "기준 B 점 X (Baseline 이 이미 더해진 합성 좌표).",
                    ["RefBY"] = "기준 B 점 Y.",
                    ["RequireSameCycle"] = "AUTO RUN 에서 이번 사이클에 기록된 포즈만 인정합니다 (기본 켬).\n끄면 마지막 값이 유지되어 편집/튜닝이 편하지만, 운전 중 스텝 A 매칭이 실패했을 때 이전 사이클 값으로 잘못 계산될 수 있습니다.",
                    ["EnableJudgment"] = "변위가 허용 범위 이내인지 판정합니다. 합격: √(ΔX²+ΔY²) ≤ Max ΔXY 그리고 |Δθ| ≤ Max Δθ.",
                    ["MaxDeltaXY"] = "위치 변위 허용 반경 (합성 좌표계 단위 — 설정 패널의 '기준 단위' 와 같은 단위, mm 캘리브 시 mm).",
                    ["MaxDeltaTheta"] = "각도 변위 허용값 (°).",
                    ["EnableRobotTransform"] = "켜면 Δ에 핸드아이 행렬 상위 2x2 를 적용해 로봇/스테이지 좌표계 변위(RobotDX/DY/DTheta)를 출력합니다.",
                    ["RobotM11"] = "핸드아이 행렬 상위 2x2 의 (1,1) 성분. 항등(1,0/0,1)이면 합성 좌표계 그대로 출력합니다.",
                    ["RobotM12"] = "핸드아이 행렬 상위 2x2 의 (1,2) 성분.",
                    ["RobotM21"] = "핸드아이 행렬 상위 2x2 의 (2,1) 성분.",
                    ["RobotM22"] = "핸드아이 행렬 상위 2x2 의 (2,2) 성분.",
                    ["RobotThetaSign"] = "로봇 좌표계의 회전 방향 부호 (+1/−1).",
                    ["DrawOverlay"] = "결과 요약 패널(Δ 수치)을 이미지 좌상단에 표시합니다. 두 점이 서로 다른 FOV 라 점 위치는 그리지 않습니다."
                }
            },

            ["ShapeMatchTool"] = new ToolHelp
            {
                Name = "Shape Match (NCC + 피라미드 형상 매칭)",
                Description = "정규화 상관(NCC) + 다중 해상도 피라미드 + Coarse-to-Fine 회전·스케일 탐색으로 학습된 형상을 검출합니다.\n1단계 Coarse: 1/2^N 해상도에서 큰 각도 스텝으로 모든 후보 평가\n2단계 Fine: 풀 해상도에서 상위 N개 후보 주변만 정밀화\nFeatureMatchTool의 에지 기반 매칭에 비해 단순하지만, 텍스처 없는 단색 형상·로고·인쇄 마크에 안정적입니다.",
                Usage = "Training Region에 패턴을 학습(Train Template) → Search Region으로 검색 범위 제한 → Run. 회전 범위는 ±180° 고정이며 AngleStep으로 정밀도를 조절합니다.\nTraining Region은 대상 둘레에 배경이 조금 들어가게 그리세요 — 회전 탐색 때 영역 테두리의 밝기를 배경으로 삼아 회전으로 생기는 모서리를 채웁니다.",
                CognexEquivalent = "CogPMAlignTool (PatMax) — 단순화된 NCC 버전",
                Parameters = new Dictionary<string, string>
                {
                    ["AngleStep"] = "회전 각도 검색 간격 (도). 작을수록 정밀하지만 매칭 횟수 증가.\n• 5°: 기본 (속도/정확도 균형)\n• 2°: 정밀, 느림\n• 10° 이상: 빠름, 정밀도 ↓",
                    ["MinScale"] = "검색할 최소 스케일 배수.\n• 0.8: 학습 대비 80% 크기까지 허용\n• 1.0: 스케일 변화 없음 (가장 빠름)",
                    ["MaxScale"] = "검색할 최대 스케일 배수.\n• 1.2: 학습 대비 120% 크기까지 허용\n• 1.0: 스케일 변화 없음",
                    ["ScaleStep"] = "스케일 검색 간격.\n• 0.05~0.1 권장\n• 너무 작으면 매칭 횟수 폭증",
                    ["ScoreThreshold"] = "매칭 점수 임계값 (0~1). 이 값 이상이면 Pass.\n• 0.5: 느슨한 매칭\n• 0.7: 기본\n• 0.85: 엄격한 매칭\nNCC 특성상 조명 변화에는 강건하지만 부분 가림에는 약합니다.",
                    ["UseAngleJudgment"] = "각도 판정 활성화. 1순위 매칭의 회전 각도가 하한~상한을 벗어나면 NG 처리합니다.\n다중 인스턴스 모드에서도 판정은 1순위 매칭 기준입니다.\nWeb 파라미터(패턴 프리셋의 Angle Lower/Upper Limit)와 연동 가능합니다.",
                    ["AngleLowerLimit"] = "허용 각도 하한 (도). 1순위 매칭 각도가 이 값보다 작으면 NG.",
                    ["AngleUpperLimit"] = "허용 각도 상한 (도). 1순위 매칭 각도가 이 값보다 크면 NG.",
                    ["UseScaleJudgment"] = "스케일 판정 활성화. 1순위 매칭의 크기 배율이 하한~상한을 벗어나면 NG 처리합니다.\nWeb 파라미터(패턴 프리셋의 Scale Lower/Upper Limit)와 연동 가능합니다.",
                    ["ScaleLowerLimit"] = "허용 스케일 하한. 1순위 매칭 스케일이 이 값보다 작으면 NG (0.9 = 90% 크기).",
                    ["ScaleUpperLimit"] = "허용 스케일 상한. 1순위 매칭 스케일이 이 값보다 크면 NG (1.1 = 110% 크기).",
                    ["NumPyramidLevels"] = "피라미드 단계 수 (1~4).\n• 1: 풀 해상도만 (단순, 느림)\n• 2: 1/2 다운샘플 (기본)\n• 3: 1/4 다운샘플 (빠름, 작은 객체에선 위험)\n• 4: 1/8 다운샘플 (매우 빠름, 대형 객체용)",
                    ["TopCandidates"] = "Fine pass에서 정밀화할 상위 후보 수.\n• 1: 가장 빠르나 최적해를 놓칠 수 있음\n• 3: 기본 (균형)\n• 5+: 안전, 느림",
                    ["MaxInstances"] = "찾을 최대 인스턴스 수.\n• 1: 단일 매칭 (기존 동작, 가장 빠름)\n• 2~20: 한 이미지에 같은 패턴이 여러 개 있을 때 (예: PCB의 동일 부품 N개)\n다중 모드에서는 매칭맵의 로컬 피크를 여러 개 추출 + NMS로 중복 제거.",
                    ["NmsDistanceFactor"] = "NMS(중복 억제) 중심 거리 임계 배수. 매칭 박스의 짧은 변 × 이 값보다 가까운 매칭들은 중복으로 간주, 점수 높은 것만 살림.\n• 0.3: 매우 좁게 (박스가 거의 겹쳐도 별개)\n• 0.5: 기본\n• 1.0: 박스 폭만큼 떨어져야 별개\n• 1.5~2.0: 매우 넓게 (정말 떨어진 것만)",
                    ["UseSearchRegion"] = "Search Region 사용 여부. 활성화하면 지정 영역에서만 검색하므로 속도가 영역 크기에 비례해 빨라집니다.",
                    ["SearchRegionX"] = "Search Region의 X 좌표 (픽셀).",
                    ["SearchRegionY"] = "Search Region의 Y 좌표 (픽셀).",
                    ["SearchRegionWidth"] = "Search Region의 너비 (픽셀).",
                    ["SearchRegionHeight"] = "Search Region의 높이 (픽셀)."
                }
            },

            // Blob Analysis
            ["BlobTool"] = new ToolHelp
            {
                Name = "Blob Analysis (블롭 분석)",
                Description = "이진화된 이미지에서 연결된 영역(블롭)을 찾고 분석합니다.",
                Usage = "객체 검출, 개수 카운팅, 면적/둘레 측정, 결함 검출에 사용됩니다.",
                CognexEquivalent = "CogBlobTool",
                Parameters = new Dictionary<string, string>
                {
                    // Segmentation
                    ["UseInternalThreshold"] = "내부 이진화 사용 여부. 활성화하면 ThresholdValue로 자체 이진화를 수행합니다. 비활성화 시 입력 이미지가 이미 이진화되어 있어야 합니다.",
                    ["ThresholdValue"] = "내부 이진화 임계값 (0-255). 이 값을 기준으로 픽셀을 흑/백으로 분류합니다.\n• 낮은 값: 더 많은 영역이 흰색(객체)으로 분류\n• 높은 값: 밝은 영역만 흰색으로 분류",
                    ["SegmentationPolarity"] = "검출 극성 선택:\n• LightOnDark: 어두운 배경 위의 밝은 객체 검출 (Binary)\n• DarkOnLight: 밝은 배경 위의 어두운 객체 검출 (BinaryInv)",

                    // Area Filter
                    ["MinArea"] = "최소 블롭 면적 (픽셀²). 이 값보다 작은 블롭은 필터링됩니다.\n• 노이즈 제거에 유용 (예: 100 이상으로 설정)\n• 기본값: 100",
                    ["MaxArea"] = "최대 블롭 면적 (픽셀²). 이 값보다 큰 블롭은 필터링됩니다.\n• 너무 큰 객체를 제외할 때 사용\n• 기본값: 무제한",

                    // Shape Filter
                    ["MinCircularity"] = "최소 원형도 (0~1). 4π × 면적 / 둘레²로 계산됩니다.\n• 1.0: 완전한 원\n• 0.78: 정사각형\n• 값이 낮을수록 불규칙한 형상 허용",
                    ["MaxCircularity"] = "최대 원형도 (0~1). 원형에 가까운 블롭만 제외할 때 사용합니다.\n• 기본값: 1.0 (제한 없음)",
                    ["MinPerimeter"] = "최소 블롭 둘레 (픽셀). 이 값보다 작은 둘레를 가진 블롭을 제외합니다.\n• 기본값: 0 (제한 없음)",
                    ["MaxPerimeter"] = "최대 블롭 둘레 (픽셀). 이 값보다 큰 둘레를 가진 블롭을 제외합니다.\n• 기본값: 무제한",
                    ["MinAspectRatio"] = "최소 종횡비 (너비/높이). 가로로 긴 블롭만 검출할 때 사용합니다.\n• 1.0: 정사각형\n• 2.0: 가로가 세로의 2배\n• 기본값: 0 (제한 없음)",
                    ["MaxAspectRatio"] = "최대 종횡비 (너비/높이). 세로로 긴 블롭만 검출할 때 사용합니다.\n• 기본값: 무제한",
                    ["MinConvexity"] = "최소 볼록도 (0~1). 블롭 면적 / 볼록 껍질 면적으로 계산됩니다.\n• 1.0: 완전히 볼록한 형상\n• 값이 낮으면 오목한 형상도 허용\n• 기본값: 0 (제한 없음)",

                    // Sort & Limit
                    ["SortBy"] = "블롭 정렬 기준:\n• Area: 면적 기준\n• Perimeter: 둘레 기준\n• CenterX: X좌표 기준 (왼쪽→오른쪽)\n• CenterY: Y좌표 기준 (위→아래)\n• Circularity: 원형도 기준\n• AspectRatio: 종횡비 기준",
                    ["SortDescending"] = "내림차순 정렬 여부. 활성화하면 큰 값부터 정렬합니다.\n• 면적 기준 + 내림차순: 가장 큰 블롭이 첫 번째",
                    ["MaxBlobCount"] = "반환할 최대 블롭 수. 정렬 후 상위 N개만 결과에 포함됩니다.\n• 기본값: 100",

                    // Judgment
                    ["EnableJudgment"] = "양/불 판정 활성화. 면적 판정·개수 판정을 쓰지 않을 때 켜면 블롭이 1개 이상이면 PASS, 0개면 FAIL 입니다.\n• Use Area Judgment / Use Count Judgment 를 켜면 이 항목과 관계없이 해당 판정을 합니다.",
                    ["UseAreaJudgment"] = "면적 기반 판정 사용. 검출된 블롭 전체의 총 면적이 기준 면적 ± 허용 오차 범위 내에 있는지 판정합니다.\n• 블롭이 0개면 총 면적 0 으로 판정합니다.",
                    ["ExpectedArea"] = "기준 면적 (픽셀²). 전체 블롭의 총 면적이 ExpectedArea - Minus ~ ExpectedArea + Plus 범위에 있으면 PASS.\n• 예: 기준 5000, +500/-300 → 4700~5500이면 합격",
                    ["AreaTolerancePlus"] = "면적 상한 허용 오차 (픽셀²). 기준 면적(ExpectedArea)에 이 값을 더한 것이 허용 상한입니다.\n• 기준 1000, +200 → 상한 1200",
                    ["AreaToleranceMinus"] = "면적 하한 허용 오차 (픽셀²). 기준 면적(ExpectedArea)에서 이 값을 뺀 것이 허용 하한입니다.\n• 기준 1000, -200 → 하한 800",
                    ["UseCountJudgment"] = "개수 기반 판정 사용. 검출된 블롭 개수가 설정 조건을 만족하는지 판정합니다.",
                    ["CountMode"] = "개수 판정 모드:\n• Equal: 정확히 N개일 때 합격\n• GreaterOrEqual: N개 이상일 때 합격\n• LessOrEqual: N개 이하일 때 합격\n• Range: Min~Max 범위 내일 때 합격\n• Tolerance: 기준 개수 ± 공차 범위 내일 때 합격 (Web 파라미터 연동 권장 모드)",
                    ["ExpectedCount"] = "기준 블롭 개수.\n• Equal 모드: 정확히 이 수와 일치해야 합격\n• GreaterOrEqual 모드: 이 수 이상이면 합격\n• LessOrEqual 모드: 이 수 이하면 합격\n• Range 모드: 최소값으로 사용\n• Tolerance 모드: 기준값으로 사용",
                    ["ExpectedCountMax"] = "최대 블롭 개수 (Range 모드에서만 사용). 블롭 수가 ExpectedCount ~ ExpectedCountMax 범위 내에 있으면 합격.",
                    ["CountUpperTol"] = "개수 상한 공차 (Tolerance 모드에서만 사용). 허용 상한 = ExpectedCount + CountUpperTol.\n• 기준 5, +2 → 상한 7",
                    ["CountLowerTol"] = "개수 하한 공차 (Tolerance 모드에서만 사용). 허용 하한 = ExpectedCount − CountLowerTol.\n• 기준 5, 2 → 하한 3 (음수로 입력해도 크기로 해석)",

                    // Display
                    ["DrawContours"] = "블롭 외곽선(컨투어) 그리기. 각 블롭이 다른 색상으로 표시됩니다.",
                    ["DrawBoundingBox"] = "바운딩 박스(외접 사각형) 그리기. 청록색 사각형으로 표시됩니다.",
                    ["DrawCenterPoint"] = "블롭 중심점 표시. 빨간색 십자 마커로 표시됩니다.",
                    ["DrawLabels"] = "블롭 번호 라벨 표시. 중심점 옆에 #0, #1, #2... 형태로 표시됩니다."
                }
            },

            // Measurement
            ["CaliperTool"] = new ToolHelp
            {
                Name = "Caliper (캘리퍼)",
                Description = "지정된 경로를 따라 엣지를 검출하고 거리를 측정합니다.",
                Usage = "폭 측정, 엣지 간 거리 측정, 위치 검출에 사용됩니다.",
                CognexEquivalent = "CogCaliperTool",
                Parameters = new Dictionary<string, string>
                {
                    ["StartPoint"] = "검색 시작점 좌표.",
                    ["EndPoint"] = "검색 끝점 좌표.",
                    ["SearchWidth"] = "프로파일 투영 폭 (픽셀). 검색 라인에 수직인 방향의 폭으로, 이 범위 내 픽셀을 평균하여 프로파일을 생성합니다.\n• 클수록 노이즈에 강하지만 미세 엣지를 놓칠 수 있음\n• 작을수록 정밀하지만 노이즈에 민감",
                    ["SearchAxis"] = "탐색 방향 축 설정. ROI의 Width/Height 비율이 변해도 탐색 방향이 고정됩니다.\n• AlongWidth: ROI의 Width 축 방향으로 탐색\n• AlongHeight: ROI의 Height 축 방향으로 탐색\n\n화살표 방향이 실제 탐색 방향을 나타냅니다.",
                    ["Polarity"] = "검출할 엣지의 극성 (탐색 방향 기준):\n• DarkToLight: 탐색 방향을 따라 어두움→밝음으로 변하는 엣지\n• LightToDark: 탐색 방향을 따라 밝음→어두움으로 변하는 엣지\n• Any: 양방향 모두 검출",
                    ["EdgeThreshold"] = "엣지 검출 임계값 (그래디언트 크기). 높을수록 강한 엣지만 검출됩니다.\n• 낮은 값 (5~20): 약한 엣지도 검출 (노이즈 주의)\n• 중간 값 (30~60): 일반적인 사용\n• 높은 값 (70~100): 매우 강한 엣지만 검출",
                    ["FilterHalfWidth"] = "미분 필터의 반폭. 필터 커널 크기 = 2×반폭+1.\n• 작을수록 (1~2): 날카로운 엣지에 민감, 노이즈에 약함\n• 클수록 (4~10): 넓은 영역 평균, 노이즈에 강함\n\nGaussian Filter 사용 시 가우시안 커널 크기도 이 값으로 결정됩니다.",
                    ["Mode"] = "캘리퍼 동작 모드:\n• SingleEdge: 단일 엣지 검출 — 1개의 엣지 위치 반환\n• EdgePair: 엣지 쌍 검출 — 반대 극성의 두 엣지 사이 폭(Width) 측정",
                    ["MaxEdges"] = "최대 검출 엣지 수. 이 수를 초과하는 엣지 후보는 Score 순으로 잘립니다.\n• EdgePair 모드에서는 쌍 조합의 기반이 되므로 충분히 크게 설정",
                    ["ScorerMode"] = "엣지 점수 산정 모드. 여러 엣지 후보 중 최적을 선정하는 가중치 프리셋:\n• MaxContrast: 대비(밝기 차이)가 가장 큰 엣지 우선\n• Closest: 검색 라인 중앙에 가장 가까운 엣지 우선\n• BestOverall: 대비 + 위치 + 극성 종합 평가\n• Custom: 가중치를 수동 설정",
                    ["SelectionMode"] = "최종 엣지 선택 방식:\n• Best: Score가 가장 높은 엣지 선택\n• First: 검색 시작점에서 가장 가까운 엣지 선택\n• Last: 검색 시작점에서 가장 먼 엣지 선택\n\nFirst/Last는 밀집된 패턴에서 특정 위치의 엣지만 선택할 때 유용합니다.",
                    ["ExpectedWidth"] = "예상 폭 (EdgePair 모드에서 사용, 픽셀). 엣지 쌍 사이 거리가 이 값에 가까운 쌍이 우선 선택됩니다. Web 파라미터에 연결하면 기대값을 Web 에서 관리할 수 있습니다.",
                    ["WidthTolerance"] = "예상 폭 허용 오차 (±픽셀, EdgePair 모드). 엣지 쌍 사이 거리가 예상 폭 ± 이 값 안인 쌍만 채택합니다 — 밖이면 \"Edge Pair를 찾을 수 없습니다\" 로 실패합니다.",
                    ["ProjectionMode"] = "프로파일 투영 방식:\n• Uniform: 균일 평균 — 검색 폭 내 모든 픽셀을 동일 가중치로 평균\n• Gaussian: 가우시안 가중 평균 — 중심선에 가까운 픽셀에 높은 가중치\n\nGaussian 모드는 엣지 양 끝단의 노이즈 영향을 줄여줍니다.",
                    ["UseGaussianFilter"] = "가우시안 1D 필터 사용 여부.\n• 활성화: 가우시안 평활화 + 가우시안 미분 커널 적용 (정밀도 향상)\n• 비활성화: 기존 이동 평균 미분 필터 사용 (빠름)\n\n고정밀 측정에는 활성화를 권장합니다.",
                    ["GaussianSigma"] = "가우시안 필터의 표준편차 (σ). Gaussian Filter 활성화 시 사용됩니다.\n• 작을수록 (0.3~1.0): 날카로운 엣지에 민감\n• 클수록 (2.0~5.0): 넓은 범위 평활화, 노이즈에 강함\n• 권장: 1.0~2.0",
                    ["UseNormalizedContrast"] = "정규화된 대비 스코어링 사용 여부.\n• 활성화: 그래디언트를 국부 평균 밝기로 나누어 정규화 — 조명 불균일 환경에 효과적\n• 비활성화: 절대 그래디언트 값으로 스코어링",
                    ["SubPixelMethod"] = "서브픽셀 보간 방법:\n• Parabolic: 3점 포물선 보간 (기본, 빠름)\n• Gaussian: 3점 가우시안 피팅 (대칭 피크에 정확)\n• Quartic5Point: 5점 다항식 피팅 (고정밀, 약간 느림)\n\n고정밀 측정에는 Gaussian 또는 Quartic5Point를 권장합니다."
                }
            },

            ["LineFitTool"] = new ToolHelp
            {
                Name = "Line Fit (라인 피팅)",
                Description = "여러 점에서 엣지를 검출하고 직선을 피팅합니다.",
                Usage = "직선 엣지의 위치/각도 측정, 정렬 검사에 사용됩니다.",
                CognexEquivalent = "CogFindLineTool",
                Parameters = new Dictionary<string, string>
                {
                    ["NumCalipers"] = "사용할 캘리퍼 수. 기준선을 따라 균등 배치됩니다.\n• 많을수록 정확하지만 처리 시간 증가\n• 권장: 5~20",
                    ["SearchLength"] = "각 캘리퍼의 검색 길이 (기준선에 수직 방향). 엣지를 찾기 위해 탐색하는 거리입니다.\n• 짧으면 빠르지만 엣지가 범위 밖일 수 있음\n• 길면 넓은 범위 탐색 가능",
                    ["SearchWidth"] = "각 캘리퍼의 프로파일 투영 폭 (기준선 방향). 이 범위 내 픽셀을 평균하여 노이즈를 줄입니다.",
                    ["Polarity"] = "검출할 엣지의 극성 (탐색 방향 기준):\n• DarkToLight: 어두움→밝음 방향 엣지\n• LightToDark: 밝음→어두움 방향 엣지\n• Any: 양방향 모두 검출",
                    ["EdgeThreshold"] = "엣지 검출 임계값. 그래디언트 크기가 이 값을 초과해야 엣지로 인정됩니다.",
                    ["FilterHalfWidth"] = "미분 필터의 반폭. 필터 커널 크기 = 2×반폭+1.\n• 작을수록: 날카로운 엣지에 민감\n• 클수록: 노이즈에 강함",
                    ["FitMethod"] = "라인 피팅 방법:\n• LeastSquares: 최소자승법 — 빠르지만 이상치에 민감\n• RANSAC: 이상치에 강건함 — 부분적으로 가려진 엣지에 효과적",
                    ["RansacThreshold"] = "RANSAC 이상치 판정 거리 (픽셀). 피팅 라인으로부터 이 거리 이상 떨어진 점은 이상치로 처리됩니다.",
                    ["MinFoundCalipers"] = "최소 검출 캘리퍼 수. 유효 엣지가 이보다 적으면 피팅 실패로 판정됩니다.",
                    ["SearchAxis"] = "엣지를 훑는 방향. ROI 화살표가 가리키는 쪽이 곧 이 방향이고, 캘리퍼들은 그와 수직으로 늘어섭니다.\n• AlongWidth: ROI 가로 방향으로 훑음 (기준선은 세로)\n• AlongHeight: 세로 방향으로 훑음 (기준선은 가로)\n• LongerSide: 긴 변을 기준선으로 삼는 구버전 동작 — 화살표와 어긋날 수 있어 새 설정에는 권장하지 않습니다.",
                    ["SelectionMode"] = "한 캘리퍼에서 엣지가 여러 개 잡힐 때 무엇을 쓸지 (대비가 최대의 50% 이상인 후보 중에서 고릅니다).\n• First: 탐색 시작점(화살표 꼬리)에 가장 가까운 엣지\n• Last: 가장 먼 엣지\n• Best: 대비가 가장 큰 엣지\n• ClosestToCenter: 검색선 중심에 가장 가까운 엣지 — 구버전 동작"
                }
            },

            ["CircleFitTool"] = new ToolHelp
            {
                Name = "Circle Fit (원 피팅)",
                Description = "원주 위의 여러 점에서 엣지를 검출하고 원을 피팅합니다.",
                Usage = "원형 객체의 중심/반지름 측정, 동심도 검사에 사용됩니다.",
                CognexEquivalent = "CogFindCircleTool",
                Parameters = new Dictionary<string, string>
                {
                    ["CenterPoint"] = "예상 원 중심 좌표.",
                    ["CenterPoint.X"] = "예상 원 중심의 X 좌표 (픽셀). ROI 설정 시 자동으로 동기화됩니다.",
                    ["CenterPoint.Y"] = "예상 원 중심의 Y 좌표 (픽셀). ROI 설정 시 자동으로 동기화됩니다.",
                    ["ExpectedRadius"] = "예상 원 반지름 (픽셀). 이 반지름을 기준으로 캘리퍼가 방사형으로 배치됩니다.\nROI 설정 시 자동으로 동기화됩니다.",
                    ["NumCalipers"] = "원주를 따라 배치할 캘리퍼 수.\n• 많을수록 정확하지만 처리 시간 증가\n• 권장: 8~36 (원 크기에 따라 조정)",
                    ["SearchLength"] = "각 캘리퍼의 검색 길이 (반경 방향). 예상 반지름을 중심으로 안쪽/바깥쪽으로 탐색하는 거리입니다.",
                    ["SearchWidth"] = "각 캘리퍼의 프로파일 투영 폭 (원주 접선 방향). 이 범위 내 픽셀을 평균하여 노이즈를 줄입니다.",
                    ["StartAngle"] = "검색 시작 각도 (도). 0°=오른쪽, 90°=아래쪽.\n전체 원: 0°, 부분 원호: 시작 위치 지정.",
                    ["EndAngle"] = "검색 끝 각도 (도). 0°=오른쪽, 90°=아래쪽.\n전체 원: 360°, 부분 원호: 끝 위치 지정.",
                    ["SearchDirection"] = "캘리퍼 탐색 방향:\n• InwardToOutward: 원 중심에서 바깥쪽으로 탐색\n• OutwardToInward: 바깥쪽에서 원 중심으로 탐색\n\n객체 안에서 바깥 엣지를 찾을 때는 InwardToOutward,\n바깥에서 안쪽 엣지를 찾을 때는 OutwardToInward를 사용합니다.",
                    ["Polarity"] = "검출할 엣지의 극성 (탐색 방향 기준):\n• DarkToLight: 어두움→밝음 방향 엣지\n• LightToDark: 밝음→어두움 방향 엣지\n• Any: 양방향 모두 검출",
                    ["EdgeThreshold"] = "엣지 검출 임계값. 그래디언트 크기가 이 값을 초과해야 엣지로 인정됩니다.",
                    ["FitMethod"] = "원 피팅 방법:\n• LeastSquares: 최소자승법 — 빠르고 일반적\n• RANSAC: 이상치에 강건함 — 부분적으로 가려진 원에 효과적"
                }
            },

            // 3D Analysis
            ["HeightSlicerTool"] = new ToolHelp
            {
                Name = "Height Slicer (높이 슬라이서)",
                Description = "3D 포인트 클라우드 데이터에서 지정된 높이 범위의 영역을 추출하여 2D 이미지로 변환합니다.",
                Usage = "3D 검사에서 특정 높이 범위의 객체만 분리할 때 사용됩니다. 높이 기반 결함 검출, 볼륨 측정의 전처리 단계로 활용됩니다.",
                CognexEquivalent = "CogIPOneImageTool (3D Height Slice)",
                Parameters = new Dictionary<string, string>
                {
                    ["MinZ"] = "최소 높이값 (mm). 이 높이 이하의 포인트는 제외됩니다.\n• 배경(바닥면)을 제거할 때 사용\n• 기준면 높이보다 약간 높게 설정",
                    ["MaxZ"] = "최대 높이값 (mm). 이 높이 이상의 포인트는 제외됩니다.\n• 관심 영역의 상한 설정\n• MinZ~MaxZ 범위의 포인트만 결과에 포함"
                }
            },

            // Judgment
            ["ResultTool"] = new ToolHelp
            {
                Name = "Result (결과 판정)",
                Description = "연결된 도구들의 결과를 종합하여 최종 OK/NG 판정을 수행합니다.",
                Usage = "검사 파이프라인의 마지막 단계에서 사용됩니다. 여러 도구의 성공/실패 결과를 논리 연산으로 결합하여 최종 판정을 내립니다.\n\n[PLC/IO 출력 위치 안내]\n• 최종 OK/NG 를 PLC·IO 보드로 내보내는 설정은 이 도구가 아니라 VMS의 시퀀스 에디터에서 합니다 — Branch(AllInspectionsOk) → OutputAction 노드가 BUSY→결과 비트→COMPLETE→클리어 핸드셰이크와 함께 출력합니다 (기본 시퀀스에 포함).\n• 이 도구의 PLC Output 섹션은 PassCount 등 통계 값을 보조로 전송할 때 사용합니다.",
                CognexEquivalent = "CogResultAnalysisTool",
                Parameters = new Dictionary<string, string>
                {
                    ["JudgmentMode"] = "판정 모드:\n• AllPass: 연결된 모든 도구가 성공해야 OK (AND 논리)\n• AnyPass: 연결된 도구 중 하나라도 성공하면 OK (OR 논리)",
                    ["PlcMappings"] = "PLC Output — 통계 키(PassCount/FailCount/TotalCount)를 PLC 주소로 전송합니다.\n최종 OK/NG(Success) 출력은 시퀀스 에디터의 Branch → OutputAction 에서 설정하세요 (핸드셰이크 포함)."
                }
            },

            // Identification
            ["OCRTool"] = new ToolHelp
            {
                Name = "OCR (문자 인식)",
                Description = "듀얼 엔진 OCR 문자 인식 도구입니다.\nTesseract 5 LSTM 또는 PP-OCRv4 ONNX 엔진을 선택할 수 있습니다.\n유통기한, 시리얼 번호, 로트 번호 등 산업용 문자를 인식합니다.\n폰트 학습 없이 범용적으로 영어, 한국어, 일본어, 중국어를 인식할 수 있습니다.",
                Usage = "PCB 마킹 판독, 부품 라벨 검사, 유통기한 확인, 시리얼 번호 검증에 사용됩니다.\n• ROI를 문자 영역에 맞게 설정하면 인식 속도와 정확도가 향상됩니다.\n• 기울어진 문자는 RectangleAffine ROI로 WarpAffine 정규화를 적용하세요.\n• tessdata 폴더에 언어별 .traineddata 파일이 필요합니다.",
                CognexEquivalent = "CogOCRMaxTool, CogOCRMaxFontTool",
                Parameters = new Dictionary<string, string>
                {
                    // Engine
                    ["OcrEngine"] = "OCR 엔진 선택:\n• Tesseract: Tesseract 5 LSTM 기반 (tessdata 필요, 세밀한 전처리/PSM 제어)\n• PPOcrOnnx: PP-OCRv4 ONNX Runtime 기반 (모델 자동 다운로드, 자체 전처리, 산업용 우수)\n\n──────────────────\n엔진별 강약 (산업 라벨 기준)\n──────────────────\n\n[PPOcrOnnx 권장 — 대부분의 산업 케이스]\n• DB Detection 모델이 텍스트 영역을 먼저 자동으로 찾고 → CRNN 인식 → 노이즈/배경 면역\n• PP-OCRv4는 SynthText, ICDAR, MTWI 등 대규모 산업/다국어 데이터셋으로 학습\n• 회전, 원근, 저대비, 이질 폰트(스텐실, 도트 매트릭스, 임프린트)에 강건\n• 흰배경/검은배경 자동 처리 (Invert 불필요)\n• 자체 전처리 수행 — Auto Preprocess/Invert/Denoise/Target Height 설정 무시\n• Char Whitelist + Output Format으로 산업용 검증 완성\n\n[Tesseract — 제한적 사용]\n• 학습 분포: 주로 문서 스캔 (책, 신문, 폼). 산업 폰트는 학습 분포 밖\n• Detection 단계 없음 — 입력 전체를 텍스트로 가정. ROI에 테두리/잡음 섞이면 line finder 실패\n• 검은 글자 + 흰 배경 + 30~40px 이상 글자 높이가 사실상 전제\n• Otsu 이진화가 ideal ratio(20%)에 못 맞추는 백/흑 반전 라벨에 약함\n• 유리한 케이스: 깨끗한 영문 문서 스캔, Times/Arial/Courier 단순 폰트, 단일 단어 (PSM=SingleWord) + 매우 tight한 ROI\n• 한글/일본어 일부 케이스에서 PP-OCR 사전 부족 시 대안\n\n[더 강력한 검증이 필요할 때]\n• OCV (Optical Character Verification) 도구 — 학습된 폰트 라이브러리로 문자 단위 NCC 매칭. 정해진 폰트의 PASS/FAIL 검증에 최적.",

                    // Detection
                    ["Language"] = "OCR 인식 언어:\n• English: 영어 (eng)\n• Korean: 한국어 (kor)\n• Japanese: 일본어 (jpn)\n• ChineseSimplified: 중국어 간체 (chi_sim)\n• EnglishKorean: 영어+한국어 동시 인식 (eng+kor)",
                    ["PageSegMode"] = "페이지 분할 모드 (텍스트 레이아웃 해석 방법):\n• Auto: 자동 감지\n• SingleBlock: 단일 텍스트 블록 (기본 문서)\n• SingleLine: 단일 라인 (시리얼 번호 등)\n• SingleWord: 단일 단어\n• SingleChar: 단일 문자\n• VerticalBlock: 세로 텍스트",
                    ["EngineMode"] = "OCR 엔진 모드:\n• LstmOnly: LSTM 신경망만 사용 (기본, 정확도 우선)\n• Combined: Legacy + LSTM 결합 (호환성)\n• LegacyOnly: 기존 Tesseract 엔진 (속도 우선)",
                    ["CharacterWhitelist"] = "인식 허용 문자 제한. 빈 문자열이면 모든 문자를 인식합니다.\nTesseract와 PP-OCR 모두 지원.\n\n예시:\n• \"0123456789\": 숫자만 인식\n• \"0123456789ABCDEF\": 16진수 문자만\n• \"0123456789-/\": 날짜 형식 (2024-01/15)\n• 공백이 들어가는 문자열(예: LOT 261013)은 공백도 넣습니다 — 빠지면 공백 없이 붙여 나옵니다\n\n주요 효과:\n• '/' ↔ '7', 'O' ↔ '0', 'l' ↔ '1' 같은 시각적 혼동 차단\n• 산업용 시리얼/LOT/날짜에 strongly 추천",
                    ["ConfidenceThreshold"] = "최소 신뢰도 임계값 (0~100%).\n이 값 미만의 인식 결과는 무시됩니다.\n• 기본값: 40%\n• 높일수록 오인식 감소, 미인식 증가",

                    // Preprocessing
                    ["AutoPreprocess"] = "자동 전처리 활성화.\n• CLAHE 대비 향상 → Otsu 이진화 → 모폴로지 노이즈 제거\n• 비활성화: 원본 그레이스케일 이미지 그대로 OCR 수행\n• 이미 전처리된 이미지를 입력받는 경우 비활성화하세요.",
                    ["InvertImage"] = "이미지 반전.\nTesseract는 흰 배경에 검은 글씨를 선호합니다.\n• 검은 배경에 흰 글씨인 경우 활성화하세요.\n• 레이저 마킹(밝은 각인)에 유용합니다.",
                    ["TargetTextHeight"] = "목표 문자 높이(px). 이미지의 문자가 이 높이보다 작으면 자동으로 확대합니다.\nTesseract는 30~40px 이상의 문자 높이에서 최적 성능을 발휘합니다.\n• 기본값: 40\n• 0: 스케일업 비활성화\n• 최대 4배까지 확대",
                    ["DenoiseLevel"] = "노이즈 제거 강도. 이진화 전에 GaussianBlur를 적용하여 픽셀 노이즈를 제거합니다.\n문자 외곽선이 부드러워져 인식률이 향상됩니다.\n• 0: 없음\n• 1: 약 (3x3 커널, 기본값)\n• 2: 중 (5x5 커널)\n• 3: 강 (7x7 커널)\n\n강한 노이즈 제거는 얇은 문자를 훼손할 수 있으므로 주의하세요.",
                    ["DotMatrixMode"] = "도트 매트릭스 모드. 도트 프린트로 인쇄된 끊어진 문자를 연결합니다.\n• 활성화: 팽창(Dilation)으로 인접 도트를 연결 → 오프닝으로 잔여 노이즈 제거\n• 유통기한 도트 마킹, 잉크젯 인쇄 등에 효과적입니다.\n• 일반 인쇄 문자에는 비활성화하세요 (문자가 두꺼워져 인식률 저하 가능).",

                    // Output Format
                    ["FormatPreset"] = "결과 형식 프리셋. 산업 라벨에서 자주 쓰는 날짜/시간/LOT 패턴을 자동 적용해 모델 오인식 (예: '/' → '7')을 위치 기반으로 강제 보정합니다.\n\n토큰 규칙:\n• D/M/Y/H/S/f = 숫자 자리 (해당 자리가 숫자가 아니면 매칭 실패)\n• L = 영문자, A = 영숫자, ? = 임의\n• 그 외 모든 char (/, -, :, ., 공백 등) = 리터럴. OCR이 무엇을 봤든 그 자리에 강제 치환\n\n예: DD/MM/YYYY 프리셋 + OCR 결과 '31703/2099' → 위치 2의 '7'이 '/'로 강제 치환 → '31/03/2099'.\n\n매칭 실패 시 원본 텍스트 그대로 반환 (RawText 키에도 노출). 자유 텍스트는 'None' 선택 또는 'Custom' + 빈 입력.",
                    ["CustomOutputFormat"] = "Custom 선택 시 직접 입력하는 패턴 목록 (한 줄에 하나).\n여러 패턴이 있으면 길이 긴 순으로 시도되어 첫 매칭 성공 패턴이 채택됩니다.\n\n예시:\nDD/MM/YYYY HH:MM:SS.fff\nDD/MM/YYYY HH:MM:SS\nDD/MM/YYYY HH:MM\nDD/MM/YYYY",

                    // Verification
                    ["EnableVerification"] = "텍스트 검증 활성화. 인식된 텍스트를 ExpectedText와 비교하여 PASS/FAIL 판정합니다.\n비활성화 시 문자가 인식되고 신뢰도가 충분하면 항상 Success입니다.",
                    ["ExpectedText"] = "기대 텍스트. 인식 결과와 비교할 문자열입니다.\n• UseRegexMatch 비활성화: 대소문자 무시 정확히 일치\n• UseRegexMatch 활성화: 정규식 패턴 매칭\n\n예시: \"LOT-12345\", \"^SN\\d{8}$\"",
                    ["UseRegexMatch"] = "정규식 매칭 사용 여부.\n• 비활성화: 인식 텍스트 == ExpectedText (대소문자 무시)\n• 활성화: Regex.IsMatch(인식 텍스트, ExpectedText)\n\n예시: ^\\d{4}[-/]\\d{2}[-/]\\d{2}$ → 날짜 형식 검증",

                    // Display
                    ["DrawOverlay"] = "인식 결과 오버레이 표시. 단어별 바운딩 박스와 신뢰도를 이미지 위에 그립니다.\n• 녹색: 인식 성공 (PASS)\n• 빨간색: 인식 실패 (FAIL)",

                    // Advanced
                    ["TessdataPath"] = "tessdata 폴더 경로. 비어있으면 실행 파일 기준 ./tessdata/ 를 자동 탐색합니다.\n\ntessdata 파일 다운로드:\n• LSTM (권장): github.com/tesseract-ocr/tessdata_best\n• Fast: github.com/tesseract-ocr/tessdata_fast",

                    // PP-OCR ONNX
                    ["MaxSideLen"] = "PP-OCR ONNX 엔진의 입력 이미지 최대 변 길이 (320~4096 픽셀).\n이미지의 긴 변이 이 값을 초과하면 비율을 유지하며 축소합니다.\n작은 이미지는 이 값까지 확대됩니다.\n• 960 (기본): 일반적인 텍스트 인식에 적합\n• 1600~2000: 신문, 조밀한 표 등 작은 글씨가 많은 이미지에 권장\n• 높을수록 정확하지만 처리 시간과 메모리 사용량 증가",
                    ["RecognizeWholeRoi"] = "글자 검출 없이 ROI 전체를 한 줄로 읽습니다 (PP-OCR ONNX 전용, 기본 꺼짐).\n위치가 고정된 S/N · Lot 처럼 ROI 하나가 글자 한 줄일 때 켭니다.\n• 먼저 글자 줄에 ROI 를 그린 뒤에 켭니다 — ROI 가 없으면 영상 전체를 한 줄로 읽어 엉뚱한 글자가 나옵니다(결과에 OcrWarning)\n• ROI 는 글자 줄을 감싸게 그리고, 여러 줄이면 줄마다 도구를 둡니다\n• 글자가 기울어 있으면 회전 ROI 로 줄과 나란하게 맞춥니다\n• MLOps 에서 학습한 모델은 라벨링 상자를 잘라 배웠으므로, 라벨링 때와 비슷한 여백으로 ROI 를 그리면 가장 잘 읽습니다\n• 검출 단계가 없어 대비가 낮은 타각에서도 글자를 놓치지 않고 더 빠릅니다. Max Side Length 는 쓰지 않습니다",
                    ["CustomDetModelPath"] = "커스텀 Detection 모델 파일 경로 (.onnx).\nFine-tuning된 텍스트 검출 모델을 사용하려면 ONNX 파일의 전체 경로를 입력하세요.\n비어있으면 기본 PP-OCRv4 Detection 모델을 사용합니다.\n\n예: C:\\Models\\custom_det.onnx",
                    ["CustomRecModelPath"] = "커스텀 Recognition 모델 파일 경로 (.onnx) 또는 레지스트리 참조(model://).\nMLOps 에서 학습한 인식 모델을 지정합니다 — 문자 사전이 모델 안에 들어 있어 Dict 칸은 비워 둡니다.\n비어있으면 기본 PP-OCRv4 Recognition 모델을 사용합니다.\n지정한 파일이 없거나 참조를 아직 받지 못했으면 기본 모델로 대신하지 않고 실패합니다.\n\n예: C:\\Models\\custom_rec.onnx, model://{모델 id}@production",
                    ["CustomDictPath"] = "커스텀 딕셔너리 파일 경로 (.txt).\nFine-tuning 시 사용한 문자 사전 파일을 지정합니다.\n한 줄에 하나의 문자가 기록된 텍스트 파일이어야 합니다.\n비어있으면 기본 ppocr_keys_v1.txt를 사용합니다.\n인식 모델에 사전이 들어 있으면(MLOps 학습 모델) 이 칸보다 모델의 사전을 씁니다 — 모델과 다른 사전은 글자를 한 칸씩 밀어 읽습니다."
                }
            },

            // Geometry
            ["GeometryTool"] = new ToolHelp
            {
                Name = "Geometry (기하 연산)",
                Description = "연결된 도구들에서 추출한 기하 요소(점, 직선, 원) 사이의 관계를 계산합니다.\nCaliper, LineFit, CircleFit 등의 결과를 입력으로 받아 거리, 각도, 교차점 등 고차원 치수를 도출합니다.",
                Usage = "Measurement 도구들의 결과를 조합하여 정밀 치수를 측정할 때 사용합니다.\n• Result 연결 타입으로 소스 도구를 연결하세요.\n• 2개 이상의 기하 요소가 연결되어야 연산이 가능합니다.\n• CaliperTool → Point, LineFitTool → Line, CircleFitTool → Circle로 자동 변환됩니다.",
                CognexEquivalent = "CogDistancePointLineTool, CogIntersectLineLineTool, CogAngleLineLineTool",
                Parameters = new Dictionary<string, string>
                {
                    ["Operation"] = "기하 연산 종류:\n• PointPointDistance: 두 점 사이의 유클리드 거리\n• PointLineDistance: 점에서 직선까지의 수직 거리 (수선의 발 좌표도 출력)\n• LineLineDistance: 두 직선 사이의 수직 거리 (폭/갭 측정, 평행도 검사에 활용)\n• LineLineAngle: 두 직선 사이의 각도 (0°~90° 및 부호 있는 각도)\n• LineLineIntersection: 두 직선의 교차점 좌표\n• LineCircleIntersection: 직선과 원의 교차점 (접선인 경우 1개, 관통 시 2개)\n• CircleCircleDistance: 두 원의 중심 간 거리 및 엣지 간 거리",
                    ["EnableJudgment"] = "측정값을 기준값 ± 공차와 비교해 합격/불합격을 판정합니다.\n\n• 판정 결과는 이 도구의 성공/실패(Success)에 반영되어, Result 도구를 연결하면 최종 OK/NG 로 집계됩니다.\n• 결과 이미지 좌상단에 OK(초록)/NG(빨강) 배지가 표시됩니다.\n• 끄면 기존처럼 측정만 하고 항상 성공으로 처리합니다.\n\n판정 대상: 거리 연산 = Distance(CircleCircle 은 중심 간 거리), 각도 연산 = Angle(°). 교차점 연산은 판정 대상 값이 없어 경고만 표시됩니다.",
                    ["JudgmentUnit"] = "기준값과 공차를 해석할 단위입니다.\n\n• Mm: 실제 길이(mm)로 판정 — 캘리브레이션 또는 스텝의 Resolution(mm/px) 설정이 필요합니다. 변환할 수 없으면 픽셀 값으로 잘못 판정하는 대신 명확히 실패 처리됩니다.\n• Px: 픽셀 값 그대로 판정 — 캘리브레이션 없이 쓸 수 있지만, 카메라 거리·배율이 바뀌면 기준값도 다시 잡아야 합니다.\n\n각도 연산(LineLineAngle)은 이 설정과 무관하게 항상 도(°)로 판정합니다.",
                    ["ExpectedValue"] = "판정 기준값(공칭 치수)입니다. 단위는 Unit 설정을 따릅니다 (거리 = mm 또는 px, 각도 = °).\n\n예: 두 엣지 간 거리가 도면상 100mm 라면 100 을 입력합니다. 합격 범위는 [기준값 − Tolerance(−)] ~ [기준값 + Tolerance(+)] 입니다.",
                    ["ToleranceMinus"] = "하한 공차 — 측정값이 [기준값 − 이 값] 이상이어야 합격입니다.\n\n예: 기준 100, Tolerance(−) 0.5 → 99.5 미만이면 NG. 도면의 비대칭 공차(예: 100 +0.2/−0.5)를 그대로 넣을 수 있습니다.",
                    ["TolerancePlus"] = "상한 공차 — 측정값이 [기준값 + 이 값] 이하여야 합격입니다.\n\n예: 기준 100, Tolerance(+) 0.5 → 100.5 초과면 NG. 도면의 비대칭 공차(예: 100 +0.2/−0.5)를 그대로 넣을 수 있습니다."
                }
            },

            // Deep Learning
            ["DetectionTool"] = new ToolHelp
            {
                Name = "Detection (객체 검출)",
                Description = "ONNX 기반 객체 검출 도구입니다.\nMLOps 에서 학습한 D-FINE(기본) 또는 YOLOv8/v11 ONNX 모델을 로드하여 이미지에서 객체의 위치와 클래스를 검출합니다. 모델 종류는 파일에서 자동 판별됩니다.",
                Usage = "부품 유무 검사, 다종 객체 검출, 결함 검출에 사용됩니다.\n• MLOps 웹에서 데이터셋을 라벨링 · 학습한 모델을 [레지스트리…] 로 고르거나, best.onnx 파일을 지정합니다 (D-FINE 기본).\n• Class Names 는 모델 메타데이터에서 자동으로 채워지며, 없으면 학습 시 사용한 클래스 이름을 콤마로 구분하여 입력하세요.",
                CognexEquivalent = "Cognex ViDi Blue Locate",
                Parameters = new Dictionary<string, string>
                {
                    ["ModelPath"] = "검출 ONNX 모델 파일 경로 (.onnx) 또는 레지스트리 참조(model://).\nMLOps 에서 학습한 모델을 지정합니다.\n• D-FINE / YOLOv8·v11 규약 자동 판별",
                    ["InputSize"] = "모델 입력 이미지 크기 (픽셀).\n학습 시 설정한 imgsz와 동일하게 설정하세요.\n• D-FINE / YOLOv8 기본: 640",
                    ["ConfidenceThreshold"] = "검출 신뢰도 임계값 (0~1). 이 값 이상의 신뢰도를 가진 객체만 검출됩니다.\n• 낮은 값 (0.25): 많은 객체 검출, 오검출 증가\n• 높은 값 (0.7): 확실한 객체만 검출",
                    ["IouThreshold"] = "NMS IoU 임계값 (0~1). 겹치는 검출 박스를 제거하는 기준입니다.\n• 낮은 값 (0.3): 강한 중복 제거\n• 높은 값 (0.7): 약한 중복 제거 (밀집 객체에 적합)",
                    ["ClassNamesText"] = "클래스 이름 목록 (콤마 구분).\n학습 시 사용한 클래스 순서대로 입력합니다.\n예: good,defect,crack",
                    ["NgClassesText"] =
                        "**하나라도 검출되면 NG** 로 볼 클래스를 고릅니다 (여러 개 가능 — 예: scratch, crack).\n\n" +
                        "• 지정하면: 고른 클래스가 한 건도 검출되지 않으면 OK, 한 건이라도 검출되면 NG 입니다. 아무것도 검출되지 않아도 OK 입니다. " +
                        "화면에는 NG 클래스 박스가 빨강, 나머지가 초록으로 그려집니다.\n" +
                        "• 비워 두면: 무엇이든 하나 이상 검출되면 OK, 하나도 없으면 NG 입니다 — 부품 유무 검사용입니다. " +
                        "결함 클래스를 검출해도 OK 가 되므로, 결함을 찾는 검사라면 반드시 지정하세요.\n\n" +
                        "결과 값 NgCount 에 NG 클래스 검출 수가 들어갑니다. " +
                        "모델을 바꿔 고른 클래스가 Class Names 에 없어지면 도구가 실행되지 않고 다시 고르라고 알립니다.",
                    ["DrawOverlay"] = "검출 결과 오버레이 표시. 바운딩 박스, 클래스 이름, 신뢰도를 이미지 위에 그립니다.",

                    // ── 클래스별 임계값 ──
                    ["UsePerClassThresholds"] =
                        "클래스마다 다른 신뢰도 임계값을 씁니다. 켜면 클래스 목록이 나타나 각각 값을 정할 수 있습니다.\n\n" +
                        "잘 잡히는 결함과 잘 안 잡히는 결함이 섞여 있을 때 씁니다 — 예를 들어 크랙은 0.3 으로 " +
                        "느슨하게, 스크래치는 0.6 으로 엄격하게. 끄면 위의 공통 임계값 하나를 모든 클래스에 씁니다.",

                    // ── CLAHE (추론 전 대비 보정) ──
                    ["UseClahe"] =
                        "추론 전에 **국소 대비를 끌어올립니다**. 조명이 고르지 않아 어두운 쪽 결함이 묻히는 현장에서 검출률이 올라갑니다.\n\n" +
                        "이미지 전체를 밝히는 것이 아니라 구역별로 대비를 조절하므로, 밝은 곳은 타지 않고 어두운 곳만 살아납니다.\n" +
                        "조명이 이미 균일하면 켤 필요가 없습니다 — 노이즈만 늘어납니다.",
                    ["ClaheClipLimit"] =
                        "대비를 얼마나 세게 올릴지입니다. **값을 올리면 대비와 함께 노이즈도 증폭**됩니다.\n\n" +
                        "• 2.0 (기본) — 대부분의 경우\n" +
                        "• 3~4 — 많이 어두운 이미지\n" +
                        "• 6 이상 — 거친 표면에서는 노이즈가 결함처럼 보일 수 있습니다",
                    ["ClaheTileGridSize"] =
                        "이미지를 몇 × 몇 구역으로 나눠 각각 대비를 조절할지입니다 (8 이면 8×8).\n\n" +
                        "• 작게 (4) — 넓은 범위로 부드럽게\n" +
                        "• 8 (기본) — 일반적인 출발점\n" +
                        "• 크게 (16) — 좁은 범위까지 살리지만 구역 경계가 드러날 수 있습니다",

                    // ── SAHI (타일 분할 추론) ──
                    ["UseSahi"] =
                        "큰 이미지를 **여러 조각으로 잘라 각각 추론**한 뒤 결과를 합칩니다.\n\n" +
                        "고해상도 이미지에서 아주 작은 결함을 찾을 때 씁니다. 모델은 입력을 정해진 크기로 줄여서 보는데, " +
                        "그 과정에서 작은 결함이 사라지기 때문입니다. 조각마다 원본 해상도로 보므로 작은 것도 살아남습니다.\n\n" +
                        "**대신 조각 수만큼 느려집니다** — 검사 택트에 여유가 있는지 먼저 확인하세요.",
                    ["SahiTileSize"] =
                        "잘라낼 조각 한 변의 크기(px)입니다. **모델 입력 크기의 1~2배**를 권합니다(입력이 640 이면 640~1280).\n\n" +
                        "작게 하면 작은 결함에 유리하지만 조각 수가 늘어 느려지고, 크게 하면 빠르지만 축소 효과가 커집니다.",
                    ["SahiOverlapRatio"] =
                        "조각끼리 겹치는 비율입니다 (0.2 = 20% 겹침).\n\n" +
                        "**경계에 걸친 결함이 잘려 사라지는 것을 막습니다.** 결함 크기가 조각의 20% 를 넘는다면 " +
                        "겹침을 더 늘리세요. 겹침이 클수록 조각 수가 늘어 느려집니다 (0~0.5 범위).",

                    // ── Dot 분석 (박스 내부 점 군락) ──
                    ["UseDotAnalysis"] =
                        "검출된 박스 **안쪽의 점(dot) 군락**을 한 번 더 분석합니다. 점의 개수 · 배치 · 정렬 각도를 잽니다.\n\n" +
                        "인쇄 도트, 타공 패턴, 납땜 볼처럼 \"박스 안에 점이 몇 개 어떻게 박혔는지\" 가 판정 기준인 경우에 씁니다.\n" +
                        "끄면 박스 위치와 클래스만 나옵니다.",
                    ["MinDotArea"] =
                        "이 넓이(px²)보다 작은 덩어리는 점으로 보지 않고 버립니다. **노이즈를 거르는 하한**입니다.\n\n" +
                        "화면에서 점 하나의 면적을 재 보고 그보다 넉넉히 작게 잡으세요 (기본 10).",
                    ["MaxDotArea"] =
                        "이 넓이(px²)보다 큰 덩어리는 점으로 보지 않습니다. 배경 얼룩이나 붙어버린 점 덩어리를 거릅니다 (기본 500).\n\n" +
                        "점이 서로 붙어 하나로 잡히면 이 값을 넘겨 사라지므로, 검출 수가 모자라면 아래 " +
                        "**최소 점 간격**과 함께 살펴보세요.",
                    ["DotCircularityThreshold"] =
                        "얼마나 동그래야 점으로 볼지입니다 (0~1, 1이 완벽한 원). 기본 0.7.\n\n" +
                        "길쭉한 흠집이나 긁힘을 점으로 오인하지 않게 해 줍니다. 점이 타원으로 찍히는 각도라면 값을 낮추세요.",
                    ["MinDotDistance"] =
                        "이 거리(px)보다 가까운 점 두 개는 **하나로 합칩니다**.\n\n" +
                        "한 점이 두 개로 쪼개져 잡히는 경우를 막습니다. 실제 점 간격보다 작게 잡아야 합니다 — " +
                        "크게 잡으면 서로 다른 점이 합쳐져 개수가 모자라게 나옵니다 (기본 10).",
                    ["DotClaheClipLimit"] =
                        "점이 배경과 거의 같은 밝기여서 잘 안 보일 때, 박스 안쪽만 대비를 올립니다. 값이 클수록 세게 (기본 3.0).\n\n" +
                        "전처리 방식을 CLAHE 로 골랐을 때만 쓰입니다.",
                    ["DotMorphKernelSize"] =
                        "밝은(또는 어두운) 작은 점만 남기고 배경을 걷어내는 필터의 크기(px, 홀수)입니다.\n\n" +
                        "**점보다는 크고 주변 구조물보다는 작게** 잡아야 효과가 납니다 (기본 15). " +
                        "너무 작으면 점까지 지워지고, 너무 크면 배경이 남습니다. 전처리 방식을 Top-hat 계열로 골랐을 때만 쓰입니다.",
                    ["DotAdaptiveBlockSize"] =
                        "밝기 경계를 정할 때 주변 몇 px 를 보고 판단할지입니다 (홀수, 기본 25).\n\n" +
                        "• 크게 — 부드럽게 판단, 넓은 밝기 변화에 강함\n" +
                        "• 작게 — 민감하게 판단, 작은 점을 잘 잡지만 노이즈도 늘어남\n\n" +
                        "이진화 방식을 Adaptive 로 골랐을 때만 쓰입니다.",
                    ["DotAdaptiveC"] =
                        "주변 평균 밝기에서 이만큼 뺀 값을 경계로 씁니다. **값을 올리면 더 뚜렷한 것만 점으로 인정**합니다 (기본 5).\n\n" +
                        "배경 얼룩이 점으로 잡히면 올리고, 흐린 점이 안 잡히면 내립니다. " +
                        "이진화 방식을 Adaptive 로 골랐을 때만 쓰입니다."
                }
            },

            ["ClassifyTool"] = new ToolHelp
            {
                Name = "Classify (이미지 분류)",
                Description = "ONNX 기반 이미지 분류 도구입니다.\nResNet, MobileNet 등 분류 모델의 ONNX를 로드하여 이미지를 분류합니다.",
                Usage = "양품/불량 판정, 부품 종류 분류, 외관 등급 판정에 사용됩니다.\n• MLOps 웹에서 분류 데이터셋으로 학습한 ONNX 모델을 사용합니다.\n• Class Names에 학습 시 사용한 폴더명(클래스)을 콤마로 구분하여 입력하세요.\n• 양품/불량 판정에 쓸 때는 OK Classes 에서 양품 클래스를 고르세요.",
                CognexEquivalent = "Cognex ViDi Green Classify",
                Parameters = new Dictionary<string, string>
                {
                    ["ModelPath"] = "분류 ONNX 모델 파일 경로 (.onnx) 또는 레지스트리 참조(model://).\nMLOps 에서 학습한 모델을 지정합니다.",
                    ["InputWidth"] = "모델 입력 이미지 너비 (픽셀). 학습 시 imgsz와 동일하게 설정.\n• 기본값: 224",
                    ["InputHeight"] = "모델 입력 이미지 높이 (픽셀). 학습 시 imgsz와 동일하게 설정.\n• 기본값: 224",
                    ["ConfidenceThreshold"] = "분류 신뢰도 임계값 (0~1). 가장 확률이 높은 클래스의 신뢰도가 이 값보다 낮으면 NG 입니다.\n" +
                        "OK Classes 를 지정했으면, 그 클래스로 분류되고 신뢰도도 이 값 이상일 때만 OK 입니다.\n• 기본값: 0.5",
                    ["ClassNamesText"] = "클래스 이름 목록 (콤마 구분).\n학습 데이터의 폴더명 순서대로 입력합니다.\n예: good,scratch,dent",
                    ["OkClassesText"] =
                        "판정에서 **양품으로 볼 클래스**를 고릅니다 (여러 개 가능 — 예: good_front, good_back).\n\n" +
                        "• 지정하면: 고른 클래스로 분류되고 신뢰도가 Confidence Threshold 이상일 때만 OK. " +
                        "불량 클래스로 분류되면 신뢰도가 높아도 NG, 양품 클래스라도 신뢰도가 낮으면 NG 입니다.\n" +
                        "• 비워 두면: 신뢰도만으로 판정합니다 — 불량 클래스로 자신 있게 분류돼도 OK 가 되므로, 양품 · 불량을 가르는 검사라면 반드시 지정하세요.\n\n" +
                        "모델을 바꿔 고른 클래스가 Class Names 에 없어지면 도구가 실행되지 않고 다시 고르라고 알립니다.",
                    ["UseImageNetNormalization"] = "ImageNet 정규화 사용 여부.\n• 활성화 (기본): mean=[0.485,0.456,0.406], std=[0.229,0.224,0.225]\n• 비활성화: 0~1 단순 정규화\n\ntorchvision pretrained 모델은 활성화를 권장합니다.",
                    ["DrawOverlay"] = "분류 결과 오버레이 표시. 클래스 이름과 신뢰도를 이미지 위에 표시하고, PASS/FAIL에 따라 녹색/빨간색 테두리를 그립니다."
                }
            },

            ["AnomalyTool"] = new ToolHelp
            {
                Name = "Anomaly (이상 탐지)",
                Description = "ONNX 기반 이상 탐지 도구입니다.\nPatchCore, FastFlow, EfficientAD 등 anomalib 호환 모델을 로드하여 정상/이상 판정 및 히트맵을 생성합니다.",
                Usage = "학습 데이터에 정상 이미지만 사용하여 이상(결함)을 탐지합니다.\n• MLOps 웹에서 정상 이미지로 학습한 ONNX 모델을 사용합니다.\n• Anomaly Threshold를 조정하여 정상/이상 경계를 설정합니다.\n• 히트맵으로 이상 영역을 시각적으로 확인할 수 있습니다.",
                CognexEquivalent = "Cognex ViDi Red Analyze",
                Parameters = new Dictionary<string, string>
                {
                    ["ModelPath"] = "이상 탐지 ONNX 모델 파일 경로 (.onnx) 또는 레지스트리 참조(model://).\nMLOps 또는 anomalib 으로 학습한 모델을 지정합니다.",
                    ["InputSize"] = "모델 입력 이미지 크기 (픽셀). 학습 시 image_size와 동일하게 설정.\n• 기본값: 224",
                    ["AnomalyThreshold"] = "이상 판정 임계값 (0~1). Anomaly Score가 이 값 미만이면 정상, 이상이면 이상으로 판정합니다.\n• 낮은 값 (0.3): 엄격한 판정 (약간의 이상도 검출)\n• 높은 값 (0.7): 느슨한 판정 (확실한 이상만 검출)",
                    ["DrawOverlay"] = "판정 결과 오버레이 표시. NORMAL/ANOMALY 텍스트와 점수를 표시하고, 정상=녹색/이상=빨간색 테두리를 그립니다.",
                    ["ShowHeatmap"] = "이상 히트맵 표시. 모델이 anomaly_map을 출력하는 경우 Jet 컬러맵으로 이상 영역을 시각화합니다.",
                    ["HeatmapOpacity"] = "히트맵 투명도 (0~1). 원본 이미지 위에 히트맵을 알파 블렌딩하는 비율입니다.\n• 0: 히트맵 미표시\n• 0.4 (기본): 적당한 투명도\n• 1.0: 히트맵만 표시",
                    ["CalibrationSigma"] =
                        "정상 샘플 폴더로 임계값을 자동 계산할 때, **정상 점수 평균에서 표준편차 몇 배 위**를 " +
                        "임계값으로 삼을지입니다 (임계값 = 평균 + 이 값 × 표준편차).\n\n" +
                        "• 2 — 느슨함. 정상인데 이상으로 잡는 일(과검)이 줄지만 약한 결함을 놓칠 수 있습니다\n" +
                        "• 3 (기본) — 일반적인 출발점\n" +
                        "• 4~5 — 엄격함. 확실한 이상만 걸립니다\n\n" +
                        "[Calibrate Threshold] 를 누르면 계산된 값이 Anomaly Threshold 에 바로 들어갑니다. " +
                        "정상 샘플에 결함품이 섞여 있으면 임계값이 통째로 느슨해지니, 폴더 내용을 먼저 확인하세요.\n\n" +
                        "ROI 를 쓰면 정상 샘플도 같은 ROI 영역만 잘라 점수를 매깁니다 (검사와 같은 기준). " +
                        "그래서 폴더에는 검사 때와 같은 화각 · 크기로 찍은 원본 이미지를 넣으세요 — 미리 잘라 둔 이미지를 넣으면 ROI 가 맞지 않습니다."
                }
            },

            // Code Reading
            ["CodeReaderTool"] = new ToolHelp
            {
                Name = "Code Reader (코드 리더)",
                Description = "이미지에서 QR 코드, 1D 바코드, DataMatrix, PDF417 등 다양한 코드를 인식하고 디코딩합니다.\nZXing.Net 엔진 기반이며, 저대비 코드(레이저 마킹 등)에 대해 CLAHE 자동 보정을 지원합니다.\n회전된 ROI(RectangleAffine) 사용 시 WarpAffine으로 이미지를 정규화하여 인식률을 극대화합니다.",
                Usage = "PCB 마킹 검사, 부품 추적, 물류 바코드 인식, 레이저 마킹 판독에 사용됩니다.\n• ROI를 코드 영역에 맞게 설정하면 인식 속도와 정확도가 향상됩니다.\n• 코드가 기울어진 경우 RectangleAffine ROI를 사용하여 회전 각도에 맞추세요.",
                CognexEquivalent = "CogIDTool (DataMatrix), CogBarcodeTool (1D Barcode)",
                Parameters = new Dictionary<string, string>
                {
                    // Detection
                    ["CodeReaderMode"] = "코드 인식 모드:\n• Auto: 모든 코드 타입 자동 인식 (느리지만 범용)\n• QRCode: QR 코드 전용 (빠름)\n• Barcode1D: 1D 바코드 전용 (CODE_128, CODE_39, EAN_13 등)\n• DataMatrix: DataMatrix 전용 (PCB 마킹에 주로 사용)\n• PDF417: PDF417 전용",
                    ["MaxCodeCount"] = "최대 인식 코드 수 (1~50).\n하나의 이미지에서 여러 코드를 동시에 인식할 때 결과 수를 제한합니다.\n• 기본값: 10",
                    ["TryHarder"] = "정밀 검출 모드. 활성화하면 더 많은 시간을 들여 코드를 찾습니다.\n• 활성화 (권장): 인식률 향상, 속도 약간 저하\n• 비활성화: 빠르지만 흐릿하거나 작은 코드를 놓칠 수 있음",
                    ["UseLocalization"] = "DataMatrix 후보 영역 사전 탐색 (DataMatrix/Auto 모드에서만 동작).\nROI가 넓고 텍스트/잡음이 섞여 있어 ZXing 직접 디코딩이 실패하는 경우, OpenCV 휴리스틱(adaptive threshold + morph close + contour 정사각/고밀도 필터)으로 DM 후보 bbox를 먼저 찾아 영역별로 디코딩합니다.\n• DataMatrix 위치가 이미지 내에서 이동하고 주변에 다른 텍스트가 있을 때 활성화 권장\n• 깨끗한 단일 코드 이미지는 추가 시간 미미 (후보 0~1개)\n• QR/1D 바코드에는 영향 없음 (DM/Auto 모드 한정)",

                    // Verification
                    ["EnableVerification"] = "텍스트 검증 활성화. 활성화하면 디코딩된 텍스트를 ExpectedText와 비교하여 PASS/FAIL을 판정합니다.\n비활성화 시 코드가 1개 이상 검출되면 항상 Success입니다.",
                    ["ExpectedText"] = "기대 텍스트. 디코딩된 코드 중 이 텍스트와 일치하는 코드가 있으면 PASS.\n• UseRegexMatch 비활성화: 정확히 일치해야 합격\n• UseRegexMatch 활성화: 정규식 패턴으로 매칭\n\n예시: \"ABC-12345\", \"^LOT-\\d{6}$\"",
                    ["UseRegexMatch"] = "정규식 매칭 사용 여부.\n• 비활성화: 디코딩 텍스트 == ExpectedText 정확히 일치\n• 활성화: Regex.IsMatch(디코딩 텍스트, ExpectedText)로 패턴 매칭\n\n정규식 예시:\n• ^SN\\d{8}$: \"SN\" + 숫자 8자리\n• ^(OK|PASS): \"OK\" 또는 \"PASS\"로 시작",

                    // GS1
                    ["ParseGs1"] = "GS1 AI(Application Identifier) 파싱.\nFNC1 구분자가 포함되거나 GS1 심볼 식별자(]C1, ]d2 등)가 있는 데이터를 (01)GTIN, (10)Batch, (17)Expiry, (21)Serial 등으로 분리합니다.\n\n결과 키:\n• Gs1Formatted: \"(01)08801234567890 (17)260101 (10)LOT123\" 형식\n• Gs1ElementCount: 추출된 AI 개수\n• Gs1_01, Gs1_17, Gs1_10 등: 각 AI 값 (PLC 매핑 가능)",

                    // Quality Grading
                    ["EnableQualityGrading"] = "ISO/IEC 15415 간소화 품질 등급 계산 (DataMatrix 한정).\n활성화 시 다음 결과 키가 노출됩니다:\n• OverallGrade (A~F): 최종 등급\n• SymbolContrast: 명/암 모듈 대비 (0~1)\n• Modulation: 모듈 균일도\n• FixedPatternDamage: L-finder/클럭 트랙 무결성\n• AxialNonuniformity: 가로/세로 모듈 폭 차이\n• PixelsPerModule: 모듈당 픽셀 수\n• SymbolSize: 추정 심볼 크기 (n×n 모듈)",
                    ["MinPassGrade"] = "품질 등급 활성화 시 PASS 판정의 최소 OverallGrade.\n계산된 등급이 이 값보다 낮으면 Success=false로 처리됩니다.\n• A (4.0): 매우 엄격, 신규 마킹 검증용\n• C (2.0, 기본): 산업 표준 최저 허용\n• F: 등급 게이팅 비활성화 (디코딩만 성공하면 PASS)",

                    // Display
                    ["DrawOverlay"] = "검출 결과 오버레이 표시. 활성화하면 검출된 코드 위치에 폴리곤과 디코딩 텍스트를 그립니다.\n• 녹색: 인식 성공 (PASS)\n• 빨간색: 인식 실패 (FAIL)\n품질 등급 활성화 시 상단에 SC/MOD/FPD/AN/PPM 요약 배지, GS1 활성화 시 파싱된 AI 문자열 배지가 추가됩니다."
                }
            },

            // Image Enhance
            ["ImageEnhanceTool"] = new ToolHelp
            {
                Name = "Image Enhance (선명도 강화)",
                Description = "Sharpen 또는 Unsharp Mask로 이미지 선명도를 강화합니다. OCR/CodeReader 전단 전처리에 유용.",
                Usage = "PCB 마킹, 라벨 인쇄 등 미세한 글자/패턴을 더 선명하게.\n• Sharpen: 단순 Laplacian 3x3 — 빠르지만 노이즈 동시 증폭\n• Unsharp Mask (산업 표준): Gaussian blur 후 원본−blur 차이를 amount로 강조. Threshold로 잡음 영역은 sharp 회피.",
                CognexEquivalent = "CogIPOneImageTool — Sharpen / Unsharp 연산자",
                Parameters = new Dictionary<string, string>
                {
                    ["Mode"] = "Sharpen: 3x3 라플라시안 커널 컨볼루션 (단순/빠름)\nUnsharpMask: 원본 + amount×(원본 − Gaussian blur). 더 자연스럽고 제어 가능 — 권장.",
                    ["Amount"] = "강화 강도. 0.5~2.0이 일반적. 너무 크면 halo/ringing 아티팩트 발생.",
                    ["BlurKernelSize"] = "(Unsharp Mask 전용) Gaussian 커널 크기. 홀수 (3, 5, 7, 11...). 클수록 큰 구조물 강조, 작은 디테일 보존.",
                    ["Threshold"] = "(Unsharp Mask 전용) 원본과 blur의 차이가 이 값 미만이면 변경 안 함. 잡음 영역 sharpening 회피.\n• 0: 모든 픽셀 강화 (잡음도 증폭)\n• 5~15: 잡음 억제 + 글자 강화 균형\n• 30+: 강한 엣지만 강화"
                }
            },

            // Polar Unwrap
            ["PolarUnwrapTool"] = new ToolHelp
            {
                Name = "Polar Unwrap (원형 → 직사각형)",
                Description = "원형/원통 표면의 라벨을 극좌표 변환으로 직사각형으로 펼칩니다.\n캡/약병/파이프 라벨 OCR이나 코드 인식의 표준 전처리.",
                Usage = "Center는 수동 입력 또는 CircleFit Tool 결과를 Coordinates 연결로 자동 주입.\n1) 라벨 영역의 내반경(병목)과 외반경(병몸)을 추정해서 InnerRadius/OuterRadius 입력\n2) 시작 각도 + 방향 설정 (라벨 텍스트가 좌→우 정렬되도록)\n3) 출력 너비/높이는 0이면 자동 (둘레 × 반경 차)\n4) 출력을 OCRTool/CodeReaderTool에 연결",
                CognexEquivalent = "CogPolarUnwrapTool",
                Parameters = new Dictionary<string, string>
                {
                    ["CenterX"] = "원 중심 X 좌표 (픽셀). CircleFit 도구의 CenterX를 Coordinates 연결로 자동 주입 가능.",
                    ["CenterY"] = "원 중심 Y 좌표 (픽셀).",
                    ["InnerRadius"] = "내반경 (픽셀). 라벨이 시작되는 안쪽 경계. 0이면 중심부터 펼침.",
                    ["OuterRadius"] = "외반경 (픽셀). 라벨 바깥 경계. InnerRadius보다 커야 함.",
                    ["StartAngleDeg"] = "펼침 시작 각도(°). 0 = 오른쪽(3시), 90 = 위, 180 = 왼쪽, 270 = 아래.\n출력 이미지의 좌측 첫 컬럼이 이 각도에서 시작.",
                    ["Direction"] = "회전 방향:\n• Clockwise: 시계방향 — 출력 가로축이 시계방향으로 진행\n• Counterclockwise: 반시계방향 (기본)",
                    ["OutputWidth"] = "출력 너비 (px). 0이면 자동: 2π × OuterRadius (둘레 근사).\n후속 도구의 해상도를 고정하려면 명시.",
                    ["OutputHeight"] = "출력 높이 (px). 0이면 자동: OuterRadius − InnerRadius."
                }
            },

            // OCV
            ["OCVTool"] = new ToolHelp
            {
                Name = "OCV (문자 검증)",
                Description = "학습된 폰트 라이브러리와의 NCC 매칭으로 각 문자가 학습 폰트와 일치하는지 검증합니다.\nOCR이 '읽기'라면 OCV는 '대조 검증' — 인쇄 결함(찍힘, 번짐, 누락)을 문자 단위로 검출합니다.\n동일 문자에 여러 폰트/스타일 템플릿을 등록 가능 (매칭은 최고 점수 사용).",
                Usage = "PCB 마킹 PASS/FAIL 검증, 정해진 폰트의 시리얼 번호 OK 판정, 도트 마킹 일관성 검사에 사용됩니다.\n1) ROI를 학습용 텍스트에 맞추고 Known String 입력 후 Train 클릭.\n2) 분할 개수와 Known String 길이가 일치해야 학습 성공.\n3) 학습 후 새 이미지에서 자동으로 분할/매칭하여 GoodChar/BadChar 카운트.",
                CognexEquivalent = "CogOCRMaxTool (Verify Mode), CogOCRMaxFontTool",
                Parameters = new Dictionary<string, string>
                {
                    ["KnownString"] = "Train 시 사용할 정답 문자열. Training Region 내부 분할 segments와 1:1 대응됩니다.\n예: \"ABC123\" → 6개 문자로 분할되어야 학습 성공.\n분할 개수가 다르면 분할 파라미터(Min/Max Height/Width) 조정 또는 Training Region 재설정.",
                    ["UseSearchRegion"] = "검색 영역 사용 여부. Execute 단계에서 문자를 검색할 영역을 Training Region과 분리해서 지정.\n• 비활성: 전체 이미지에서 검색\n• 활성: SearchRegion(X/Y/W/H)으로 지정한 사각형만 검색\n\n학습은 정해진 위치(라벨 인쇄 표본)에서 하고, 검증은 매번 다른 위치의 라벨(컨베이어 위 등)에서 하는 워크플로우에 필수. FeatureMatchTool로 fixture 보정 후 SearchRegion을 위치 보정해도 좋음.",
                    ["SearchRegionX"] = "검색 영역 좌상단 X 좌표 (픽셀).",
                    ["SearchRegionY"] = "검색 영역 좌상단 Y 좌표 (픽셀).",
                    ["SearchRegionWidth"] = "검색 영역 너비 (픽셀).",
                    ["SearchRegionHeight"] = "검색 영역 높이 (픽셀).",
                    ["InvertImage"] = "이진화 후 흰=배경/검=문자인 경우 활성화.\n기본은 흰 배경 + 검은 문자. 통계로 자동 판정하므로 대부분 비활성화로 동작합니다.",
                    ["MinCharHeight"] = "분할된 컴포넌트 최소 높이(px). 이 미만은 노이즈로 간주하여 무시.",
                    ["MaxCharHeight"] = "분할된 컴포넌트 최대 높이(px). 이를 초과하면 배경 영역으로 간주하여 무시.",
                    ["MinCharWidth"] = "분할된 컴포넌트 최소 너비(px). 점선/얇은 줄 노이즈 제거용.",
                    ["MatchThreshold"] = "NCC 매칭 임계값 (0~1). 각 문자의 최고 매칭 점수가 이 미만이면 BadChar로 판정.\n• 0.65 (기본): 산업 인쇄 문자 기본값\n• 0.80+: 엄격한 일치 요구 (동일 폰트만 통과)\n• 0.50 이하: 매우 관대 (오인식 위험)",
                    ["ExpectedText"] = "(선택) 예상 텍스트. 비어있지 않으면 위치별 char를 비교하여 추가 검증.\n분할 개수와 길이가 다르면 LengthMatch=false로 FAIL 처리.\n비어있으면 NCC 점수만으로 판정.",
                    ["DrawOverlay"] = "분할 박스 + 인식 문자 + 점수 오버레이.\n• 녹색: 매칭 PASS\n• 빨간색: BadChar (점수 < Threshold 또는 ExpectedText 불일치)"
                }
            },

            // ─── 3D Measurement / Calibration / DL 추가 도구 ───

            ["PlaneFitTool"] = new ToolHelp
            {
                Name = "Plane Fit (3D 평면 피팅)",
                Description = "ROI 영역 내 3D 포인트들에서 평면 방정식(ax+by+cz+d=0)을 추출합니다.\n3D 카메라 / 라인스캔 / HeightMap 메타데이터의 PixelTo3D 변환을 사용해 2D ROI → 3D 포인트로 복원 후 피팅.",
                Usage = "평탄도 / 기울기 / 단차 측정의 기준면을 만들 때 사용. Geometry3DTool 의 PointToPlaneDistance / PlaneToPlaneAngle 입력으로 연결.\n• 평탄도 검사: 평면 피팅 후 ROI 잔차의 RMS 평가\n• 기울기 측정: 기준 평면과의 PlaneToPlaneAngle\n• 단차 검사: 두 평면 사이 PointToPlaneDistance",
                CognexEquivalent = "Cognex 3D Plane Tool (DS1000 / DSMax)",
                Parameters = new Dictionary<string, string>
                {
                    ["FitMethod"] = "피팅 알고리즘:\n• LeastSquares: 최소자승법 — 빠르지만 outlier 에 민감\n• RANSAC: 무작위 표본 합의 — outlier 강건 (기본 권장)",
                    // ⚠ 키는 PlaneFitToolSettings.xaml 의 ParameterName 과 1:1.
                    //   예전에는 InlierThresholdMm·MaxIterations·MinInlierRatio 라는 **옛 이름**을 설명하고
                    //   실제 항목 3개는 비어 있었다 (2026-09-15 소스 스캔으로 발견).
                    ["RansacThreshold"] =
                        "평면에서 이 거리(mm) 안에 있는 점을 \"평면 위의 점\" 으로 봅니다. 나머지는 잡음으로 버립니다.\n\n" +
                        "• 0.1 — 정밀 (가공면 평탄도)\n" +
                        "• 0.5 — 일반 (보드 · 케이스)\n" +
                        "• 2.0 — 거친 표면\n\n" +
                        "너무 작으면 정상 점까지 버려 피팅이 실패하고, 너무 크면 튀어나온 부분까지 평면에 포함돼 결과가 기웁니다.",
                    ["RansacIterations"] =
                        "후보 평면을 몇 번 시도해 볼지입니다. 클수록 정확하지만 느려집니다. 보통 200~500 이면 충분합니다.\n\n" +
                        "점군이 지저분하거나 평면이 화면의 일부만 차지할수록 값을 올립니다.",
                    ["SampleStride"] =
                        "점을 몇 개 건너뛰며 쓸지입니다. 2 면 가로·세로 두 칸에 하나씩만 씁니다.\n\n" +
                        "• 값을 올리면 빨라지지만 작은 굴곡을 놓칠 수 있습니다\n" +
                        "• 점이 아주 많은 3D 카메라에서 속도가 문제될 때 올립니다\n" +
                        "• 1 이면 모든 점을 씁니다",
                    ["EnableJudgment"] = "평탄도 판정 사용. 켜면 평탄도가 Max Flatness 이하일 때 OK, 넘으면 NG.\n판정이 NG 여도 평면 자체는 3D Geometry 의 기준면으로 계속 쓰입니다.",
                    ["MaxFlatness"] =
                        "평탄도 상한 (mm). 평탄도 = ROI 안 점들이 평면에서 떨어진 거리의 (최대 − 최소).\n\n" +
                        "• 0.1~0.3 — 가공면\n" +
                        "• 0.5 — 일반 (기본)\n" +
                        "• 1~3 — 거친 면·잡음이 큰 3D 카메라\n\n" +
                        "ROI 를 검사면 위에만 두세요. 다른 물체나 턱이 들어가면 그 높이만큼 평탄도가 커집니다."
                }
            },

            ["Geometry3DTool"] = new ToolHelp
            {
                Name = "Geometry 3D (3D 기하 연산)",
                Description = "3D 기하 요소(점/평면/직선) 간 관계를 계산합니다 — 점-점 거리, 점-평면 수직거리, 평면-평면 각도 등.\n점 소스: 수동 픽셀 입력(높이맵에서 3D 복원) 또는 Result 연결(PointCloud Cluster의 클러스터 중심점 mm).\n평면 소스: PlaneFitTool Result 연결.\n직선 소스: PointCloud Line Fit Result 연결 (점-직선 거리).",
                Usage = "3D 측정 파이프라인의 마지막 단계 — 형상 추출 도구의 결과를 Result로 연결해 정량 측정값 산출.\n예1: PlaneFitTool(A) + PlaneFitTool(B) → PlaneToPlaneAngle → 두 평면 각도.\n예2: PointCloud Cluster → PointToPointDistance → 검출된 두 객체(Cluster A/B 번호) 중심 간 mm 거리. 연결 소스를 쓰려면 Use Manual Points를 끄세요.\n예3: PointCloud Cluster + PlaneFitTool → PointToPlaneDistance → 객체 중심에서 기준면까지 높이.",
                CognexEquivalent = "Cognex 3D Result Analysis Tool",
                Parameters = new Dictionary<string, string>
                {
                    ["Operation"] = "기하 연산 종류:\n• PointToPointDistance: 두 점 사이 유클리드 거리(mm)\n• PointToPlaneDistance: 점에서 평면까지 수직 거리\n• PlaneToPlaneAngle: 두 평면 사이 각도(도)\n• PlaneToPlaneDistance: 평행 평면 간 거리\n• PointToLineDistance3D: 점에서 직선까지 수직 거리",
                    ["UseManualPoints"] = "포인트 소스 선택 (라디오): 수동 입력 = PointA/B 픽셀을 높이맵에서 3D 복원 / 연결 소스 = Result 연결(클러스터 중심점 등) 사용. 점을 쓰는 연산에서만 표시됩니다.",
                    ["SourceAClusterIndex"] = "첫 번째 클러스터 소스에서 쓸 클러스터 번호 (기본 0 = 가장 큰 덩어리). Run 후에는 콤보박스에서 '#번호 — 점수, 길이x폭'으로 선택 가능하고, 선택하면 2D 뷰어에 해당 덩어리가 강조 표시됩니다.",
                    // 판정 항목(EnableJudgment·ExpectedValue·Tolerance±)은 v1.42.7 에 실제로 추가됐다
                    // (2026-09-15 스캔 당시에는 도구에 없는 항목을 설명하고 있어 지웠었다).
                    ["EnableJudgment"] = "판정 사용. 켜면 연산 결과를 기준값 ± 공차로 판정해 OK/NG 를 냅니다 (Result 도구가 그대로 집계).\n• 거리 연산(점-점·점-평면·평면-평면 거리·점-직선): Distance3D (mm)\n• 평면-평면 각도: AngleDeg (°)\n꺼 두면 값만 계산합니다.",
                    ["ExpectedValue"] = "기준값 — 거리(mm) 또는 각도(°).\n예: 부품 높이 90mm 면 90, 두 면이 평행해야 하면 0(°).",
                    ["ToleranceMinus"] = "하한 공차. 기준값 − 이 값까지 합격.\n예: 기준 90, 하한 2 → 88mm 이상이면 합격.",
                    ["TolerancePlus"] = "상한 공차. 기준값 + 이 값까지 합격.\n예: 기준 90, 상한 2 → 92mm 이하면 합격.",
                    ["SourceBClusterIndex"] = "두 번째 점의 클러스터 번호 (기본 1). 클러스터 툴 하나만 연결해도 A/B 두 클러스터 중심 간 거리를 잽니다.\n※ mm 정확도는 Cluster의 Scale Mode를 따름 — AutoFromCamera(권장) 또는 XyScale 설정 필요. XyScale=1이면 픽셀 혼합 단위."
                }
            },

            // ⚠ 파라미터 키는 ImageRectifyToolSettings.xaml 의 ParameterName 과 1:1 이어야 한다.
            //   예전에는 존재하지 않는 항목 3개(UseCalibrationFile·CalibrationFilePath·InterpolationMode)를
            //   설명하고 정작 있는 ApplyHomography 는 비어 있었다 — 물음표를 눌러도 아무것도 안 떴다.
            ["ImageRectifyTool"] = new ToolHelp
            {
                Name = "Image Rectify (이미지 보정)",
                Description = "캘리브레이션 결과로 렌즈 왜곡을 펴거나, 비스듬히 본 평면을 정면에서 본 것처럼 바로잡습니다.\n\n" +
                              "쓰는 값은 현재 레시피에 적용된 캘리브레이션입니다 (Camera → Calibration Manager 에서 [Apply to Current Recipe]).\n" +
                              "캘리브레이션이 없으면 이미지를 그대로 통과시킵니다 — 실패가 아니라 '할 일이 없음' 입니다.",
                Usage = "측정 파이프라인 맨 앞에 두어, 뒤따르는 도구들이 왜곡 없는 이미지를 보게 합니다.\n\n" +
                        "두 체크박스는 캘리브레이션 방식에 따라 동작 여부가 갈립니다:\n" +
                        "• Checkerboard · Circles Grid 로 캘리브레이션 → Undistort 만 동작\n" +
                        "• N-Point 로 캘리브레이션 → Apply Homography 만 동작\n" +
                        "• Single Scale 로 캘리브레이션 → 둘 다 동작하지 않음 (mm 환산 비율만 나오는 방식)\n\n" +
                        "켰는데 화면이 그대로면 대개 방식이 맞지 않는 경우입니다. 상태 메시지에 실제로 무엇이 적용됐는지 표시됩니다.",
                CognexEquivalent = "CogIPOneImageTool (Calibration Apply), Cognex Calibration Wizard",
                Parameters = new Dictionary<string, string>
                {
                    ["Undistort"] = "렌즈 왜곡(배럴·핀쿠션)을 폅니다. 직선이어야 할 제품 모서리가 화면 가장자리에서 휘어 보일 때 켭니다.\n\n" +
                                    "• 필요한 것: **Checkerboard 또는 Circles Grid** 방식 캘리브레이션 (카메라 내부 파라미터 + 왜곡 계수)\n" +
                                    "• N-Point · Single Scale 로만 캘리브레이션했다면 켜도 아무 일도 일어나지 않습니다\n" +
                                    "• 광각 렌즈 · 짧은 작동거리일수록 효과가 큽니다. 망원에 가까우면 차이가 거의 없습니다",
                    ["ApplyHomography"] = "비스듬히 내려다본 평면을 정면에서 본 것처럼 폅니다. 사다리꼴로 찍힌 사각 제품이 직사각형이 됩니다.\n\n" +
                                          "• 필요한 것: N-Point 방식 캘리브레이션 (평면 호모그래피)\n" +
                                          "• Checkerboard · Single Scale 로만 캘리브레이션했다면 켜도 아무 일도 일어나지 않습니다\n" +
                                          "• 카메라를 제품 면에 수직으로 세울 수 없는 설비에서 씁니다\n" +
                                          "• 펴는 과정에서 가장자리가 잘리거나 늘어날 수 있습니다 — ROI 는 편 뒤의 화면 기준으로 잡으세요"
                }
            },

            ["SegmentationTool"] = new ToolHelp
            {
                Name = "Segmentation (Semantic 세그멘테이션)",
                Description = "딥러닝 모델(U-Net 등 픽셀 단위 분류)로 이미지를 클래스별 마스크로 분할합니다.\n인스턴스 분할(같은 클래스 인스턴스를 분리)이 필요하면 YoloSegTool 사용.",
                Usage = "결함 영역 픽셀 단위 분할, 배경/전경 분리, 클래스별 영역 면적 측정에 사용. 후속 BlobTool 로 결함 개수/크기 분석 또는 ResultTool 로 OK/NG 판정.",
                CognexEquivalent = "ViDi Red Analyze, Cognex Deep Learning Segmentation",
                Parameters = new Dictionary<string, string>
                {
                    // ⚠ 키는 SegmentationToolSettings.xaml 의 ParameterName 과 1:1.
                    //   예전에는 ConfidenceThreshold·TargetClassIndex·DrawOverlay 라는 **옛 이름**을 설명하고
                    //   실제 항목(UseImageNetNormalization·BackgroundClass·ShowOverlay)은 비어 있었다
                    //   (2026-09-15 소스 스캔으로 발견).
                    ["ModelPath"] = "ONNX 모델 파일 경로(.onnx). U-Net 등 출력이 [B, C, H, W] 형식의 픽셀별 클래스 확률.",
                    ["InputSize"] = "추론 입력 크기(px). 학습 시 쓴 크기와 같아야 합니다 (256 · 512 · 1024 등).\n\n" +
                                    "다르게 넣으면 오류는 안 나지만 정확도가 조용히 떨어집니다.",
                    ["UseImageNetNormalization"] =
                        "입력 이미지를 ImageNet 기준(평균·표준편차)으로 정규화한 뒤 모델에 넣습니다.\n\n" +
                        "**학습할 때 쓴 방식과 같아야 합니다.** 사전학습 백본(ResNet 등)을 쓴 모델은 대개 켭니다.\n" +
                        "맞지 않으면 마스크가 엉뚱하게 나오거나 아무것도 못 찾습니다 — 결과가 이상하면 여기부터 확인하세요.",
                    ["BackgroundClass"] =
                        "배경으로 취급할 클래스 번호입니다(보통 0). 이 클래스로 분류된 픽셀은 마스크에서 제외됩니다.\n\n" +
                        "학습 데이터의 클래스 순서를 따릅니다. 배경이 0 이 아닌 모델이면 그 번호를 넣으세요.",
                    ["ShowOverlay"] = "예측 마스크를 컬러 반투명으로 이미지 위에 겹쳐 보여 줍니다. 판정에는 영향이 없습니다.",
                    ["OverlayOpacity"] = "겹쳐 보여 줄 때의 투명도 (0~1). 0 에 가까울수록 원본이 잘 보입니다."
                }
            },

            ["EnsembleTool"] = new ToolHelp
            {
                Name = "Ensemble (DL 앙상블 판정)",
                Description = "여러 딥러닝 도구 결과를 결합해 과검(오탐) / 미검(누락)을 동시에 개선합니다.\nDetection + Anomaly 등 서로 다른 알고리즘의 판정을 AND/OR/Weighted/Consensus 로 합산.",
                Usage = "단일 모델로 만족스러운 정확도가 안 나올 때 사용. 예: Detection 으로 정상 영역 검출 + Anomaly 로 미지 결함 캐치 → AND 로 둘 다 OK 일 때만 통과 (과검 최소화).\nResultTool 의 SourceResults 처럼 여러 DL 도구를 연결 입력으로 받음.",
                CognexEquivalent = "Cognex Deep Learning Solution Builder (Multi-model)",
                Parameters = new Dictionary<string, string>
                {
                    ["Mode"] = "앙상블 판정 모드:\n• And: 모든 소스가 정상이어야 OK — 과검 최소화 (보수적 PASS)\n• Or: 하나라도 정상이면 OK — 미검 최소화 (보수적 NG)\n• Weighted: 가중치 합산 점수로 판정\n• Consensus: 모델 간 일치 시 고신뢰, 불일치는 검토 플래그",
                    ["DetectionWeight"] = "Weighted 모드 — Detection 실패 점수에 곱할 가중치 (0~1).",
                    ["AnomalyWeight"] = "Weighted 모드 — Anomaly 점수에 곱할 가중치 (0~1).",
                    ["WeightedThreshold"] = "Weighted 모드 — 가중 합산 점수가 이 값 초과 시 NG 판정. 기본 0.5.",
                    ["DrawOverlay"] = "각 소스 모델의 판정 결과를 색상별 영역으로 시각화."
                }
            },

            ["PhotometricStereoTool"] = new ToolHelp
            {
                Name = "Photometric Stereo (조명 방향별 촬영 합성)",
                Description = "같은 자리에서 **조명 방향만 바꿔 찍은 사진 여러 장**을 합쳐, 표면의 미세한 " +
                              "요철을 드러냅니다.\n\n" +
                              "색이나 밝기 차이가 거의 없어 일반 촬영으로는 안 보이는 결함 — 눌린 자국, 얕은 긁힘, " +
                              "각인 누락, 표면 굴곡 — 을 찾는 데 씁니다. 조명 방향이 바뀌면 요철의 그림자도 " +
                              "바뀐다는 성질을 이용합니다.",
                Usage = "조명 3개 이상(보통 4개)을 제품 둘레에 배치하고, 하나씩 켜 가며 같은 장면을 찍습니다.\n" +
                        "각 조명의 **방향(Lx, Ly, Lz)** 과 그때 찍은 사진을 아래 목록에 등록하세요.\n\n" +
                        "조명 방향이 실제 배치와 다르면 결과가 통째로 어긋납니다 — 방향값은 대략이라도 실제와 맞춰야 합니다.",
                Parameters = new Dictionary<string, string>
                {
                    ["OutputType"] =
                        "무엇을 출력할지 고릅니다.\n\n" +
                        "• **DefectEnhanced (기본)** — 표면 굴곡을 강조한 이미지. 결함 검사용으로 이걸 쓰면 됩니다. " +
                        "뒤에 Blob 이나 Threshold 도구를 붙여 판정합니다.\n\n" +
                        "• **NormalMap** — 각 픽셀이 어느 쪽을 향하는지를 색으로 표현한 이미지. " +
                        "주로 확인·디버깅용입니다.\n\n" +
                        "• **Albedo** — 조명 영향을 걷어낸 \"제품 본래의 밝기\". 형상 대신 **인쇄·오염** 을 " +
                        "볼 때 유용합니다.",
                    ["CurvatureGain"] =
                        "DefectEnhanced 출력에서 **굴곡을 얼마나 세게 강조**할지입니다 (기본 8).\n\n" +
                        "• 값을 올리면 얕은 결함도 드러나지만 표면 거칠기까지 같이 도드라집니다\n" +
                        "• 배경이 지저분하게 일어나면 내리고, 결함이 흐리면 올립니다\n\n" +
                        "다른 출력 방식에서는 쓰이지 않습니다.",
                    ["ShadowThreshold"] =
                        "이 밝기(0~255) **이하로 어두운 픽셀**은 그 조명에서 그림자에 들어간 것으로 보고 " +
                        "계산에서 신뢰도를 낮춥니다 (기본 10).\n\n" +
                        "깊은 그림자는 표면 방향 정보를 담고 있지 않아 그대로 쓰면 결과가 튑니다. " +
                        "전체적으로 어두운 조명 조건이면 값을 낮추세요.",
                    ["HighlightThreshold"] =
                        "이 밝기(0~255) **이상으로 밝은 픽셀**은 정반사(번들거림)로 포화된 것으로 보고 " +
                        "신뢰도를 낮춥니다 (기본 245).\n\n" +
                        "광택 있는 금속면에서 특히 중요합니다 — 포화된 픽셀은 실제 밝기를 잃어버려 " +
                        "표면 방향을 잘못 계산하게 만듭니다. 번들거림이 심하면 값을 조금 낮추세요."
                }
            },

            // ─── Calibration Manager 창 (Camera → Calibration Manager…) ───
            // 도구가 아니라 창이지만 HelpIcon 은 ToolType 키로 조회하므로 같은 사전을 쓴다.
            // CalibrationManagerWindow.xaml 의 ToolType="CalibrationManager" 와 짝.
            ["CalibrationManager"] = new ToolHelp
            {
                Name = "Calibration Manager (카메라 캘리브레이션)",
                Description = "화면의 픽셀이 실제로 몇 mm 인지 카메라에게 가르치는 창입니다.\n\n" +
                              "여기서 만든 결과를 레시피에 적용하면 ① 측정 도구가 mm 로 판정하고 " +
                              "② Image Rectify 도구가 렌즈 왜곡·기울어짐을 바로잡을 수 있습니다.",
                Usage = "순서: 이미지 준비 → 방식 선택 → 값 입력 → [Run Calibration] → 결과 확인 → [Apply to Current Recipe].\n\n" +
                        "이미지는 세 가지로 가져옵니다 — 파일 열기 / 카메라로 직접 촬영 / 실행 중인 VMS 화면 받기.",
                Parameters = new Dictionary<string, string>
                {
                    ["CalibrationMode"] =
                        "무엇을 알아낼지에 따라 방식을 고릅니다. 방식마다 나오는 결과가 다릅니다.\n\n" +
                        "• Checkerboard — 체커보드(격자무늬) 사진으로 렌즈 왜곡까지 알아냅니다. " +
                        "Image Rectify 의 Undistort 를 쓰려면 이 방식 또는 아래 Circles Grid 여야 합니다.\n\n" +
                        "• Circles Grid (dots) — 원형(도트) 타겟으로 같은 결과를 냅니다. 산업용 타겟이 " +
                        "대부분 이 형태이고, **초점이 약간 흐려도 중심을 잘 잡아** 현장에서 더 잘 맞습니다.\n\n" +
                        "• N-Point (planar) — 이미지에서 점 4개 이상을 찍고 각 점의 실제 mm 좌표를 입력합니다. " +
                        "카메라가 제품 면을 비스듬히 볼 때 쓰며, Image Rectify 의 Apply Homography 가 이 결과를 씁니다.\n\n" +
                        "• Single Scale (2 points) — 길이를 아는 구간의 양 끝을 찍고 그 길이를 입력합니다. " +
                        "가장 간단하고 픽셀당 mm 비율만 나옵니다. 왜곡 보정은 못 합니다.",

                    ["PatternCols"] =
                        "체커보드의 가로 방향 **안쪽 교차점 수**입니다. 칸 수가 아닙니다.\n\n" +
                        "검은칸·흰칸이 가로로 10칸이면 안쪽 교차점은 9개이므로 9 를 넣습니다. " +
                        "가장 자주 틀리는 값이며, 틀리면 패턴을 못 찾았다는 메시지가 나옵니다.",
                    ["PatternRows"] =
                        "체커보드의 세로 방향 **안쪽 교차점 수**입니다. 칸 수가 아닙니다.\n\n" +
                        "가로·세로 수가 서로 달라야 방향을 구분할 수 있으므로, 정사각 패턴(예: 9×9)은 피하세요.",
                    ["SquareSizeMm"] =
                        "체커보드 한 칸의 실제 한 변 길이(mm)입니다. 인쇄물이면 자로 재서 넣으세요 — " +
                        "인쇄 배율이 100% 가 아닌 경우가 흔합니다.\n\n" +
                        "이 값이 틀리면 왜곡 보정은 맞게 되지만 mm 환산이 통째로 어긋납니다.",
                    ["AccumulateMultiView"] =
                        "여러 장을 모아 한 번에 계산합니다. 체커보드를 각도·위치를 바꿔 가며 찍은 사진을 " +
                        "차례로 불러와 [Run Calibration] 을 반복하면 누적됩니다.\n\n" +
                        "• 한 장만으로도 계산되지만, 보통 **10~20장**을 모아야 왜곡 계수가 안정됩니다\n" +
                        "• 화면의 서로 다른 구석을 채우도록 찍는 것이 중요합니다 — 가운데에서만 찍으면 " +
                        "가장자리 왜곡을 알아낼 수 없습니다\n" +
                        "• 다시 시작하려면 [Reset] 을 누릅니다",

                    // ── Circles Grid (도트 타겟) ──
                    ["CirclePatternCols"] =
                        "한 행에 있는 **원의 개수**입니다. 체커보드와 달리 \"교차점\" 이 아니라 원을 그대로 셉니다.\n\n" +
                        "⚠ **엇갈린(비대칭) 배열**이면 위아래 두 행을 합쳐 한 행으로 셉니다 — " +
                        "OpenCV 관례입니다. 한 행에 4개, 그 아래 엇갈린 행에 5개라면 여기 넣을 값은 **9** 가 아니라 " +
                        "보통 **4** 입니다(타겟 사양서의 표기를 따르고, 안 되면 4 와 9 를 바꿔 보세요).",
                    ["CirclePatternRows"] =
                        "**원이 놓인 행의 개수**입니다.\n\n" +
                        "엇갈린 배열이면 엇갈린 행까지 각각 한 행으로 셉니다. " +
                        "행·열을 바꿔 넣어도 찾지 못하므로, 안 되면 두 값을 서로 바꿔 보세요.",
                    ["CircleSpacingMm"] =
                        "**원 중심에서 이웃 원 중심까지의 거리(mm)** 입니다. 타겟에 보통 적혀 있습니다 " +
                        "(예: `CGB-020 5x4-20mm` 이면 20).\n\n" +
                        "⚠ 엇갈린(비대칭) 배열에서는 **엇갈린 이웃 행까지의 가로 방향 거리**를 뜻합니다 — " +
                        "같은 행에서 옆 원까지의 거리는 이 값의 2배가 됩니다. 어느 쪽인지 타겟 사양서로 확인하세요. " +
                        "이 값이 틀리면 왜곡 보정은 맞게 되지만 **mm 환산만 통째로 어긋납니다** — " +
                        "결과의 Pixel Size 로 알고 있는 치수를 재 보면 바로 드러납니다.",
                    ["AsymmetricCircles"] =
                        "원의 행이 **서로 반 칸씩 엇갈려** 있으면 켭니다(벌집 모양). 격자처럼 가지런하면 끕니다.\n\n" +
                        "산업용 도트 타겟은 대부분 엇갈린 배열이라 **기본이 켜짐**입니다. " +
                        "배열 종류가 틀리면 개수가 맞아도 패턴을 찾지 못합니다 — 못 찾으면 이것부터 바꿔 보세요.",

                    ["KnownLengthMm"] =
                        "Single Scale 방식에서, 이미지에 찍은 두 점 사이의 실제 길이(mm)입니다.\n\n" +
                        "제품의 알려진 치수나 자를 함께 놓고 촬영해 쓰면 됩니다. " +
                        "길게 잡을수록 오차가 줍니다 — 화면을 가로지르는 길이를 권합니다.",

                    ["ReprojectionError"] =
                        "캘리브레이션이 얼마나 잘 맞았는지 보여주는 값입니다. **작을수록 좋습니다.**\n\n" +
                        "• Checkerboard · Circles Grid — 단위는 픽셀. 보통 **1 픽셀 미만**이면 양호, 2 를 넘으면 " +
                        "패턴 값이 틀렸거나 사진이 흔들렸을 가능성이 큽니다\n" +
                        "• N-Point — 단위는 mm. 입력한 좌표와 계산 결과의 차이입니다\n" +
                        "• Single Scale — 항상 0 입니다. 검증할 여분의 점이 없는 방식이라 값의 의미가 없습니다",
                    ["PixelSizeMm"] =
                        "픽셀 하나가 실제로 몇 mm 인지입니다. 측정 도구가 픽셀을 mm 로 바꿀 때 이 값을 씁니다.\n\n" +
                        "알고 있는 치수를 화면에서 재 보고 값이 맞는지 한 번 확인하세요 — " +
                        "체커보드 칸 크기를 잘못 넣으면 이 값만 어긋납니다.",

                    ["ApplyToRecipe"] =
                        "계산 결과를 실제로 쓰이는 자리에 넣습니다. 한 번 누르면 **세 가지가 함께** 일어납니다.\n\n" +
                        "① **레시피에 저장** — 측정 도구가 mm 로 판정하고, Image Rectify 가 왜곡·기울어짐을 " +
                        "바로잡을 수 있게 됩니다\n" +
                        "② **고른 스텝의 Resolution(mm/px) 갱신** — 위 목록에서 체크한 스텝만 바뀝니다\n" +
                        "③ **레시피 파일 저장** — 따로 [Save] 를 누를 필요가 없습니다\n\n" +
                        "적용하면 VisionSetup 왼쪽 **Steps 표의 Resolution** 값이 바로 바뀌는 것으로 확인할 수 있습니다. " +
                        "값이 그대로라면 그 스텝이 목록에서 체크되지 않았다는 뜻입니다.\n\n" +
                        "레시피마다 따로 보관되므로, 카메라나 렌즈·작동거리가 다른 레시피는 각각 캘리브레이션해야 합니다.",
                    ["AppliedSummary"] =
                        "**지금 이 레시피에 저장돼 있는** 캘리브레이션입니다 — 방금 계산한 값이 아니라 저장된 값입니다.\n\n" +
                        "방식 · 픽셀 크기(mm/px) · 재투영 오차 · 캘리브레이션한 시각을 보여 주므로, " +
                        "[Apply to Current Recipe] 를 누르기 전과 후를 비교하면 적용이 됐는지 바로 알 수 있습니다.\n\n" +
                        "\"없음\" 이면 이 레시피는 아직 캘리브레이션되지 않았습니다.",
                    ["ApplyTargets"] =
                        "캘리브레이션 결과(mm/px)를 **어느 스텝의 Resolution 에 넣을지** 고릅니다. " +
                        "체크한 스텝만 바뀌고, 오른쪽에 `현재값 → 적용값` 이 미리 보입니다.\n\n" +
                        "왜 고르게 하나요? 캘리브레이션은 레시피에 한 벌만 저장되지만 Resolution 은 스텝마다 따로 " +
                        "있습니다. 한 레시피에 **카메라가 여러 대**면 렌즈·작동거리가 달라 같은 mm/px 를 모두에게 " +
                        "밀어 넣으면 다른 카메라의 측정이 틀어집니다.\n\n" +
                        "• 카메라로 직접 촬영해 캘리브레이션했다면 **그 카메라의 스텝만** 자동으로 체크됩니다\n" +
                        "• 파일이나 VMS 프레임으로 했다면 어느 카메라인지 알 수 없어 **전체가 체크**됩니다 — " +
                        "카메라가 여러 대인 레시피라면 직접 확인하고 해제하세요\n" +
                        "• 전부 해제하면 캘리브레이션만 저장되고 스텝 Resolution 은 건드리지 않습니다",
                    ["ClearRecipeCalibration"] =
                        "현재 레시피에서 캘리브레이션을 지웁니다. 지운 뒤 Image Rectify 는 이미지를 그대로 통과시킵니다.\n\n" +
                        "⚠ **스텝의 Resolution(mm/px) 값은 지워지지 않습니다** — 측정 도구는 그 값으로 계속 mm 환산을 " +
                        "합니다. 완전히 픽셀 단위로 돌리려면 Steps 표에서 Resolution 도 0 으로 바꾸세요.\n\n" +
                        "카메라·렌즈·설치 높이를 바꿨다면 지우고 다시 캘리브레이션하세요 — 옛 값이 더 위험합니다.",

                    ["ImageSource"] =
                        "캘리브레이션에 쓸 이미지를 가져오는 방법입니다.\n\n" +
                        "• Load Image… — 저장해 둔 사진 파일을 엽니다\n" +
                        "• Capture from Camera — 연결된 카메라로 지금 한 장 찍습니다. " +
                        "VisionSetup 메인 화면이 그 카메라를 쓰고 있으면 그쪽에 부탁해 받아오므로 연결을 끊을 필요가 없습니다\n" +
                        "• Grab from VMS — VMS 에 \"지금 한 장 찍어 달라\" 고 요청해 그 사진을 받아옵니다. " +
                        "VMS 가 실행 중이면 카메라 소유권이 VMS 에 있으므로 이 방법을 씁니다. " +
                        "운전(AUTO RUN)·라이브 중에는 카메라를 뺏지 않도록 거절되며, 그 사유가 표시됩니다\n\n" +
                        "버튼이 비활성이면 [Refresh Source Availability] 를 눌러 상태를 다시 확인하세요."
                }
            },

            // ─── Common Settings — 모든 도구가 공통으로 갖는 설정 ───
            ["Common"] = new ToolHelp
            {
                Name = "Common Settings",
                Description = "모든 비전 도구가 공통으로 갖는 기본 설정. Enabled / Use ROI 두 항목.",
                Parameters = new Dictionary<string, string>
                {
                    ["Enabled"] = "도구 활성화 여부. 비활성화하면 검사 파이프라인에서 이 도구는 건너뛰어집니다.\n\n사용 예:\n• 디버깅 시 특정 도구만 활성화해 영향 분리\n• 임시로 결함 검출 도구를 끄고 정렬 도구만 실행\n• 도구 효과를 켜고/끄며 결과 비교\n\n레시피 저장 시에도 유지 — 매번 다시 켤 필요 없음.",
                    ["UseROI"] = "관심영역(Region of Interest, ROI) 사용 여부.\n\n• 활성화: 도구가 ROI 안의 픽셀만 처리. 검사 속도 ↑, 정확도 ↑ (배경 노이즈 영향 ↓).\n• 비활성화: 전체 이미지 처리.\n\n일부 도구는 자체 ROI 섹션(Training Region / Search Region 등)을 갖고 있어 이 공용 ROI 가 숨겨집니다."
                }
            },

            // ─── Sequence Editor Nodes — 노드 팔레트 호버 도움말 ───
            // key 규칙: "SequenceNode_{SequenceNodeType}" — NodePaletteItem.HelpKey 와 일치.
            // HelpIcon 의 ToolType binding 으로 lookup.
            ["SequenceNode_Start"] = new ToolHelp
            {
                Name = "Start (시작)",
                Description = "시퀀스의 진입점입니다. 외부 트리거(PLC 신호 / 수동 실행 / 타이머)가 발생하면 이 노드부터 흐름이 시작됩니다.\n\n모든 시퀀스에 정확히 1개의 Start 노드가 존재해야 하며, 여기서 출력된 흐름이 하위 노드들로 전달됩니다. Start 가 없거나 둘 이상이면 시퀀스는 실행되지 않습니다.",
                Usage = "시퀀스 캔버스에 가장 먼저 배치합니다. Start 의 출력 포트를 InputCheck / Inspection / Delay 등 첫 동작 노드에 연결하세요.\n\n전형적 흐름:\nStart → InputCheck(제품 도착 신호) → Inspection → Branch → End"
            },

            ["SequenceNode_End"] = new ToolHelp
            {
                Name = "End (종료)",
                Description = "시퀀스 한 사이클의 종료점입니다. End 노드에 도달하면 사이클이 완료된 것으로 간주하고 결과를 외부(PLC / Web) 로 통보합니다.\n\n정상 종료(OK)와 NG 종료를 구분하려면 Branch 의 각 가지 끝에 End 를 여러 개 배치하는 패턴이 일반적입니다.",
                Usage = "Inspection 결과 분기 끝마다 End:\nBranch.True → OutputAction(OK 램프) → End(OK)\nBranch.False → OutputAction(NG 분배) → End(NG)\n\nRepeat 안에서 End 는 사이클을 빠져나가는 break 역할로도 사용 가능."
            },

            ["SequenceNode_InputCheck"] = new ToolHelp
            {
                Name = "Input Check (입력 신호 검사)",
                Description = "PLC 입력 어드레스(비트 / 워드) 의 값을 읽어 조건을 검사합니다. 검사 결과(True / False) 에 따라 다음 노드로 분기하거나 대기합니다.\n\nBranch 와의 차이: Branch 가 직전 노드 결과(주로 Inspection PASS/FAIL) 를 기준으로 한다면, InputCheck 는 외부 신호(센서·광커튼·작업자 버튼 등) 가 기준입니다.",
                Usage = "예: '제품 도착 신호 X0 가 ON 인가?' 검사 후\n• True 가지 → Inspection (실제 검사 시작)\n• False 가지 → Delay(50ms) → 다시 InputCheck (폴링 루프)\n\n타임아웃 옵션으로 무한 대기 방지.",
                Parameters = new Dictionary<string, string>
                {
                    ["DeviceId"] = "검사할 외부 디바이스 식별자.\n• MainPLC: AppSetup 에서 설정된 기본 PLC\n• ADLink_* / Advantech_*: 등록된 IO 보드\n\nIO 보드 선택 시 주소 입력 형식이 채널 번호로 자동 전환됩니다.",
                    ["PlcAddress"] = "PLC: 벤더별 어드레스 (예: X0, M100, D200, %MX0.0).\nIO 보드: 채널 번호 (예: 0, 5, 15).\n\n비트 디바이스 (X/Y/M 등) + Bit 모드 = 비트 검사,\n워드 디바이스 (D/W 등) + Word 모드 = 정수 비교.",
                    ["CheckMode"] = "검사 모드:\n• BitOn: 비트가 1 일 때 True\n• BitOff: 비트가 0 일 때 True\n• WordEquals: 워드 == CompareValue\n• WordGreaterThan / WordLessThan: 비교 연산",
                    ["CompareValue"] = "Word 모드에서 비교할 정수 값. Bit 모드에서는 사용하지 않습니다.",
                    ["TimeoutMs"] = "조건이 만족될 때까지 대기할 최대 시간 (밀리초).\n• -1: 무제한 대기 (조건 만족까지 무한 폴링)\n• 1000: 1초 후 시간 초과 시 False 분기\n• 0: 한 번만 확인 후 즉시 결과 반환"
                }
            },

            ["SequenceNode_OutputAction"] = new ToolHelp
            {
                Name = "Output Action (출력 신호 발생)",
                Description = "PLC 출력 어드레스에 비트 / 워드 값을 씁니다. 검사 결과 알림(OK / NG 램프), 분배기 액추에이터 트리거, 컨베이어 정지·재가동 등 외부 장비 제어에 사용됩니다.",
                Usage = "결과 분기 직후 신호 발생:\nBranch.True  → OutputAction(Y0 = ON, OK 램프)\nBranch.False → OutputAction(Y1 = ON, NG 분배기)\n\n펄스 출력이 필요한 경우:\nOutputAction(ON) → Delay(100ms) → OutputAction(OFF) 으로 폭 제어.",
                Parameters = new Dictionary<string, string>
                {
                    ["DeviceId"] = "출력 대상 디바이스. PLC 또는 IO 보드 선택 (InputCheck 와 동일).\nIO 보드는 Bit 출력만 지원합니다.",
                    ["PlcAddress"] = "PLC: 벤더별 어드레스 / IO 보드: 채널 번호.\n워드 출력은 D/W 영역 등 워드 디바이스 사용.",
                    ["OutputDataType"] = "쓸 데이터 타입:\n• Bit: 1 비트 (ON/OFF)\n• Int16 (Word): 16-bit 정수\n• Int32 (DWord): 32-bit 정수\n• Float: IEEE 754 32-bit 부동소수\n\nIO 보드는 Bit 만 가능 — 그 외는 자동으로 숨겨집니다.",
                    ["BitValue"] = "Bit 모드에서 출력할 값 (True=ON, False=OFF).",
                    ["WordValue"] = "Word / Int16 / Int32 모드에서 출력할 정수값.",
                    ["FloatValue"] = "Float 모드에서 출력할 실수값. IEEE 754 형식으로 32-bit 메모리에 기록됩니다."
                }
            },

            ["SequenceNode_Inspection"] = new ToolHelp
            {
                Name = "Inspection (비전 검사)",
                Description = "현재 로드된 레시피의 비전 도구 시퀀스를 실행하고 결과(PASS / FAIL + 측정값) 를 반환합니다.\n\n카메라 그랩 → 도구 파이프라인(전처리 → 패턴매칭 → 측정 등) → 판정의 한 사이클이 이 노드 안에서 완결됩니다. 결과는 후속 Branch / OutputAction 에서 변수로 사용 가능.",
                Usage = "표준 흐름:\nStart → InputCheck(제품 도착) → Inspection → Branch(결과 PASS/FAIL) → End\n\n멀티-스텝 검사:\nRepeat(N=4) { StepChange(idx) → Inspection } 로 한 제품의 여러 위치를 순회."
            },

            ["SequenceNode_Branch"] = new ToolHelp
            {
                Name = "Branch (조건 분기)",
                Description = "이전 노드의 결과(주로 Inspection 의 PASS / FAIL 또는 사용자 정의 변수) 를 기준으로 흐름을 두 가지로 나눕니다.\n\nTrue / False 출력 포트가 각각 다른 하위 노드로 연결됩니다. 외부 신호 기반 분기가 필요하면 InputCheck 를 대신 사용하세요.",
                Usage = "Inspection 직후 표준 패턴:\nInspection → Branch\n  ├ True  → OutputAction(OK) → End\n  └ False → OutputAction(NG) → End\n\n다중 조건은 Branch 를 직렬로 연결하거나 InputCheck 와 조합.",
                Parameters = new Dictionary<string, string>
                {
                    ["BranchOnAllCameras"] = "분기 판정 기준:\n• 체크 (활성): 등록된 모든 카메라의 Inspection 결과가 OK 일 때만 True. 한 카메라라도 NG 면 False.\n• 해제 (기본): 직전 Inspection 노드 1개의 결과로만 분기.\n\n다중 카메라 검사가 모두 통과해야 하는 라인에서는 활성, 단일 검사 흐름에서는 해제 권장."
                }
            },

            ["SequenceNode_Delay"] = new ToolHelp
            {
                Name = "Delay (시간 지연)",
                Description = "지정한 시간(밀리초) 동안 흐름을 멈췄다가 다음 노드로 진행합니다.\n\n액추에이터 동작 완료 대기, 카메라 그랩 후 진동 안정화, 폴링 간격 확보 등에 사용됩니다.",
                Usage = "진동 안정화:\nOutputAction(컨베이어 정지) → Delay(200ms) → Inspection\n\n폴링 간격:\nInputCheck → Delay(50ms) → 다시 InputCheck (루프)\n\n튜닝 가이드: 너무 짧으면 흔들림에 의한 검사 노이즈, 너무 길면 택트 타임 손실 — 현장에서 측정 후 결정.",
                Parameters = new Dictionary<string, string>
                {
                    ["DelayMs"] = "지연 시간 (밀리초).\n• 50~100: 폴링 루프 간격\n• 200~500: 진동 안정화 / 액추에이터 응답 대기\n• 1000+: 컨베이어 큰 이송 대기\n\n0 이하 입력 시 즉시 통과 (효과 없음)."
                }
            },

            ["SequenceNode_WorkOrderComplete"] = new ToolHelp
            {
                Name = "WO Complete (WO 완료 시)",
                Description = "작업지시(WO)가 완료되면 자동 운전은 진행 중인 사이클을 끝낸 뒤 멈춥니다. 이 노드는 그때 한 번만 실행되는 별도 시작점으로, 설비에 \"WO 완료\" 신호를 보내 다음 제품 투입을 멈추게 할 때 씁니다.\n\nWO 완료는 Web 서버가 판정하므로 Web 연동 레시피로 작업지시를 선택해 운전할 때만 실행됩니다. 수동 [정지]·오류 정지에서는 실행되지 않습니다.",
                Usage = "운전 흐름(Start 쪽)과 선으로 잇지 말고 따로 둡니다. 시퀀스에 하나만 둘 수 있습니다.\n\n펄스 신호:\nWO Complete → Output Action(Y20 = ON) → Delay(500ms) → Output Action(Y20 = OFF)\n\n계속 켜 두는 신호:\nWO Complete → Output Action(Y20 = ON)\n이때는 다음 운전을 시작할 때 꺼지도록 운전 흐름 앞쪽(Start 다음)에 Output Action(Y20 = OFF) 를 두세요.\n\n이 노드 뒤에는 Output Action · Delay · End 만 쓸 수 있고, 전체가 10초 안에 끝나야 합니다."
            },

            ["SequenceNode_Repeat"] = new ToolHelp
            {
                Name = "Repeat (반복 루프)",
                Description = "내부 노드 그룹을 지정 횟수(N회) 만큼 또는 조건이 만족될 때까지 반복 실행합니다.\n\n다중 위치 검사, 재시도 로직, 폴링 루프(신호가 들어올 때까지 대기) 등에 사용됩니다. 무한 루프 방지를 위해 항상 최대 반복 횟수 또는 타임아웃을 설정하세요.",
                Usage = "다중 위치 순회 검사:\nRepeat(N=4) {\n  StepChange(idx=loopIndex) → Inspection\n}\n\n재시도 로직:\nRepeat(N=3) {\n  Inspection → Branch(PASS) → break\n  Branch(FAIL) → Delay(500ms) → 재시도\n}",
                Parameters = new Dictionary<string, string>
                {
                    ["RepeatCount"] = "최대 반복 횟수.\n• 양수 (1 이상): 명시 횟수만큼 반복 후 종료.\n• -1: 무한 반복 — 폴링 루프나 상시 모니터링용. Reset / InputCheck timeout 으로 종료 보장 필요.\n\n0 이하의 다른 값은 의미 없음 (1 회만 실행)."
                }
            },

            ["SequenceNode_RecipeChange"] = new ToolHelp
            {
                Name = "Recipe Change (레시피 전환)",
                Description = "현재 로드된 비전 레시피를 다른 레시피로 교체합니다.\n\n동일 라인에서 다품종 생산 시 제품 변경(작업지시 변경) 시점에 사용합니다. 전환 시 도구 인스턴스가 재초기화되므로 Fixture 기준점도 새로 설정됩니다 — 첫 검사는 reference 캡처용으로 활용.",
                Usage = "품종 변경 자동화:\nStart → InputCheck(품종 변경 신호 X10) → RecipeChange(RecipeId=2) → Inspection\n\nWeb WorkOrder 연동 환경:\n작업지시 선택 시 시스템이 자동으로 권장 레시피로 RecipeChange 트리거 — 작업자 수동 개입 불필요.",
                Parameters = new Dictionary<string, string>
                {
                    ["DeviceId"] = "Signal / Index 를 읽을 디바이스. PLC 또는 IO 보드.\nIO 보드 선택 시 Signal=채널 비트, Index=포트 번호로 해석.",
                    ["RecipeSignalAddress"] = "(선택) 레시피 변경 트리거 신호 주소.\n• 설정 시: 신호 조건 만족할 때만 Index 를 읽어 레시피 교체.\n• 미설정 시: 매 통과 시 Index 를 읽어 자동 동기화.\n\n빈도 높은 폴링 환경에서는 신호 기반이 효율적.",
                    ["RecipeSignalCheckMode"] = "신호 검사 모드 (InputCheck 와 동일):\n• BitOn / BitOff: 1 비트 검사\n• WordEquals / GreaterThan / LessThan: 워드 비교",
                    ["RecipeSignalCompareValue"] = "Word 모드에서 비교할 정수값.",
                    ["RecipeIndexAddress"] = "레시피 인덱스를 담은 워드 주소.\n• PLC: D-영역 워드 주소 (예: D210).\n• IO 보드: 포트 번호 (32-bit ReadPort).\n\n읽은 정수를 레시피 목록 인덱스로 사용 — 현재 레시피와 다르면 교체."
                }
            },

            ["SequenceNode_StepChange"] = new ToolHelp
            {
                Name = "Step Change (단계 변경)",
                Description = "현재 레시피 내에서 다음 검사 단계(InspectionStep) 로 전환합니다.\n\n한 제품에 대해 다중 위치 / 다중 카메라 검사를 순차 수행할 때 단계 인덱스를 명시적으로 변경합니다. RecipeChange 와 달리 레시피는 유지되고 단계만 이동하므로 도구 인스턴스 / Fixture 기준이 보존됩니다.",
                Usage = "멀티-스텝 순회:\nRepeat(N=3) {\n  StepChange(idx=0) → Inspection\n  StepChange(idx=1) → Inspection\n  StepChange(idx=2) → Inspection\n}\n\n분배 기반 다음 위치 이동:\nOutputAction(분배 액추에이터) → Delay(300ms) → StepChange → Inspection",
                Parameters = new Dictionary<string, string>
                {
                    ["DeviceId"] = "Signal / Index 를 읽을 디바이스. RecipeChange 와 동일 패턴.",
                    ["StepSignalAddress"] = "(선택) 단계 변경 트리거 신호. RecipeChange.RecipeSignalAddress 와 같은 의미 — 만족 시에만 Index 를 읽어 단계 이동.",
                    ["StepSignalCheckMode"] = "신호 검사 모드 (Bit/Word).",
                    ["StepSignalCompareValue"] = "Word 모드 비교값.",
                    ["StepIndexAddress"] = "단계 인덱스를 담은 워드 주소. 미설정 시 항상 0번 단계.\n\n예: Inspection 카메라가 한 라인에 3개 있고 PLC 가 현재 위치를 D211 워드에 0/1/2 로 기록하면, 이 주소로 단계 자동 이동."
                }
            }
        };

        #endregion

        /// <summary>
        /// 도구 타입으로 도움말 정보 가져오기
        /// </summary>
        public static ToolHelp? GetToolHelp(string toolType) => GetToolHelp(toolType, PlcEnabled);

        internal static ToolHelp? GetToolHelp(string toolType, bool plcEnabled)
        {
            if (!plcEnabled && _ioOnlyHelp.Value.TryGetValue(toolType, out var ioOnly))
                return ioOnly;
            return _toolHelp.TryGetValue(toolType, out var help) ? help : null;
        }

        /// <summary>
        /// 파라미터 도움말 가져오기
        /// </summary>
        public static string? GetParameterHelp(string toolType, string parameterName)
        {
            if (GetToolHelp(toolType) is { Parameters: { } parameters } &&
                parameters.TryGetValue(parameterName, out var paramHelp))
            {
                return paramHelp;
            }
            return null;
        }

        #region IO 보드 전용 문구 (PLC 연동 확장 옵션 없음)

        /// <summary>
        /// PLC 연동 확장 옵션 — false 면 시퀀스 노드 · Result 도구 도움말을 IO 보드 기준 문구로 바꿔 보여 준다.
        /// VMS · VisionSetup App 이 시작 시 라이선스 옵션으로 set (AppSetup 은 Linked Compile 이라 기본값 그대로).
        /// </summary>
        public static bool PlcEnabled { get; set; } = true;

        /// <summary>
        /// PLC 연동 확장 옵션이 없을 때(기본 구성) 대신 보여 줄 도움말 — PLC 주소 · 워드 예시 없이 IO 보드 채널 기준.
        /// 원본(_toolHelp)을 복사해 바뀌는 칸만 덮어쓴다.
        /// </summary>
        private static readonly Lazy<Dictionary<string, ToolHelp>> _ioOnlyHelp = new(BuildIoOnlyHelp);

        private static Dictionary<string, ToolHelp> BuildIoOnlyHelp()
        {
            var result = new Dictionary<string, ToolHelp>();

            void Override(string key, Action<ToolHelp> edit)
            {
                var src = _toolHelp[key];
                var copy = new ToolHelp
                {
                    Name = src.Name,
                    Description = src.Description,
                    Usage = src.Usage,
                    CognexEquivalent = src.CognexEquivalent,
                    Parameters = src.Parameters == null ? null : new Dictionary<string, string>(src.Parameters),
                    Results = src.Results
                };
                edit(copy);
                result[key] = copy;
            }

            Override("ResultTool", h =>
            {
                h.Usage = "검사 파이프라인의 마지막 단계에서 사용됩니다. 여러 도구의 성공/실패 결과를 논리 연산으로 결합하여 최종 판정을 내립니다.\n\n[IO 출력 위치 안내]\n• 최종 OK/NG 를 IO 보드로 내보내는 설정은 이 도구가 아니라 시퀀스 에디터에서 합니다 — Branch(AllInspectionsOk) → Output Action 노드로 결과 채널을 켭니다.";
                h.Parameters?.Remove("PlcMappings");
            });

            Override("CodeReaderTool", h =>
            {
                if (h.Parameters != null && h.Parameters.TryGetValue("ParseGs1", out var gs1))
                    h.Parameters["ParseGs1"] = gs1.Replace(" (PLC 매핑 가능)", string.Empty);
            });

            Override("SequenceNode_Start", h =>
                h.Description = "시퀀스의 진입점입니다. 자동 운전(AUTO RUN)을 시작하면 이 노드부터 흐름이 시작됩니다. 외부 신호(IO 보드 입력)를 기다리려면 Start 다음에 Input Check 를 둡니다.\n\n모든 시퀀스에 정확히 1개의 Start 노드가 존재해야 하며, 여기서 출력된 흐름이 하위 노드들로 전달됩니다. Start 가 없거나 둘 이상이면 시퀀스는 실행되지 않습니다.");

            Override("SequenceNode_End", h =>
                h.Description = "시퀀스 한 사이클의 종료점입니다. End 노드에 도달하면 사이클이 완료된 것으로 간주하고 결과를 Web 등 외부로 통보합니다.\n\n정상 종료(OK)와 NG 종료를 구분하려면 Branch 의 각 가지 끝에 End 를 여러 개 배치하는 패턴이 일반적입니다.");

            Override("SequenceNode_InputCheck", h =>
            {
                h.Description = "IO 보드 입력 채널의 값(ON / OFF)을 읽어 조건을 검사합니다. 검사 결과(True / False) 에 따라 다음 노드로 분기하거나 대기합니다.\n\nBranch 와의 차이: Branch 가 직전 노드 결과(주로 Inspection PASS/FAIL) 를 기준으로 한다면, InputCheck 는 외부 신호(센서·광커튼·작업자 버튼 등) 가 기준입니다.";
                h.Usage = "예: '제품 도착 신호(입력 채널 0)가 ON 인가?' 검사 후\n• True 가지 → Inspection (실제 검사 시작)\n• False 가지 → Delay(50ms) → 다시 InputCheck (폴링 루프)\n\n타임아웃 옵션으로 무한 대기 방지.";
                h.Parameters = new Dictionary<string, string>
                {
                    ["DeviceId"] = "검사할 IO 보드 — 시스템 설정(AppSetup)에서 등록한 보드 (ADLink_* / Advantech_*).",
                    ["PlcAddress"] = "IO 보드 입력 채널 번호 (예: 0, 5, 15).",
                    ["CheckMode"] = "검사 모드:\n• BitOn: 신호가 ON 일 때 True\n• BitOff: 신호가 OFF 일 때 True\n• BitRisingEdge: OFF → ON 으로 바뀌는 순간 True\n• BitFallingEdge: ON → OFF 로 바뀌는 순간 True",
                    ["TimeoutMs"] = _toolHelp["SequenceNode_InputCheck"].Parameters!["TimeoutMs"]
                };
            });

            Override("SequenceNode_OutputAction", h =>
            {
                h.Description = "IO 보드 출력 채널을 켜거나 끕니다. 검사 결과 알림(OK / NG 램프), 분배기 액추에이터 트리거, 컨베이어 정지·재가동 등 외부 장비 제어에 사용됩니다.";
                h.Usage = "결과 분기 직후 신호 발생:\nBranch.True  → OutputAction(채널 0 = ON, OK 램프)\nBranch.False → OutputAction(채널 1 = ON, NG 분배기)\n\n펄스 출력이 필요한 경우:\nOutputAction(ON) → Delay(100ms) → OutputAction(OFF) 으로 폭 제어.";
                h.Parameters = new Dictionary<string, string>
                {
                    ["DeviceId"] = "출력 대상 IO 보드 (InputCheck 와 동일).",
                    ["PlcAddress"] = "IO 보드 출력 채널 번호 (예: 0, 1).",
                    ["OutputDataType"] = "IO 보드는 Bit(ON / OFF) 출력만 지원합니다.",
                    ["BitValue"] = "출력할 값 (True=ON, False=OFF)."
                };
            });

            Override("SequenceNode_WorkOrderComplete", h =>
                h.Usage = "운전 흐름(Start 쪽)과 선으로 잇지 말고 따로 둡니다. 시퀀스에 하나만 둘 수 있습니다.\n\n펄스 신호:\nWO Complete → Output Action(채널 5 = ON) → Delay(500ms) → Output Action(채널 5 = OFF)\n\n계속 켜 두는 신호:\nWO Complete → Output Action(채널 5 = ON)\n이때는 다음 운전을 시작할 때 꺼지도록 운전 흐름 앞쪽(Start 다음)에 Output Action(채널 5 = OFF) 를 두세요.\n\n이 노드 뒤에는 Output Action · Delay · End 만 쓸 수 있고, 전체가 10초 안에 끝나야 합니다.");

            Override("SequenceNode_Repeat", h =>
            {
                if (h.Parameters != null)
                    h.Parameters["RepeatCount"] = "최대 반복 횟수.\n• 양수 (1 이상): 명시 횟수만큼 반복 후 종료.\n• -1: 무한 반복 — 폴링 루프나 상시 모니터링용. InputCheck timeout 으로 종료 보장 필요.\n\n0 이하의 다른 값은 의미 없음 (1 회만 실행).";
            });

            Override("SequenceNode_RecipeChange", h =>
            {
                h.Usage = "품종 변경 자동화:\nStart → InputCheck(품종 변경 신호, 입력 채널 10) → RecipeChange(RecipeId=2) → Inspection\n\nWeb WorkOrder 연동 환경:\n작업지시 선택 시 시스템이 자동으로 권장 레시피로 RecipeChange 트리거 — 작업자 수동 개입 불필요.";
                h.Parameters = new Dictionary<string, string>
                {
                    ["DeviceId"] = "Signal / Index 를 읽을 IO 보드. Signal = 입력 채널, Index = 포트 번호로 해석.",
                    ["RecipeSignalAddress"] = "(선택) 레시피 변경 트리거 신호 채널.\n• 설정 시: 신호 조건 만족할 때만 Index 를 읽어 레시피 교체.\n• 미설정 시: 매 통과 시 Index 를 읽어 자동 동기화.",
                    ["RecipeSignalCheckMode"] = "신호 검사 모드 (BitOn / BitOff).",
                    ["RecipeIndexAddress"] = "레시피 인덱스를 읽을 IO 보드 포트 번호 (32-bit ReadPort).\n\n읽은 정수를 레시피 목록 인덱스로 사용 — 현재 레시피와 다르면 교체."
                };
            });

            Override("SequenceNode_StepChange", h =>
            {
                h.Parameters = new Dictionary<string, string>
                {
                    ["DeviceId"] = "Signal / Index 를 읽을 IO 보드. RecipeChange 와 동일 패턴.",
                    ["StepSignalAddress"] = "(선택) 단계 변경 트리거 신호 채널. RecipeChange.RecipeSignalAddress 와 같은 의미 — 만족 시에만 Index 를 읽어 단계 이동.",
                    ["StepSignalCheckMode"] = "신호 검사 모드 (BitOn / BitOff).",
                    ["StepIndexAddress"] = "단계 인덱스를 읽을 IO 보드 포트 번호. 미설정 시 항상 0번 단계.\n\n예: 설비가 현재 위치를 포트 입력에 0/1/2 로 내보내면, 이 포트로 단계 자동 이동."
                };
            });

            return result;
        }

        #endregion
    }

    /// <summary>
    /// 도구 도움말 정보
    /// </summary>
    public class ToolHelp
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string Usage { get; set; } = "";
        public string CognexEquivalent { get; set; } = "";
        public Dictionary<string, string>? Parameters { get; set; }

        /// <summary>
        /// Run Results 의 Data 키별 의미. 키 순서대로 도움말 팝업 "결과값 보는 법" 섹션에 표시.
        /// </summary>
        public Dictionary<string, string>? Results { get; set; }
    }
}

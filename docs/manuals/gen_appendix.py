# 부록 HTML 생성 — docs/manuals/src/11_appendix.html
#   A. 단축키  B. 비전 도구 파라미터 전체표 (docs/gs/pipeline/_tool_params.json 에서)  C. 검사 결과 값 이름
import json, io, os, html
HERE = os.path.dirname(os.path.abspath(__file__))
PARAMS = os.path.normpath(os.path.join(HERE, "..", "gs", "pipeline", "_tool_params.json"))
OUT = os.path.join(HERE, "src", "11_appendix.html")
tools = json.load(io.open(PARAMS, encoding="utf-8"))
# 기본판(인증 범위) 매뉴얼에서 빼는 파라미터 — 확장 옵션(로봇 연동)에서만 보이는 Robot Transform 항목
def in_scope_param(name):
    return not (name.startswith("Robot") or name == "EnableRobotTransform")
for t in tools:
    if t.get("params"): t["params"] = [p for p in t["params"] if in_scope_param(p["param"])]

DESC = {
  "ThresholdValue":"이진화 임계값. 픽셀값이 이 값보다 크면 전경(흰색)으로 처리(Threshold Type 이 Binary 일 때)","ThresholdType":"이진화 방식(Binary · BinaryInv · Trunc · ToZero · ToZeroInv). BinaryInv 는 임계값보다 어두운 픽셀이 흰색","MaxValue":"이진화 시 전경에 적용할 값(보통 255)","UseOtsu":"Otsu 자동 임계값 사용(체크 시 Threshold Value 무시)","UseAdaptive":"적응형 이진화(국소 영역별 임계값 — 조명 불균일에 강함)","BlockSize":"적응형 이진화 국소 블록 크기(홀수)","CValue":"적응형 이진화 보정 상수(클수록 전경 감소)",
  "BlurType":"블러 종류(Average · Gaussian · Median · Bilateral)","KernelSize":"커널 크기(홀수). 클수록 강한 평활화","SigmaX":"가우시안 X 표준편차(0 이면 커널에서 자동)","SigmaY":"가우시안 Y 표준편차(0 이면 SigmaX 사용)",
  "Operation":"연산 종류","KernelWidth":"구조 요소(커널) 너비","KernelHeight":"구조 요소(커널) 높이","Iterations":"연산 반복 횟수",
  "Method":"에지 검출 방법(Canny · Sobel · Scharr · Laplacian)","CannyThreshold1":"Canny 하위(연결) 임계값","CannyThreshold2":"Canny 상위(강한 에지) 임계값","CannyApertureSize":"Canny 가 밝기 기울기를 계산할 때 쓰는 커널 크기(홀수, Method 가 Canny 일 때만 쓰임)","L2Gradient":"정확한 L2 그래디언트 사용(정밀도↑ 속도↓)","ClipLimit":"CLAHE 대비 제한값","TileGridWidth":"CLAHE 타일 격자 가로 분할 수","TileGridHeight":"CLAHE 타일 격자 세로 분할 수",
  "UseInternalThreshold":"도구 안에서 이진화를 수행(외부 전처리 불필요)","SegmentationPolarity":"전경 극성(밝은 블롭 / 어두운 블롭)","MinArea":"검출 최소 면적(px)","MaxArea":"검출 최대 면적(px)","EnableJudgment":"이 도구의 OK/NG 판정 사용","UseAreaJudgment":"면적 기준 판정 사용","ExpectedArea":"기준(목표) 면적","AreaTolerancePlus":"면적 상한 허용오차(+)","AreaToleranceMinus":"면적 하한 허용오차(−)","UseCountJudgment":"블롭 개수 기준 판정 사용","CountMode":"개수 판정 모드(같음 · 이상 · 이하 · 범위 · 공차)","ExpectedCount":"기준 개수","ExpectedCountMax":"개수 상한(범위 모드)","CountUpperTol":"기준 개수 위쪽 허용 개수(공차 모드)","CountLowerTol":"기준 개수 아래쪽 허용 개수(공차 모드)","DrawContours":"윤곽선 오버레이","DrawBoundingBox":"외접 사각형 표시","DrawCenterPoint":"중심점 표시","DrawLabels":"번호/라벨 표시",
  "SearchWidth":"탐색(투영) 폭","SearchAxis":"탐색 축 방향","Polarity":"에지 극성(밝→어두 · 어두→밝 · 모두)","EdgeThreshold":"에지로 인정할 최소 강도","FilterHalfWidth":"에지 필터 반폭(노이즈 평활)","Mode":"동작 모드","MaxEdges":"검출할 최대 에지 수","ScorerMode":"에지 점수 산정 방식","SelectionMode":"사용할 에지 선택 방식(첫 · 최강 · 마지막 등)","ProjectionMode":"프로파일 투영 방식","UseGaussianFilter":"가우시안 필터 적용","GaussianSigma":"가우시안 시그마","UseNormalizedContrast":"대비 정규화","SubPixelMethod":"서브픽셀 보간 방식","NumCalipers":"캘리퍼 개수(많을수록 정밀 · 느림)","SearchLength":"캘리퍼 탐색 길이","FitMethod":"피팅 방법(최소제곱 · RANSAC)","RansacThreshold":"RANSAC 인라이어 허용오차","MinFoundCalipers":"유효로 인정할 최소 캘리퍼 수","ExpectedRadius":"예상 반지름","StartAngle":"탐색 시작 각도","EndAngle":"탐색 종료 각도","SearchDirection":"에지 탐색 방향(내→외 · 외→내)","CenterPoint.X":"예상 중심 X","CenterPoint.Y":"예상 중심 Y",
  "AngleStep":"각도 탐색 간격","MinScale":"최소 스케일","MaxScale":"최대 스케일","ScaleStep":"스케일 탐색 간격","ScoreThreshold":"매칭 점수 임계값(이상이면 검출)","MaxInstances":"최대 검출 개수","NmsDistanceFactor":"중복 검출 억제 거리 계수","NumPyramidLevels":"이미지 피라미드 레벨 수","TopCandidates":"정밀화할 상위 후보 수","UseSearchRegion":"탐색 영역 제한 사용","SearchRegionX":"탐색 영역 X","SearchRegionY":"탐색 영역 Y","SearchRegionWidth":"탐색 영역 너비","SearchRegionHeight":"탐색 영역 높이","UseContrastInvariant":"명암 반전에도 매칭","IsAutoTuneEnabled":"파라미터 자동 튜닝","AngleStart":"각도 탐색 시작","AngleExtent":"각도 탐색 범위","Greediness":"탐욕도(높을수록 빠르나 정확도↓)","NumLevels":"피라미드 레벨 수","CannyLow":"모델 에지 추출 하위 임계값","CannyHigh":"모델 에지 추출 상위 임계값","MaxModelPoints":"모델 특징점 최대 수","CurvatureWeight":"곡률 가중치","MinCoverage":"특징점 일치 비율 하한(반쪽 매칭 차단, 0 = 끔)",
  "CodeReaderMode":"판독할 코드 종류(Auto · QRCode · Barcode1D · DataMatrix · PDF417)","MaxCodeCount":"한 화면에서 판독할 최대 코드 수","TryHarder":"저품질 코드 정밀 탐색","UseLocalization":"DataMatrix 후보 지역화","EnableVerification":"판독 결과 검증(기대값 비교)","ExpectedText":"기대 문자열","UseRegexMatch":"정규식으로 검증","ParseGs1":"GS1 AI 파싱","EnableQualityGrading":"인쇄 품질 등급화","MinPassGrade":"합격 최소 품질 등급","DrawOverlay":"결과 오버레이 표시",
  "OcrEngine":"OCR 엔진(Tesseract · PPOcrOnnx)","Language":"인식 언어","PageSegMode":"페이지 분할 모드","EngineMode":"엔진 모드","CharacterWhitelist":"허용 문자 집합","MaxSideLen":"입력 이미지 최대 변 길이","CustomDetModelPath":"커스텀 검출 모델 경로","CustomRecModelPath":"커스텀 인식 모델 경로","CustomDictPath":"커스텀 문자 사전 경로","ConfidenceThreshold":"신뢰도 임계값","AutoPreprocess":"자동 전처리","InvertImage":"명암 반전 후 인식","TargetTextHeight":"목표 글자 높이(0 = 자동)","DenoiseLevel":"노이즈 제거 강도","DotMatrixMode":"도트매트릭스(각인) 문자 모드","TessdataPath":"Tesseract tessdata 경로",
  "ModelPath":"모델 파일(.onnx) 경로([폴더] 버튼으로 선택)","InputSize":"모델 입력 크기(px)","IouThreshold":"박스 중복 제거 IoU 임계값","UseROI":"ROI 안에서만 실행",
  "MinCircularity":"최소 원형도(4π×면적÷둘레², 원=1.0) — 이보다 낮은 덩어리는 개수·면적에서 제외","MaxCircularity":"최대 원형도 — 이보다 원에 가까운 덩어리를 제외","MinConvexity":"최소 볼록도(면적÷볼록 껍질 면적) — 오목하게 패인 덩어리를 제외","ExpectedValue":"판정 기준값(거리 · 각도 · 높이 등)","ToleranceMinus":"기준값 아래쪽 허용오차","TolerancePlus":"기준값 위쪽 허용오차","MaxFlatness":"합격 최대 평탄도(mm)","MaxStraightness":"합격 최대 직진도(mm)","MinConfidence":"합격 최소 정합 신뢰도(0~1)","UseSizeJudgment":"클러스터 크기(길이 · 폭) 판정 사용","ExpectedLength":"기준 길이(mm)","ExpectedWidth":"기준 폭(mm)","SizeToleranceMinus":"크기 하한 허용오차","SizeTolerancePlus":"크기 상한 허용오차","DistanceThreshold":"직선으로 인정할 점의 최대 거리(mm)","MinInliers":"직선으로 인정할 최소 점 개수",
}
# 같은 속성 이름을 여러 도구가 쓰는 경우의 도구별 설명 (설정 XAML 파일 이름, 속성 이름)
DESC_TOOL = {
  ("CaliperToolSettings.xaml","ExpectedWidth"):"엣지 쌍의 기대 폭(px) — Mode 가 EdgePair 일 때만 사용",
  ("CaliperToolSettings.xaml","WidthTolerance"):"기대 폭의 허용 오차(±px) — 이 범위 안의 엣지 쌍만 채택",
  ("PointCloudClusterToolSettings.xaml","UseCountJudgment"):"덩어리 개수 기준 판정 사용",
  ("PointCloudClusterToolSettings.xaml","CountMode"):"개수 판정 모드(같음 · 이상 · 이하 · 범위)",
  ("PointCloudClusterToolSettings.xaml","Tolerance"):"이 거리(mm) 안의 점을 같은 덩어리로 묶음",
  ("OCRToolSettings.xaml","OutputFormatPreset"):"출력 형식 강제(기본 '(없음 — 형식 무시)')",
  ("OCRToolSettings.xaml","CustomOutputFormat"):"직접 입력하는 출력 형식(한 줄에 하나)",
  ("DetectionToolSettings.xaml","ClassNamesText"):"모델의 클래스 이름. 모델에 클래스 정보가 있으면 목록으로 표시되고, 없으면 쉼표로 구분해 입력",
  ("DetectionToolSettings.xaml","NgClassesText"):"결함으로 볼 클래스 — 고른 클래스가 한 건이라도 검출되면 NG",
  ("DetectionToolSettings.xaml","ClassThresholds"):"클래스별 신뢰도 임계값(Use Per-Class Thresholds 를 켰을 때)",
  ("DetectionToolSettings.xaml","DotDetectionMethod"):"점(dot) 검출 방식",
  ("DetectionToolSettings.xaml","DotPatternMetric"):"점 배치의 각도를 재는 방식",
  ("DetectionToolSettings.xaml","DotPreprocessMode"):"저대비 점을 위한 전처리 방식",
  ("DetectionToolSettings.xaml","DotThresholdMode"):"점 이진화 방식",
  ("DetectionToolSettings.xaml","DotExpectations"):"클래스별 기대 점 개수 ± 공차, 각도 검사(기준 각도 ± 공차)",
  ("ClassifyToolSettings.xaml","ClassNamesText"):"모델의 클래스 이름. 모델에 클래스 정보가 있으면 목록으로 표시되고, 없으면 쉼표로 구분해 입력",
  ("ClassifyToolSettings.xaml","OkClasses"):"양품으로 볼 클래스 — 지정하면 그 클래스로 분류되고 신뢰도도 임계값 이상일 때만 OK",
  ("AnomalyToolSettings.xaml","CalibrationFolder"):"임계값 자동 계산에 쓸 정상 이미지 폴더",
  ("AnomalyToolSettings.xaml","CalibrationSigma"):"임계값 = 정상 점수 평균 + k × 표준편차 의 k",
  ("Geometry3DToolSettings.xaml","PointSource"):"점을 직접 넣을지(수동 입력), 연결한 PointCloud Cluster 의 덩어리 중심을 쓸지",
  ("Geometry3DToolSettings.xaml","PointA"):"수동 입력 점 A 의 픽셀 좌표",
  ("Geometry3DToolSettings.xaml","PointB"):"수동 입력 점 B 의 픽셀 좌표",
  ("Geometry3DToolSettings.xaml","ClusterA"):"연결 소스에서 고르는 덩어리 A",
  ("Geometry3DToolSettings.xaml","ClusterB"):"연결 소스에서 고르는 덩어리 B",
  ("PhotometricStereoToolSettings.xaml","LightDirection"):"조명 방향 벡터(조명마다)",
  ("PhotometricStereoToolSettings.xaml",""):"그 조명에서 찍은 이미지 경로(조명마다)",
  ("MultiStepAlignToolSettings.xaml","PointASource"):"A 점을 낼 스텝과 Feature Match 도구",
  ("MultiStepAlignToolSettings.xaml","PointBSource"):"B 점을 낼 스텝과 Feature Match 도구",
}
# Expert Mode 를 켜야 보이는 칸 — 각 설정 XAML 의 IsExpertMode 바인딩 기준
EXPERT = {
  "CaliperToolSettings.xaml": "SearchWidth SearchAxis MaxEdges ProjectionMode UseGaussianFilter GaussianSigma UseNormalizedContrast SubPixelMethod",
  "LineFitToolSettings.xaml": "FitMethod RansacThreshold MinFoundCalipers",
  "CircleFitToolSettings.xaml": "StartAngle EndAngle FitMethod",
  "ShapeMatchToolSettings.xaml": "AngleStep MinScale MaxScale ScaleStep NumPyramidLevels TopCandidates",
  "FeatureMatchToolSettings.xaml": "AngleStart AngleExtent MinScale MaxScale AngleStep ScaleStep Greediness NumLevels NmsDistanceFactor CannyLow CannyHigh MaxModelPoints CurvatureWeight",
  "OCRToolSettings.xaml": "Language PageSegMode EngineMode CharacterWhitelist MaxSideLen CustomDetModelPath CustomRecModelPath CustomDictPath ConfidenceThreshold AutoPreprocess InvertImage TargetTextHeight DenoiseLevel DotMatrixMode OutputFormatPreset CustomOutputFormat EnableVerification ExpectedText UseRegexMatch TessdataPath",
  "OCVToolSettings.xaml": "InvertImage MinCharHeight MaxCharHeight MinCharWidth",
  "CodeReaderToolSettings.xaml": "EnableVerification ExpectedText UseRegexMatch ParseGs1 EnableQualityGrading MinPassGrade",
  "ColorExtractToolSettings.xaml": "HueMin HueMax SaturationMin SaturationMax ValueMin ValueMax",
  "ColorMatchToolSettings.xaml": "MeanL MeanA MeanB",
}
EXPERT = {k: set(v.split()) for k, v in EXPERT.items()}
# 분류 · 도구 이름을 Tool Palette(6장)와 같게 — (분류, [(_tool_params.json 의 도구 키, 표시 이름)])
APPX_ORDER = [
  ("Preprocessing (Color)", [("Blur (블러)", None), ("Morphology (형태학 연산)", None), ("Image Enhance (이미지 보정)", None), ("Polar Unwrap (극좌표 펼치기)", None)]),
  ("Conversion (Gray)", [("Grayscale (그레이 변환)", None), ("Threshold (이진화)", None), ("Edge Detection (에지 검출)", None), ("Histogram (히스토그램)", None)]),
  ("Pattern Matching", [("Feature Match (특징 매칭)", None), ("Shape Match (형상 매칭)", None)]),
  ("Alignment", [("Match Align (매치 얼라인)", None), ("Multi-Step Align (다중 스텝 얼라인)", None)]),
  ("Blob Analysis", [("Blob Analysis (블롭 분석)", "Blob (블롭 분석)")]),
  ("Measurement", [("Caliper (캘리퍼 측정)", None), ("Line Fit (직선 피팅)", None), ("Circle Fit (원 피팅)", None), ("Geometry (기하 측정)", None)]),
  ("Identification", [("OCR (문자 인식)", None), ("OCV (문자 검증)", None)]),
  ("Code Reading", [("Code Reader (코드 판독)", None)]),
  ("3D Processing", [("Point Cloud Filter (포인트클라우드 필터)", "PointCloud Filter (포인트클라우드 필터)"), ("Point Cloud Registration (포인트클라우드 정합)", "PointCloud Registration (포인트클라우드 정합)"), ("Point Cloud Mask Crop (마스크 점군 크롭)", "PointCloud Mask Crop (마스크 점군 크롭)"), ("Point Cloud Cluster (포인트클라우드 클러스터)", "PointCloud Cluster (포인트클라우드 클러스터)")]),
  ("3D Measurement", [("Point Cloud Deviation (기준 형상 편차)", "PointCloud Deviation (기준 형상 편차)"), ("Height Slicer (높이 슬라이스)", None), ("Plane Fit (평면 피팅)", None), ("Geometry 3D (3D 기하)", "3D Geometry (3D 기하)"), ("Point Cloud Line Fit (포인트클라우드 직선 피팅)", "PointCloud Line Fit (포인트클라우드 직선 피팅)")]),
  ("Deep Learning", [("Detection (딥러닝 검출)", None), ("Segmentation (분할)", None), ("RF-DETR-seg (인스턴스 분할)", None), ("Classify (분류)", None), ("Anomaly (이상 탐지)", None)]),
  ("Judgment", [("Result (결과/판정)", None), ("Ensemble (앙상블)", None)]),
  ("Color", [("Color Extract (색 추출)", None), ("Color Match (색 매칭)", None)]),
  ("Calibration", [("Image Rectify (이미지 정류)", None)]),
  ("Surface Analysis", [("Photometric Stereo (포토메트릭 스테레오)", None)]),
]
esc = html.escape
# 11.4 기능 리스트 대응표 — GS 신청 기능 리스트(체크리스트 xlsx '기능 리스트' 탭 6~70행)의 각 항목을 설명하는 절
FUNC_MAP = [
  ("검사 운전 (VMS 메인)", "자동 운전", "AUTO RUN 연속 검사", "§4.3 · §4.8"),
  ("검사 운전 (VMS 메인)", "자동 운전", "수동 검사 실행", "§4.5"),
  ("검사 운전 (VMS 메인)", "자동 운전", "외부 트리거 연동", "§3.5 · §5.10"),
  ("검사 운전 (VMS 메인)", "판정·집계", "양불 판정 및 카운트", "§4.4 · §5.6"),
  ("검사 운전 (VMS 메인)", "판정·집계", "NG 이력 조회", "§4.2 · §4.5 · §4.6"),
  ("검사 운전 (VMS 메인)", "판정·집계", "단독 모드 로컬 생산 이력", "§4.9 · §4.10"),
  ("검사 운전 (VMS 메인)", "생산 관리 연동", "작업지시(WO) 운전", "§4.3 · §4.8 · §8.7"),
  ("검사 운전 (VMS 메인)", "생산 관리 연동", "멀티 Lot 관리", "§4.3 · §8.7"),
  ("검사 운전 (VMS 메인)", "생산 관리 연동", "작업자 로그인", "§4.3 · §4.12 · §8.9"),
  ("검사 운전 (VMS 메인)", "생산 관리 연동", "검사 결과 웹 업로드", "§8.6 · §8.26"),
  ("검사 운전 (VMS 메인)", "시퀀스 제어", "IO 시퀀스 운전", "§3.5 · §5.10"),
  ("검사 운전 (VMS 메인)", "레시피", "레시피 불러오기 · 새로 만들기 · 저장 · 내보내기 · 가져오기", "§4.6"),
  ("검사 운전 (VMS 메인)", "설정", "이미지 저장 설정 (Image Save Settings)", "§4.6 · §9.2"),
  ("검사 운전 (VMS 메인)", "설정", "검사 기준값 동기화 (Sync Parameters)", "§4.6 · §5.7"),
  ("검사 운전 (VMS 메인)", "관리자 도구", "감사 로그 조회 (Audit Log Viewer)", "§4.11"),
  ("검사 운전 (VMS 메인)", "관리자 도구", "시스템 상태 점검 (Health Check)", "§4.11"),
  ("검사 운전 (VMS 메인)", "관리자 도구", "백업 · 복원 · 자동 백업 (Backup / Restore · Auto Backup Settings)", "§4.11 · §9.1"),
  ("검사 운전 (VMS 메인)", "관리자 도구", "데이터 보존 정책 (Retention Settings)", "§4.11 · §9.2"),
  ("검사 운전 (VMS 메인)", "관리자 도구", "진단 패키지 (Support Package)", "§4.11 · §9.7"),
  ("레시피 편집 (Vision Setup)", "레시피 관리", "레시피 생성/저장/복사/이름 변경", "§5.3 · §8.10"),
  ("레시피 편집 (Vision Setup)", "레시피 관리", "예제 템플릿 갤러리", "§5.8"),
  ("레시피 편집 (Vision Setup)", "카메라·영상 취득", "카메라 연결/촬영/라이브", "§3.4 · §4.5 · §5.4 · §5.12"),
  ("레시피 편집 (Vision Setup)", "카메라·영상 취득", "이미지 파일 로드", "§4.5 · §5.4"),
  ("레시피 편집 (Vision Setup)", "카메라·영상 취득", "3D 데이터 불러오기 · 저장 · 높이 맵 생성", "§5.2 · §5.4"),
  ("레시피 편집 (Vision Setup)", "카메라·영상 취득", "이미지 뷰 (2D Image · Depth Map · Point Cloud, 이미지 저장)", "§5.1 · §5.4"),
  ("레시피 편집 (Vision Setup)", "ROI·좌표계", "ROI 설정(사각형 · 회전 사각형 · 원 · 타원 · 다각형)", "§5.5"),
  ("레시피 편집 (Vision Setup)", "ROI·좌표계", "좌표 보정(Fixture)", "§5.5 · §7.3"),
  ("레시피 편집 (Vision Setup)", "영상 전처리 도구", "Blur / Morphology / Image Enhance / Grayscale / Threshold / Edge Detection / Histogram", "§6.1 · §6.2"),
  ("레시피 편집 (Vision Setup)", "영상 전처리 도구", "Polar Unwrap (원형 → 띠 펼침)", "§6.1"),
  ("레시피 편집 (Vision Setup)", "패턴 매칭 도구", "Feature Match (기하학적 패턴 매칭)", "§6.3 · §7.3"),
  ("레시피 편집 (Vision Setup)", "패턴 매칭 도구", "Shape Match (템플릿 매칭)", "§6.3"),
  ("레시피 편집 (Vision Setup)", "측정·판정 도구", "Blob (입자 분석)", "§6.5 · §7.1"),
  ("레시피 편집 (Vision Setup)", "측정·판정 도구", "Caliper / Line Fit / Circle Fit (치수 측정)", "§6.6 · §7.2"),
  ("레시피 편집 (Vision Setup)", "측정·판정 도구", "Geometry (기하 연산)", "§6.6 · §7.2"),
  ("레시피 편집 (Vision Setup)", "측정·판정 도구", "Result (판정 종합)", "§5.6 · §6.12"),
  ("레시피 편집 (Vision Setup)", "측정·판정 도구", "Code Reader (1D 바코드 · QR · DataMatrix · PDF417 · GS1)", "§6.8 · §7.5"),
  ("레시피 편집 (Vision Setup)", "측정·판정 도구", "OCR (문자 인식)", "§6.7 · §7.6"),
  ("레시피 편집 (Vision Setup)", "측정·판정 도구", "OCV (문자 검증)", "§6.7 · §7.6"),
  ("레시피 편집 (Vision Setup)", "측정·판정 도구", "Color Extract / Color Match (색상 검사)", "§6.13 · §7.4"),
  ("레시피 편집 (Vision Setup)", "측정·판정 도구", "Photometric Stereo (표면 결함 검사)", "§6.15"),
  ("레시피 편집 (Vision Setup)", "딥러닝 도구", "Detection (객체 검출)", "§6.11 · §7.7"),
  ("레시피 편집 (Vision Setup)", "딥러닝 도구", "RF-DETR-seg (인스턴스 분할)", "§6.11"),
  ("레시피 편집 (Vision Setup)", "딥러닝 도구", "Segmentation (시맨틱 분할)", "§6.11"),
  ("레시피 편집 (Vision Setup)", "딥러닝 도구", "Classify (분류)", "§6.11"),
  ("레시피 편집 (Vision Setup)", "딥러닝 도구", "Anomaly (이상 탐지)", "§6.11 · §7.7"),
  ("레시피 편집 (Vision Setup)", "딥러닝 도구", "Ensemble (앙상블 판정)", "§6.12"),
  ("레시피 편집 (Vision Setup)", "정렬(얼라인)", "Match Align (1점/2점 정렬)", "§6.4 · §7.8"),
  ("레시피 편집 (Vision Setup)", "정렬(얼라인)", "Multi-Step Align (2-스텝 정렬)", "§6.4"),
  ("레시피 편집 (Vision Setup)", "3D 측정 도구", "3D 점군 측정(높이·평면·직선·기하)", "§6.10 · §7.9"),
  ("레시피 편집 (Vision Setup)", "3D 측정 도구", "3D 정렬·편차·객체 검출", "§6.9 · §6.10 · §7.9"),
  ("레시피 편집 (Vision Setup)", "검증 도구", "배치 테스트·CSV 리포트", "§5.11"),
  ("레시피 편집 (Vision Setup)", "캘리브레이션", "카메라 캘리브레이션 (mm 환산)", "§5.9"),
  ("레시피 편집 (Vision Setup)", "캘리브레이션", "Image Rectify (왜곡 보정)", "§6.14"),
  ("시스템 구성 (App Setup)", "장치 구성", "카메라 등록·시스템 구성 마법사", "3 장"),
  ("시스템 구성 (App Setup)", "보안", "사용자 계정·보안 모드", "§3.6 · §4.11 · §4.12"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "대시보드", "공장 전체 현황", "§8.2 · §8.3"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "현장 모니터링", "안돈 보드", "§8.4"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "현장 모니터링", "알람", "§8.5"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "현장 모니터링", "생산 이력", "§8.6"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "생산 관리", "작업 지시", "§8.7"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "생산 관리", "제품 · 작업자", "§8.8 · §8.9"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "품질 관리", "레시피 파라미터 (검사 기준값)", "§5.7 · §8.10"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "품질 관리", "파레토 분석 · SPC 관리도", "§8.11 · §8.12"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "품질 관리", "불량 코드", "§8.13"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "품질 관리", "교대 리포트 · PDF 리포트", "§8.14 · §8.15"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "설비 관리", "비전 클라이언트 (라인)", "§8.16"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "설비 관리", "OEE · 설비 신뢰성", "§8.17 · §8.18"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "설비 관리", "예방 보전", "§8.19"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "설비 관리", "불량률 예측", "§4.3 · §8.4 · §8.20"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "시스템 관리 (Admin)", "사용자 승인 · 권한", "§8.22"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "시스템 관리 (Admin)", "감사 로그", "§8.23"),
  ("생산 관리 웹 (동봉 BODA.VMS.Web)", "시스템 관리 (Admin)", "교대 마스터 · 시스템 설정 · SW 라이선스", "§8.21 · §8.24 · §8.25"),
  ("공통", "계정·권한", "로그인·권한 제한", "§4.12 · §8.1 · §8.2"),
  ("공통", "라이선스", "라이선스 인증", "§2.5 · §3.6 · §8.24 · §9.4"),
  ("공통", "유지 관리", "인앱 업데이트", "§2.6 · §4.6"),
]

out = []
out.append('<section id="appendix">\n<h2>11. 부록</h2>\n<div class="callout"><strong>⚙ 부록은 관리자와 기술 지원 담당자용 참고 자료입니다.</strong></div>\n')
out.append('''<h3 id="appx-keys">11.1 단축키 · 마우스 조작 (VisionSetup)</h3>
<table class="cols-2-3-4">
  <tr><th>키 / 조작</th><th>범위</th><th>동작</th></tr>
  <tr><td>← / →</td><td>메인 창 (폴더 열기 후)</td><td>이전 / 다음 이미지. 툴바의 Navigate · Run All · Run Selected 모드에 따라 이동 시 자동 실행</td></tr>
  <tr><td>Esc / 우클릭</td><td>Tool Workspace</td><td>도구 연결 모드 취소</td></tr>
  <tr><td>마우스 휠 / 빈 곳 드래그</td><td>Tool Workspace</td><td>커서 기준 확대 · 축소 (30%~200%) / 화면 이동. 오른쪽 아래 [전체 보기] 는 도구가 모두 보이게 맞추고 [100%] 는 원래 크기로 되돌립니다</td></tr>
  <tr><td>두 번 클릭 또는 F2 · Enter</td><td>Steps 표의 Resolution 칸</td><td>값 편집 시작 / 확정</td></tr>
  <tr><td>마우스 휠</td><td>이미지 뷰</td><td>커서 기준 확대 · 축소 (10%~500%)</td></tr>
  <tr><td>우클릭</td><td>이미지 뷰</td><td>다각형 ROI 완성(점 3 개 이상) / 그 외 선택 해제</td></tr>
  <tr><td>드래그 (흰 원 핸들 / 금색 원 핸들)</td><td>ROI</td><td>크기 조절 / 회전 (회전 사각형 ROI)</td></tr>
  <tr><td>← / → · Esc</td><td>Batch Test 실패 케이스 창</td><td>이전 / 다음 실패 케이스 · 창 닫기</td></tr>
  <tr><td>Ctrl + 휠 · Esc</td><td>학습 마스크 편집기</td><td>확대 · 축소 / 진행 중 다각형 취소</td></tr>
  <tr><td>Enter</td><td>SLM Recipe Bot 입력창 · 작업자 로그인 PIN</td><td>전송 / 로그인</td></tr>
</table>
<p>메뉴에 표시된 Ctrl+O · Ctrl+S · F5 · F6 는 관례 표기이며, 실제 실행은 메뉴 또는 툴바 버튼으로 합니다.</p>
''')
out.append('<h3 id="appx-params">11.2 비전 도구 파라미터 전체표</h3>\n<p>Tool Settings 패널에 표시되는 파라미터를 Tool Palette 의 분류 · 도구 순서로 정리했습니다. 라벨은 화면 표기와 같으며, 각 도구의 용도와 사용 요령은 6장을 참고하세요. <strong>(Expert)</strong> 표시가 붙은 칸은 Expert Mode 를 켜야 보입니다. 학습 · 영역 그리기 같은 버튼과 연결된 도구 목록은 6장의 도구별 표에서 설명합니다.</p>\n')
by_key = {t["tool"]: t for t in tools}
assert sum(len(i) for _, i in APPX_ORDER) == len(tools), "APPX_ORDER 와 _tool_params.json 의 도구 수가 다릅니다"
for cat, items in APPX_ORDER:
    out.append(f'<h4>{esc(cat)}</h4>\n')
    for key, disp in items:
        t = by_key[key]
        out.append(f'<h5>{esc(disp or key)}</h5>\n')
        if not t.get("params"):
            out.append('<p>이 도구는 별도 수치 파라미터 없이 ROI · 입력 연결만으로 동작합니다.</p>\n'); continue
        out.append('<table class="cols-3-3-4">\n<tr><th>파라미터 (UI 라벨)</th><th>컨트롤 / 범위</th><th>설명</th></tr>\n')
        for p in t["params"]:
            ctrl = p["ctrl"]
            if p.get("enum"): ctrl += f' ({p["enum"]})'
            elif p.get("min") or p.get("max"): ctrl += f' [{p.get("min","")}~{p.get("max","")}]'
            d = DESC_TOOL.get((t["file"], p["param"])) or DESC.get(p["param"], "")
            label = p["label"] + (" (Expert)" if p["param"] in EXPERT.get(t["file"], ()) else "")
            out.append(f'<tr><td>{esc(label)}</td><td>{esc(ctrl)}</td><td>{esc(d)}</td></tr>\n')
        out.append('</table>\n')
out.append('''<h3 id="appx-results">11.3 검사 결과 값 이름</h3>
<p>도구가 내보내는 결과 값 이름입니다. VisionSetup 의 Run Results 목록에 이 이름으로 표시됩니다. 자주 쓰는 이름은 다음과 같습니다.</p>
<table class="cols-3-6">
  <tr><th>도구</th><th>대표 결과 값</th></tr>
  <tr><td>Blob</td><td>BlobCount · TotalArea · Area · CenterX/Y · Perimeter · Circularity · Angle · AreaJudgment · CountJudgment · JudgmentPass (Area · CenterX/Y 등은 첫 블롭의 값)</td></tr>
  <tr><td>Caliper</td><td>EdgeX/Y · EdgeScore · Width · Edge1X/Y · Edge2X/Y · CenterX/Y · EdgeCount</td></tr>
  <tr><td>Line Fit</td><td>FoundCount · LineAngle · LinePointX/Y · FitError · InlierCount</td></tr>
  <tr><td>Circle Fit</td><td>FoundCount · CenterX/Y · Radius · Diameter · FitError · InlierCount</td></tr>
  <tr><td>Geometry</td><td>Distance · DistanceMm · CenterDistance · Angle · IntersectionX/Y · JudgmentValue · JudgmentPass</td></tr>
  <tr><td>Feature Match · Shape Match</td><td>MatchCount · Score · CenterX/Y · Angle · Scale · Match{n}_Score/CenterX/CenterY/Angle/Scale (n 은 0 부터)</td></tr>
  <tr><td>Match Align · Multi-Step Align</td><td>DeltaX · DeltaY · DeltaTheta · JudgmentPass</td></tr>
  <tr><td>Code Reader</td><td>DecodedText · CodeFormat · CodeCount · OverallGrade · Gs1_xx</td></tr>
  <tr><td>OCR</td><td>RecognizedText · Confidence · WordCount · VerificationPass</td></tr>
  <tr><td>OCV</td><td>ReadString · CharCount · GoodCharCount · BadCharCount · MeanScore · AllCharsPass</td></tr>
  <tr><td>Detection</td><td>DetectionCount · NgCount · Det{n}_Class · Det{n}_Confidence · Det{n}_X/Y/Width/Height (n 은 0 부터)</td></tr>
  <tr><td>Segmentation</td><td>NumClasses · ForegroundPixels · ForegroundRatio · Class{n}_Name/Pixels/AreaRatio</td></tr>
  <tr><td>RF-DETR-seg</td><td>InstanceCount · Inst{n}_Class/ClassName/Score/X/Y/Width/Height/MaskPixels (n 은 0 부터)</td></tr>
  <tr><td>Classify</td><td>ClassName · ClassId · Confidence</td></tr>
  <tr><td>Anomaly</td><td>AnomalyScore · IsNormal · Threshold</td></tr>
  <tr><td>PointCloud Cluster · 3D Geometry</td><td>ClusterCount · Cluster{i}_SizeX/Y/Z · Cluster{i}_Length/Width · Distance3D · AngleDeg</td></tr>
  <tr><td>Result</td><td>PassCount · FailCount · TotalCount</td></tr>
  <tr><td>Ensemble</td><td>Mode · SourceCount · DetectionCount · AnomalyScore</td></tr>
</table>
<h3 id="appx-funcmap">11.4 기능 목록 — 설명 위치</h3>
<p>제품 기능 목록의 항목마다 이 매뉴얼에서 화면과 사용법을 설명하는 절입니다.</p>
<table class="cols-2-2-3-2">
  <tr><th>대분류</th><th>중분류</th><th>기능</th><th>설명 절</th></tr>
''')
for big, mid, small, sec in FUNC_MAP:
    out.append(f'  <tr><td>{esc(big)}</td><td>{esc(mid)}</td><td>{esc(small)}</td><td>{sec}</td></tr>\n')
out.append('''</table>
<h3 id="appx-version">11.5 문서 정보</h3>
<table class="cols-3-6">
  <tr><th>항목</th><th>값</th></tr>
  <tr><td>문서 이름</td><td>BODA VMS 사용자 매뉴얼</td></tr>
  <tr><td>문서 버전</td><td>3.3 (2026-12-07)</td></tr>
  <tr><td>대상 소프트웨어</td><td>BODA VMS v1.48.1 (VMS · VMS.AppSetup · VMS.VisionSetup · 생산 관리 웹)</td></tr>
  <tr><td>구성</td><td>VMS · VMS.VisionSetup · VMS.AppSetup (검사 런타임) / BODA.VMS.Web (생산 관리)</td></tr>
  <tr><td>발행</td><td>주식회사 바심 (VASIM Co., Ltd.)</td></tr>
  <tr><td>주소 · 연락처</td><td>경기도 수원시 권선구 산업로156번길 142-10, 비동 418·419호 · TEL 031-421-9063 · gdkim@vasim.co.kr</td></tr>
  <tr><td>제공 형태</td><td>전자 문서(PDF). A4 용지에 인쇄해 쓸 수 있게 만들었습니다. 인쇄본이 필요하면 공급자에게 요청합니다.</td></tr>
  <tr><td>문서 이력</td><td>3.0 (2026-09-17) 전면 개편 · 3.1 (2026-11-02) 인증 시험 범위 기준 정리 · 3.2 (2026-11-22) 제품 동작과 대조해 본문 정리 · 3.3 (2026-12-07) 인증 범위 밖 기능 · 장비 표시(§1.6), 로그인 잠금 · 비밀번호 규칙, 약어 · 찾아보기 추가</td></tr>
</table>
''')

# 11.6 약어 — 이 매뉴얼에 나오는 약어만 (본문에 없는 약어는 빌드 때 경고)
ABBR = [
  ("API", "Application Programming Interface", "프로그램 사이의 연동 규약"),
  ("AVX2", "Advanced Vector Extensions 2", "CPU 벡터 연산 명령어. VMS 에 필수(§1.3)"),
  ("CLAHE", "Contrast Limited Adaptive Histogram Equalization", "영역별 대비 보정"),
  ("Cp / Cpk", "Process Capability Index", "공정 능력 지수"),
  ("CPU", "Central Processing Unit", "중앙 처리 장치"),
  ("CSV", "Comma-Separated Values", "쉼표로 구분한 텍스트 파일 형식"),
  ("Cuda", "Compute Unified Device Architecture", "GPU 연산 방식. GPU 추론은 인증 범위 밖(§1.6)"),
  ("DAQNavi", "—", "Advantech IO 보드 드라이버. Advantech 보드는 인증 범위 밖(§1.6)"),
  ("DASK", "Data Acquisition Software Kit", "ADLink IO 보드 드라이버(PCIS-DASK)"),
  ("DB", "Database", "데이터베이스"),
  ("FMA", "Fused Multiply-Add", "곱셈과 덧셈을 한 번에 하는 CPU 명령어. VMS 에 필수(§1.3)"),
  ("GigE", "Gigabit Ethernet", "1Gbps 이더넷. 카메라 연결 규격 GigE Vision"),
  ("GPU", "Graphics Processing Unit", "그래픽 처리 장치"),
  ("GS1", "—", "국제 상품 식별 코드 표준과 그 데이터 규격"),
  ("HSV", "Hue · Saturation · Value", "색상 · 채도 · 명도 색 공간"),
  ("HTTP / HTTPS", "HyperText Transfer Protocol (Secure)", "웹 통신 규약 / 암호화된 웹 통신"),
  ("ID", "Identifier", "식별자, 계정 이름"),
  ("IO", "Input / Output", "디지털 입출력"),
  ("IP", "Internet Protocol", "네트워크 주소 체계"),
  ("JSON", "JavaScript Object Notation", "설정 · 데이터 파일 형식"),
  ("KPI", "Key Performance Indicator", "핵심 성과 지표"),
  ("Lab", "CIE L*a*b*", "밝기 · 적녹 · 황청 축의 색 공간"),
  ("LTSC", "Long-Term Servicing Channel", "Windows 장기 서비스 채널"),
  ("MSI", "Windows Installer 패키지", "Windows 설치 파일 형식"),
  ("MTBF", "Mean Time Between Failures", "평균 고장 간격"),
  ("MTTR", "Mean Time To Repair", "평균 수리 시간"),
  ("NCC", "Normalized Cross-Correlation", "정규화 상관 템플릿 매칭"),
  ("NG / OK", "No Good / OK", "불량 / 양품 판정"),
  ("OCR", "Optical Character Recognition", "광학 문자 인식"),
  ("OCV", "Optical Character Verification", "광학 문자 검증"),
  ("OEE", "Overall Equipment Effectiveness", "설비 종합 효율"),
  ("ONNX", "Open Neural Network Exchange", "딥러닝 모델 교환 파일 형식"),
  ("PC", "Personal Computer", "개인용 컴퓨터. 라인 PC · 서버 PC"),
  ("PCI", "Peripheral Component Interconnect", "PC 확장 슬롯 규격"),
  ("PDF", "Portable Document Format", "문서 파일 형식"),
  ("PDF417", "—", "2D 적층형 바코드 규격"),
  ("PIN", "Personal Identification Number", "작업자 숫자 비밀번호(4~8 자리)"),
  ("PROC", "Processing time", "검사 1 건 처리 시간(ms)"),
  ("QR", "Quick Response code", "2D 매트릭스 코드"),
  ("RF-DETR", "— (DETR = DEtection TRansformer)", "트랜스포머 기반 검출 · 분할 모델 구조"),
  ("ROI", "Region of Interest", "검사 관심 영역"),
  ("S/N", "Serial Number", "제품 일련번호"),
  ("SDK", "Software Development Kit", "소프트웨어 개발 도구"),
  ("SHA-256", "Secure Hash Algorithm 256-bit", "파일 무결성 검증 해시"),
  ("SLM", "Small Language Model", "소형 언어 모델. SLM Recipe Bot 은 인증 범위 밖(§1.6)"),
  ("SPC", "Statistical Process Control", "통계적 공정 관리"),
  ("SSO", "Single Sign-On", "통합 로그인 — VMS 로그인을 Web 계정으로 확인(§3.3)"),
  ("SW", "Software", "소프트웨어"),
  ("TACT TIME", "Tact time", "연속 검사 사이클 간격(초)"),
  ("TCP / UDP", "Transmission Control / User Datagram Protocol", "네트워크 전송 규약"),
  ("TensorRT", "—", "GPU 추론 가속 엔진. GPU 추론은 인증 범위 밖(§1.6)"),
  ("UAC", "User Account Control", "Windows 권한 확인 창"),
  ("UI", "User Interface", "사용자 화면"),
  ("URL", "Uniform Resource Locator", "웹 주소"),
  (".vpc", "—", "VMS 3D 점군 저장 파일(제품 고유 형식)"),
  ("WO", "Work Order", "작업지시"),
  ("ZIP", "—", "압축 파일 형식"),
]
# 11.7 찾아보기 — (용어, [절 번호])
INDEX = [
  ('3D Geometry', ['6.10']),
  ('3D 검사', ['6.9', '6.10', '7.9']),
  ('감사 로그', ['4.11', '8.23']),
  ('계정과 권한', ['4.12']),
  ('관리자 도구', ['4.11']),
  ('교대 리포트', ['8.14']),
  ('교대 마스터', ['8.21']),
  ('권장 사양', ['1.3']),
  ('기하 계산', ['6.6']),
  ('네트워크 · 방화벽', ['2.4', '10.5']),
  ('노드 (시퀀스)', ['5.10']),
  ('단독 모드', ['3.3', '4.9']),
  ('단축키', ['11.1']),
  ('대시보드', ['8.3']),
  ('데이터 보존', ['4.11', '9.2']),
  ('도구 배치 · 연결', ['5.5']),
  ('딥러닝 추론', ['5.12', '6.11', '7.7']),
  ('라이선스', ['2.5', '3.6', '8.24', '9.4']),
  ('라인 번호 (Client Index)', ['1.4', '3.3', '8.27']),
  ('레시피', ['1.4', '4.6', '5.3']),
  ('레시피 파라미터 (검사 기준값)', ['5.7', '8.10']),
  ('로그 · 데이터 위치', ['9.6']),
  ('로그인', ['4.3', '8.1']),
  ('문제 보고', ['9.7']),
  ('문제점 및 조치', ['10']),
  ('배치 테스트', ['5.11']),
  ('백업 · 복원', ['4.11', '9.1']),
  ('보안 모드 (Production / Development)', ['3.6', '2.4']),
  ('불량 코드', ['8.13']),
  ('불량률 예측', ['8.20']),
  ('비밀번호 변경', ['8.1']),
  ('비전 클라이언트 (라인)', ['8.16']),
  ('사용자 승인', ['8.22']),
  ('사이드 패널', ['4.6']),
  ('상태바', ['4.7']),
  ('생산 이력', ['4.10', '8.6']),
  ('설비 신뢰성 (MTBF / MTTR)', ['8.18']),
  ('설정 마법사', ['3']),
  ('설치', ['2.1', '2.2']),
  ('수동 검사', ['4.5']),
  ('스텝', ['1.4', '5.3']),
  ('시스템 설정 (웹)', ['8.25']),
  ('시퀀스 편집기', ['5.10']),
  ('안돈 보드', ['8.4']),
  ('알람', ['8.5']),
  ('얼라인', ['6.4', '7.8']),
  ('업그레이드 · 제거', ['2.6']),
  ('업데이트 (인앱)', ['2.6', '4.6']),
  ('예방 보전', ['8.19']),
  ('예제 템플릿 갤러리', ['5.8']),
  ('운영 흐름', ['1.2', '4.3']),
  ('이미지 가져오기', ['5.4']),
  ('이미지 저장', ['4.6']),
  ('자동 백업', ['4.11', '9.1']),
  ('작업 절차', ['4.8']),
  ('작업자', ['1.4', '4.3', '8.9']),
  ('작업지시', ['1.4', '4.3', '8.7']),
  ('점군 (.vpc)', ['6.9', '6.10', '7.9']),
  ('제품 (기준 정보)', ['8.8']),
  ('좌석 (라이선스)', ['2.5', '9.4']),
  ('지원 패키지', ['4.11', '9.7']),
  ('추적 정보 (Ctx)', ['4.3']),
  ('카메라 교체 · IP 변경', ['9.3']),
  ('카메라 설정', ['3.4', '4.5', '5.3']),
  ('카메라 캘리브레이션', ['5.9']),
  ('키오스크', ['8.9']),
  ('파레토 분석', ['8.11']),
  ('판정 규칙', ['5.6']),
  ('핵심 용어', ['1.4']),
  ('화면 구성 (VisionSetup)', ['5.1']),
  ('화면 구성 (VMS)', ['4.2']),
  ('회원가입', ['8.1']),
  ('Anomaly', ['6.11']),
  ('Audit Log Viewer', ['4.11']),
  ('Auto Backup Settings', ['4.11']),
  ('AUTO RUN / STOP', ['4.3']),
  ('Backup / Restore', ['4.11']),
  ('Blob', ['6.5', '7.1']),
  ('Blur', ['6.1']),
  ('Calibration', ['5.9', '6.14']),
  ('Caliper', ['6.6', '7.2']),
  ('Camera Manager', ['5.12']),
  ('Circle Fit', ['6.6']),
  ('Classify', ['6.11']),
  ('Code Reader', ['6.8', '7.5']),
  ('Color Extract', ['6.13', '7.4']),
  ('Color Match', ['6.13']),
  ('Detection', ['6.11']),
  ('Edge Detection', ['6.2']),
  ('Ensemble', ['6.12']),
  ('Feature Match', ['6.3', '7.3']),
  ('Fixture', ['1.4', '7.3']),
  ('Geometry', ['6.6']),
  ('Grayscale', ['6.2']),
  ('Health Check', ['4.11']),
  ('Height Slicer', ['6.10']),
  ('Histogram', ['6.2']),
  ('Image Enhance', ['6.1']),
  ('Image Rectify', ['6.14']),
  ('Image Saving', ['4.6']),
  ('Inference Settings', ['5.12']),
  ('KPI 스트립', ['4.4']),
  ('Line Fit', ['6.6']),
  ('Lot', ['1.4', '8.7']),
  ('Match Align', ['6.4']),
  ('Morphology', ['6.1']),
  ('Multi-Step Align', ['6.4']),
  ('OCR', ['6.7', '7.6']),
  ('OCV', ['6.7', '7.6']),
  ('OEE', ['8.17']),
  ('PDF 리포트', ['8.15']),
  ('Photometric Stereo', ['6.15']),
  ('Plane Fit', ['6.10']),
  ('PointCloud Cluster', ['6.9']),
  ('PointCloud Deviation', ['6.10']),
  ('PointCloud Filter', ['6.9']),
  ('PointCloud Line Fit', ['6.10']),
  ('PointCloud Mask Crop', ['6.9']),
  ('PointCloud Registration', ['6.9']),
  ('Polar Unwrap', ['6.1']),
  ('Recent Inspections', ['4.6']),
  ('Recipe Manager', ['5.3']),
  ('Result', ['5.6', '6.12']),
  ('Retention Settings', ['4.11']),
  ('RF-DETR-seg', ['6.11']),
  ('ROI', ['1.4', '5.5']),
  ('Segmentation', ['6.11']),
  ('Shape Match', ['6.3']),
  ('SPC 관리도', ['8.12']),
  ('Statistics', ['4.6']),
  ('Support Package', ['4.11', '9.7']),
  ('System Log', ['4.7']),
  ('Threshold', ['6.2']),
  ('Updates', ['4.6']),
  ('User Management', ['4.11']),
  ('Web Parameters', ['4.6']),
  ('Web 서버 설치', ['2.3']),
  ('인증 범위 밖 기능 · 장비', ['1.6']),
  ('비밀번호 규칙', ['3.3', '4.11', '4.12', '8.1']),
  ('로그인 잠금 (연속 실패)', ['4.3', '4.12', '8.1', '8.9']),
  ('PIN (작업자)', ['4.3', '8.9']),
  ('local-admin (비상 계정)', ['3.3', '4.12']),
  ('Web SSO', ['3.3', '4.12']),
  ('SLM Recipe Bot', ['5.12']),
  ('약어', ['11.6']),
]

# 색인이 가리키는 절이 실제로 있는지 확인 — 본문(src/NN_*.html)의 장 · 절 번호
import glob, re
_known = set()
for _f in glob.glob(os.path.join(HERE, "src", "[0-9][0-9]_*.html")):
    if _f.endswith("11_appendix.html"): continue
    _t = io.open(_f, encoding="utf-8").read()
    _known.update(re.findall(r"<h2[^>]*>(\d+)\.", _t)); _known.update(re.findall(r"<h3[^>]*>(\d+\.\d+)\s", _t))
_known.update(["11", "11.1", "11.2", "11.3", "11.4", "11.5", "11.6", "11.7"])
_bad = [(t, r) for t, refs in INDEX for r in refs if r not in _known]
assert not _bad, f"색인의 절 번호가 본문에 없습니다: {_bad}"

def _group(term):
    c = term[0]
    if c.isdigit() or c == ".": return "숫자 · 기호"
    if "가" <= c <= "힣":
        return "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ"[(ord(c) - 0xAC00) // 588].replace("ㄲ", "ㄱ").replace("ㄸ", "ㄷ").replace("ㅃ", "ㅂ").replace("ㅆ", "ㅅ").replace("ㅉ", "ㅈ")
    return c.upper()
def _order(g):
    if g == "숫자 · 기호": return (0, g)
    if "ㄱ" <= g <= "ㅎ": return (1, "ㄱㄴㄷㄹㅁㅂㅅㅇㅈㅊㅋㅌㅍㅎ".index(g))
    return (2, g)

out.append('<h3 id="appx-abbr">11.6 약어</h3>\n<p>이 매뉴얼에 나오는 약어와 영문 머리글자입니다.</p>\n<table class="cols-2-4-4">\n  <tr><th>약어</th><th>원어</th><th>뜻</th></tr>\n')
for a, b, c in sorted(ABBR, key=lambda x: x[0].lstrip(".").upper()):
    out.append(f'  <tr><td>{esc(a)}</td><td>{esc(b)}</td><td>{esc(c)}</td></tr>\n')
out.append('</table>\n')
out.append('<h3 id="appx-index">11.7 찾아보기</h3>\n<p>용어와 화면 이름을 가나다 · 알파벳 순으로 모았습니다. 오른쪽은 설명이 있는 절 번호입니다.</p>\n<table class="cols-1-5-3">\n  <tr><th>구분</th><th>용어</th><th>절</th></tr>\n')
_prev = None
for term, refs in sorted(INDEX, key=lambda x: (_order(_group(x[0])), x[0].upper())):
    g = _group(term)
    out.append(f'  <tr><td>{esc(g) if g != _prev else ""}</td><td>{esc(term)}</td><td>{" · ".join(("§" + r) if "." in r else (r + " 장") for r in refs)}</td></tr>\n')
    _prev = g
out.append('</table>\n</section>\n')
io.open(OUT, "w", encoding="utf-8", newline="\n").write("".join(out))
print("WROTE", OUT, "tools:", len(tools))

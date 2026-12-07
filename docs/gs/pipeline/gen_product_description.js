// GS 제출용 제품설명서 (ISO/IEC 25051 기준) + 기능명세 생성기
// 출력: docs/gs/VMS_제품설명서_v1.3.docx
const path = require("path");
const fs = require("fs");
const GLOBAL = "C:/Users/vinos/AppData/Roaming/npm/node_modules";
const {
  Document, Packer, Paragraph, TextRun, Table, TableRow, TableCell,
  AlignmentType, LevelFormat, HeadingLevel, BorderStyle, WidthType, ShadingType,
  VerticalAlign, PageNumber, PageBreak, Header, Footer, ImageRun, TableOfContents,
} = require(path.join(GLOBAL, "docx"));

const SHOT = path.join(__dirname, "..", "screenshots");
const OUT = path.join(__dirname, "..", "VMS_제품설명서_v1.3.docx");
// GS 신청 기능 리스트(70 항목) — KTR 기능 리스트 xlsx · 사용자 매뉴얼 11.4 와 같은 원본
const FEATURES = JSON.parse(fs.readFileSync(path.join(__dirname, "feature_list.json"), "utf8")).items;

// ---- A4 ----
const PAGE_W = 11906, PAGE_H = 16838, MARGIN = 1440;
const CONTENT_W = PAGE_W - 2 * MARGIN; // 9026

// ---- helpers ----
const border = { style: BorderStyle.SINGLE, size: 1, color: "BFBFBF" };
const borders = { top: border, bottom: border, left: border, right: border };
const cellMargins = { top: 60, bottom: 60, left: 110, right: 110 };

function P(text, opts = {}) {
  return new Paragraph({
    spacing: { after: 120, line: 276, ...(opts.spacing || {}) },
    alignment: opts.alignment,
    children: [new TextRun({ text, bold: opts.bold, italics: opts.italics, size: opts.size, color: opts.color })],
  });
}
function H1(text) { return new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(text)] }); }
function H2(text) { return new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(text)] }); }
function H3(text) { return new Paragraph({ heading: HeadingLevel.HEADING_3, children: [new TextRun(text)] }); }
function bullet(text, level = 0) {
  return new Paragraph({ numbering: { reference: "b", level }, spacing: { after: 60, line: 276 },
    children: [new TextRun({ text, size: 21 })] });
}

function hcell(text, w, fill = "1F3864") {
  return new TableCell({ borders, width: { size: w, type: WidthType.DXA }, margins: cellMargins,
    shading: { fill, type: ShadingType.CLEAR }, verticalAlign: VerticalAlign.CENTER,
    children: [new Paragraph({ spacing: { after: 0 }, children: [new TextRun({ text, bold: true, color: "FFFFFF", size: 19 })] })] });
}
function cell(text, w, opts = {}) {
  const runs = Array.isArray(text) ? text : [new TextRun({ text: String(text), size: 19, bold: opts.bold, font: opts.mono ? "Consolas" : undefined })];
  return new TableCell({ borders, width: { size: w, type: WidthType.DXA }, margins: cellMargins,
    shading: opts.fill ? { fill: opts.fill, type: ShadingType.CLEAR } : undefined,
    verticalAlign: VerticalAlign.CENTER,
    children: [new Paragraph({ spacing: { after: 0, line: 252 }, children: runs })] });
}

// 2-col info table (label/value)
function infoTable(rows) {
  const L = 2600, R = CONTENT_W - L;
  return new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: [L, R],
    rows: rows.map(([k, v]) => new TableRow({ children: [
      cell(k, L, { bold: true, fill: "EAEFF7" }), cell(v, R),
    ] })) });
}

// Function list table: ID | 기능명(UI) | 설명
function funcTable(items) {
  const c1 = 1150, c2 = 2700, c3 = CONTENT_W - c1 - c2;
  const head = new TableRow({ tableHeader: true, children: [
    hcell("ID", c1), hcell("기능명 (UI 라벨)", c2), hcell("설명", c3),
  ] });
  const rows = items.map((it, i) => new TableRow({ children: [
    cell(it[0], c1, { mono: true, fill: i % 2 ? "F4F7FB" : "FFFFFF" }),
    cell(it[1], c2, { bold: true, fill: i % 2 ? "F4F7FB" : "FFFFFF" }),
    cell(it[2], c3, { fill: i % 2 ? "F4F7FB" : "FFFFFF" }),
  ] }));
  return new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: [c1, c2, c3], rows: [head, ...rows] });
}

function image(file, wPx) {
  const full = path.join(SHOT, file);
  if (!fs.existsSync(full)) return P(`[스크린샷 누락: ${file}]`, { italics: true, color: "C00000" });
  // intrinsic size
  const buf = fs.readFileSync(full);
  // PNG dims from IHDR
  const iw = buf.readUInt32BE(16), ih = buf.readUInt32BE(20);
  const hPx = Math.round(wPx * ih / iw);
  return new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 80, after: 80 },
    children: [new ImageRun({ type: "png", data: buf, transformation: { width: wPx, height: hPx },
      altText: { title: file, description: file, name: file } })] });
}
function caption(text) {
  return new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 200 },
    children: [new TextRun({ text, italics: true, size: 18, color: "595959" })] });
}

// ============================ CONTENT ============================
// 문서 정보 — 제출본마다 버전 · 작성일 · 문서 이력을 함께 올린다
const DOC_VERSION = "1.3";
const DOC_DATE = "2026-12-07";
const PRODUCT_VERSION = "v1.48.1";
const APPLICANT = "(주)바심 (사업자등록번호 387-87-00586)";
const AUTHOR = "김기동 부장 (기업부설연구소) / TEL 031-421-9063 · gdkim@vasim.co.kr";

const children = [];

// 2열 표(머리글 + 행) — 1열 굵게
function kvTable(head, rows, c1 = 2600) {
  const c2 = CONTENT_W - c1;
  return new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: [c1, c2], rows: [
    new TableRow({ tableHeader: true, children: [hcell(head[0], c1), hcell(head[1], c2)] }),
    ...rows.map(([a, b], i) => new TableRow({ children: [
      cell(a, c1, { bold: true, fill: i % 2 ? "F4F7FB" : "FFFFFF" }), cell(b, c2, { fill: i % 2 ? "F4F7FB" : "FFFFFF" }),
    ] })),
  ] });
}
// n열 표(머리글 + 행), 열 폭 비율
function gridTable(head, rows, ratio) {
  const sum = ratio.reduce((a, x) => a + x, 0);
  const widths = ratio.map((x) => Math.floor(CONTENT_W * x / sum));
  widths[widths.length - 1] += CONTENT_W - widths.reduce((a, x) => a + x, 0);
  return new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: widths, rows: [
    new TableRow({ tableHeader: true, children: head.map((h, i) => hcell(h, widths[i])) }),
    ...rows.map((r, ri) => new TableRow({ children: r.map((v, i) => cell(v, widths[i], { bold: i === 0, fill: ri % 2 ? "F4F7FB" : "FFFFFF" })) })),
  ] });
}
function note(text) { return P(text, { italics: true, size: 18, color: "595959" }); }

// ---- 표지 ----
children.push(new Paragraph({ spacing: { before: 2400, after: 0 }, alignment: AlignmentType.CENTER,
  children: [new TextRun({ text: "제품설명서", bold: true, size: 60, color: "1F3864" })] }));
children.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 120 },
  children: [new TextRun({ text: "(Product Description)", size: 28, color: "595959" })] }));
children.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 240, after: 60 },
  children: [new TextRun({ text: "BODA VMS", bold: true, size: 34 })] }));
children.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 600 },
  children: [new TextRun({ text: "산업용 머신비전 검사 플랫폼", size: 24, color: "595959" })] }));
children.push(image("01_vms_main.png", 460));
children.push(new Paragraph({ spacing: { before: 600 }, alignment: AlignmentType.CENTER,
  children: [new TextRun({ text: "ISO/IEC 25051 기준 / GS 인증 제출용", size: 22, color: "595959" })] }));
children.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 120 },
  children: [new TextRun({ text: `버전 ${DOC_VERSION} · 작성일 ${DOC_DATE}`, size: 22 })] }));
children.push(new Paragraph({ children: [new PageBreak()] }));

// ---- 문서 정보 ----
children.push(H1("문서 정보"));
children.push(infoTable([
  ["제품명", "BODA VMS"],
  ["제품 버전", PRODUCT_VERSION],
  ["문서 버전", DOC_VERSION],
  ["작성일", DOC_DATE],
  ["대상 운영체제", "Windows 10 IoT Enterprise LTSC 2021 (x64)"],
  ["개발 언어 / 프레임워크", "C# / .NET 8.0 (WPF), C++ (영상처리 가속 라이브러리)"],
  ["신청 기업 (공급자)", APPLICANT],
  ["작성자 / 연락처", AUTHOR],
]));
if (/\[기입\]/.test(APPLICANT + AUTHOR))
  children.push(P("※ 대괄호 [ ] 항목은 신청 기관 제출 전 신청인 정보로 채워야 합니다.", { italics: true, size: 18, color: "C00000" }));

children.push(new TableOfContents("목차", { hyperlink: true, headingStyleRange: "1-2" }));
children.push(new Paragraph({ children: [new PageBreak()] }));

// ---- 1. 제품 개요 ----
children.push(H1("1. 제품 개요"));
children.push(P("BODA VMS(이하 VMS)는 생산 라인에서 제품을 산업용 카메라로 촬영하고, 비전 도구(전처리, 패턴 매칭, 블롭, 치수 측정, 문자 · 코드 판독, 3D 점군 측정, 딥러닝 추론 등)를 조합한 검사 레시피로 양품(OK) · 불량(NG)을 자동 판정하는 머신비전 검사 소프트웨어이다. 검사 결과는 함께 제공되는 생산 관리 웹(BODA.VMS.Web)에 기록되어 작업지시 · Lot · 작업자 단위의 생산 이력, 품질 분석, 설비 관리에 쓰인다."));
children.push(P("VMS는 .NET 8.0 WPF 기반 데스크톱 프로그램 3종(VMS, VMS.AppSetup, VMS.VisionSetup)과 생산 관리 웹(BODA.VMS.Web)으로 구성되며, 모든 구성 요소는 하나의 설치 파일(MSI)로 제공된다. 웹 서버 없이 검사만 운전하는 단독 모드도 지원한다."));
children.push(H2("1.1 주요 특징"));
[
  "드래그앤드롭 방식의 비전 도구 워크스페이스(VMS.VisionSetup)로 코딩 없이 검사 레시피 구성",
  "15개 카테고리 40종의 비전 도구와 5종 ROI(사각형 · 회전 사각형 · 원 · 타원 · 다각형) 제공",
  "학습된 ONNX 모델을 이용한 딥러닝 추론(검출 · 분할 · 분류 · 이상 탐지 · 앙상블) — 제품 안에서 모델을 학습하지 않음",
  "카메라가 없어도 저장 이미지 · 저장 점군(.vpc) 파일로 레시피 편집과 검사 시험 가능",
  "작업지시 · Lot · 시리얼 · 작업자 추적성, 생산 이력 · 파레토 · SPC · OEE · 보고서 등 생산 관리 웹 동봉",
  "역할 기반 권한, 로그인 연속 실패 잠금, 감사 로그, 백업 · 복원, 라이선스 관리, 인앱 업데이트 등 운영 · 보안 기능 내장",
].forEach((t) => children.push(bullet(t)));
children.push(H2("1.2 용도와 대상 사용자"));
children.push(kvTable(["항목", "내용"], [
  ["용도", "제조 라인의 외관 · 치수 · 문자 · 코드 · 3D 형상 자동 검사와 검사 실적 관리"],
  ["적용 업종 예", "전자 · 자동차 부품, 제약 · 식품 포장, 일반 조립품 등 카메라 검사가 필요한 제조 현장"],
  ["사용자 유형", "설치 담당자(설치 · 시스템 구성), 비전 엔지니어(레시피 작성 · 튜닝), 현장 작업자(운전 · 작업지시 처리), 생산 · 품질 관리자(웹 조회 · 분석), 시스템 관리자(계정 · 백업 · 라이선스)"],
  ["사전 지식", "작업자: Windows 기본 조작, 마우스 · 키보드 사용. 엔지니어: 머신비전 기초(조명 · 노출 · ROI · 이진화 개념), 카메라 IP 설정 등 기본 네트워크 지식. 관리자: 웹 브라우저(Chrome) 사용, 생산 관리 용어(작업지시 · Lot · 불량 코드). 사용자 매뉴얼 §1.4 핵심 용어와 부록 §11.6 약어를 함께 제공한다"],
]));

// ---- 2. 목적 및 적용 범위 ----
children.push(H1("2. 목적 및 적용 범위"));
children.push(H2("2.1 목적"));
children.push(P("본 제품설명서는 VMS의 제품 개요, 동작 환경(하드웨어 · 소프트웨어 요구사항), 구현 · 검증된 기능 명세(Function List), 보안 · 신뢰성 · 유지보수 정보와 공급자 정보를 기술한다. 본 문서에 기술된 기능 목록은 GS 인증 시험 시나리오의 기준이 된다."));
children.push(H2("2.2 적용 범위"));
children.push(P("적용 범위는 BODA VMS 를 이루는 운영 클라이언트 VMS, 시스템 설정 VMS.AppSetup, 비전 설정 VMS.VisionSetup, 영상처리 가속 라이브러리 NativeVision, 생산 관리 웹 BODA.VMS.Web 이며, 모든 구성 요소는 하나의 설치 파일로 제공된다. 딥러닝 검사는 학습된 ONNX 모델 파일을 불러와 추론하는 기능이며, 제품에 모델 학습 기능은 없다."));
children.push(note("※ 본 문서에는 현재 정식 구현 · 동작이 확인된 기능만 기술하였다."));
children.push(H2("2.3 인증 범위 밖 기능 · 장비"));
children.push(P("인증 시험 구성은 PC 1대에 검사 프로그램과 생산 관리 웹 서버를 함께 설치하고, Basler 카메라 1대와 ADLink PCI-7432 IO 보드를 연결하며, 같은 PC 의 Chrome 으로 웹에 접속하는 단일 PC 구성이다(5.2). 다음 기능 · 장비 · 구성은 제품 화면이나 사용자 매뉴얼에 나오더라도 인증 범위 밖이다."));
children.push(gridTable(["기능 · 장비 · 구성", "비고"], [
  ["SLM Recipe Bot (비전 설정의 AI 레시피 제안 도우미)", "로컬 언어 모델 서버가 따로 있어야 동작한다"],
  ["생산 관리 웹의 영어 화면 전환", "제품은 한국어 화면으로 제공한다"],
  ["Basler 외 카메라 제조사 (HIK · Matrox · Dalsa 등)", "시뮬레이션 영상으로만 동작한다"],
  ["Advantech IO 보드 (PCI-1730/1750 계열)", "인증 시험 IO 보드는 ADLink PCI-7432"],
  ["별도 서버 PC 에 웹 서버 설치 · 웹 서버 여러 대 운영", "인증 시험은 단일 PC 구성"],
  ["한 PC 에서 두 라인 운용 (다중 인스턴스)", "—"],
  ["VisionServer 연동", "—"],
  ["GPU 추론 (Cuda · DirectML · TensorRT)", "딥러닝 도구는 CPU 로 추론한다"],
  ["PLC 연동 · 로봇 연동 · 롤러/라인스캔 검사", "기본 구성 라이선스를 설치한 PC 에서는 화면에 나오지 않는다(라이선스 확장 옵션)"],
  ["3D 카메라 실제 촬영", "3D 검사는 저장된 점군 파일(.vpc)을 입력으로 한다"],
  ["AI 모델 학습 · 학습 서버, 다국어 화면", "—"],
], [5, 4]));

// ---- 3. 제품 구성 ----
children.push(H1("3. 제품 구성"));
children.push(P("VMS는 다음 모듈로 구성된다."));
children.push(kvTable(["모듈", "역할"], [
  ["VMS (운영 클라이언트)", "생산 현장 운전 화면. 카메라 제어 · 검사 실행(AUTO RUN) · 판정 · 통계 · 작업지시 · 이미지 저장 · 관리자 도구"],
  ["VMS.AppSetup (시스템 설정)", "시스템 구성 마법사. 애플리케이션 · 웹 연동 · 카메라 · IO 보드 · 초기 관리자 계정 · 보안 모드 · 라이선스 설정"],
  ["VMS.VisionSetup (비전 설정)", "검사 레시피 작성 도구. 영상 취득 · ROI 지정 · 도구 조합 · 시퀀스 편집 · 배치 테스트 · 캘리브레이션"],
  ["NativeVision (C++ 가속)", "AVX2 · FMA 명령어를 쓰는 영상처리 가속 네이티브 라이브러리(VMS · VisionSetup 이 내부적으로 사용)"],
  ["BODA.VMS.Web (생산 관리 웹)", "ASP.NET Core 8 + Blazor 웹. Windows 서비스(BodaVmsWeb, TCP 5292)로 동작. 대시보드 · 작업지시 · 생산 이력 · 품질 · 설비 · 감사 로그 · 라이선스 관리. 같은 설치 파일에서 「Web 서버 포함」으로 설치"],
]));

// ---- 4. 동작 환경 ----
children.push(H1("4. 동작 환경 및 요구사항"));
children.push(H2("4.1 하드웨어 요구사항"));
children.push(kvTable(["항목", "요구 사양"], [
  ["CPU", "x64, AVX2 · FMA 명령어 지원 필수(Intel 4세대 Core 이후 / AMD Zen 이후). Intel Core i5 이상 권장. AVX2 · FMA 를 지원하지 않는 CPU 에서는 동작을 보장하지 않는다"],
  ["메모리", "16GB 이상 권장"],
  ["저장장치", "설치 공간 907MB(웹 서버 포함 설치, 처음 실행 전 기준) + 검사 이미지 저장 공간(보존 일수 × 일 생산량 × 장당 크기). SSD 256GB 이상 권장"],
  ["디스플레이", "1920×1080 이상"],
  ["네트워크", "카메라 연결용 GigE(1Gbps) 포트. 카메라 전용 네트워크 카드 권장(점보 프레임 9000)"],
  ["GPU", "불필요 — 딥러닝 추론은 CPU 로 동작한다(GPU 추론은 인증 범위 밖, 2.3)"],
  ["카메라", "GigE Vision 2D 에어리어 카메라. 미연결 시 저장 이미지 파일로 검사 가능"],
  ["디지털 IO 보드", "ADLink PCI-7432 등(트리거 입력 · 판정 출력, 64비트 드라이버). 설비 신호 연동 시"],
]));
children.push(P("외부 연동 하드웨어 (인증 시험 구성):", { bold: true }));
children.push(gridTable(["구분", "제조사 / 모델", "사양 · 연결", "용도"], [
  ["카메라", "Basler / acA2440-20gc", "GigE Vision, 컬러, 2448×2048(5MP), PoE 또는 외부 전원", "영상 취득 (미연결 시 이미지 파일로 대체)"],
  ["디지털 IO 보드", "ADLink / PCI-7432", "PCI, 절연 DI 32 / DO 32 채널", "트리거 입력, 판정 결과 출력"],
  ["카메라 케이블 · 전원", "—", "Cat5e 이상 LAN 케이블, PoE 인젝터(필요 시)", "카메라 연결"],
], [2, 3, 4, 3]));
children.push(H2("4.2 소프트웨어 요구사항"));
children.push(gridTable(["구분", "명칭", "버전", "비고"], [
  ["운영체제", "Windows 10 IoT Enterprise LTSC 2021", "21H2 (x64)", "라인 PC · 서버 PC 공통"],
  ["런타임", ".NET 8 (Desktop / ASP.NET Core)", "8.0.32", "설치 파일에 동봉(self-contained), 별도 설치 불필요"],
  ["런타임", "Visual C++ 런타임 (x64)", "14.51.36247.0", "런타임 DLL 을 설치 폴더에 동봉, 별도 설치 불필요"],
  ["데이터베이스", "SQLite (Microsoft.Data.Sqlite 내장)", "8.0.0", "프로그램에 내장, 별도 설치 불필요"],
  ["카메라 드라이버", "Basler pylon Camera Software Suite", "26.07.2", "사용자가 별도 설치 (카메라 제조사 제공)"],
  ["IO 보드 드라이버", "ADLink PCIS-DASK", "x64 판", "사용자가 별도 설치 (보드 제조사 제공)"],
  ["웹 브라우저", "Google Chrome (64비트)", "158.0.8127.108 에서 확인", "생산 관리 웹 접속용"],
], [2, 4, 2.5, 4]));
children.push(note("※ 버전은 확인에 쓴 PC 의 설치본 기준이다. .NET · Visual C++ 런타임은 설치 파일에 함께 들어 있어 따로 설치하지 않는다."));
children.push(H2("4.3 주요 사용 라이브러리"));
children.push(P("VMS가 사용하는 주요 오픈소스/서드파티 라이브러리는 다음과 같다. (라이선스 고지는 별도 'OSS 라이선스 확인서' 참조)"));
{
  const c1 = 3400, c2 = 1700, c3 = CONTENT_W - c1 - c2;
  children.push(new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: [c1, c2, c3], rows: [
    new TableRow({ tableHeader: true, children: [hcell("라이브러리", c1), hcell("버전", c2), hcell("용도", c3)] }),
    ...[
      ["OpenCvSharp4 (+ Extensions/WpfExtensions/runtime.win)", "4.11.0", "영상처리"],
      ["CommunityToolkit.Mvvm", "8.4.0", "MVVM 인프라"],
      ["HelixToolkit.Wpf.SharpDX", "3.1.2", "3D 포인트클라우드 시각화"],
      ["Microsoft.ML.OnnxRuntime.Gpu", "1.21.0", "딥러닝 추론"],
      ["Tesseract", "5.2.0", "OCR 문자 인식"],
      ["ZXing.Net", "0.16.11", "바코드/QR/DataMatrix 판독"],
      ["Microsoft.AspNetCore.SignalR.Client", "8.0.0", "Web 실시간 연동"],
      ["Microsoft.Data.Sqlite", "8.0.0", "로컬 데이터 저장"],
      ["BCrypt.Net-Next", "4.0.3", "비밀번호 단방향 해시"],
    ].map(([a, b, c], i) => new TableRow({ children: [
      cell(a, c1, { fill: i % 2 ? "F4F7FB" : "FFFFFF" }),
      cell(b, c2, { mono: true, fill: i % 2 ? "F4F7FB" : "FFFFFF" }),
      cell(c, c3, { fill: i % 2 ? "F4F7FB" : "FFFFFF" }),
    ] })),
  ] }));
}
children.push(H2("4.4 성능 및 처리 용량"));
children.push(kvTable(["항목", "내용"], [
  ["검사 처리 시간", "도구 종류 · 개수 · 이미지 크기에 따라 달라진다. 검사 1회 처리 시간은 VMS 화면 KPI 의 PROC(ms), 연속 검사 간격은 TACT TIME(초)으로 표시된다"],
  ["카메라 연결 수", "인증 시험 구성: 라인 PC 1대에 카메라 1대 (설정 마법사에서 여러 대 등록 가능)"],
  ["라인 PC 연결 수", "웹 서버 1대당 라인 PC 최대 100대 (라인 번호 0~99)"],
  ["생산 이력 보관", "라인 PC 로컬 검사 이력 기본 90일(Retention Settings 에서 변경), 웹 검사 이력 기본 무제한"],
  ["검사 이미지 보관", "라인 PC: 보존 기간(일) 설정, 0 = 무제한. 기간이 지난 날짜 폴더는 VMS 시작 2분 뒤 한 번, 켜 둔 동안 하루 한 번 정리한다. 웹 서버에 올린 검사 사진: 기본 90일 보관 후 자동 삭제"],
  ["오프라인 보관", "웹 서버 연결이 끊긴 동안 결과를 업로드 큐(파일)에 보관했다가 연결이 돌아오면 순서대로 재전송한다(재시작 후에도 유지)"],
  ["디스크 여유 공간", "프로그램이 쓰는 드라이브의 여유 공간이 1GB 미만이면 Health Check 가 경고(Warn)한다"],
]));
children.push(H2("4.5 적용 표준 및 규격"));
children.push(kvTable(["표준 / 규격", "적용 내용"], [
  ["GigE Vision / GenICam", "카메라 연결 · 제어 인터페이스"],
  ["GS1 General Specifications", "Code Reader 의 GS1 데이터(Application Identifier) 해석"],
  ["ISO/IEC 16022 · 18004 · 15417 · 15438", "DataMatrix · QR Code · Code 128 · PDF417 판독"],
  ["ISO/IEC 15415 (준용)", "DataMatrix 인쇄 품질 등급(A~F) 간이 산출. 공인 검증기를 대체하지 않는다"],
  ["ONNX", "딥러닝 모델 파일 형식"],
  ["HTTP/1.1 · TLS · WebSocket", "웹 통신, 원격 서버 HTTPS 연결, 실시간 화면 갱신"],
  ["PDF · CSV · XLSX", "보고서 · 이력 내보내기 파일 형식"],
], 3400));

// ---- 5. 설치 및 실행 ----
children.push(H1("5. 설치 및 실행"));
children.push(P("상세 절차 및 화면은 '사용자 매뉴얼' 2장 · 3장에서 스크린샷과 함께 다룬다. 본 장은 개요만 기술한다."));
children.push(H2("5.1 설치 주체와 방법"));
children.push(kvTable(["항목", "내용"], [
  ["설치 주체", "고객이 설치 파일(MSI)로 직접 설치할 수 있으며, 요청 시 공급자(바심) 엔지니어가 방문해 설치 · 시스템 구성 · 레시피 작성을 지원한다(지원 조건은 계약에 따른다)"],
  ["설치 파일", "BODA VMS MSI 1개(데스크톱 프로그램 + 생산 관리 웹 + 런타임 동봉). 인터넷 연결 없이 설치 가능"],
  ["설치 권한", "Windows 관리자 권한 필요(웹 서비스 등록 · 방화벽 규칙 생성)"],
  ["사전 설치", "카메라 드라이버(Basler pylon), IO 보드 드라이버(ADLink PCIS-DASK x64) — 4.2 참조"],
  ["라이선스", "PC 지문 코드로 발급받은 라이선스 파일을 시스템 설정 마법사 마지막 단계에서 가져온다. 라이선스를 먼저 넣어야 마법사가 기본 구성(5단계)으로 표시된다"],
]));
children.push(H2("5.2 인증 시험 구성"));
children.push(P("인증 시험 구성은 PC 1대에 검사 프로그램(VMS · VMS.AppSetup · VMS.VisionSetup)과 생산 관리 웹 서버를 함께 설치하고, 같은 PC 의 Chrome 으로 웹(http://localhost:5292)에 접속하는 단일 PC 구성이다. 카메라(Basler acA2440-20gc)는 카메라 전용 네트워크 카드에, IO 보드(ADLink PCI-7432)는 PC 의 PCI 슬롯에 연결한다."));
children.push(H2("5.3 설치 절차 개요"));
[
  "1) 카메라 · IO 보드 드라이버를 설치하고 카메라 IP 를 설정한다.",
  "2) BODA VMS MSI 를 실행해 설치한다(설치 구성 「Web 서버 포함」 기본 선택).",
  "3) 최초 실행 시 시스템 설정 마법사(VMS.AppSetup)가 열린다. 마지막 단계에서 라이선스를 먼저 가져온 뒤, 애플리케이션 · 웹 서버 연동(또는 단독 모드) · 초기 관리자 비밀번호 · 카메라 · IO 보드 · 보안 모드를 차례로 설정하고 저장한다.",
  "4) 마법사 2단계에서 동봉 웹 서버를 켜면 Windows 서비스(BodaVmsWeb)로 동작하며 http://localhost:5292 로 접속할 수 있다.",
  "5) VMS.VisionSetup 에서 검사 레시피를 작성하고, VMS 에서 레시피를 불러와 운전한다.",
].forEach((t) => children.push(bullet(t)));

children.push(new Paragraph({ children: [new PageBreak()] }));

// ---- 6. 기능 명세 ----
children.push(H1("6. 기능 명세 (Function List)"));
children.push(P(`6.1 은 GS 인증 신청 기능 리스트(${FEATURES.length} 항목)와 같은 번호 · 내용이다. 시험은 이 번호를 기준으로 한다. 6.2 ~ 6.5 는 같은 기능을 프로그램 · 화면별 버튼과 메뉴 이름으로 풀어 쓴 것이다.`));

children.push(H2(`6.1 기능 리스트 (${FEATURES.length} 항목)`));
{
  const ratio = [5, 15, 13, 22, 45];
  const sum = ratio.reduce((a, x) => a + x, 0);
  const w = ratio.map((x) => Math.floor(CONTENT_W * x / sum));
  w[w.length - 1] += CONTENT_W - w.reduce((a, x) => a + x, 0);
  const rows = FEATURES.map((f, i) => {
    const fill = i % 2 ? "F4F7FB" : "FFFFFF";
    const det = [new TextRun({ text: f.detail, size: 19 })];
    if (f.note) det.push(new TextRun({ text: "※ " + f.note, size: 17, color: "595959", break: 1 }));
    return new TableRow({ cantSplit: true, children: [
      cell(String(f.no), w[0], { bold: true, fill }), cell(f.big, w[1], { fill }), cell(f.mid, w[2], { fill }),
      cell(f.small, w[3], { bold: true, fill }), cell(det, w[4], { fill }),
    ] });
  });
  children.push(new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: w, rows: [
    new TableRow({ tableHeader: true, children: ["번호", "대분류", "중분류", "기능", "상세 내용"].map((h, i) => hcell(h, w[i])) }),
    ...rows,
  ] }));
}
children.push(P("※ 표시는 시험 구성 · 조건에 관한 참고 사항이다.", { italics: true, size: 18, color: "595959" }));

children.push(H2("6.2 시스템 설정 — VMS.AppSetup"));
children.push(P("6.2 ~ 6.5 의 기능명(UI 라벨)은 실제 화면의 버튼/메뉴 텍스트와 일치한다. 영문 라벨은 화면 표기를 그대로 표기하였다. 글자 없이 아이콘만 있는 버튼은 「아이콘」으로 표기하고 마우스를 올리면 나오는 안내를 설명에 적었다."));
children.push(funcTable([
  ["AS-01", "Application Settings", "애플리케이션 기본 설정 및 네트워크(Web 서버 주소 등) 구성"],
  ["AS-02", "Camera Configuration", "카메라 제조사·IP 등 연결 설정"],
  ["AS-03", "IO Board Configuration", "디지털 IO 보드(ADLink / Advantech) 등록 · 채널 수 설정"],
  ["AS-04", "Initial Admin Passwords", "초기 VMS Admin / Local Fallback Admin 계정 비밀번호 설정(Application Settings 단계의 카드). 기본 비밀번호 없음, 비밀번호 규칙(3종 8자 이상 또는 2종 10자 이상) 확인"],
  ["AS-05", "Security & License", "보안 모드(Production / Development) 저장, SW 라이선스 설치 · 상태 확인"],
]));

children.push(H2("6.3 운영 클라이언트 — VMS (메인 화면)"));
children.push(H3("6.3.1 카메라 제어 / 검사 실행"));
children.push(funcTable([
  ["OP-01", "Grab", "카메라에서 단일 이미지 1장 취득"],
  ["OP-02", "Live", "연속 라이브 그랩 시작"],
  ["OP-03", "Stop", "라이브 그랩 정지"],
  ["OP-04", "AUTO RUN", "자동 검사 운영 시작(작업자 로그인·레시피 등 조건 충족 시)"],
  ["OP-05", "STOP", "자동 운영 정지"],
  ["OP-06", "Inspect", "현재 이미지로 검사 1회 수동 실행"],
]));
children.push(H3("6.3.2 레시피 관리"));
children.push(funcTable([
  ["RC-01", "Load", "선택한 레시피 로드"],
  ["RC-02", "New", "새 레시피 생성"],
  ["RC-03", "「아이콘」 저장", "현재 레시피 저장 — 안내 「현재 레시피를 저장합니다」"],
  ["RC-04", "「아이콘」 내보내기", "레시피 파일 내보내기 — 안내 「현재 레시피를 파일로 내보냅니다」"],
  ["RC-05", "「아이콘」 가져오기", "레시피 파일 가져오기 — 안내 「레시피 파일을 가져옵니다」"],
  ["RC-06", "Available Recipes", "사용 가능한 레시피 목록 표시/선택"],
]));
children.push(H3("6.3.3 작업지시 / 추적성"));
children.push(funcTable([
  ["WO-01", "Work Orders", "작업지시 목록 조회·선택(Order No / Product / Recipe / Progress / Status / Planned Start)"],
  ["WO-02", "Operator (Login / Logout)", "작업자 로그인/로그아웃"],
  ["WO-03", "Ctx: WO / Lot / S/N", "작업지시·Lot·시리얼 컨텍스트 입력(추적성 첨부). Lot 은 Web 에서 발행한 열린 Lot 목록에서 선택(여러 Lot 병행 운영)"],
]));
children.push(H3("6.3.4 통계 / 결과 모니터링"));
children.push(funcTable([
  ["ST-01", "TACT TIME / YIELD / TOTAL / OK / NG", "실시간 검사 KPI 표시"],
  ["ST-02", "Recent Inspections", "최근 검사 이력(Total / Pass / Fail) 및 Clear"],
  ["ST-03", "NG History", "불량 이미지 히스토리 표시"],
  ["ST-04", "전체 이력", "이 PC 에 저장된 검사 이력 조회(기간·판정·레시피 필터, 일별 집계, NG 파레토, CSV) — Web 서버 없이 운전하는 단독 모드 포함"],
]));
children.push(H3("6.3.5 이미지 저장 / Web 연동 / 업데이트"));
children.push(funcTable([
  ["IM-01", "Image Save Settings", "양품/불량 이미지 저장(저장 경로·포맷/품질·파일명 규칙·보존 기간·Web 전송) 설정"],
  ["SY-01", "Sync Parameters", "Web 서버와 레시피 파라미터 동기화"],
  ["UP-01", "Check for updates", "신규 버전 확인"],
]));
children.push(H3("6.3.6 외부 도구 실행"));
children.push(funcTable([
  ["EX-01", "Vision Tool Setup", "비전 설정(VMS.VisionSetup) 실행"],
  ["EX-02", "System Setup", "시스템 설정(VMS.AppSetup) 실행"],
]));
children.push(H3("6.3.7 관리자 도구 (Admin 전용)"));
children.push(funcTable([
  ["AD-01", "User Management", "사용자 계정·권한 관리, 비밀번호 변경(연속 실패 잠금 해제)"],
  ["AD-02", "Audit Log Viewer", "감사 로그 조회"],
  ["AD-03", "Health Check", "시스템 상태 점검"],
  ["AD-04", "Backup / Restore", "데이터 백업 및 복원"],
  ["AD-05", "Auto Backup Settings", "자동 백업 정책 설정"],
  ["AD-06", "Retention Settings...", "데이터 보존 정책 설정"],
  ["AD-07", "Support Package...", "원격 지원용 진단 패키지 생성"],
]));

children.push(H2("6.4 비전 설정 — VMS.VisionSetup"));
children.push(H3("6.4.1 워크스페이스 / 카메라 / 레시피"));
children.push(funcTable([
  ["VS-01", "Camera", "카메라 선택 및 이미지 취득(미연결 시 파일 불러오기)"],
  ["VS-02", "Steps", "검사 스텝 추가/삭제/순서 변경"],
  ["VS-03", "Recipe", "레시피 신규/열기/저장"],
  ["VS-04", "Run", "검사 파이프라인 1회/연속 실행"],
  ["VS-05", "Sequence", "시퀀스(IO 보드 트리거 입력 · 판정 출력 흐름) 편집"],
  ["VS-06", "Batch Test...", "다수 이미지 일괄 검사/검증"],
  ["VS-07", "Camera → Calibration Manager...", "카메라 캘리브레이션 (체커보드 · 원형 그리드)"],
  ["VS-08", "3D (Load 3D Data / Save 3D Data / Generate Height Map)", "저장 점군(.vpc) 불러오기 · 저장, 높이 맵 생성 — 3D 검사 도구의 입력"],
  ["VS-09", "예제 Template", "예제 템플릿 갤러리 — 검사 유형별 예제 템플릿을 골라 선택한 스텝에 적용"],
]));
children.push(H3("6.4.2 ROI(검사 영역) 지정"));
children.push(funcTable([
  ["RoI-01", "Select", "ROI 선택/편집 모드"],
  ["RoI-02", "Rectangle", "사각형 ROI 지정"],
  ["RoI-03", "RectAffine", "회전 사각형(Affine) ROI 지정"],
  ["RoI-04", "Circle", "원형 ROI 지정"],
  ["RoI-05", "Ellipse", "타원 ROI 지정"],
  ["RoI-06", "Polygon", "다각형 ROI 지정"],
]));
children.push(H3("6.4.3 이미지 뷰"));
children.push(funcTable([
  ["IV-01", "2D Image / Depth Map / Point Cloud", "2D·깊이맵·포인트클라우드 뷰 전환"],
  ["IV-02", "Save Image", "현재 표시 이미지 저장"],
  ["IV-03", "- / + / Fit / Delete / Clear All", "축소/확대·화면 맞춤·ROI 삭제·전체 지우기"],
]));
children.push(H3("6.4.4 비전 도구 팔레트 (15 카테고리 · 40종)"));
children.push(funcTable([
  ["TP-01", "Preprocessing (Color)", "컬러 전처리 — Blur / Morphology / Image Enhance / Polar Unwrap (4종)"],
  ["TP-02", "Conversion (Gray)", "그레이 변환 — Grayscale / Threshold / Edge Detection / Histogram (4종)"],
  ["TP-03", "Pattern Matching", "패턴 매칭 — Feature Match / Shape Match (2종)"],
  ["TP-04", "Alignment", "얼라인 — Match Align / Multi-Step Align (2종), 설비(스테이지) 보정량 산출"],
  ["TP-05", "Blob Analysis", "블롭 분석 — Blob (1종)"],
  ["TP-06", "Measurement", "치수 측정 — Caliper / Line Fit / Circle Fit / Geometry (4종)"],
  ["TP-07", "Identification", "문자 인식·검증 — OCR / OCV (2종)"],
  ["TP-08", "Code Reading", "코드 판독 — Code Reader (1종, 1D 바코드·2D QR/DataMatrix)"],
  ["TP-09", "3D Processing", "점군 처리 — PointCloud Filter / Registration / Mask Crop / Cluster (4종)"],
  ["TP-10", "3D Measurement", "3D 측정 — PointCloud Deviation / Height Slicer / Plane Fit / 3D Geometry / PointCloud Line Fit (5종)"],
  ["TP-11", "Deep Learning", "딥러닝 추론 — Detection / Segmentation / RF-DETR-seg / Classify / Anomaly (5종)"],
  ["TP-12", "Judgment", "종합 판정 — Result / Ensemble (2종, Ensemble 은 딥러닝 판정 결합)"],
  ["TP-13", "Color", "색상 검사 — Color Extract / Color Match (2종)"],
  ["TP-14", "Calibration", "보정 적용 — Image Rectify (1종). 캘리브레이션 자체는 별도 메뉴"],
  ["TP-15", "Surface Analysis", "표면 분석 — Photometric Stereo (1종)"],
]));

children.push(H2("6.5 생산 관리 웹 — BODA.VMS.Web"));
children.push(funcTable([
  ["WB-01", "대시보드 (Dashboard)", "라인 생산/품질 KPI 대시보드"],
  ["WB-02", "안돈 보드 (Andon Board)", "현장 표시용 라인 상태 보드"],
  ["WB-03", "알람 (Alarms)", "알람 조회"],
  ["WB-04", "생산 이력 (Production History)", "검사 생산 이력 조회(검사 이미지 열람 포함)"],
  ["WB-05", "작업 지시 (Work Orders)", "작업지시 생성/진행/완료 관리"],
  ["WB-06", "제품 (Products) · 작업자 (Operators)", "제품 마스터 · 작업자 관리"],
  ["WB-07", "레시피 파라미터 (Recipe Parameters)", "레시피별 검사 기준값(파라미터) 관리"],
  ["WB-08", "파레토 분석 (Pareto Analysis) · SPC 관리도 (SPC Chart)", "불량 파레토 분석 · SPC 관리도"],
  ["WB-09", "불량 코드 (Defect Codes)", "불량 코드 마스터 관리"],
  ["WB-10", "교대 리포트 (Shift Report) · PDF 리포트 (PDF Reports)", "교대별 생산 리포트 · PDF 리포트 생성"],
  ["WB-11", "비전 클라이언트 (Vision Clients)", "라인(검사 PC) 관리"],
  ["WB-12", "OEE 설비종합효율 (OEE) · 설비 신뢰성 (Reliability (MTBF/MTTR))", "설비종합효율 · MTBF/MTTR 조회"],
  ["WB-13", "예방 보전 (Maintenance)", "예방 보전 관리"],
  ["WB-14", "불량률 예측 (Defect Rate Forecast)", "불량률 예측 조회"],
  ["WB-15", "사용자 승인 (User Approvals)", "웹 사용자 승인 · 권한 관리 (Admin)"],
  ["WB-16", "감사 로그 (Audit Logs)", "감사 로그 조회 (Admin)"],
  ["WB-17", "교대 마스터 (Shift Master) · 시스템 설정 (Settings) · SW 라이선스 (SW License)", "교대 마스터 · 시스템 설정 · SW 라이선스 좌석 현황 (Admin)"],
]));
children.push(P("※ 웹 메뉴 이름은 한국어 화면 표기이며, 괄호 안 영문은 참고 표기다. 웹의 영어 화면 전환은 인증 범위 밖이다(2.3).", { italics: true, size: 18, color: "595959" }));

children.push(new Paragraph({ children: [new PageBreak()] }));

// ---- 7. 대표 화면 ----
children.push(H1("7. 사용자 인터페이스 및 대표 화면"));
children.push(P("아래는 제품의 대표 화면이다. 화면별 상세 조작법은 '사용자 매뉴얼'에서 다룬다."));
children.push(H2("7.1 운영 클라이언트 (VMS) 메인 화면"));
children.push(image("01_vms_main.png", 600));
children.push(caption("그림 7-1. VMS 운영 메인 화면 — 상단 운영 흐름(작업자/작업지시/AUTO RUN), KPI 스트립, 카메라 표시 영역, 사이드 패널(Settings)"));
children.push(H2("7.2 비전 설정 (VMS.VisionSetup) 워크스페이스"));
children.push(image("v3/vs/full_main_scene.png", 600));
children.push(caption("그림 7-2. 비전 설정 — 카메라/Steps/Tool Palette(15 카테고리 40종), Tool Workspace, ROI 도구(Select/Rectangle/RectAffine/Circle/Ellipse/Polygon) 및 이미지 뷰"));
children.push(H2("7.3 시스템 설정 마법사 (VMS.AppSetup)"));
children.push(image("02_appsetup_welcome.png", 420));
children.push(caption("그림 7-3. 시스템 설정 마법사 시작 화면"));

children.push(H2("7.4 인터페이스 유형과 화면 언어"));
children.push(kvTable(["항목", "내용"], [
  ["데스크톱 GUI", "VMS · VMS.AppSetup · VMS.VisionSetup — WPF 창 기반 그래픽 사용자 인터페이스, 마우스 · 키보드 입력"],
  ["웹 GUI", "BODA.VMS.Web — Chrome 브라우저 화면. 작업자 출근 · 퇴근용 키오스크 전체 화면 포함"],
  ["외부 인터페이스", "카메라(GigE Vision), 디지털 IO 보드(트리거 입력 · 판정 출력), 라인 PC ↔ 웹 서버(HTTP, 실시간 알림)"],
  ["화면 언어", "한국어. 버튼 · 도구 이름 일부는 업계에서 쓰는 영문 용어를 그대로 쓴다. 웹의 영어 화면 전환은 인증 범위 밖(2.3)"],
  ["화면 해상도", "1920×1080 기준"],
]));

// ---- 8. 보안 ----
children.push(new Paragraph({ children: [new PageBreak()] }));
children.push(H1("8. 보안"));
children.push(H2("8.1 사용자 인증"));
children.push(kvTable(["대상", "인증 방식과 규칙"], [
  ["데스크톱 시스템 사용자", "아이디 · 비밀번호 로그인. 등급 Operator / Engineer / Admin. 비밀번호는 대문자 · 소문자 · 숫자 · 특수문자 가운데 3종을 섞으면 8자 이상, 2종이면 10자 이상이어야 하며, 사용자를 만들 때 · 비밀번호를 바꿀 때 · 설정 마법사에서 정할 때 확인한다. 같은 계정으로 연속 5회 틀리면 15분 동안 잠기고(프로그램을 다시 시작해도 유지), 로그인 창이 남은 시간을 안내한다. 관리자가 새 비밀번호를 정하면 바로 풀린다"],
  ["초기 관리자 계정", "고정된 기본 비밀번호가 없다. VMS 관리자(admin)와 비상 계정(local-admin)의 비밀번호는 설치할 때 시스템 설정 마법사에서 정하며, 정하기 전에는 그 계정으로 로그인할 수 없다. 웹 관리자(admin) 비밀번호도 설치할 때 정한다(설정 마법사 또는 배포 스크립트)"],
  ["작업자", "사번 + PIN(숫자 4~8자리)으로 VMS 또는 키오스크에서 로그인하고 출근 이력이 남는다. 같은 사번으로 PIN 을 연속 5회 틀리면 15분 동안 잠기며, 관리자가 웹에서 PIN 을 다시 정하면 바로 풀린다"],
  ["웹 사용자", "아이디 · 비밀번호 로그인, 회원가입 후 관리자 승인. 비밀번호 8자 이상 + 대/소문자 · 숫자 · 특수문자 중 3종, 또는 10자 이상 + 2종. 연속 5회 실패 시 15분 잠금"],
  ["로그인 실패 안내", "데스크톱은 없는 사용자와 틀린 비밀번호를, 웹은 없는 계정 · 틀린 비밀번호 · 승인 대기를 구분하지 않는 하나의 안내 문구를 쓴다"],
], 2600));
children.push(H2("8.2 접근 권한 관리"));
children.push(P("데스크톱은 등급별로 레시피 편집 · 삭제, 카메라 설정, 설정 도구 실행, 시스템 구성 변경, 사용자 관리 권한을 나눈다. 권한이 없는 기능은 버튼이 꺼지거나 보이지 않아 실행할 수 없으며, 로그인 거부(틀린 비밀번호 · 잠금 등)는 감사 로그의 Authentication 분류에 Denied 로 기록된다. 웹은 Guest / User / Admin 역할로 메뉴 접근을 제한하며, 권한 없는 화면에 주소로 직접 들어가도 화면과 데이터 요청이 모두 차단된다. (등급별 권한표: 사용자 매뉴얼 §4.12 · §8.2)"));
children.push(H2("8.3 데이터 보호 (암호화)"));
[
  "비밀번호와 작업자 PIN 은 BCrypt 단방향 해시로 DB 에 저장한다.",
  "웹 초기 관리자 비밀번호는 설정 마법사(또는 배포 스크립트)가 웹 서버 설정 파일에 적어 두며, 웹 서버가 처음 시작해 admin 계정을 만든 직후 설정 파일에서 지운다. 관리자 비밀번호를 재설정할 때 적어 둔 값도 적용 직후 지운다.",
  "웹 로그인 토큰 서명 키는 설치할 때 무작위로 만들며, 웹 서버 설정 파일의 접근 권한을 관리자로 제한한다.",
  "보안 모드 Production(운영 권장)에서는 다른 PC 의 웹 서버에 HTTPS 로만 연결하고 인증서를 검증한다. 같은 PC(localhost) 연결만 HTTP 를 허용한다.",
  "설치 파일과 함께 설치한 동봉 웹 서버는 이 PC 의 모든 네트워크 주소(포트 5292)에서 응답하고, 설치 파일이 Windows 방화벽 인바운드 규칙 「BODA VMS Web (5292/TCP)」을 만든다. 다른 PC 에서 접속할 필요가 없는 현장은 이 규칙을 끄거나 프로필을 줄인다(사용자 매뉴얼 §2.4).",
  "인앱 업데이트로 내려받은 설치 파일은 SHA-256 해시로 검증한 뒤 설치하며, 해시 정보가 없거나 맞지 않으면 설치하지 않는다.",
].forEach((t) => children.push(bullet(t)));
children.push(H2("8.4 감사 로그"));
children.push(P("데스크톱은 로그인 성공 · 거부, 사용자 관리, 설정 변경, 백업 등 관리 행위를 날짜별 파일로 기록하고 Audit Log Viewer 로 기간 · 분류 · 결과별 조회와 CSV 내보내기를 한다. 웹은 기준 정보의 생성 · 수정 · 삭제와 로그인 · 로그아웃 · 잠금 이력을 DB 에 기록한다. 비밀번호 · PIN 값은 기록하지 않거나 가려서 기록하며, 기록은 화면에서 수정 · 삭제할 수 없다."));
children.push(H2("8.5 소프트웨어 사용권 (라이선스)"));
children.push(P("PC 하드웨어 지문에 묶인 라이선스 파일로 사용권 상태, 확장 옵션 구성, 좌석 수를 관리한다. 웹 서버가 있는 구성은 서버에만 라이선스를 설치하고 라인 PC 는 서버에서 사용권(좌석)을 받는다. 서버와 연결이 끊겨도 마지막 좌석 갱신 후 72시간 동안 정상 동작하며, 72시간 동안 갱신이 없는 좌석은 자동 반환된다. 현재 판은 라이선스가 없거나 맞지 않아도 실행을 막지 않고 상태 표시와 기록에 경고를 남긴다. 라이선스 파일이 없는 PC 는 확장 옵션 화면이 모두 보이므로, 인증 시험 PC 에는 기본 구성 라이선스를 먼저 설치한다."));

// ---- 9. 신뢰성 ----
children.push(H1("9. 신뢰성"));
children.push(H2("9.1 오류 방지 기능"));
[
  "입력값 확인: 라인 번호가 0~99 를 벗어나면 설정 마법사가 다음 단계로 넘어가지 않는다. 자동 백업 주기(1~720시간)와 보존 기간(1~365일)은 범위를 벗어난 값을 허용 범위의 끝값으로 맞춰 저장한다. 비밀번호 · 작업자 PIN 이 규칙에 맞지 않으면 저장하지 않는다.",
  "확인 절차: 프로그램 종료, 시스템 사용자 삭제, 웹의 데이터 삭제 등 되돌릴 수 없는 작업 전에 확인 창을 표시한다.",
  "운전 조건 점검: 작업자 로그인 · 작업지시 선택 등 조건이 충족되지 않으면 AUTO RUN 을 시작하지 않고 버튼 안내로 사유를 알린다.",
  "데이터 무결성: 출근 이력이 있는 작업자는 삭제할 수 없고 비활성으로만 바꾼다. 같은 검사 결과가 두 번 전송되어도 수량은 한 번만 집계된다.",
  "판정 안전 처리: 좌표 기준 도구가 대상을 찾지 못하면 후속 도구를 실행하지 않고 NG 로 처리한다.",
  "무단 접근 방지: 데스크톱 · 웹 로그인과 작업자 PIN 은 연속 5회 실패 시 15분 동안 잠긴다.",
].forEach((t) => children.push(bullet(t)));
children.push(H2("9.2 오류 발생 시 운영"));
children.push(kvTable(["상황", "동작"], [
  ["웹 서버 연결 끊김", "검사는 계속하며 결과를 업로드 큐에 보관하고, 연결이 돌아오면 순서대로 재전송한다. 상태바에 Web Disconnected 표시"],
  ["라인 PC 응답 없음", "15초 이상 생존 신호가 없으면 웹이 라인을 오프라인으로 처리하고 알람을 만들며 작업자 세션을 닫는다. 복구되면 알람은 자동 해제"],
  ["라이선스 서버 연결 끊김", "마지막 좌석 갱신 후 72시간 동안 정상 동작"],
  ["카메라 연결 실패", "상태바 CAM 표시와 System Log 로 알리고, 저장 이미지 파일로 수동 검사 가능"],
  ["디스크 공간 부족", "Health Check 가 여유 공간 1GB 미만을 경고한다. 보존 정책으로 기간이 지난 검사 이미지 · 이력 · 로그를 자동 정리한다"],
  ["업데이트 실패", "설치 파일을 복구용으로 남기고 실패 사유를 기록한다. 남긴 설치 파일을 다시 실행해 복구한다"],
  ["웹 서버 미사용", "단독 모드로 검사만 운전하고 이력은 라인 PC 의 로컬 DB 에 저장한다"],
]));
children.push(H2("9.3 백업 및 복구"));
children.push(gridTable(["대상", "백업 방법", "복구 방법"], [
  ["라인 PC (설정 · 레시피 · 사용자 · 검사 이력)", "관리자 도구 → Backup / Restore 에서 ZIP 생성(수동), Auto Backup Settings 로 주기 백업(자동)", "Backup / Restore 에서 ZIP 선택 → 「기존 파일 덮어쓰기」 확인 → [Run Restore] → VMS 재시작"],
  ["웹 서버 DB", "하루 1회 자동으로 DB 사본을 만들어 14벌 보관 (C:\\ProgramData\\BODA\\VMS\\backups)", "웹 서비스를 멈추고 백업 사본을 DB 파일(BodaVision.db) 자리에 복사한 뒤 서비스를 시작한다"],
  ["웹 서버 설정 · 서명 키", "설정 파일(appsettings.Production.json)을 수동 복사", "같은 경로에 복사한 뒤 서비스 재시작"],
], [3, 4, 4]));
children.push(note("※ 레시피를 크게 바꾸기 전, 프로그램 업그레이드 전, PC 교체 전에는 수동 백업을 권장한다. 상세 절차: 사용자 매뉴얼 §9.1"));

// ---- 10. 유지보수 ----
children.push(H1("10. 유지보수"));
children.push(H2("10.1 유지보수 지원 기능"));
[
  "Health Check: 설정 파일 · 보안 옵션 · 웹 서버 · 라이선스 · 디스크 여유 공간을 점검해 Pass / Warn / Fail 로 표시한다.",
  "Support Package: 설정 · 감사 로그 · 환경 정보 · 상태 스냅샷을 ZIP 으로 만들어 공급자에 전달한다(레시피 · 사용자 DB 제외, 설정 안의 비밀 값은 가림).",
  "System Log 와 로그 파일: 프로그램 동작 · 오류를 화면과 날짜별 파일로 기록한다.",
  "버전 확인: 프로그램 화면(로그인 창 · 상태바)과 웹 화면에서 설치된 제품명 · 버전을 확인할 수 있다.",
].forEach((t) => children.push(bullet(t)));
children.push(H2("10.2 변경(업데이트) 절차"));
children.push(kvTable(["항목", "내용"], [
  ["인앱 업데이트", "VMS 사이드 패널 Updates → [Check for updates] → 새 버전 다운로드(SHA-256 검증) → 설치. 웹 서비스는 설치 후 다시 시작해 응답까지 확인한다. 인터넷 연결 필요"],
  ["설치 파일 업그레이드", "새 버전 MSI 를 실행하면 이전 버전을 자동으로 제거하고 설치한다. 설치 구성(웹 서버 포함 여부)은 이전 설치를 따른다"],
  ["데이터 보존", "설정 · 레시피 · 검사 이력 · 캘리브레이션은 업그레이드 · 제거 뒤에도 남아 새 버전에서 그대로 쓴다"],
  ["변경 이력 제공", "버전별 변경 내용을 릴리스 노트로 제공한다"],
]));
children.push(H2("10.3 유지보수 정책"));
children.push(kvTable(["항목", "내용"], [
  ["하자 보수", "납품(설치) 후 계약에서 정한 기간 동안 무상으로 하자를 보수한다"],
  ["유지보수 계약", "무상 기간 이후 연간 유지보수 계약 — 업데이트 제공, 기술 지원, 원격 점검"],
  ["지원 방법", "전화 · 이메일 접수, 원격 지원(Support Package 분석), 필요 시 현장 방문"],
  ["지원 범위", "소프트웨어 결함 수정, 업데이트 배포, 사용 문의 응대. 고객 요청에 따른 기능 추가 · 레시피 신규 작성은 별도 협의"],
]));

// ---- 11. 공급자 ----
children.push(H1("11. 공급자 및 운영 지원"));
children.push(kvTable(["항목", "내용"], [
  ["공급자", "주식회사 바심 (VASIM Co., Ltd.)"],
  ["주소", "경기도 수원시 권선구 산업로156번길 142-10, 비동 418·419호"],
  ["홈페이지", "https://vasim.co.kr"],
  ["기술 지원 연락처", "TEL 031-421-9063 · E-mail gdkim@vasim.co.kr (기업부설연구소)"],
  ["지원 시간", "평일 근무 시간 (주말 · 공휴일 제외)"],
]));

// ---- 12. 제약사항 ----
children.push(H1("12. 제약사항"));
[
  "운영체제는 Windows 10 IoT Enterprise LTSC 2021 (x64)에서 동작을 확인하였다.",
  "CPU 는 AVX2 · FMA 명령어를 지원해야 하며, 지원하지 않는 CPU 에서는 동작을 보장하지 않는다.",
  "카메라는 GigE Vision 2D 에어리어 카메라를 지원하며, 인증 시험 구성 모델은 Basler acA2440-20gc 이다. 그 밖의 제조사는 시뮬레이션으로 동작한다.",
  "3D 검사는 저장된 점군 파일(.vpc)을 입력으로 한다.",
  "딥러닝 도구는 사용자가 준비한 ONNX 모델로 CPU 추론만 수행하며, 모델 학습 기능은 제공하지 않는다.",
  "인앱 업데이트는 업데이트 서버에 접속할 수 있는 인터넷 연결이 필요하다. 폐쇄망에서는 설치 파일로 업그레이드한다.",
  "라인 번호는 0~99, 웹 서버 1대당 라인 PC 는 최대 100대이다.",
  "생산 관리 웹은 Google Chrome 사용을 기준으로 한다.",
  "화면 언어는 한국어이며, 2.3 의 인증 범위 밖 기능 · 장비는 시험 대상이 아니다.",
].forEach((t) => children.push(bullet(t)));

// ---- 문서 이력 ----
children.push(new Paragraph({ children: [new PageBreak()] }));
children.push(H1("문서 이력"));
{
  const c1 = 1600, c2 = 1600, c3 = CONTENT_W - c1 - c2;
  children.push(new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: [c1, c2, c3], rows: [
    new TableRow({ tableHeader: true, children: [hcell("버전", c1), hcell("일자", c2), hcell("변경 내용", c3)] }),
    new TableRow({ children: [cell("1.0", c1), cell("2026-06-12", c2), cell("최초 작성 (제품 개요·동작환경·기능명세·대표화면)", c3)] }),
    new TableRow({ children: [cell("1.1", c1), cell("2026-11-02", c2), cell("제품명 · 버전 BODA VMS v1.48.1 반영, 시험범위 기준으로 기능 명세 정리(PLC 연동 · 롤러 검사 제외), 운영체제 표기 통일, 신청 기업 · 작성자 기입, 대표 화면 갱신", c3)] }),
    new TableRow({ children: [cell("1.2", c1), cell("2026-11-22", c2), cell("제품 화면 · 동작과 대조해 기능 이름을 화면 글자로 통일, 동작 환경(AVX2 필수 · 메모리 16GB 이상 권장)을 사용자 매뉴얼과 일치, 생산 관리 웹 기능 목록 정리", c3)] }),
    new TableRow({ children: [cell("1.3", c1), cell("2026-12-07", c2), cell("용도 · 대상 사용자, 인증 범위 밖 기능 · 장비, 의존 소프트웨어 버전, 성능 · 용량, 적용 표준, 설치 주체 · 시험 구성, 인터페이스 · 화면 언어, 보안(인증 · 권한 · 암호화 · 감사 · 라이선스), 신뢰성(오류 방지 · 오류 시 운영 · 백업 · 복구), 유지보수, 공급자, 제약사항 추가. 6장에 GS 신청 기능 리스트 70 항목(6.1)을 넣고 화면별 기능을 6.2 ~ 6.5 로 옮김", c3)] }),
  ] }));
}

// ============================ DOC ============================
const doc = new Document({
  creator: "BODA VMS",
  title: "VMS 제품설명서",
  styles: {
    default: { document: { run: { font: "Malgun Gothic", size: 21 } } },
    paragraphStyles: [
      { id: "Heading1", name: "Heading 1", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { size: 30, bold: true, color: "1F3864", font: "Malgun Gothic" },
        paragraph: { spacing: { before: 280, after: 160 }, outlineLevel: 0 } },
      { id: "Heading2", name: "Heading 2", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { size: 25, bold: true, color: "2E5496", font: "Malgun Gothic" },
        paragraph: { spacing: { before: 220, after: 120 }, outlineLevel: 1 } },
      { id: "Heading3", name: "Heading 3", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { size: 22, bold: true, color: "404040", font: "Malgun Gothic" },
        paragraph: { spacing: { before: 160, after: 80 }, outlineLevel: 2 } },
    ],
  },
  numbering: { config: [
    { reference: "b", levels: [
      { level: 0, format: LevelFormat.BULLET, text: "•", alignment: AlignmentType.LEFT,
        style: { paragraph: { indent: { left: 520, hanging: 260 } } } },
      { level: 1, format: LevelFormat.BULLET, text: "–", alignment: AlignmentType.LEFT,
        style: { paragraph: { indent: { left: 980, hanging: 260 } } } },
    ] },
  ] },
  sections: [{
    properties: { page: { size: { width: PAGE_W, height: PAGE_H }, margin: { top: MARGIN, right: MARGIN, bottom: MARGIN, left: MARGIN } } },
    headers: { default: new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT,
      children: [new TextRun({ text: `BODA VMS 제품설명서 v${DOC_VERSION}`, size: 16, color: "808080" })] })] }) },
    footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER,
      children: [new TextRun({ text: "", size: 16, color: "808080" }),
        new TextRun({ children: [PageNumber.CURRENT], size: 16, color: "808080" }),
        new TextRun({ text: " / ", size: 16, color: "808080" }),
        new TextRun({ children: [PageNumber.TOTAL_PAGES], size: 16, color: "808080" })] })] }) },
    children,
  }],
});

Packer.toBuffer(doc).then((buf) => { fs.writeFileSync(OUT, buf); console.log("WROTE " + OUT + " (" + buf.length + " bytes)"); });

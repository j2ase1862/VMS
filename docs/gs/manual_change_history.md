# 매뉴얼 반영 대기 — 변경 히스토리 (상세)

`README.md` 의 "매뉴얼 반영 대기" 표는 **한 줄 요지**만 적는 장부이고, 이 문서는 매뉴얼 검토 기간
(2026-09-02~) 동안 코드 쪽에서 바꾼 내용을 **매뉴얼 편집자가 코드를 다시 열지 않아도 되도록**
화면 · 문구 · 스크린샷 · 대상 절 단위로 풀어 쓴 상세 기록이다.

- 기재 시점: 사용자에게 보이는 변경 PR 을 만들 때 (머지 전이라도 먼저 적고, 머지 후 PR 번호를 채운다)
- 매뉴얼 갱신 완료 시: 항목을 "반영 완료" 로 표시하고 기준선을 올린다 (README 표와 동시에)
- 기준선: **SW v1.29.0 / Web v1.8.0 / 매뉴얼 v2.0 (2026-09-04 §1~§8 전부 반영 — 대기 항목 없음)**

---

## 1. AppSetup 3단계(카메라 구성) — Area Scan 노출/게인 입력란 제거 — **반영 완료 (2026-09-04): HTML §3.1 콜아웃·§5.3 상호 참조·§11.4 한 줄, 생성기 3단계 표 3행 삭제 + 안내 카드 행, 10_appsetup_step3.png 재캡처 + P3_camtypes_* 전부 재캡처·재대조, docx 재생성**

| 항목 | 내용 |
|------|------|
| PR | #416 (`fix/appsetup-remove-exposure-gain`) |
| 날짜 | 2026-09-02 |
| 앱 · 화면 | VMS.AppSetup 설정 마법사 3단계 "Camera Configuration", 카메라 카드의 〈Area Scan〉 패널 |
| 변경 종류 | UI 제거 + 안내 문구 대체 (동작 변경 없음) |

### 무엇이 바뀌었나
- 카메라 타입이 AreaScan2D / AreaScan3D 일 때 카드 아래에 있던 **Exposure (μs)** 와 **Gain** 입력란 2개를 제거했다.
- 같은 자리에 안내 문구 한 줄을 표시한다 (§2 의 3D 항목 제거와 합쳐 카메라 종류와 무관하게 항상 표시):
  > 노출(Exposure)·게인(Gain)과 3D 취득 옵션(점군 후처리 필터, 깊이 Z 범위)은 여기서 설정하지 않습니다. VMS 메인 화면의 카메라 스텝 설정 또는 VisionSetup 레시피 스텝에서 조정하며, 기본은 카메라에 저장된 현재 값을 그대로 사용합니다.
- Line Scan(Trigger / Line Rate / Scan Length / Encoder Res), 3D(Capture Mode / Filter / Z-range), Frame Grabber(MIL) 패널은 그대로다.

### 왜 바꿨나 (매뉴얼에 넣을 설명의 근거)
- 마법사가 저장하던 카메라 단위 노출/게인 값은 VMS · VisionSetup 어느 쪽에서도 읽지 않았다. 사용자가 값을 바꿔도 촬영 결과가 달라지지 않는 죽은 설정이었다.
- 실제 런타임은 **스텝 단위** 값을 쓴다.
  - VMS 메인: 카메라별 스텝의 "카메라 설정 유지"(기본 ON) 체크 → OFF 일 때만 스텝의 노출/게인을 카메라에 적용.
  - VisionSetup: 레시피 스텝의 "카메라 설정 유지"(기본 ON) 와 노출/게인.
- 기존 `system_config.json` 에 남아 있는 `cameras[].exposure` / `gain` 키는 그대로 읽고 보존되므로 업그레이드 시 오류 없음 (값은 사용되지 않음).

### 매뉴얼 반영 지점
| 위치 | 해야 할 일 |
|------|-----------|
| §3.2 AppSetup 3단계 입력 항목 표 (`gen_user_manual.js` `wizardTable` 의 `10_appsetup_step3.png` 블록) | 행 **"〈Area Scan〉 Exposure(μs) / Gain — 노출 시간 / 게인 — 5000 / 1.0"** 삭제. 캡션 문자열 "노출/게인/캡처모드" → "캡처모드" 로 수정 |
| §3.2 3단계 본문 | "노출·게인은 3단계에서 설정하지 않으며 VMS 스텝 설정(§4.x) 또는 VisionSetup 레시피 스텝(§5.3) 에서 조정" 한 문장 추가 |
| §4 VMS 운전 · 카메라 스텝 설정 / §5.3 스텝 관리와 카메라 설정 | 노출/게인 조정 위치가 여기임을 명시 (이미 서술돼 있으면 상호 참조만) |
| §11.4 변경 이력 | "AppSetup 3단계 노출/게인 입력란 제거 (런타임 미사용 설정 정리)" 한 줄 |

### 스크린샷
| 파일 | 조치 |
|------|------|
| `docs/gs/screenshots/10_appsetup_step3.png` (3단계 풀페이지) | AreaScan 카메라 카드가 보이는 상태로 **재캡처** (`VMS.AppSetup.exe --capture-fullpage`) |
| `appsetup_ctl/P3_camtypes_10_TextBox_5000.png`, `P3_camtypes_12_TextBox_1.png` | 더 이상 생성되지 않음 — 표에서 참조 제거. `--capture-controls` 재실행 시 P3_camtypes_* 번호가 당겨지므로 **3단계 컨트롤 캡처 파일명 전부 재대조** 필요 |

### 코드 참조 (검증용)
- `VMS.AppSetup/MainWindow.xaml` — Row 2 Area Scan Border
- `VMS.AppSetup/Models/SetupConfiguration.cs` — `Exposure` / `Gain` 필드는 호환용으로 유지
- 런타임 소비처: `VMS/ViewModels/CameraViewModel.cs` (`Use2DCameraDefault` 분기), `VMS.VisionSetup/ViewModels/MainViewModel.cs` `ApplyStepCameraSettingsAsync`

---

## 2. AppSetup 3단계(카메라 구성) — 3D 패널(Capture Mode / Filter Strength / Z Min / Z Max) + Encoder Res 제거 — **반영 완료 (2026-09-04): HTML §3.1 콜아웃·§5.3 상호 참조·§11.4 한 줄, 생성기 3단계 표 3행 삭제 + 안내 카드 행, 10_appsetup_step3.png 재캡처 + P3_camtypes_* 전부 재캡처·재대조, docx 재생성**

| 항목 | 내용 |
|------|------|
| PR | #416 (§1 과 같은 PR) |
| 날짜 | 2026-09-02 |
| 앱 · 화면 | VMS.AppSetup 설정 마법사 3단계, 카메라 카드의 〈3D〉 패널 전체 + 〈Line Scan·Encoder〉 Encoder Res(P/mm) |
| 변경 종류 | UI 제거 (동작 변경 없음) |

### 무엇이 바뀌었나
- 3D 카메라(AreaScan3D / LineScan3D) 카드에 있던 **Capture Mode / Filter Strength / Z Min (mm) / Z Max (mm)** 4개 입력란을 제거했다. (이 패널은 원래 2D 카메라에는 표시되지 않았다.)
- Line Scan + Trigger=Encoder 일 때 나타나던 **Encoder Res (P/mm)** 입력란을 제거했다.
- §1 의 안내 카드 문구에 3D 취득 옵션을 합쳐 카메라 종류와 무관하게 카드 1장을 항상 표시한다.
- 남는 패널: 〈Line Scan〉 Trigger / Line Rate / Scan Length, 〈Frame Grabber〉 Board Type / Board# / Digitizer# / DCF.

### 왜 바꿨나
- `cameras[].captureMode / filterStrength / zRangeMin / zRangeMax / encoderResolution` 은 VMS · VisionSetup · 카메라 드라이버 어디에서도 읽지 않는다.
- 3D 취득 옵션의 실제 소유자는 **VisionSetup 레시피 스텝**(점군 후처리 프리셋 `PointCloudPostProcess`, 깊이 범위 `UseDepthRange` / `DepthRangeMinMm` / `DepthRangeMaxMm`) 이며 Grab/Live 직전에 `Apply3DSettingsAsync` 로 카메라에 적용된다.
- Line Scan 의 Trigger / Line Rate / Scan Length 는 VMS 가 `CameraInfo` 로 넘기긴 하지만 **현재 드라이버(Basler·Mech-Mind·Matrox) 중 읽는 곳이 없다** — 라인 스캔 드라이버 자체가 미구현(시뮬레이션만). 배관이 있어 이번엔 남겨 두었고, 라인 스캔 지원 여부 결정 시 함께 정리.

### 매뉴얼 반영 지점
| 위치 | 해야 할 일 |
|------|-----------|
| §3.2 3단계 입력 항목 표 (`gen_user_manual.js`) | 행 **"〈Line Scan·Encoder〉 Encoder Res(P/mm)"** 와 **"〈3D〉 Capture Mode / Filter / Z Min·Max(mm)"** 삭제. 캡션 "노출/게인/캡처모드" → 항목 목록에서 캡처모드도 제거 |
| §3.2 3단계 본문 | "3D 취득 옵션(점군 후처리·깊이 범위)은 VisionSetup 레시피 스텝(§5.3)에서 조정" 문장 (§1 문장과 합쳐 한 문장으로) |
| §5.3 스텝 관리와 카메라 설정 | 3D 설정(후처리 프리셋·깊이 범위)이 스텝 소유임을 명시 (이미 서술돼 있으면 상호 참조만) |
| §11.4 변경 이력 | §1 과 한 줄로 합쳐 "AppSetup 3단계 노출/게인·3D 옵션·Encoder Res 입력란 제거 (런타임 미사용 설정 정리)" |

### 스크린샷
| 파일 | 조치 |
|------|------|
| `10_appsetup_step3.png` | §1 과 동일 — 재캡처 1회로 충분 (3D 카메라 카드 기준: Name/IP/Type/Manufacturer + 안내 카드) |
| `appsetup_ctl/P3_camtypes_28_TextBox_10.png`, `P3_camtypes_42_ComboBox_Both.png`, `P3_camtypes_44_TextBox_3.png` | 더 이상 생성되지 않음 — 표에서 참조 제거 |

### 코드 참조 (검증용)
- `VMS.AppSetup/MainWindow.xaml` — Row 2 안내 카드(항상 표시), Row 3 Line Scan 그리드 5열
- `VMS.AppSetup/Models/SetupConfiguration.cs` — `CaptureMode`/`FilterStrength`/`ZRangeMin`/`ZRangeMax`/`EncoderResolution` 필드 호환용 유지, `ShowEncoderResolution` 제거
- 런타임 3D 소유자: `VMS.VisionSetup/Models/InspectionStep.cs`, `VMS.VisionSetup/ViewModels/MainViewModel.cs` `ApplyStepCameraSettingsAsync`

---

## 3. VMS 메인 — 단독 모드에서도 Recent Inspections(최근 검사) 패널에 기록 — **반영 완료 (2026-09-04, v1.28.1 핫픽스 PR 동승: HTML §4.3·§4.5·§7.6·§9.4·§11.3·§11.4 + docx 재생성 + 캡처 36_dlg_inspection_history / 28_dlg_retention 교체)**

| 항목 | 내용 |
|------|------|
| PR | #417 (`fix/standalone-recent-inspections`) |
| 날짜 | 2026-09-04 |
| 앱 · 화면 | VMS 메인 화면 우측 슬라이딩 패널 "Recent Inspections" (Total/Pass/NG 셀 + 최근 200건 목록) |
| 변경 종류 | 동작 수정 (단독 모드 공백) + 도움말 문구 수정 |

### 무엇이 바뀌었나
- **단독 모드(Web 서버 미구성)** 에서 AUTO RUN·수동 검사를 해도 Recent Inspections 패널이 항상 0건이던 문제를 고쳤다. 이제 Web 연동 여부와 무관하게 사이클(또는 수동 검사) 1건마다 기록된다.
- 목록의 **NG 코드 자리**: Web 연동 레시피면 종전대로 Web 파라미터 코드, 단독 모드·파라미터 미연결 레시피면 **실패한 도구 이름**(예: `Blob 1,Edge 2`)이 표시된다.
- 목록의 **레시피 이름**: 단독 모드에서도 현재 로컬 레시피 이름이 표시된다 (종전엔 "Recipe#0").
- 패널 도움말(?) 문구: "단독 모드나 Web 연결이 끊긴 상태에서도 기록되며, VMS 를 다시 시작하면 비워집니다 (Web 연동 시 전체 이력은 Web 의 Production History)".
- Web 연동 모드 부수 효과: 수동 검사에서 파라미터는 전부 OK 인데 최종 판정이 NG 인 경우 종전엔 PASS 로 기록되던 것이 NG(실패 도구 이름 포함)로 바로잡힘. 파라미터 미연결 레시피의 수동 검사도 이제 목록에 남는다.

### 왜 바꿨나
- 로컬 이력 push 코드가 "Web 동기화 서비스 + Web 레시피 ID" 가드 안쪽에 있어 단독 모드에서는 실행되지 않았다. 단독 모드(#407) 도입 후 드러난 공백.
- 영구 로컬 생산이력(SQLite 저장소 + 조회 창)은 후속 PR 로 별도 진행 — 본 건은 그 1단계.

### 매뉴얼 반영 지점
| 위치 | 해야 할 일 |
|------|-----------|
| §3.5 단독 모드 절차 | "검사 결과는 화면 우측 Recent Inspections 패널에서 최근 200건까지 확인(재시작 시 비워짐)" 한 문장 추가. NG 코드 자리에 실패 도구 이름이 표시됨을 명시 |
| §4 VMS 운전 · Recent Inspections 설명 | 도움말 문구 갱신에 맞춰 "Web 연동 시 전체 이력은 Web" 으로 서술 조정 |
| §11.4 변경 이력 | "단독 모드에서도 최근 검사 패널에 기록 (실패 도구 이름 표시)" 한 줄 |

### 스크린샷
| 파일 | 조치 |
|------|------|
| Recent Inspections 패널 (단독 모드, NG 행에 도구 이름 표시 상태) | 신규 캡처 권장 — 기존 스크린샷이 Web 연동 기준이면 교체 |

### 코드 참조 (검증용)
- `VMS/Services/InspectionService.cs` — `RecordLocalInspection` / `RecordInspectionOutcome` / `FlushCycleResultAsync` (로컬 기록이 Web 가드 바깥으로 이동), `CurrentRecipeNameProvider`
- `VMS/App.xaml.cs` — `CurrentRecipeNameProvider` 배선 (단독 모드 분기 직후)
- `VMS.Core/Models/InspectionRecord.cs` — `DisplayLabel` 의 "Recipe#0" 대체
- 테스트: `VMS.Tests/Services/StandaloneRecentInspectionsTests.cs`

---

## 4. VMS 메인 — 로컬 검사 이력 영구 저장 (inspection_history.db) + 보존 설정 — **반영 완료 (2026-09-04, v1.28.1 핫픽스 PR 동승: HTML §4.3·§4.5·§7.6·§9.4·§11.3·§11.4 + docx 재생성 + 캡처 36_dlg_inspection_history / 28_dlg_retention 교체)**

| 항목 | 내용 |
|------|------|
| PR | #417 (§3 과 같은 PR — 2단계) |
| 날짜 | 2026-09-04 |
| 앱 · 화면 | VMS 메인 (백그라운드 기록, 화면 없음) + 관리자 〈Retention Settings〉 창 전역 카드 4번째 행 |
| 변경 종류 | 기능 추가 (조회 화면은 후속 3단계) |

### 무엇이 바뀌었나
- 검사 결과가 **PC 로컬 SQLite 파일**(`%LocalAppData%\BODA VISION AI\inspection_history.db`)에 사이클 1건(AUTO RUN) 또는 수동 검사 1건당 1행으로 영구 저장된다. 단독 모드에서 VMS 를 다시 켜도 이력이 남는 첫 기능이며, Web 연동 모드에서도 항상 기록되어 오프라인 백업이 된다.
- 저장 내용: 검사 시각, 판정, 레시피 이름, NG 코드(단독 모드는 실패 도구 이름), 도구별 판정/소요 시간, 저장된 이미지 파일 경로(이미지 저장 옵션이 켜져 있을 때, NG 이미지 우선), 작업지시/Lot/시리얼(연동 시), 사이클 시간.
- 〈Retention Settings〉(관리자 → Admin Tools) 전역 카드에 **"검사 이력 (inspection_history.db)"** 행 추가: 보존일 입력(기본 90일, [1, 3650]) + **"검사 결과를 로컬 이력 DB 에 저장"** 체크박스(기본 켜짐). 미리보기(Preview)에 "검사 이력 DB — 삭제 예정 N 건" 행 추가, CSV 내보내기에도 포함. 프리셋: Conservative 365 / Standard 90 / Minimal 30.
- 오래된 행은 VMS 시작 시 자동 삭제(보존일 기준). 백업/복원(Backup & Restore)에 이 파일이 포함된다. 지원 패키지에는 포함되지 않는다.

### 왜 바꿨나
- 단독 모드(Web 서버 없음)에서는 생산 이력이 어디에도 남지 않았다 (Recent Inspections 는 재시작 시 소멸, 감사 로그는 NG 만).

### 매뉴얼 반영 지점
| 위치 | 해야 할 일 |
|------|-----------|
| §3.5 단독 모드 | "검사 이력은 PC 에 자동 저장되며(기본 90일) 관리자 보존 설정에서 기간/저장 여부를 바꿀 수 있다" 문단. 조회 화면은 3단계 반영 시 함께 |
| §4.9 관리자 · Retention Settings | 전역 행 4개로 갱신(검사 이력 행 + 체크박스), 미리보기 행, 프리셋 표에 InspHistory 열 |
| §4.x 백업/복원 | 백업 대상 파일 목록에 `inspection_history.db` 추가 |
| §11.4 변경 이력 | "검사 결과 로컬 영구 저장(inspection_history.db) + 보존 설정" 한 줄 |

### 스크린샷
| 파일 | 조치 |
|------|------|
| Retention Settings 창 (전역 카드) | 재캡처 — `VMS.exe --capture-dialogs` |

### 코드 참조 (검증용)
- `VMS/Services/LocalHistory/LocalInspectionHistoryStore.cs` (저장소·큐·보존), `LocalInspectionEntry.cs`, `ILocalInspectionHistoryStore.cs`
- `VMS.Core/Retention/InspectionHistoryOptions.cs` — `inspectionHistory.{enabled, retentionDays}`
- `VMS/Services/InspectionService.cs` `RecordLocalInspection` — 기록 지점, `VMS/Services/InspectionImageSaver.cs` `ImageSaved` — 이미지 경로 연결
- `VMS/ViewModels/RetentionSettingsViewModel.cs` + `Views/RetentionSettingsWindow.xaml`, `VMS.Core/Retention/RetentionPresets.cs`
- `VMS.Core/Backup/BackupRestoreService.cs` 화이트리스트, GS 개요 `docs/gs/guides/gs_compliance_overview_v1.0.md` §5.11
- 테스트: `VMS.Tests/Services/LocalInspectionHistoryStoreTests.cs`, `InspectionServiceLocalHistoryTests.cs`

---

## 5. VMS 메인 — 생산 이력 조회 창 (Inspection History) 신설 — **반영 완료 (2026-09-04, v1.28.1 핫픽스 PR 동승: HTML §4.3·§4.5·§7.6·§9.4·§11.3·§11.4 + docx 재생성 + 캡처 36_dlg_inspection_history / 28_dlg_retention 교체)**

| 항목 | 내용 |
|------|------|
| PR | #417 (§3·§4 와 같은 PR — 3단계) |
| 날짜 | 2026-09-04 |
| 앱 · 화면 | VMS 메인 우측 〈Recent Inspections〉 패널 헤더의 **[전체 이력]** 버튼 → 새 창 "생산 이력 조회 — Inspection History" |
| 변경 종류 | 화면 신설 (모든 사용자 등급 진입 가능) |

### 무엇이 바뀌었나
- 〈Recent Inspections〉 헤더에 **[전체 이력]** 버튼 추가(기존 [Clear] 왼쪽). 로컬 이력 저장이 꺼져 있으면 비활성.
- 새 창 구성:
  - **필터 바**: From/To 날짜, 판정(전체/PASS/NG), 레시피(기간 내 목록 콤보), NG 코드/실패 도구 포함 검색, [조회]·[필터 초기화]·[CSV 내보내기]. Web 연동 모드에서는 "전체 이력은 Web 의 Production History" 안내 문구.
  - **탭 ① 이력 목록**: 검사 시각·판정(색)·레시피·NG 코드/실패 도구·구분(사이클/수동)·ms·추적(Serial/WO/Lot)·IMG 체크. 행 선택 시 오른쪽 **상세** — 도구별 결과 표(도구·종류·결과·ms·메시지) + 저장된 검사 이미지(NG 우선) + [폴더 열기]. 이미지가 없으면 안내 문구.
  - **탭 ② 일별 집계**: 총 검사/PASS/NG/수율 카드 + 날짜별 표.
  - **탭 ③ NG 파레토**: NG 코드(단독 모드는 도구 이름)별 건수·비율·누적 비율 상위 30.
  - **하단**: DB 파일 위치·크기, 페이지 이동(200건 단위).
- CSV 는 현재 필터의 **전체** 결과(페이지 무관)를 UTF-8 BOM 으로 저장 — Excel 에서 바로 열림. 열: InspectedAt, Verdict, Recipe, NgCodes, Mode, CycleTimeMs, SerialNumber, WorkOrderId, LotId, ImagePath, CorrelationKey, ToolResults.

### 매뉴얼 반영 지점
| 위치 | 해야 할 일 |
|------|-----------|
| §3.5 단독 모드 | "생산 이력 조회" 소절 신설: [전체 이력] 버튼 → 필터·탭 3개·CSV 절차. 기본 조회 기간 최근 7일 |
| §4 VMS 운전 · Recent Inspections | [전체 이력] 버튼 설명 한 줄 + 새 창 상호 참조 |
| §7 Web(Production History) | "단독 모드에서는 VMS 의 생산 이력 조회 창을 사용" 상호 참조 |
| §11.4 변경 이력 | "생산 이력 조회 창(로컬 DB) 신설 — 목록/상세 이미지/일별 집계/NG 파레토/CSV" |

### 스크린샷
| 파일 | 조치 |
|------|------|
| 생산 이력 조회 창 (이력 목록 탭, NG 행 선택 + 이미지) | ✅ `36_dlg_inspection_history.png` — `VMS.exe --capture-dialogs` "InspectionHistory"(이력 없으면 문서용 대표 6행) |
| 일별 집계 탭 · NG 파레토 탭 | ✅ `37_dlg_inspection_history_summary.png` · `38_dlg_inspection_history_pareto.png` — `--capture-dialogs` "InspectionHistory_Summary/_Pareto" 장면(HistoryTabs.SelectedIndex, 대표 집계 데이터 VM 주입) |
| Recent Inspections 패널 헤더 ([전체 이력] 버튼) | ✅ `vms_ctl/sec_recent.png` 재캡처 (`--capture-controls`) |

### 코드 참조 (검증용)
- `VMS/Views/InspectionHistoryWindow.xaml(.cs)`, `VMS/ViewModels/InspectionHistoryViewModel.cs`
- `VMS/Services/LocalHistory/InspectionHistoryCsvExporter.cs`, 저장소 `GetRecipeNames`
- `VMS/ViewModels/MainViewModel.cs` `OpenInspectionHistory` / `IsLocalHistoryAvailable`, `VMS/Views/MainWindow.xaml` Recent Inspections 헤더
- 테스트: `VMS.Tests/ViewModels/InspectionHistoryViewModelTests.cs` 7건

---

## 6. VMS 메인 — Settings 사이드 패널 버튼 아이콘 세로 정렬 — **반영 완료 (2026-09-04, 캡처 교체 + docx 재생성)**

| 항목 | 내용 |
|------|------|
| PR | #421 (`fix/sidepanel-icon-valign`) |
| 날짜 | 2026-09-04 |
| 앱 · 화면 | VMS 메인 우측 Settings 사이드 패널의 아이콘+텍스트 버튼 전부 (Recipe Load/New · External Tools · Updates · Web Parameters · Image Saving · Roller) |
| 변경 종류 | 시각 수정 (동작 변경 없음) |

### 무엇이 바뀌었나
- 버튼 안 아이콘(Segoe MDL2 글리프)이 텍스트보다 위로 떠 있던 것을 텍스트와 세로 중앙에 맞췼다. 원인은 가로 StackPanel 안의 TextBlock 두 개가 세로 정렬 없이 늘어나 위에서부터 그려지던 것 — 22개 TextBlock 에 VerticalAlignment=Center.

### 매뉴얼 반영 지점
| 위치 | 해야 할 일 |
|------|-----------|
| 본문 | 변경 없음 |
| 스크린샷 | `vms_ctl/sec_*.png` 사이드 패널 섹션 캡처 전부 교체(`VMS.exe --capture-controls`) — 완료 |

---

## 7. Web — 로그인 화면 "로그인 유지" 체크박스 + 세션 절대 만료 30일 — **반영 완료 (2026-09-04): HTML §7.1 3번 항목 교체 · §11.4 한 줄, `40_web_login.png` 재캡처(v1.8.0 라이브 서버, 1578×902), 생성기 캡션 갱신, docx 재생성**

| 항목 | 내용 |
|------|------|
| PR | Web #96 (`feat/login-remember-me-absolute-expiry`) |
| 날짜 | 2026-09-04 |
| 앱 · 화면 | BODA.VMS.Web 로그인 화면 (아이디·비밀번호 아래, [로그인] 버튼 위) |
| 변경 종류 | UI 추가 + 세션 유지 정책 변경 |

### 무엇이 바뀌었나
- 로그인 화면에 **"로그인 유지"** 체크박스가 생겼다 (기본 해제). 아래 힌트 문구가 함께 표시된다:
  > 체크하지 않으면 브라우저를 닫거나 8시간이 지나면 다시 로그인합니다. 공용 PC에서는 체크하지 마세요.
- **체크 안 함(기본)**: 브라우저(탭)를 닫거나 로그인 후 8시간이 지나면 다시 로그인해야 한다.
- **체크함**: 브라우저를 닫아도 로그인이 유지되고 8시간마다 자동으로 연장된다. 단 **처음 로그인한 날로부터 30일**이 지나면 무조건 다시 로그인한다.
- [로그아웃]은 종전과 같다 (즉시 끊김).

### 왜 바꿨나 (매뉴얼에 넣을 설명의 근거)
- 종전에는 로그인 상태가 자동으로 계속 연장되어 공장 공용 PC 에 관리자 계정이 사실상 무기한 남아 있었다 (실증 PC 에서 발견). GS 심사의 세션 관리 항목 대비.
- 관리자가 서버 설정으로 기간을 바꿀 수 있다: 8시간 = `Jwt:ExpireMinutes`, 30일 = `RefreshToken:AbsoluteExpireDays` (0 이면 상한 없음), 자동 연장 단위 7일 = `RefreshToken:ExpireDays`.

### 매뉴얼 반영 지점
| 위치 | 해야 할 일 |
|------|-----------|
| §7.1 로그인 / 회원가입 3번 항목 ("한 번 로그인하면 브라우저가 로그인 상태를 기억하므로…") | 문장 교체: "로그인 유지를 체크하면 브라우저를 닫아도 로그인이 유지됩니다(최대 30일). 체크하지 않으면 브라우저를 닫거나 8시간이 지나면 다시 로그인합니다. 여러 사람이 쓰는 PC 에서는 체크하지 마세요." |
| §7.1 그림 4-0 `40_web_login.png` | 체크박스가 보이도록 재캡처 (Web 배포 후 데모 캡처 절차, 운영 DB 무접촉) |
| §9 관리자 매뉴얼 (Web 서버 설정) | 세 설정 키와 기본값 한 줄 (선택) |
| §11.4 변경 이력 | Web v1.8.0 한 줄 |

### 코드 참조 (검증용)
- Web `BODA.VMS.Web.Client/Pages/Login.razor`, `Services/AuthStateProvider.cs`(localStorage ↔ sessionStorage)
- Web `Services/AuthService.cs` `IssueTokensAsync`, `Services/RefreshTokenOptions.cs`, `Data/Entities/RefreshToken.cs` `AbsoluteExpiresAt`
- 테스트: `AuthServiceRefreshTests`(+6), `AuthRefreshEndpointTests`(+1)

---

## 8. VisionSetup — Feature Match 재학습 원점 선택 + 회전 ROI 얼라인 기준 각도 + 재학습 알림 — **반영 완료 (2026-09-04): HTML §5.1 얼라인 콜아웃 · §5.7 학습 목록 보강 + "재학습 원점" 소절 신설 · §11.4 6줄, 신규 그림 `50_fm_retrain_origin.png`(`--capture-toolpanels` 09_Feature_Match 상단 크롭) + 생성기 POST 앵커, docx 재생성**

| 항목 | 내용 |
|------|------|
| PR | #424 (`fix/matchalign-trained-angle-retrain-origin`) |
| 날짜 | 2026-09-04 |
| 앱 · 화면 | VMS.VisionSetup — Feature Match 도구 설정(Models 영역), Match Align 도구, 학습(Train) 후 상태 표시줄/경고 창 |
| 변경 종류 | 결함 수정 2 + UI 옵션 추가 1 + 알림 추가 1 |

### 무엇이 바뀌었나
1. **회전 ROI로 학습한 뒤 Match Align Δθ 가 ROI 각도만큼 나오던 결함 수정.** 학습 기준 각도가 항상 0° 였는데, 이제 학습 당시 ROI 각도를 기준 각도로 씁니다. 같은 장면을 다시 Run 하면 Δθ ≈ 0.
2. **레시피를 다시 열면 학습 원점이 ROI 위치가 아닌 템플릿 중심으로 복원되던 결함 수정.** 이제 학습 원점(중심 X/Y·각도)이 레시피에 저장되고 그대로 복원됩니다. 이전 레시피는 열 때 ROI 기준으로 자동 재계산합니다.
3. Feature Match 설정 Models 영역에 **"재학습 원점"** 선택이 생겼습니다.
   - **UseCurrentImage(기본)**: [Train Selected] 로 다시 학습하면 원점을 현재 ROI 의 위치·각도로 옮기고 기준 이미지도 현재 장면으로 바꿉니다. (종전 동작)
   - **KeepReference**: 원점·기준 각도·기준 이미지는 그대로 두고 템플릿 특징만 새로 학습합니다. Match Align 마스터 포즈를 유지한 채 다른 장면으로 특징을 보강할 때 씁니다.
   - [Add Model] 로 만드는 새 모델은 항상 현재 이미지 기준입니다.
4. **재학습 후 알림.** Feature Match 에 Match Align 이 Result 로 연결돼 있으면 학습 완료 상태줄에 "기준 원점이 현재 이미지 학습 위치로 갱신됨 / 기준 이미지 그대로 유지됨"이 붙습니다. Match Align 이 **수동 기준**(학습 기준 사용 해제)을 쓰고 있으면 경고 창이 뜹니다:
   > 연결된 Match Align '…' 은(는) 수동 기준(Ref X/Y/θ)을 사용 중입니다. … 기준 부품을 놓고 Run 한 뒤 Match Align 설정의 [현재 매칭을 기준으로 등록]으로 원점을 다시 등록하세요.

### 왜 바꿨나 (매뉴얼에 넣을 설명의 근거)
- 실증 PC(2026-09-04): 표준 2D 매치 얼라인 템플릿에서 부품과 Train ROI(회전)를 옮겨 재학습했더니 같은 장면인데 Δ 가 0 이 아니었다. 회전 ROI 는 정렬 워프 후 학습되므로 매칭 각도가 ROI 각도로 나오는데 기준 각도가 0° 로 고정돼 있었다.
- 재학습이 얼라인 기준을 조용히 바꾸는 구조라서, 의도(기준 유지 vs 새 기준)를 사용자가 고를 수 있어야 하고 연결된 얼라인에 영향을 알려야 한다.

### 매뉴얼 반영 지점
| 위치 | 해야 할 일 |
|------|-----------|
| §5 VisionSetup — Feature Match 도구 설정 (Models 영역) | "재학습 원점" 항목 추가: 두 값의 뜻과 기본값, 새 모델은 항상 현재 이미지 기준. 스크린샷 재캡처 (`--capture-controls` FeatureMatch 설정) |
| §5 VisionSetup — Match Align 도구 | "학습 기준 사용" 설명에서 기준 각도 = 학습 ROI 각도(축 정렬이면 0°) 로 문구 수정. 재학습 후 상태줄/경고 창 안내 한 단락 |
| §5 얼라인 워크플로 (템플릿 갤러리 얼라인 3종) | "부품을 옮기고 재학습하면 기준이 새 위치로 바뀐다(기본). 마스터 포즈를 유지하려면 재학습 원점을 KeepReference 로" 주의 문장 |
| §11.4 변경 이력 | 한 줄 |

### 코드 참조 (검증용)
- `VMS.VisionSetup/VisionTools/PatternMatching/FeatureMatchTool.cs` `RetrainOriginMode`, `TrainPattern`(TrainedAngle), `FixLegacyTrainedOrigins`
- `VMS.VisionSetup/VisionTools/PatternMatching/MatchAlignTool.cs` 학습 기준 refTheta
- `VMS.VisionSetup/Services/ToolSerializer.cs` 모델 TrainedCenterX/Y/TrainedAngle 저장·복원, `VMS.VisionSetup/Services/MatchAlignRetrainAdvisor.cs`
- `VMS.VisionSetup/ViewModels/MainViewModel.cs` `TrainPattern`
- 테스트: `FeatureMatchRetrainOriginTests`(8), `MatchAlignToolTests`(+2), `MatchAlignRetrainAdvisorTests`(3)


---

## 9. Detection 학습 기본 백본 D-FINE(Apache 2.0) 전환 — **반영 완료 (2026-09-10, 별책 §2·§3 은 2026-09-08 선반영 + 본편 §5.10 Detection 자동 판별 한 줄)**

| 항목 | 내용 |
|------|------|
| PR | #429 (`feat/dfine-detection-backbone`, 2026-09-08 머지) |
| 날짜 | 2026-09-08 |
| 앱 · 화면 | VMS.DeepLearning 학습 패널(Training) · VMS.VisionSetup Detection 도구 설정 |
| 변경 종류 | 학습 백본 교체(라이선스 대응) + 안내 문구 · 사전 준비 절차 변경 (도구 조작 동일) |

### 무엇이 바뀌었나
- Detection 데이터셋을 열면 자동으로 잡히는 학습 스크립트가 `train_yolo.py` → **`train_dfine.py`** 로 바뀐다. Ultralytics YOLO(AGPL-3.0) 대신 D-FINE(Apache 2.0, HuggingFace transformers 구현) 으로 학습한다.
- 사전 준비(pip) 안내: `pip install ultralytics onnx` → **`pip install torch torchvision "transformers>=4.52" onnx onnxruntime pyyaml`** (선택 `torchmetrics` 설치 시 학습 패널에 mAP50 표시).
- 사전학습 모델 입력란을 비우면 `ustc-community/dfine-small-obj2coco` 를 자동 내려받는다 (첫 실행 인터넷 필요). 로컬 폴더 경로도 가능.
- 학습률 기본 권장값이 0.001(YOLO) → **0.00025**(D-FINE, AdamW). 큰 값이면 로그에 경고.
- 증강 패널 안내 문구: hsv_h/s/v 는 D-FINE·YOLO 공통, **mosaic/mixup 은 YOLO 학습에만 적용** (D-FINE 에서는 무시된다는 경고 로그).
- 라벨링 형식(YOLO txt + data.yaml)은 그대로. 세그멘테이션 폴리곤 라벨은 외접 박스로 자동 변환.
- 출력은 동일하게 `best.onnx`. VisionSetup Detection 도구는 파일을 열 때 D-FINE / YOLO 규약을 자동 판별하므로 **도구 조작·파라미터는 이전과 동일** (Model Path, Input Size 640, Confidence, IoU, SAHI, Dot 분석 전부 그대로).
- `train_yolo.py` 는 남아 있으며 학습 스크립트 경로를 수동으로 바꾸면 계속 쓸 수 있다 — Ultralytics Enterprise License 보유 사이트 전용이라는 주의 문구를 매뉴얼에 넣는다.

### 매뉴얼 반영 포인트
- §6 DeepLearning: "사전 준비" pip 목록, "학습 시작" 절의 스크립트 이름·학습률 권장값, 증강 절의 mosaic/mixup 주석, 스크린샷(학습 패널 안내 문구 변경).
- §5 Detection 도구: 도움말 문구 "D-FINE 또는 YOLO ONNX 자동 판별" 한 줄.
- §11.4 변경 이력 한 줄 + 부록 라이선스 표(`gs_distribution_policy.md` §2.6 과 동일하게 D-FINE Apache 2.0 / YOLO 옵션·AGPL).

---

## 10. AI 학습 도구 GS 인증 범위 제외 — 매뉴얼 6장 별책 분리 · 인스톨러 선택 구성 — **반영 완료 (2026-09-08)**

| 항목 | 내용 |
|------|------|
| PR | #431 (`feat/aitools-installer-feature`, 코드) + #432 (`docs/gs-scope-ai-tools`, 문서) — 2026-09-08 머지, v1.31.0 |
| 날짜 | 2026-09-08 |
| 앱 · 화면 | 설치 마법사 "설치 구성 선택" 화면 · VisionSetup Tools 메뉴 · OCR Synth Data 창 |
| 변경 종류 | 설치 옵션 추가 + 매뉴얼 구성 변경 (인증 범위 정의: `guides/gs_scope_ai_tools.md`) |

### 무엇이 바뀌었나
- 설치 구성 선택 화면에 **"AI 학습 도구 포함 (VMS.DeepLearning: 라벨링·모델 학습)"** 체크박스가 Web 서버 체크박스 아래에 추가됐다(기본 켬). 해제하면 VMS.DeepLearning 과 `scripts\*.py` 가 설치되지 않는다. 무인 설치는 `INSTALLAITOOLS=0`.
- 미설치 PC 에서는 VisionSetup Tools 메뉴의 **Deep Learning 항목이 보이지 않는다**. OCR Synth Data 창은 학습 카드와 [Generate & Train] 이 숨겨지고 합성 데이터 생성만 남는다.
- GS 인증 제출 빌드(`VMS-x.y.z-cert.msi`)에는 이 구성 요소가 아예 없다.
- 매뉴얼: 본편 6장을 **별책 `BODA-VMS-AI-Tools-Manual.html`** 로 옮기고, 본편 6장은 "AI 학습 도구 (별책 · 선택 구성 요소)" 안내 절로 축약. 별책 §2 에 #429(D-FINE) 사전 준비·학습률·증강 안내, §3 에 라이선스 안내 수록.

### 매뉴얼 반영 포인트
- §2.1 설치: 설치 구성 선택 화면 캡처 `71_msi_weboption.png` 재캡처 필요 (체크박스 2개).
- §6·§11.4·목차: 반영 완료 (HTML). docx 재생성 필요.
- 제품설명서 생성기(`gen_product_description.js`) 적용 범위 문장·구성표 갱신 → docx 재생성 필요.

---

## 11. AI 학습 도구 ↔ MLOps 레지스트리 연동 + RF-DETR-seg 도구 신설 — **반영 완료 (2026-09-10: 별책 §1 소절 2개·§2.1·§3·§4 v1.1, 본편 §5.10 신설(51_rfdetr_seg_panel.png)·§3 고급 설정·§11.4 + 등록/내려받기 창 그림 3장 `deeplearning_dlg/60~62`(VMS.DeepLearning `--capture-dialogs`, 2026-09-10))**

| 항목 | 내용 |
|------|------|
| PR | #439 (`feature/wpf-registry-upload`) · #440 (`feature/wpf-dataset-download`) · #441 (`feature/rfdetr-segmentation`) · #442 (`feature/rfdetr-seg-wiring`) — 2026-09-09 머지, 릴리즈 미발행 |
| 날짜 | 2026-09-09 |
| 앱 · 화면 | VMS.DeepLearning 학습 패널(Training)·Export 구역 · VMS.VisionSetup Deep Learning 도구 팔레트·RF-DETR-seg 도구 설정 |
| 변경 종류 | 기능 추가 (버튼 2개 + 창 2개, 도구 1종) + 결함 수정 1건 |

### 무엇이 바뀌었나
- **[레지스트리에 등록]** (학습 패널, #439): 학습이 끝난 ONNX 를 MLOps 모델 레지스트리에 새 버전으로 올린다. 창에서 웹 계정으로 로그인 → 새 모델 계열 또는 기존 계열 선택 → 라이선스(YOLO 계열은 AGPL-3.0 필수)·메모 → [올리기]. 올린 버전은 **Candidate** 라 라인에 바로 나가지 않고, 레지스트리에서 승격해야 라인 PC 가 `model://` 참조로 받아 간다. 등록 권한은 현재 **Web Admin 계정만** 통과한다(MLOps Engineer 정책, Web 역할에 Engineer 없음 — 운영 정책 확정 시 문구 재검토).
- **[웹 데이터셋 내려받기]** (Export 구역, #440): 웹에서 라벨링한 데이터셋의 **판(스냅샷)** 을 골라 받으면 학습 스크립트가 읽는 내보내기 폴더로 풀리고 학습 데이터셋 경로가 그 폴더로 설정된다. 이미 뜬 판을 고르거나 [새 판 뜨기] 로 지금 상태를 굳힌다. 옵션: 미라벨 포함(검출 배경 샘플용)·검토 완료만. 폴더 이름 `{판 이름}-{해시 8자리}`, 다시 받으면 폴더를 비우고 새로 푼다.
- 두 창 모두 `system_config.json` 의 MLOps 서버 주소·웹 서버 주소가 없으면 열리지 않고 무엇이 빠졌는지 알려 준다 (설정 마법사 2단계 고급 설정).
- **RF-DETR-seg 도구** (#441 #442): Deep Learning 팔레트에 YOLOv8-seg 옆 [RF-DETR-seg]. 하는 일은 같고 Ultralytics(AGPL-3.0) 의존이 없다. 파라미터: Model Path(.onnx, [레지스트리…] 가능) · Input Size(**모델을 열면 ONNX 가 정하는 값으로 덮이고 칸이 잠김** — RF-DETR 은 모델마다 배수가 달라 손으로 맞추면 안 됨) · Confidence Threshold · Max Instances(점수 순 상한) · Show Mask Overlay·Overlay Opacity·Draw Boxes · Output Mask Image. **IoU·마스크 임계 없음**(집합 예측이라 NMS 미사용). 결과 키 `Inst{i}_Class/ClassName/Score/X/Y/Width/Height/MaskPixels`, 0건 검출 = NG(자매 도구와 동일).
- 세그멘테이션 데이터셋을 열면 학습 스크립트가 `train_rfdetr_seg.py` 로 자동 매칭된다. 사전 준비: `pip install "rfdetr[train]>=1.10,<2" onnx onnxruntime` (COCO 형식 내보내기 사용).
- 결함 수정: YOLOv8-seg 도구의 Output Mask Image 가 레시피를 다시 열면 꺼져 있던 문제 — 이제 저장한 대로 복원.

### 매뉴얼 반영 포인트
- 별책 `BODA-VMS-AI-Tools-Manual.html`: 학습 패널 절에 [레지스트리에 등록] 소절(창 캡처 4상태 중 로그인·등록 대상 2장), Export 절에 [웹 데이터셋 내려받기] 소절(창 캡처 1장), §2 학습 환경 준비에 세그멘테이션 스크립트·pip 한 줄, 라이선스 표에 RF-DETR Apache 2.0 한 줄.
- 본편 §5 Deep Learning 도구 표에 RF-DETR-seg 행 + 소절(툴 패널 캡처 `--capture-toolpanels` → `32_RF-DETR-seg.png`, 임시 캡처 `D:/Temp/toolpanels/32_RF-DETR-seg.png` 참고), YOLOv8-seg 소절에 "라이선스 회피 대안 RF-DETR-seg" 상호 참조 한 줄.
- 본편 §3.2 설정 마법사 2단계 고급 설정 표: MLOps 서버 주소·웹 서버 주소가 학습 도구의 등록·내려받기에도 쓰인다는 한 줄.
- §11.4 변경 이력 3줄 (등록·내려받기·RF-DETR-seg) + 부록 라이선스 표(RF-DETR Apache 2.0).
- 6장 별책은 GS 인증 범위 외이므로 인증 제출본에는 본편 §5 도구 행만 들어간다.

---

## 12. 불량 이미지 MLOps 학습 데이터 수집 (라인 NG 송신부) — **반영 완료 (2026-09-10: 본편 §4.3 소절·21_dlg_imagesave.png 재촬영·§3 고급 설정·§11.4, 별책 §1 상호 참조)**

| 항목 | 내용 |
|------|------|
| PR | #446 (`feat/mlops-line-ng-sender`) — 2026-09-09 머지, 릴리즈 미발행 |
| 날짜 | 2026-09-09 |
| 앱 · 화면 | VMS 메인 → 설정 → 이미지 저장 설정 창 → 새 카드 "MLOps 학습 데이터 수집" (Web 연동 카드 아래, 파일명 규칙 위) |
| 변경 종류 | 기능 추가 (체크박스 1 + 숫자 칸 1 + 안내 문구) |

### 무엇이 바뀌었나
- **[NG 이미지 MLOps 전송]** 체크: 불량으로 판정된 사진을 원본 해상도 그대로 MLOps 데이터 풀에 올린다. 웹의 데이터 관리 화면에 출처 "라인 NG" 로 쌓이고, 라벨링해 다음 모델 학습에 쓴다. Web 생산 이력으로 가는 "NG 이미지 Web 전송"(썸네일, 사람이 보는 용도)과는 별개의 스위치다.
- **양품 샘플 비율**: 양품 N 장에 1 장을 함께 보낸다(기본 200). 0 이면 양품은 보내지 않는다. 정상 사진이 조금은 있어야 모델이 "정상" 을 배운다는 뜻을 안내 문구로.
- 카드 아래 안내: MLOps 서버 주소·라인 토큰이 설정돼 있으면 "설정되어 있습니다", 없으면 "설정 마법사(AppSetup) 2단계 고급 설정에서 입력해야 전송됩니다" — 토글을 켜도 나가지 않는 상황을 화면이 먼저 말한다.
- 동작 특성(사용자에게 보이는 것만): 검사 속도에 영향 없음, 서버가 꺼져 있으면 큐에 쌓였다가 다시 켜지면 나감(재시작해도 유지), 서버가 파일을 거절하면 다시 보내지 않고 `mlops_line_ng_queue\rejected` 에 사유 파일과 함께 남음.

### 매뉴얼 반영 포인트
- 본편 §4 이미지 저장 설정 절: 카드 소절 1개 + 설정 창 캡처 재촬영(카드가 추가돼 창이 길어짐, `--capture-dialogs` 의 `ImageSave.png`).
- 본편 §3.2 설정 마법사 2단계 고급 설정 표: MLOps 서버 주소·라인 토큰이 "불량 이미지 수집" 에도 쓰인다는 한 줄(§11 의 한 줄과 합쳐도 됨).
- 별책(AI 학습 도구) 데이터 관리 절: "라인에서 올라온 NG 사진" 이 어디서 켜지는지 본편 §4 상호 참조 한 줄.
- §11.4 변경 이력 1줄.

---

## 13. 인스톨러 "AI 학습 도구 포함" 기본 해제 — **반영 완료 (2026-09-10, 문구 + 71_msi_weboption.png 재캡처)**

| 항목 | 내용 |
|------|------|
| PR | #452 (`chore/installer-aitools-default-off`) |
| 날짜 | 2026-09-10 |
| 앱 · 화면 | 설치 마법사 "설치 구성 선택" 화면 — "AI 학습 도구 포함 (VMS.DeepLearning: 라벨링·모델 학습, 기본 해제)" 체크박스 |
| 변경 종류 | 기본값 변경 (체크 → 해제) + 업그레이드 시 이전 선택 유지 |

### 무엇이 바뀌었나
- 새로 설치할 때 AI 학습 도구 체크가 **해제** 상태로 시작한다. 라벨링·학습이 MLOps 플랫폼(웹 라벨링·학습 워커)으로 옮겨 가서, MLOps 서버 없이 이 PC 에서 직접 학습해야 하는 현장만 체크한다.
- 이미 AI 학습 도구를 설치한 PC 를 업그레이드(인앱 업데이트 포함)하면 이전 선택이 유지된다 — 체크가 켜진 채로 나오며, 무인 업그레이드도 도구를 지우지 않는다. 업그레이드 화면에서 체크를 해제하면 그때 제거되고 다음부터는 기억하지 않는다. 마커가 없던 v1.33 이하에서 올라오는 첫 업그레이드는 기본 설치 폴더의 `VMS.DeepLearning.exe` 존재로 판정(설치 폴더를 바꾼 PC 는 첫 업그레이드를 MSI 수동 실행으로).
- 무인 설치는 `INSTALLAITOOLS=1` 로 포함(이전에는 `=0` 으로 제외). GS 인증 빌드(-cert.msi)는 종전대로 컨트롤 자체가 없다.

### 매뉴얼 반영 포인트
- 본편 §6 안내 문단·§11.4 한 줄, 별책 "이 문서의 위치" 콜아웃 — 반영 완료.
- `71_msi_weboption.png` 재캡처 완료 — `tools\capture-msi-weboption.ps1`(msiexec UI → 준비 대기 → 다음(N) BM_CLICK 2회 → PrintWindow → UI 종료, 설치 없음).

---

## 14. MLOps 학습 워커 설치 패키지 (Phase 3 마무리) — **반영 완료 (2026-09-14, 별책 §2 '웹에서 학습하기' + 그림 3장 `mlops/worker_install_wizard.png`·`mlops/worker_register_dialog.png`·`mlops/worker_card.png`)** — 스크린샷 잔여 없음. 설치 마법사 그림은 dev PC 에서 제거→마법사 캡처→재설치로 얻었다(worker.json·venv 는 %ProgramData% 에 남아 그대로 복구, 같은 workerId 로 재등록 확인)

| 항목 | 내용 |
|------|------|
| PR | BODA.VMS.MLOps `feat/trainworker-msi` (VMS 리포 변경 없음) |
| 날짜 | 2026-09-10 |
| 앱 · 화면 | 학습 워커 설치 마법사(설치 폴더 → 워커 연결 설정 → 설치) · Windows 서비스 `BodaVmsTrainWorker` · CLI `configure`/`diag` |
| 변경 종류 | 신규 설치 패키지 + 오프라인 wheel 번들 + 워커 설치 가이드 |

### 무엇이 바뀌었나
- GPU PC 에 학습 워커를 MSI 로 설치한다(`BODA-VMS-TrainWorker-<버전>.msi`, .NET 동봉 약 30MB). 마법사에서 관리 서버 주소·워커 토큰을 넣으면 서비스가 바로 시작되어 파이썬 환경(venv)을 스스로 준비한다(온라인 약 6GB, 10~40분). 폐쇄망은 `-offline.msi`.
- 라인 PC 는 그대로 CPU 추론만 한다. 학습은 공장당 GPU PC 1대(올인원 또는 분리형)가 맡는다.
- 절차 원본: `D:\Repo\BODA.VMS.MLOps\docs\워커 설치 가이드.md`.

### 매뉴얼 반영 포인트
- 별책(AI 학습 도구) §2 를 "웹에서 학습" 절로 확장: 워커 설치(가이드 §1~§4 요약) · 관리 화면 ▸ 워커 ▸ 토큰 발급 · 학습 작업 제출 시 사전학습 자산 선택 필수(없으면 워커가 실패).
- 본편 §3.2 설정 마법사 고급 설정 표 옆에 "학습 PC 구성" 한 줄: MLOps 서버 주소는 라인 PC(수집·모델 받기)와 워커 PC(학습)가 같은 값을 쓴다.
- 배포 정책 §2.6: 인스톨러 "AI 학습 도구" 체크는 MLOps 서버가 없는 사이트 전용, 서버가 있으면 워커 MSI 로 대체.
- 캡처: 워커 설치 마법사 "워커 연결 설정" 화면 1장, 관리 화면 워커 카드 1장.

---

## 15. train_dfine.py 학습 곡선·에폭별 지표 아티팩트 — **반영 완료 (2026-09-14, 별책 §2 '학습이 끝나면 생기는 파일' + 본편 §11.4)**

| 항목 | 내용 |
|------|------|
| PR | #454 (`feat/dfine-train-curves`) + MLOps #3(사본·화면) |
| 날짜 | 2026-09-10 |
| 앱 · 화면 | 학습 스크립트(WPF 도구·CLI·MLOps 워커 공통) · MLOps 관리 화면 학습 작업 상세 "학습 곡선" 칸 |
| 변경 종류 | 출력 파일 추가 (`metrics.json`·`curves.png`), 사용자 조작 없음 |

### 무엇이 바뀌었나
- D-FINE 학습이 에폭마다 `metrics.json`(요약 숫자 + 에폭별 history)과 `curves.png`(손실·mAP50 곡선, best 에폭 점선)를 출력 폴더에 남긴다. MLOps 워커가 올리면 작업 상세에 곡선이 보이고 모델 버전 지표에 epochs·best_epoch·train_loss·val_loss·map50 요약이 들어간다.
- WPF 학습 도구로 돌려도 같은 파일이 출력 폴더에 생긴다.

### 매뉴얼 반영 포인트
- 별책(AI 학습 도구) 학습 결과 절: 출력 폴더 파일 목록에 두 파일 한 줄 + "웹에서 학습" 절의 작업 상세 그림에 곡선 칸.

---

## 16. MLOps 연동 비활성 사유 표시 (상태바 칩 · 이미지 저장 설정 힌트) — **반영 완료 (2026-09-14, 본편 §4.2.10 신설 + §4.3 카드 + 마법사 표 + 그림 `vms_ctl/status_mlops_issue_chip.png`)** · ⚠ 칩 위치는 **헤더가 아니라 하단 상태바** — 캡처하면서 확인해 문구 정정

| 항목 | 내용 |
|------|------|
| PR | #455 (`feat/mlops-disabled-reason`) |
| 날짜 | 2026-09-10 |
| 앱 · 화면 | VMS 메인 헤더 상태 칩 "MLOps 비활성" · 이미지 저장 설정 창 "MLOps 학습 데이터 수집" 카드 힌트 |
| 변경 종류 | 상태 표시 추가 (동작 변경 없음) |

### 무엇이 바뀌었나
- 실증에서 라인 PC 가 Production 보안 모드일 때 `http://` MLOps 서버 주소가 보안 정책에 거부되어 NG 수집·모델 받기가 **아무 표시 없이** 꺼져 있던 문제. 이제 설정은 있는데 시작 시 연동 클라이언트가 만들어지지 못하면 헤더에 빨간 "MLOps 비활성" 칩(툴팁에 사유)이 뜨고, 이미지 저장 설정 창 힌트가 빨간색으로 사유와 조치("MLOps 서버를 https 로 열거나, 사내 실증이면 AppSetup 보안 모드를 Development 로 바꾼 뒤 VMS 재시작")를 보여 준다.
- MLOps 서버 주소·라인 토큰이 없는(연동 안 하는) PC 에는 아무것도 뜨지 않는다.

### 매뉴얼 반영 포인트
- 본편 §4.3 "MLOps 학습 데이터 수집" 카드 설명에 "전송이 비활성입니다" 힌트와 조치 한 줄.
- 본편 §3.2 보안 모드 설명에 "http:// MLOps 서버는 Production 모드에서 거부됨(https 필요)" 한 줄.
- 헤더 칩 그림 1장(비활성 상태 재현 필요: Production 모드 + http 주소).

---

## 17. MLOps 수집 사진은 오버레이 전 원본으로 전송 — **반영 완료 (2026-09-14, 본편 §4.3 — 로컬·Web 사진과의 차이 명시)**

| 항목 | 내용 |
|------|------|
| PR | #456 (`feat/mlops-original-image`), v1.35.1 |
| 날짜 | 2026-09-10 |
| 앱 · 화면 | VMS 메인 검사 흐름(화면 변화 없음) |
| 변경 종류 | 동작 수정 — MLOps 로 보내는 사진이 결과 그래픽 없는 원본으로 바뀜 |

### 무엇이 바뀌었나
- 실증에서 MLOps 에 올라온 라인 사진에 검사 결과 그래픽(박스·문자)이 그려져 있었다. 검사 완료 이벤트가 화면용 오버레이 이미지를 넘겨 저장·업로드 모두 그 이미지를 쓰고 있었기 때문. 이제 검사에 넣은 원본을 함께 넘기고 **MLOps 학습 데이터 수집만 원본**을 보낸다.
- 로컬 OK/NG 저장과 Web NG 이미지는 사람이 보는 용도라 종전대로 결과 그래픽이 있는 이미지를 유지한다.

### 매뉴얼 반영 포인트
- 본편 §4.3 "MLOps 학습 데이터 수집" 카드 설명에 "결과 그래픽 없는 원본 해상도 사진이 올라간다" 한 줄. (로컬 저장·Web 업로드는 결과 그래픽 포함 — 차이 명시)

---

## 18. Web 연동 계약 결함 3건 (API 키·결과 폐기·이미지 평문) — **반영 완료 (2026-09-14, 본편 §8.3·§10.1 + 마법사 표 API Key 행)**

| 항목 | 내용 |
|------|------|
| PR | #459 (`fix/web-audit-vms-contract`), v1.36.0 |
| 날짜 | 2026-09-14 |
| 앱 · 화면 | VMS 메인(작업자 로그인·작업지시·Lot·예측 위젯), 이미지 업로드 |
| 변경 종류 | 동작 수정 — 화면 구성 변화 없음, 오류 메시지 1건 변경 |

### 무엇이 바뀌었나

1. **Web API 키를 보내지 않던 통신 4종** — 작업자 로그인, 작업지시 목록, Lot 자동 채움, 예측 위젯이
   `X-API-Key` 를 아예 보내지 않았다. 운영 Web 을 키 강제 모드(`ClientApiKey:Required=true`)로 바꾸면
   이 넷이 전부 인증 실패가 되는데, 화면에는 "데이터가 없다" 로만 보였다. 이제 다른 통신과 같은 방식으로
   키를 보낸다. **운영 전환 전제: 이 빌드가 현장 전 라인에 배포돼 있어야 한다.**
2. **작업자 로그인 실패 메시지** — 기존에는 원인과 무관하게 "사번 또는 PIN이 올바르지 않습니다" 였다.
   이제 서버가 키를 거부한 경우 **"Web 서버가 이 PC 의 API 키를 거부했습니다. 시스템 설정의 [Web API 키]를
   확인하세요."** 로 구분되고, 이 PC 에 키가 설정돼 있지 않으면 그 사실을 함께 알려 준다.
3. **검사 결과 폐기** — Web 이 "이 라인을 모른다"(404)고 답하면 그 결과를 다시 보내지 않고 치웠다.
   Web DB 복원·라인 재등록 중이면 수십 초 뒤 정상화되는데 그 사이 생산분의 검사 이력·작업지시 수량이
   경고 없이 사라졌다. 이제 재시도 큐에 남겨 30분까지 다시 시도하고, 그래도 안 되면 큐를 막지 않도록
   격리하면서 감사 로그에 남긴다.
4. **이미지 업로드 보안 정책** — 이미지 업로드만 TLS/HTTP 차단 검사를 타지 않아 Production 보안 모드에서도
   원격 `http://` 로 이미지와 API 키가 평문 전송됐다. 이제 다른 통신과 같은 정책을 적용하며, 그 때문에
   업로드가 꺼지면 로그에 `검사 이미지 업로드 비활성화` 와 사유가 남는다.

### 매뉴얼 반영 포인트

- 본편 §4.9(또는 Web 연동 설정 절): "Web API 키" 항목에 **모든 라인에 같은 키를 넣어야 한다**는 한 줄과,
  서버를 키 강제 모드로 바꿀 때의 순서(전 라인 배포 → 서버 전환) 안내.
- 본편 §9(트러블슈팅): "작업지시 목록이 비어 보인다 / 작업자 로그인이 계속 실패한다" → 서버 키 강제 모드와
  PC 키 설정 확인. 새 오류 문구를 그대로 인용.
- 본편 §9: "NG 이미지가 Web 에 올라가지 않는다" → 로그의 `검사 이미지 업로드 비활성화` 확인,
  원격 `http://` 는 Production 모드에서 차단되므로 `https://` 로 바꾸거나 보안 모드 조정.
- 스크린샷 변경 없음.

---

## 19. Web 연동 정합성 마무리 (검사 시각·종료 통지·이미지 큐·지표) — **반영 완료 (2026-09-14, 본편 §7.6·§8.3·§8.5·§9.4·§10.1·§11.4 + 그림 `vms_ctl/sec_system_log_wo_warning.png`)**

| 항목 | 내용 |
|------|------|
| PR | #462 · #464 · #465 · #466 · #467 · #468, v1.37.0 (동봉 Web v1.10.0) |
| 날짜 | 2026-09-14 |
| 앱 · 화면 | VMS 메인(운전·작업자 세션·이미지 업로드), 설정 마법사 2단계, Web 전반 |
| 변경 종류 | 동작 수정 + 경고 표시 1건 신설 — 화면 구성 변화 없음 |

### 무엇이 바뀌었나

1. **다른 라인에 배정된 작업지시로 올라간 검사를 알린다** (#462) — Web 에서 WO 를 다른 라인으로
   재배정했는데 이 PC 가 그대로 운전 중이면 검사 이력은 남지만 **수량이 집계되지 않는다.** 예전에는
   아무 표시가 없어 "생산했는데 수량이 안 는다" 로만 보였다. 이제 그 사실을 현장에 경고로 알린다
   (다른 WO 소속 Lot 도 동일).
2. **검사 시각이 '도착 시각' 으로 찍히던 문제** (#467) — 네트워크가 끊기면 결과는 재전송 큐에 쌓였다가
   복구 후 한꺼번에 올라간다. 판정 전용 업로드(측정값 없이 OK/NG 만 보내는 사이클)는 올라간 시각으로
   기록돼 몇 시간치가 전부 '지금' 이 됐다 — 교대 배정·일별 집계·불량률 예측이 어긋난다. 이제 **검사한
   시각**을 함께 보낸다.
3. **정상 종료했는데 작업자가 로그아웃되지 않던 문제** (#465) — 종료 통지에만 API 키가 빠져 있어,
   서버를 키 강제 모드로 바꾸면 이 통지만 거부된다. 그러면 대시보드에 라인이 '접속 중' 으로 남고
   **작업자 세션이 열린 채 남아 다음 검사가 이미 퇴근한 작업자에게 귀속**된다.
4. **NG 이미지가 큐에서 밀려나던 문제** (#465 · #466) — 서버가 받을 수 없다고 답해도(400/413 등)
   영원히 재시도해 큐를 채웠고, 상한에 걸리면 정상 NG 이미지부터 버려졌다. 이제 다시 보내도 소용없는
   응답은 보관함으로 옮기고, 재시도도 6시간을 넘기면 치운다(보관함은 최근 200건·200MB 제한).
   전송 크기가 서버 상한(30MB)을 넘으면 **JPEG → 썸네일 순으로 낮춰 보낸다** — 다MP 카메라의 무압축
   BMP 는 예전에는 영원히 올라가지 못했다.
5. **사이클 검사 시간이 작게 기록되던 문제** (#465) — AUTO RUN 사이클 업로드의 검사 시간이 마지막
   스텝 값만 담겨 로컬 이력(택트)과 Web 이력의 숫자가 달랐다. 이제 사이클 합계를 보낸다.
6. **16bit·실수 이미지에서 품질 지표가 전부 0** (#464) — 밝기·대비·초점 등 5종이 소리 없이 0 으로
   기록됐다. 8bit 기준으로 변환한 뒤 계산한다. 설정 마법사의 **라인 번호 입력 범위(0~99)** 도 서버와
   맞췄다 — 벗어나면 하트비트는 통과하는데 등록만 영구 실패해 라인 미등록 + 결과 폐기로 이어졌다.
7. **작업자 로그아웃·실시간 푸시 계약** (#468) — 로그아웃 요청에 '내 세션' 임을 밝히는 값을 함께 보내고,
   실시간 푸시는 자기 라인 그룹으로 받는다. 사용자 조작은 동일.

### 동봉 Web v1.10.0 (운영자 관점)

- 검사 이미지가 **로그인해야 열린다**(예전에는 URL 만 알면 열렸다), 운영 Swagger 기본 비공개
- 비밀번호 초기화·등급 강등이 **즉시** 반영(예전엔 최대 8시간 뒤)
- 검사 0건인 라인의 Quality·OEE 가 100% 가 아니라 **빈 값**
- DB 백업이 재시작해도 주기를 이어받고, `/health` 에서 마지막 백업 시각을 볼 수 있다
- 배포가 운영 로그·이미지·백업·화면에서 바꾼 설정을 지우지 않는다

### 매뉴얼 반영 포인트

- 본편 §4(운전 화면): WO 재배정 경고 문구 소개 — "수량이 오르지 않는" 상황의 원인 표시.
- 본편 §9(트러블슈팅): ① "지난 시간 생산분이 한꺼번에 올라올 때 시각" — 이제 검사 시각으로 기록됨
  ② "NG 이미지가 안 올라간다" → 큐/보관함 폴더 확인 절차와 자동 축소 전송 설명
  ③ "작업자가 로그아웃되지 않는다 / 퇴근한 작업자가 검사에 붙는다" → 종료 통지와 키 설정.
- 본편 §3.2(설정 마법사): 라인 번호 입력 범위 0~99 명시.
- 본편 §7(Web): 검사 이미지 열람에 로그인 필요, 지표가 빈 값으로 보이는 경우의 의미.
- 본편 §11.4: 위 변경 요약 + 서버 스위치 3종(키 강제·로그아웃 신원·푸시 범위)은 **전 라인 배포 후** 전환.
- 스크린샷: WO 재배정 경고 표시 1장(현장 재현 필요) 외 변경 없음.

---

## 20. 인앱 업데이트가 Web 서버를 반쪽으로 남기던 문제 (v1.37.2, VMS #478) — **반영 완료 (2026-09-15: 본편 §10.1 항목 신설 + §11.4)**

**현장에서 무슨 일이 있었나 (2026-09-15 실증 PC).** v1.35.1 → v1.37.1 인앱 업데이트 직후부터 VMS 에서
Web 접속이 되지 않았고, 설정 마법사의 [Web 서버 서비스 시작] 을 눌러도 시작되지 않았다. 같은 설치
파일을 한 번 더 실행하니 정상으로 돌아왔다.

**원인.** 업데이트가 Web 서버를 **끄지 않은 채** 파일을 갈아 끼우려 했다. 사용 중인 파일은 지우지도
덮어쓰지도 못하므로 Web 폴더가 반쪽만 바뀌었고(구성 파일 하나가 빠짐), Web 서버가 켜지자마자 스스로
죽었다. 업데이트는 VMS 본체가 닫히는 것은 기다렸지만 Web 서버가 닫히는 것은 기다리지 않았다.

**고친 것.**

1. 업데이트 전에 Web 서버를 먼저 확실히 내린다(프로그램이 실제로 끝날 때까지 최대 30초 대기, 그래도
   남으면 강제 종료). 대상은 그 서비스의 PID 로 특정한다 — 같은 PC 에서 따로 배포해 돌리는 Web 서버를
   잘못 건드리지 않기 위해서다.
2. 그래도 Web 이 뜨지 않으면 설치 파일로 한 번 더 파일을 채워 넣고 다시 켠다(자동 복구).
3. 끝내 못 살리면 **설치 파일을 지우지 않고 남긴다** — 예전에는 지워 버려서 복구 수단이 재다운로드뿐이었다.
4. 시작 후 **실제 응답을 확인**한다(켜진 것과 서비스 중인 것은 다르다). 시작 실패는 최대 90초 재시도.
5. 실패하면 **이유를 남긴다** — 예전 기록에는 "서비스를 시작할 수 없습니다" 문장만 남아 원인을 짚을
   단서가 없었고, 이번에도 Windows 이벤트 뷰어를 따로 확인해야 원인을 알 수 있었다.
6. 관리자가 일부러 꺼 둔(사용 안 함) Web 서비스는 업데이트가 되살리지 않는다.

**⚠ 배포 순서.** 이 수정은 **업데이트를 진행하는 쪽**이 새 버전이어야 효과가 난다.

- 아직 v1.37.1 을 배포하지 않은 라인 → v1.37.1 을 건너뛰고 **v1.37.2 를 배포**
- 이미 v1.37.1 이 깔린 라인 → 이번 한 번은 예전 방식으로 진행되므로 **업데이트 후 Web 접속 확인**.
  안 되면 설정 마법사 [Web 서버 서비스 시작] → 그래도 안 되면 **설치 파일(MSI)을 한 번 더 실행**

### 매뉴얼 반영 포인트

- 본편 §10.1(트러블슈팅): **"업데이트 후 Web 접속이 안 된다"** 항목 신설 — 확인 순서(설정 마법사 카드
  상태 → `C:\ProgramData\BODA\VMS\update-bootstrap.log` → MSI 재실행)와 정상 로그 4줄
  (`stopping web service before install` / `web process exited - files are free` /
  `web service started` / `web health check OK`).
- 본편 §11.4: v1.37.2 한 줄 + 위 배포 순서 주의.
- 스크린샷: 변경 없음.

---

## 21. 안돈 보드 새 탭이 로그인을 잃던 문제 + 상시 표시 PC 운용 정책 (Web #154, Web v1.10.2) — **반영 완료 (2026-09-15: 본편 §7.1 콜아웃·§7.4 '여는 방법'·§10.3 항목 신설 + §11.4)**

**현장에서 무슨 일이 있었나 (2026-09-15 실증 PC).** Web 로그인 후 현장 모니터링 → 안돈 보드로 들어가면
새 탭이 열리는데, ① "로그인 유지" 를 끈 세션에서는 그 탭이 미인증으로 열려 다시 로그인해야 했고
② 로그인해도 안돈 보드가 아니라 대시보드가 떠서 **끝내 안돈 보드에 도달하지 못했다.**

**원인 두 가지.**

1. "로그인 유지" 를 끄면 로그인 정보는 **그 탭에만** 보관된다(2026-09-04 정책). 그런데 브라우저는
   새 탭으로 여는 링크에 보안 차단을 자동 적용해 **새 탭이 원래 탭의 보관 내용을 물려받지 못한다.**
   (Playwright 로 실측 확인: 링크 새 탭 = 값 없음, `window.open` 새 탭 = 물려받음)
2. 로그인 화면이 성공 후 **무조건 대시보드로** 갔다. 원래 가려던 주소로 돌아가는 기능이 아예 없었다.

**고친 것.** ① 안돈 보드는 브라우저 차단을 받지 않는 방식으로 새 탭을 열어 **로그인이 그대로 따라간다**
(팝업이 막히면 같은 탭에서 연다). 진입 경로가 둘이라 메뉴와 대시보드의 "전체 보기" 링크를 모두 고쳤다.
② 로그인 후 **원래 가려던 화면으로 돌아간다** — 안돈 보드뿐 아니라 북마크·새로고침·주소 직접 입력으로
보호된 화면에 들어오는 경우가 함께 고쳐졌다(같은 사이트 주소만 허용 — 외부로 튕기는 악용 방지).

**운용 정책 (2026-09-15 사용자 결정).** **안돈 보드를 벽걸이 모니터에 상시 표시하는 PC 는
"로그인 유지" 를 켜고 운용한다.** 이번 수정으로 "메뉴에서 새 탭으로 열 때" 는 해결되지만, 브라우저를
아예 닫았다 켜면 로그인 유지가 꺼진 세션은 여전히 재로그인이 필요하기 때문이다. 일반 사무용 PC 는
기본값(끄기) 유지 — 공용 PC 에서 세션이 남지 않게 하려는 것이 원래 취지다.

### 매뉴얼 반영 포인트

- 본편 §7.1(Web 로그인): "로그인 유지" 설명에 **운용 기준 한 줄 추가** — 안돈 보드 상시 표시 PC 는 켜고,
  공용·사무용 PC 는 끈 채로 쓴다.
- 본편 §7(Web) 안돈 보드 절: 메뉴에서 열면 새 탭으로 열리고 **로그인이 그대로 이어진다**는 설명.
  주소를 직접 열었을 때는 로그인 후 안돈 보드로 이어진다는 것도 함께.
- 본편 §10.1(트러블슈팅): "안돈 보드를 열면 로그인 화면이 뜬다" 항목 — 상시 표시 PC 는 로그인 유지 ON
  으로 두라는 안내(v1.10.2 미만 서버에서 발생).
- 본편 §11.4: Web v1.10.2 한 줄.
- 스크린샷: 변경 없음(로그인 화면 `40_web_login.png` 는 v1.8.0 캡처 그대로 유효).

---

## 22. 다중 Web 서버 현장 — 라인 번호 대역 규칙 — **반영 완료 (2026-09-15: 본편 §8.5 소절 신설)**

**배경 (2026-09-15 사용자 제시).** 이미 생산 중인 공장은 네트워크 공사가 어려워 모든 라인 PC 를
한 대의 서버에 연결하지 못한다. 서버 3대에 라인 15대를 5대씩 나누어 붙이거나, 라인 PC 한 대가
자기 안의 Web 을 쓰는 구성이 실제로 발생한다.

**확인한 사실.** 라인 번호(`Clients.Index`)는 **그 서버의 DB 안에서만** 유일하다(유니크 제약).
서버가 다르면 같은 번호를 써도 시스템이 막지 않는다. 그대로 두면 서버마다 "1번 라인" 이 생겨
**나중에 서버를 합치거나 보고서를 모을 때 구분이 불가능**하고, 이력이 섞이면 되돌릴 수 없다.
스키마에 공장·사이트 개념이 없어 서버 하나가 곧 하나의 섬이다.

**결정 (사용자).** 라인 번호 **십의 자리를 서버 번호**로 쓴다 — 서버당 10개씩.

| 대역 | 용도 |
|---|---|
| 0~9 | 시험·예비 (공장 배정 금지) |
| 10~19 | 1번 서버 |
| … | … |
| 90~99 | 9번 서버 |

예: `24` = 2번 서버의 다섯 번째 라인. 서버 9대 × 라인 10대 = 90대. 설정 마법사 입력 범위가
0~99 라 그대로 들어간다. **나중에 한 대로 합쳐도 번호가 유효하다** — 이 규칙의 핵심 이득.
한 서버에 10대를 넘으면 대역을 하나 더 배정하고 배포 대장에 적는다.

**중앙 서버 한 대 구성도 그대로 가능하다** — 제약은 네트워크 공사이지 소프트웨어가 아니다.
한 서버가 라인 100대까지 받는다. 운영 단순성은 중앙 집중이 가장 낫다.

### 매뉴얼 반영 포인트 (완료)

- 본편 §8.5: "Web 서버가 여러 대인 공장 — 라인 번호 대역" 소절 신설. 대역 표 + `24` 예시 +
  서버를 나누면 함께 나뉘는 것(대시보드·작업지시·품질 분석·백업·관리자 계정·기준 정보) 콜아웃.
- §11.4 는 건드리지 않았다 — 소프트웨어 변경이 아니라 운영 규칙이라서.

### 매뉴얼 밖의 잔여 (코드·운영)

- **라이선스 좌석 감사가 서버별로 쪼개진다** — `LicenseService` 는 그 서버가 본 라인만 센다.
  서버 3대에 같은 라이선스를 넣으면 어느 서버도 전체 사용량을 보지 못한다(15좌석 계약인데
  서버마다 15좌석씩 45대까지 올라가도 초과로 안 잡힘). 지금은 전환기 정책이라 항상 허용이지만,
  **좌석 강제 모드를 켜기 전에 셈 방식을 정해야 한다**.
- 전사 통합 화면은 별도 설계 필요(각 서버가 상위로 올려보내는 구조).

---

## 23. 카메라 캘리브레이션 — 도구 도움말 정정 · 창 도움말 신설 · 매뉴얼 절 신설 — **반영 완료 (2026-09-15: 본편 §5.11·§10.2·§11.4)**

**사용자 제기 (2026-09-15).** ① Image Rectify 파라미터 도움말이 부실 ② Camera → Calibration Manager
창에 도움말이 하나도 없음 ③ 카메라 캘리브레이션 사용법이 매뉴얼에 없음.

**확인한 사실 — ①은 부실이 아니라 틀린 것이었다.** `HelpContent["ImageRectifyTool"]` 이 문서화한
파라미터 4개 중 **3개는 도구에 존재하지 않고**(UseCalibrationFile · CalibrationFilePath ·
InterpolationMode), 화면에 실제로 있는 `ApplyHomography` 는 **설명이 비어 있었다**(눌러도 아무것도 안 뜸).
②는 그 창이 도움말을 실어 나르는 래퍼 컨트롤 대신 날 TextBox/CheckBox 를 써서 HelpIcon 이 0개였다.

**조치**
- `HelpContent["ImageRectifyTool"]` 을 실제 2개 항목으로 교체. **어떤 캘리브레이션 방식에서만
  동작하는지**를 명시 — Undistort 는 Checkerboard, ApplyHomography 는 N-Point 에서만 동작하고
  Single Scale 로는 둘 다 안 된다. 이걸 몰라서 "켰는데 아무 일도 안 일어난다" 가 된다.
- `HelpContent["CalibrationManager"]` 신설(11항목) + 창의 컨트롤을 래퍼로 교체해 물음표 배선.
  결과 표시의 `Reprojection Error` 단위 표기도 정정 — **방식마다 단위가 다르다**(Checkerboard=px,
  N-Point=mm, Single Scale=0). 예전에는 항상 "px" 로 찍혀 N-Point 에서 틀린 표기였다.
- 본편 **§5.11 카메라 캘리브레이션** 신설 — 창 여는 법 · 이미지 소스 3종 · 방식 3종 선택 표 ·
  체커보드 절차(안쪽 교차점 수·칸 크기 실측·10~20장 누적) · 결과 읽는 법 · 레시피 적용 ·
  Image Rectify 와의 관계 표 · Resolution 직접 입력(§5.6)과의 비교.
- 본편 **§10.2** 트러블슈팅 3건 신설 — 패턴을 못 찾는 경우 · Image Rectify 가 안 먹는 경우 ·
  mm 값이 실제와 다른 경우.

**⚠ 절 번호 주의.** 기존 절을 밀지 않고 **§5.11 로 덧붙였다** — `gen_user_manual.js` 가
`"5.10 딥러닝 도구 — 모델 파일과 레지스트리"` 제목 문자열을 키로 스크린샷을 꽂기 때문에,
번호를 밀면 그 매핑이 조용히 깨진다.

### 재발 방지 테스트 — 그리고 드러난 같은 결함 3건

`HelpContentMatchesXamlTests` 신설: XAML 의 (ToolType, ParameterName) 쌍과 도구 클래스의 실제 속성을
대조해 ① 물음표가 있는데 설명이 빈 자리 ② 도구에 없는 설정을 설명하는 자리를 잡는다.

이 스캔으로 **같은 유형의 결함이 3개 도구에 더** 있는 것이 드러났다(기준선으로 고정, `KnownStaleHelp`):

| 도구 | 설명은 이렇게 돼 있는데 | 실제 항목은 |
|---|---|---|
| PlaneFitTool | InlierThresholdMm · MaxIterations · MinInlierRatio | RansacIterations · RansacThreshold · SampleStride |
| SegmentationTool | ConfidenceThreshold · TargetClassIndex · DrawOverlay | UseImageNetNormalization · BackgroundClass · ShowOverlay |
| Geometry3DTool | ExpectedValue · Tolerance · EnableJudgment | (해당 속성 없음) |

**셋 다 문서화된 항목이 전부 옛 이름이고, 실제 항목은 설명이 비어 있었다** — Image Rectify 와 같다.
**같은 세션에서 3건 모두 정정 완료** — 실제 항목 이름으로 교체하고 설명을 새로 썼다
(PlaneFit 의 RANSAC 3항목 · Segmentation 의 정규화/배경 클래스/오버레이 · Geometry3D 는 존재하지 않는
판정 3항목 제거 + 이미 쓰여 있던 설명이 화면에 뜨도록 물음표 배선). `KnownStaleHelp` 는 **비었다**.

남은 것은 **물음표는 있는데 설명이 빈 자리 21곳**(DetectionTool 의 SAHI·CLAHE·Dot 계열,
PhotometricStereo, AnomalyTool)이며 `KnownEmptyHelp` 기준선에 올라 있다. 목록은 늘면 테스트가 깨지고,
채우면 목록에서 지우게 되어 자연히 줄어든다.

### 매뉴얼 반영 포인트 (완료)

- §5.11 신설 · §5.6 에서 §5.11 로 연결 · §10.2 트러블슈팅 3건 · §11.4 문서 보강 항목 · 목차 1줄.
- 스크린샷 없음 — 창 캡처를 넣으려면 실제 체커보드 이미지를 띄운 상태가 필요하다(잔여).

---

## 24. 캘리브레이션 적용이 "어디에 반영됐는지" 보이지 않던 문제 — **반영 완료 (2026-09-15: 본편 §5.11 5단계 개정 · §5.6 · §10.2 · §11.4 + 그림 `53_calib_apply.png`)**

| 항목 | 내용 |
|------|------|
| PR | #488 (`fix/circles-grid-blob-size` — 원형 타겟 검출 수정과 합본) · v1.38.1 발행 |
| 날짜 | 2026-09-15 |
| 앱 · 화면 | VMS.VisionSetup — Camera Calibration 창의 **Apply** 구역, 메인 화면 왼쪽 **Steps** 표 |
| 변경 종류 | 동작 추가(스텝 Resolution 갱신) + 화면 추가(적용 절차·대상 목록) + 표시 형식 변경 |

### 무엇이 문제였나 (dev PC 검증)

1. **[Apply to Current Recipe] 가 무엇을 바꾸는지 화면 어디에도 없었다.** 눌러도 상태 줄에
   `Saved to recipe '...'` 한 줄만 나왔고, 그게 측정 도구의 mm 판정에 쓰인다는 사실은 도움말을
   열어야만 알 수 있었다.
2. **왼쪽 Steps 표의 Resolution 에 적용 결과가 안 보였다.** 실제로 Apply 는 `recipe.Calibration`
   만 채우고 **스텝의 Resolution(mm/px) 은 건드리지 않았다** — 표의 값은 기본값 `0.050` 그대로였다.
   게다가 표시 형식이 `F3` 이라 고배율(예: 0.0004 mm/px)은 `0.000` 으로 뭉개져, 값을 손으로 넣어도
   확인할 수 없었다.

### 무엇이 바뀌었나

- **Apply 구역에 "적용 절차" 안내 상자** — 누르면 일어나는 세 가지를 번호로 적는다.
  ① 레시피에 저장(측정 mm 판정 + Image Rectify) ② 고른 스텝의 Resolution 갱신
  ③ 레시피 파일 저장 → 왼쪽 Steps 표에 반영.
- **"지금 레시피에 저장돼 있는 캘리브레이션" 요약 줄** — 방식 · mm/px · 재투영 오차 · 캘리브레이션
  시각. 누르기 전/후를 비교하면 적용 여부를 바로 알 수 있다. 저장된 게 없으면 "없음".
- **"Resolution 을 갱신할 스텝" 목록** (체크 + Step · Camera · `현재값 → 적용값`) 과
  [모두 선택] / [모두 해제].
  - 왜 고르게 하나: 캘리브레이션은 레시피에 **한 벌**만 저장되지만 Resolution 은 **스텝마다** 있다.
    한 레시피에 카메라가 여러 대면 같은 mm/px 를 전부에 밀어 넣으면 다른 카메라 측정이 틀어진다.
  - 기본 체크: **카메라로 직접 촬영**했으면 그 카메라의 스텝만, 파일·VMS 프레임이면 전체(어느
    카메라인지 알 수 없으므로).
- **Apply 가 실제로 스텝 Resolution 을 쓴다.** 체크한 스텝만. 저장 실패 시에는 그 사실을 알린다.
- **Steps 표 Resolution 표시 `F3` → `F5`** + 셀 툴팁("mm/px — 캘리브레이션을 레시피에 적용하면
  이 값이 갱신됩니다").
- **[Clear Calibration from Recipe] 의 안내 정정** — 지워도 **스텝 Resolution 은 남아** 측정 도구가
  계속 mm 로 환산한다. 예전 문구("픽셀 단위로 돌아간다")는 틀린 설명이었다. 완전히 픽셀로 돌리려면
  Steps 표의 Resolution 도 0 으로 바꿔야 한다.
- 곁다리 결함: `CalibrationMetadata.IsValid()` 의 switch 에 **CirclesGrid 가 빠져 있어** 원형 타겟
  결과가 항상 무효로 떨어졌다 (현재 호출자는 없지만 잠복 결함) → Checkerboard 와 같은 조건으로 합침.
- 새 창을 머지 전에 눈으로 볼 수 있도록 `--capture-dialogs` 목록에 Camera Calibration 창을 추가했다.

### 매뉴얼 반영 포인트

- **§5.11 카메라 캘리브레이션** — "레시피 적용" 부분을 다시 쓴다. 누르면 일어나는 세 가지,
  대상 스텝 고르기(다중 카메라 주의), 적용 확인 방법(**왼쪽 Steps 표의 Resolution 이 바뀌는 것으로
  확인**), 지웠을 때 스텝 Resolution 이 남는다는 점.
- **§5.6 스텝 Resolution 직접 입력** — §5.11 로 적용하면 이 값이 자동으로 채워진다는 한 줄.
- **§10.2 트러블슈팅** — "캘리브레이션을 적용했는데 mm 값이 안 바뀐다" 항목: 대상 스텝이 체크됐는지,
  Steps 표 Resolution 이 바뀌었는지 순서로 확인.
- **§11.4** 문서 보강 한 줄.
- 스크린샷: **`53_calib_apply.png` 신규 반영 완료** — 실촬영 원형 타겟(2448×2048)으로 Circles Grid 를
  실행해 20점 검출 오버레이가 그려진 상태 + Apply 구역(절차 안내 · 요약 줄 "없음" · 스텝 목록
  `0.05000 → 0.11213` 5행)이 한 화면에 담긴다. 생성기 `gen_user_manual.js` 의 `POST` 에
  `"5.11 카메라 캘리브레이션 — mm 로 재기 위한 준비"` 키로 등록했다(§5.11 절 제목이 앵커이므로
  **제목을 바꾸면 그림이 조용히 빠진다**).

### ⚠ 캡처 중 실제 레시피가 수정된 사고 (2026-09-15)

이 그림을 찍는 과정에서 `--capture-dialogs` 실행 한 번이 dev PC 의 실제 레시피
`recipe_apple_iphone17_pro.json` 에 **캘리브레이션을 저장하고 스텝 1-1 의 Resolution 을
0.05 → 0.11213 으로 바꿨다**(12:51:47Z 저장). 두 필드를 쓰는 코드 경로는 `ApplyToRecipe` 뿐인데,
**같은 명령을 두 번(격리 인스턴스 · 기본 인스턴스) 다시 돌려도 재현되지 않았다** — 호출자 스택을
기록하도록 계측한 재현 실행에서는 `ApplyToRecipe` 가 아예 불리지 않았다. 원인 미상.

- 조치: 두 필드를 원래 값으로 되돌렸다(`modifiedAt` 은 그 시각으로 남음). 캡처 직후 상태 사본은
  세션 스크래치패드에 보관했다.
- **교훈: 캡처 실행은 `--instance <이름>` 으로 격리된 AppData 에서 돌릴 것.** 기본 인스턴스로
  돌리면 실제 레시피·설정 파일이 사정권에 들어온다. 매뉴얼에 실린 그림은 격리 인스턴스에서
  다시 찍은 것이라 레시피를 건드리지 않았다.

---

## 25. 비전 설정 현장 결함 3건 (카메라 이중 점유 · 공유 프레임 수신 · Fixture 각도 전달) — **매뉴얼 반영 대기**

| 항목 | 내용 |
|------|------|
| PR | #495 (`fix/calib-camera-conflict-and-sharedframe-reader`) · #496 (`fix/fixture-angle-propagation`) · #497 (`fix/fixture-angle-canvas-sync`) · bump #498 — **v1.39.1 발행 (2026-09-16)** |
| 날짜 | 2026-09-16 |
| 앱 · 화면 | VMS.VisionSetup — Camera Calibration 창 · 메인 화면 Grab/ROI · VMS.AppSetup 2단계 「고급 설정」 |
| 변경 종류 | 동작 수정(판정이 달라질 수 있음) + 안내 추가(팝업·상태 문구) + 입력란 활성 조건 변경 |

### 무엇이 문제였나 (v1.39.0 현장 점검에서 막혀서 못 넘어간 칸들)

1. **캘리브레이션 창에서 카메라 촬영 무반응** — 비전 설정 메인 화면이 카메라를 연결해 둔 채로
   `[Capture from Camera]` 를 누르면 이미지가 안 들어왔다. 카메라를 **두 번 여는 것**이 원인
   (산업용 카메라는 배타 점유). 실패 문구가 우측 패널 맨 아래에만 떠서 "무반응" 으로 보였다.
2. **VMS 실행 중 이미지를 한 번에 못 받음(주기적)** — ① 비전 설정이 Grab 을 *요청한 뒤에* 수신
   등록을 해서 그 촬영분이 공유 메모리에 안 실렸고, ② 캘리브레이션 창이 가용성을 확인할 때마다
   여러 창이 공유하는 "수신자 있음" 신호를 꺼 버려 메인 화면 수신까지 끊겼다(창을 여닫을 때마다 재발).
3. **FeatureMatch 가 각도를 전달하지 않음** — Coordinates 연결이 ROI **중심 위치만** 회전 이동시키고
   ROI 자체는 축 정렬로 두어, 부품이 돌면 ROI 는 제자리 자세로 궤도만 돌아 **다른 자리를 봤다.**
4. **(함께 드러남) 운전에서 탐색 영역이 안 따라감** — Shape Match/Color/OCV 의 SearchRegion 시프트가
   비전 설정에만 있고 AUTO RUN 에는 없어, 같은 레시피가 설정과 운전에서 다르게 동작할 수 있었다.
5. **단독 모드가 MLOps 입력란까지 잠금** — MLOps 는 Web 과 별개 서버인데 Web 입력 블록 안에 있었다.
   현장에서는 "재설치해야 다시 넣을 수 있는 줄" 알고 F 구역 검증을 통째로 건너뛰었다.

### 무엇이 바뀌었나

- 캘리브레이션 창이 **카메라를 두 번 열지 않는다** — 메인 화면이 쥐고 있으면 그쪽에 촬영을 부탁해
  이미지만 받아온다(연결을 끊을 필요가 없다). 못 여는 상황은 **팝업으로 사유 + 할 일**을 안내한다.
- Grab 요청 **전에** 수신 등록을 하고, 가용성 확인은 공유 신호를 건드리지 않는다. 새 프레임이
  안 실렸으면 옛 이미지를 새 것인 양 넘기지 않고 `VMS가 새 프레임을 기록하지 않았습니다
  (기대 #n, 수신 #m)` 로 알린다.
- **ROI 가 부품과 같은 각도로 기운다.** 사용자가 기울여 그려 둔 ROI 는 그 기울기 **위에** 변화분이
  더해진다. 각도를 안 내보내는 소스(Blob 등)는 **지금까지와 동일**(이동만).
- 회전 ROI(RectAffine)로 그렸으면 **화면 사각형도 같이 기운다.** 축 정렬 Rectangle 로 그렸으면
  도형이 기울기를 표현 못 해 검사 영역만 기운다(정상).
- 단독 모드에서도 **MLOps 주소·라인 토큰 입력·저장 가능**(API Key 는 Web 전용이라 계속 잠김).

### ⚠ 판정 변화 가능 — 매뉴얼에 경고가 필요하다

FeatureMatch 로 ROI 를 따라가게 해 둔 레시피는 **업데이트 전후 판정이 달라질 수 있다.**
그동안 ROI 가 안 기울어 부품의 다른 자리를 보고 있었다면 **새 결과가 맞다.** 다만 그 상태에 맞춰
기준값을 조정해 두었다면 기준값을 다시 잡아야 할 수 있다.

### 매뉴얼 반영 포인트

- **§5.11 카메라 캘리브레이션** — "카메라로 직접 촬영" 항목에서 **메인 화면 연결을 끊으라는 종전
  안내가 있다면 삭제.** 이제 끊을 필요가 없다. VMS 실행 중에는 `VMS Shared Frame` 을 쓴다는 점은 유지.
- **§5.x 도구 연결(Fixture/Coordinates)** — "FeatureMatch 를 연결하면 ROI 가 부품을 따라간다" 설명에
  **"위치와 기울기가 모두 따라간다"** 를 명시. 각도를 내보내지 않는 소스(Blob 등)는 이동만이라는 점,
  회전 ROI 로 그려야 화면에서도 기우는 것이 보인다는 점을 함께.
- **§3.x 설정 마법사 2단계** — 단독 모드 체크 시 잠기는 항목 목록에서 **MLOps 두 칸을 뺀다.**
  「고급 설정」은 접혀 있어 저장된 값이 없으면 안 보인다는 한 줄과, **설정 마법사를 다시 여는 방법**
  (VMS 메인 [시스템 설정] · 시작 메뉴 "BODA VMS 설정 마법사 (AppSetup)")을 함께 적는다 —
  현장에서 "재설치해야 하는 줄" 알았던 자리다.
- **§10.2 트러블슈팅** — 항목 3개 신설: ① "캘리브레이션 창에서 촬영이 안 된다" ②
  "이미지가 안 바뀐다 / 한 번에 안 들어온다"(위 문구와 숫자를 함께 보내라는 안내) ③
  "업데이트 후 판정이 달라졌다"(FeatureMatch 각도 전달 — 새 결과가 맞고 기준값 재확인).
- **§11.4** 변경 이력 한 줄.
- 스크린샷: 별도 신규 없음. 기존 §5.11 그림(`53_calib_apply.png`)은 그대로 유효.

---

## 26. 캘리브레이션 창이 VMS 에 촬영을 요청 — 버튼 이름 변경 — **매뉴얼 반영 대기**

| 항목 | 내용 |
|------|------|
| PR | #500 (`fix/calib-receive-requests-grab`) — v1.39.1 **이후** 릴리즈에 실림 |
| 날짜 | 2026-09-16 |
| 앱 · 화면 | VMS.VisionSetup — Camera Calibration 창의 **Image Source = VMS Shared Frame** 패널 |
| 변경 종류 | 동작 추가(촬영 요청) + **버튼 이름 변경** + 안내 문구 신설 |

### 무엇이 문제였나 (v1.39.1 현장 점검)

VMS 가 실행 중이면 `[Capture from Camera]` 가 "VMS Shared Frame 으로 바꾸세요" 로 안내하는데,
정작 바꿔서 `[Receive Frame from VMS]` 를 눌러도 **이미지가 안 들어왔다.**

이 창은 공유 메모리를 **읽기만** 했다. VMS 는 받는 쪽이 붙어 있을 때만 사진을 기록하는데
이 창은 버튼을 누르는 순간에야 붙으므로, 그 전에 VMS 가 찍어 둔 사진은 애초에 기록되지 않았다.
→ **창을 열고 처음 누르면 늘 빈손.** VMS 창으로 가서 Grab 을 누르고 돌아와야 했다.

### 무엇이 바뀌었나

- **버튼 이름: `Receive Frame from VMS` → `Grab from VMS`.** 이제 실제로 카메라가 찍히므로
  "받아온다" 는 이름은 사실과 달랐다.
- 버튼 아래 안내 신설: "VMS 가 지금 한 장 찍어 이 창으로 보냅니다. 운전(AUTO RUN)·라이브 중에는
  거절됩니다."
- 거절 사유가 상태 줄에 그대로 표시된다(조용히 실패하지 않는다).
- 받은 사진의 카메라를 알 수 있게 되어 **그 카메라의 스텝만 자동 체크**된다 — 예전에는 VMS
  프레임이면 "어느 카메라인지 모름" 이라 전체가 체크됐다.

### 매뉴얼 반영 포인트

- **§5.11 카메라 캘리브레이션** — 이미지 소스 3종 설명에서 **버튼 이름을 `Grab from VMS` 로 고치고**,
  "VMS 가 그 순간 촬영한다 · 운전/라이브 중에는 거절된다" 를 명시.
  "VMS 창으로 가서 Grab 을 누르고 오라" 는 안내가 있다면 **삭제**(이제 불필요).
- **§5.11 대상 스텝 고르기** — "파일이나 VMS 화면으로 했다면 어느 카메라인지 알 수 없어 전체가
  체크된다" 는 설명에서 **VMS 를 빼고 파일만 남긴다**(VMS 프레임은 이제 카메라를 안다).
- 스크린샷: 캘리브레이션 창 그림에 이 버튼이 보이면 재캡처 필요. 현재 §5.11 그림
  (`53_calib_apply.png`)은 소스가 File 상태라 **재캡처 불필요.**

## 27. 예제 템플릿 '얼라인' 탭 2D 항목 통합 (PR #505) — **매뉴얼 반영 완료 (같은 PR)**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-17 |
| PR | #505 |
| 화면 | VisionSetup → 예제 템플릿 갤러리 → 얼라인 탭 |
| 변경 종류 | 템플릿 1개 제거 + 제목 문구 변경 |

### 무엇이 문제였나

얼라인 탭의 2D 항목 3개('표준 2D 매치 얼라인' · '2점 매치 얼라인' · '2-스텝 얼라인') 가운데
앞의 둘은 툴 팔레트의 **Match Align** 툴을 그대로 감싼 것이었다. '2점' 은 Match Align 의
Mode 를 TwoPoint 로 바꾼 것과 같은 구성이라, 갤러리에서 고른 것과 팔레트의 Match Align 이
같은 물건인지 사용자가 알기 어려웠다. '2-스텝 얼라인' 만 스텝 2개 생성 + 스텝 간 소스
배선이라는 템플릿만의 역할이 있다.

### 무엇이 바뀌었나

- **'2점 매치 얼라인' 템플릿 제거.** Match Align 템플릿 설명문에 "각도 정밀도가 더 필요하면
  Feature Match 를 하나 더 붙여 Result 로 연결하고 Mode 를 TwoPoint 로" 안내를 넣었다.
- 2D 템플릿 제목이 **툴명으로 시작**한다: "Match Align — 2D 매치 얼라인 (ΔX/ΔY/Δθ)",
  "Multi-Step Align — 2-스텝 얼라인 (카메라 이동, 대형 부품)". 3D 3종은 그대로.
- 저장된 레시피는 템플릿 Id 를 갖지 않으므로 기존 레시피 영향 없음.

### 매뉴얼 반영 (완료)

- **§5 예제 템플릿 표** — 얼라인 2행을 새 제목으로 갱신, "한 화면에 들어올 때 / 안 들어올 때"
  구분 조건과 2점 전환 방법 기재.
- **§7.8 얼라인 예제** — 1단계 문구를 "Match Align — 2D 매치 얼라인 생성 → 필요 시 Feature Match
  추가 + Mode=TwoPoint" 로 변경.
- 스크린샷: `vs/dlg_TemplateGallery.png` 은 3D 탭이 열린 그림이라 **재캡처 불필요.**
  다이어그램 `templates/2d-match-align-2pt.png` 삭제(고아).

## 28. 툴 팔레트 Alignment 카테고리 분리 (PR #506) — **매뉴얼 반영 완료 (같은 PR), 스크린샷 1장 재캡처 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-17 |
| PR | #506 (#505 후속) |
| 화면 | VisionSetup → 왼쪽 Tool Palette |
| 변경 종류 | 팔레트 카테고리 신설(툴 2종 이동) |

### 무엇이 문제였나

#505 로 갤러리 얼라인 템플릿을 정리한 뒤에도 Match Align · Multi-Step Align 이 팔레트의
**Pattern Matching** 아래 있어, 갤러리 '얼라인' 탭에서 고른 것과 팔레트의 툴이 같은 물건인지
드러나지 않았다. "템플릿에 있는 툴을 팔레트에서 빼자"는 안은 툴 삭제 후 재추가·기존 레시피에
얼라인 추가·2D+3D 하이브리드 조합이 막혀 채택하지 않았다.

### 무엇이 바뀌었나

- 팔레트에 **Alignment** 카테고리 신설(Pattern Matching 바로 뒤). Match Align · Multi-Step Align 이동.
  팔레트는 15 카테고리 39 도구.
- 레시피 직렬화와 무관(카테고리는 표시 전용) — 기존 레시피 영향 없음.

### 매뉴얼 반영 (완료)

- **§5 화면 구성 표 ③ 왼쪽 패널** — "Tool Palette(15 카테고리 39 도구)".
- **§6 비전 도구** — §6.3 Pattern Matching 은 Feature Match · Shape Match 만, **§6.4 Alignment — 얼라인** 신설
  (Match Align · Multi-Step Align). 이후 절 번호 한 칸 이동(§6.5 Blob Analysis ~ §6.15 Surface Analysis).
  다른 장에서 §6.4 이상을 참조하는 곳은 없음(§6.1·§6.3 참조만 존재).
- 생성기: `gen_tools_chapter.py` ORDER 분리, `extract_tool_params.py` 카테고리 → `_tool_params.json`.

### 스크린샷 — 재캡처 완료 (2026-09-17)

- `vs/full_main_scene.png` (§5 메인 화면): 팔레트 트리에 Alignment 카테고리(Match Align · Multi-Step Align)가
  보이고 제거된 WeldTeach 메뉴가 사라진 상태로 재캡처. `capture_visionsetup_scene.ps1` 장면 1 과 같은
  조건(mancap 인스턴스 · recipe_apple_iphone17_pro 스텝 4 · RefImages 기준 이미지 · Feature Match 선택)으로
  `--capture-fullpage` 실행 후 원본 1/2 축소. **크기 2048×1232**(이전 2560×1392) — 캡처 코드가 주 모니터
  작업 영역을 창 크기로 쓰므로 캡처 PC 의 주 모니터에 따라 달라진다. 매뉴얼은 data-width 620 고정이라 영향 없음.
- 별건: GS 제품설명서 생성기 `gen_product_description.js` 의 "팔레트 12 카테고리" 표는 이미 구식(현재 15).

---

## 29. 세그 도구 설명에서 라이선스 고지 문구 제거 (GS 제출본) — **반영 완료 (docx/PDF 재생성 2026-09-18)**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-18 |
| 앱 · 화면 | VisionSetup Tool Settings — YOLOv8-seg · RF-DETR-seg · Detection 패널과 물음표 도움말 / 사용자 매뉴얼 §6.11 |
| 변경 종류 | 문구만 (동작 · 파라미터 · 직렬화 변경 없음) |

### 무엇이 문제였나

본편 매뉴얼 §6.11 의 YOLOv8-seg 설명에 "Ultralytics 는 AGPL-3.0 이므로 상용 배포 라이선스를 확인하고"
라는 문장이 있었고, RF-DETR-seg 설명은 "Ultralytics(AGPL) 의존이 없어 소스 공개 의무가 없습니다" 로
대비시키고 있었다. GS 제출본에서 이 서술은 두 가지로 불리하다.

- **사실과 다르게 읽힌다.** VisionSetup 의 `YoloSegTool` 은 ONNX Runtime + OpenCvSharp 로 output0/output1 을
  직접 후처리하는 자체 구현이고, 제품 배포물에 Ultralytics 코드는 없다. AGPL 은 학습 패키지와 그 가중치에
  붙으며, 학습 스택(`scripts\train_yolo.py` 등)은 인스톨러 `AiTools` Feature 라 인증 빌드
  (`-p:ExcludeAiTools=true`)에는 파일 자체가 존재하지 않는다.
- **문서 층위가 맞지 않는다.** 제3자 구성요소 라이선스는 `docs/gs/guides/gs_distribution_policy.md` §2.6 이
  정본이고, 사용자 매뉴얼은 절차서다. 같은 내용을 두 곳에 두면 한쪽이 낡는다. 학습 쪽 경고는 AI 학습 도구
  별책(`BODA-VMS-AI-Tools-Manual.html`)에 그대로 남겨 두었다 — AGPL 의무가 실제로 발생하는 지점이 거기다.

### 무엇이 바뀌었나 (문구)

| 위치 | 전 | 후 |
|------|----|----|
| §6.11 제목 | YOLOv8-seg — 인스턴스 분할 (Ultralytics) | YOLOv8-seg — 인스턴스 분할 |
| §6.11 본문 | "Ultralytics 는 AGPL-3.0 이므로 상용 배포 라이선스를 확인하고, 대안으로 RF-DETR-seg 를 권장합니다." | "새로 만드는 검사에는 RF-DETR-seg 를 권장하며, 이 도구는 기존 YOLOv8/v11 규약 ONNX 를 쓰던 레시피 호환용입니다." |
| §6.11 파라미터 표 | Ultralytics 표준 export(output0 + output1 프로토타입) | YOLOv8/v11 표준 export 규약(output0 + output1 프로토타입) |
| §6.11 제목 | RF-DETR-seg — 인스턴스 분할 (Apache 2.0) | RF-DETR-seg — 인스턴스 분할 |
| §6.11 본문 | "Ultralytics(AGPL) 의존이 없어 상용 배포 시 소스 공개 의무가 없습니다." | "새로 만드는 검사에는 이 도구를 권장합니다." |
| §6.11 Detection 본문 | 기본 학습 백본은 D-FINE(Apache 2.0)이며 | 기본 학습 백본은 D-FINE 이며 |
| 물음표 도움말 `YoloSegTool` | "Ultralytics YOLOv8/v11 … 추론", "Ultralytics에서 학습한 .pt를 .onnx로 export(yolo export …)" | 벤더 명칭 없이 규약 기준 서술 + RF-DETR-seg 권장 한 줄 |
| 물음표 도움말 `RfdetrSegTool` | 이름 "RF-DETR-seg (인스턴스 분할, Apache-2.0)" · AGPL 대비 문장 | "RF-DETR-seg (인스턴스 분할)" · 권장 문장 |
| 도구 패널 하단 안내 | "Ultralytics YOLOv8/v11-seg 표준 export." / "RF-DETR(Apache-2.0) 표준 export" | "YOLOv8/v11-seg 표준 export 규약." / "RF-DETR 표준 export" |

정본은 `docs/manuals/tools_prose.json` 이고 `gen_tools_chapter.py` → `build_manual.py` 로 §6.11 을 재생성했다.
팔레트 표시 이름(`YOLOv8-seg` · `RF-DETR-seg`)과 도구 타입 문자열(`YoloSegTool` · `RfdetrSegTool`)은 손대지
않았으므로 레시피 호환성에는 영향이 없다.

### 남은 일

- docx/PDF 재생성 **완료 (2026-09-18)** — 198쪽 · 그림 154장으로 이전과 동일, PDF 본문에서
  `Ultralytics` · `AGPL` · `Apache 2.0` · `TMED` · `Cognex:` 가 모두 사라진 것과 대체 문구가 들어간 것을 확인
  (남은 `Cognex` 는 10쪽 "지원 목록에 없는 제조사" 하드웨어 목록 한 곳뿐 — 사실 기재라 유지)
- 도구 설정 패널 캡처 `tools/31_YOLOv8-seg.png` · `32_RF-DETR-seg.png` **재캡처 완료 (2026-09-18)** —
  `capture_wpf_apps.ps1` 과 같은 조건(`--instance mancap --capture-toolpanels`)으로 39개 패널을 다시 찍고
  이 2장만 반영. 크기는 이전과 동일(606×1382 · 606×1419)이고 픽셀 차이는 안내 문구 줄 22행뿐.
  이미지가 docx 에 박히므로 **docx/PDF 를 한 번 더 재생성**했다(198쪽 · 그림 154장 유지, PDF 109쪽에서
  패널 그림 하단이 "YOLOv8/v11-seg 표준 export 규약." 으로 바뀐 것 확인).

---

## 30. 예제 장에서 타사 제품명(TMED) 비유 제거 (GS 제출본) — **반영 완료 (docx/PDF 재생성 2026-09-18)**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-18 |
| 위치 | 사용자 매뉴얼 §7.3 위치 보정 후 검사 · §7.8 얼라인 (`docs/manuals/src/07_examples.html`) |
| 변경 종류 | 문구만 (코드 · 화면 무관) |

### 무엇이 문제였나

예제 두 곳이 타사 제품(TMED)의 기능 이름에 빗대어 상황을 설명하고 있었다. 집필 때 참고한 자료의
용어가 본문에 남은 것으로, 제출 문서에 남길 이유가 없다 — 타사 제품명·기능명을 제품 매뉴얼 본문에서
설명 기준으로 쓰는 것은 맞지 않고, 그 제품을 모르는 독자에게는 설명도 되지 않는다. 두 문장 모두
비유를 빼도 앞뒤 서술만으로 상황이 온전히 전달된다.

### 무엇이 바뀌었나

| 절 | 전 | 후 |
|----|----|----|
| §7.3 | "… 늘 같은 자리를 검사합니다. **TMED 방식의 "위치 보정(Fixture)" 에 해당합니다.**" | "… 늘 같은 자리를 검사합니다. **이렇게 기준을 잡아 주는 방식을 위치 보정(Fixture) 이라고 부릅니다.**" (용어 소개는 유지) |
| §7.8 | "상황 — **TMED 의 "로봇 얼라인" 처럼,** 부품이 기준 위치에서 얼마나 이동 · 회전했는지 재서 …" | "상황 — 부품이 기준 위치에서 얼마나 이동 · 회전했는지 재서 로봇이나 서보에 보정량을 보냅니다**(로봇 얼라인)**." |

본문 전체를 다시 훑어 타사 제품명이 남은 곳은 없음을 확인했다. 매뉴얼에 남아 있는 타사 명칭은
**하드웨어 호환 목록**(카메라 제조사, PLC 프로토콜 Mitsubishi · Siemens · LS Electric · Omron, NVIDIA GPU)과
**데이터셋 형식 이름**(mvtec 등) 뿐이며, 이는 사실 기재라 그대로 둔다.

### 같이 처리 — 물음표 도움말의 "Cognex 대응" 줄 숨김

VisionSetup 물음표 도움말은 도구마다 **"Cognex: ViDi …"** 한 줄을 화면에 보여 주고 있었다. 매뉴얼 본문은
아니지만 같은 성격의 타사 제품명 노출이고 심사 중 화면에 뜰 수 있어 **표시만 껐다**.

- `HelpIcon.xaml.cs` 도구 전체 도움말 분기에서 `CognexBorder` 를 항상 `Collapsed` 로 둔다
  (XAML 의 기본값도 `Collapsed` 라 어느 경로로도 뜨지 않는다).
- **데이터는 남긴다** — `HelpContent.ToolHelp.CognexEquivalent` 속성과 도구별 값은 사내 참고용으로 그대로 둔다.
  다시 보이게 하려면 그 분기 한 곳만 되돌리면 된다.
- 매뉴얼에 물음표 도움말 팝업을 찍은 그림은 없어 스크린샷 재캡처는 불필요.

---

## 31. 제품설명서 팔레트 카테고리 표 갱신 + 매뉴얼 도구 수 정정 (GS 제출본) — **반영 완료 (docx/PDF 재생성 2026-09-18)**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-18 |
| 대상 | `docs/gs/pipeline/gen_product_description.js` → `VMS_제품설명서_v1.0.docx` · 사용자 매뉴얼 §1 |
| 변경 종류 | 사실 정정 (코드·동작 무관) |

### 제품설명서 — 팔레트가 12 카테고리로 굳어 있었다

2026-06-12 작성 이후 팔레트가 **15 카테고리 39 도구**로 늘었는데(§6.4 Alignment 신설 #506, 3D 가
Processing/Measurement 로 분리, Surface Analysis 추가) 제품설명서는 12 카테고리 목록 그대로였다.
GS 시험 시나리오의 기준 문서라 실제 화면과 어긋나면 안 된다.

| 위치 | 전 → 후 |
|------|---------|
| §1.1 주요 특징 | "12개 카테고리의 비전 도구" → "15개 카테고리 39종의 비전 도구" (ROI 목록에 RectAffine 추가) |
| §6.3.4 | 제목 "(12 카테고리)" → "(15 카테고리 · 39종)", 표 TP-01~TP-12 → **TP-01~TP-15**, 각 행에 실제 도구명·개수 기입 |
| §7.2 그림 | `03_visionsetup.png`(2026-06-12 캡처, 구 팔레트) → **`v3/vs/full_main_scene.png`**(2026-09-17 재캡처, Alignment 카테고리 반영) |
| §7.2 캡션 | "Tool Palette(12 카테고리)" → "(15 카테고리 39종)" |
| §4.2 소프트웨어 요구사항 | "Windows 10 / 11", ".NET 8.0 Desktop Runtime", "Visual C++ 재배포 패키지" → **Windows 11**, 두 런타임은 "MSI에 동봉(self-contained) · 별도 설치 불필요" (#406 런타임 동봉 반영, 사전 체크리스트 기재와 일치) |
| 문서 정보 | 대상 OS "Windows 10 / 11 (x64)" → "Windows 11 (x64)", 제품 버전 자리표시자 `v1.0 ([정식 릴리스 버전 기입])` → **v1.40.1** |

문서 버전·작성일(1.0 / 2026-06-12)은 그대로 두었다 — 개정 표기는 제출 직전에 한 번에 정하는 편이 낫다.

### 사용자 매뉴얼 — 도구 수 40 → 39

§1 두 곳(화면 구성표 VisionSetup 칸, 용어표 "도구")이 **"40 종"** 이라고 적고 있었다. WeldTeach 도구가
빠지면서(#504) 팔레트가 39 종이 됐고 §5·§6 은 이미 "15 카테고리 39 도구"라 문서 안에서 숫자가 어긋났다.
`src/01_overview.html` 2곳을 39 종으로 고치고 재생성(**198쪽 · 그림 154장 유지**).

---

## 32. 제품설명서 제품 구성표에 MLOps 한 줄 추가 (GS 제출본) — **반영 완료 (docx 재생성 2026-09-18)**

사용자 매뉴얼에는 **9장 「AI 학습 플랫폼 (BODA.VMS.MLOps)」** 이 12개 절 · 그림 15장 · PDF 158~170쪽
분량으로 들어 있는데(장 첫머리에 "인증 범위 밖의 선택 구성 요소" 배지 있음), 제품설명서 §3 제품 구성표에는
MLOps 가 아예 없었다. `(선택 구성) VMS.DeepLearning` 은 이미 "인증 범위 외" 로 한 줄 잡혀 있는데
MLOps 만 빠져, 매뉴얼을 본 심사자가 "구성에 없는 프로그램" 으로 읽을 여지가 있었다.

- 추가한 행: **`(선택 구성) BODA.VMS.MLOps`** — "딥러닝 모델 수집·라벨링·학습·배포를 관리하는 별도 웹
  플랫폼(GPU 학습 워커 포함) — 선택 구성 요소, 인증 범위 외 (제품 MSI 미포함, 별도 서버에 설치).
  사용자 매뉴얼 9장 참조."
- 이로써 세 문서가 맞는다 — 매뉴얼(장 배지로 범위 밖 명시) · 제품설명서(구성에는 있되 범위 외) ·
  사전 체크리스트 기능 리스트(행 없음).

### 검토했으나 하지 않은 것

매뉴얼 9장을 10장(AI 학습 도구)처럼 **별책으로 분리하는 안은 보류**. §10~§13 절 번호가 밀리고,
본문 곳곳의 "모델 파일은 MLOps(9장)에서 만듭니다" 식 상호 참조(매뉴얼 40쪽에 걸쳐 88회)를 전부 손봐야 한다.
장 첫머리 범위 배지로 충분하다고 보고, 심사에서 문제 삼으면 그때 분리한다.

---

## 33. AI 학습 도구 별책 — 본편 v3.0 기준 상호 참조 정정 + 그림이 보이는 배포본 — **반영 완료 (2026-09-18)**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-18 |
| 대상 | `docs/manuals/BODA-VMS-AI-Tools-Manual.html` (편집용) · `docs/gs/VMS_AI학습도구매뉴얼.html` (배포용, 신규) · 본편 §10 |
| 변경 종류 | 문구·상호 참조 + 배포본 생성기 추가 |

### 문제 1 — 별책이 v2.0 시절 절 번호를 가리키고 있었다

별책은 2026-09-08 에 본편 v2.0 의 6장을 떼어 만든 문서다. 그 뒤 본편이 v3.0(13장)으로 개편되면서
절 번호가 전부 바뀌었는데 별책은 그대로였다. 표지도 실제 개정(v1.2)과 어긋난 v1.0 이었다.

| 자리 | 전 → 후 |
|------|---------|
| 표지 | `v1.0 (2026-09-08) · 대상 SW v1.31.0 · 본편 v2.0 의 6장을 분리` → **`v1.3 (2026-09-18) · 대상 SW v1.40.1 · 본편 v3.0 10장에 대응`** |
| 딥러닝 검사 도구 | 본편 §5 → **§6.11** (OCR 은 §6.7 로 분리 표기) |
| 3D 객체 검출 예제 | 본편 §5 → **§7.9** |
| Image Save Settings | 본편 §4.3 → **§4.6** (사이드 패널 Settings) |
| 설정 마법사 2단계 | 본편 §3 → **§3.3** |
| `model://` 레시피 바인딩 | 본편 §5.10 → **§9.10** |
| 도구 지정 위치(RF-DETR-seg · Detection) | 본편 §5.10 · §5 → **§6.11** |
| 도구 이름 | `YOLO-seg` → **`YOLOv8-seg`** (RF-DETR-seg 병기) |

### 문제 2 — 파일 하나만 열면 그림이 하나도 안 보인다

별책은 그림 20장을 **자기 폴더 밖**(`../gs/screenshots/…`)에서 상대 경로로 참조한다. 리포 안에서
열면 보이지만, 파일만 복사해 보내거나 상위 폴더 접근이 막힌 뷰어로 열면 **본문만 보이고 그림이 전부 깨진다**.
제출물은 파일 하나로 오가므로 그대로 두면 받는 쪽에서 그림 없는 문서를 보게 된다.

- `docs/manuals/build_ai_tools_manual.py` 신설 — `<img src>` 를 base64 `data:` URI 로 바꿔
  **`docs/gs/VMS_AI학습도구매뉴얼.html`** (1.3MB, 그림 20장 내장)을 만든다. 누락 이미지가 있으면 종료 코드 1.
- 편집은 계속 `docs/manuals/BODA-VMS-AI-Tools-Manual.html` 에서 하고, 고친 뒤 이 스크립트로 배포본을 다시 만든다
  (배포본 표지에 그 안내가 한 줄 들어간다).
- 본편 §10 의 안내 문구도 파일명을 배포본 이름으로 바꿨다 —
  "별책 「BODA VMS AI 학습 도구 매뉴얼」(`VMS_AI학습도구매뉴얼.html` — 본 매뉴얼과 함께 제공되는 별도 파일)".
  본편 docx/PDF 재생성(198쪽 · 그림 154장 유지), PDF 172쪽에서 확인.

### 문제 3 — 별책에 PDF 가 없었다 (해결)

본편은 docx/PDF 로 제출하는데 별책은 HTML 뿐이었다. **`docs/gs/VMS_AI학습도구매뉴얼.pdf`**(13쪽, 1.1MB)를
만들었다.

- 생성기 **`docs/gs/pipeline/html2pdf_chrome.ps1`** 신설 — Chrome 헤드리스 `--print-to-pdf` 로 HTML 을 그대로
  인쇄한다(A4). Word COM(`docx2pdf_render.ps1`)과 달리 브라우저가 CSS 를 해석하므로 화면과 같은 판면이 나온다.
  `-OutDir`·`-Pages` 를 주면 검수용 PNG 도 함께 뽑는다(WinRT 렌더러, docx2pdf_render.ps1 과 같은 방식).
- 별책 `@media print` 보강 — **화면은 다크 테마라 그대로 인쇄하면 흰 종이에 연회색 글씨**가 된다(브라우저는
  배경색을 인쇄하지 않는다). 인쇄 시 흰 바탕·검은 글씨로 토큰을 덮어쓰고, 사이드 목차 숨김 · A4 여백 ·
  그림/표/코드 페이지 분리 금지 · 배포본 안내 줄 숨김을 넣었다.
- 본편 §10 의 안내 파일명도 **`VMS_AI학습도구매뉴얼.pdf`** 로 맞췄다(PDF 독자가 PDF 를 찾도록). 재생성 후
  198쪽 · 그림 154장 유지, PDF 172쪽에서 확인.

> **PowerShell 함정** — Chrome 은 USB/GCM 잡음을 stderr 로 뱉는데 PowerShell 5.1 은 네이티브 stderr 를
> 오류 레코드(NativeCommandError)로 감싸 `$ErrorActionPreference='Stop'` 에서 스크립트가 죽는다.
> 호출 연산자(`&`) 대신 **`Start-Process -Wait`** 로 띄워 해결했다.

### 문제 4 — 제출본에 사내 변경 이력이 실려 있었다 (해결)

별책 §4 "변경 이력"은 개정 기록이라 시험기관·고객에게 줄 문서에 들어갈 이유가 없다
(본편 v3.0 도 개편 때 변경 이력 절을 폐지했다). 다만 기록 자체는 남겨야 하므로 **편집 원본에는 두고
배포본에서만 뺀다**:

- 원본의 해당 `<section>` 과 목차 항목에 **`data-internal`** 표시.
- `build_ai_tools_manual.py` 가 `data-internal` 이 붙은 절·목차 항목을 배포본에서 제거하고
  몇 개를 뺐는지 출력한다. 앞으로 사내 전용 내용이 생기면 같은 표시만 붙이면 된다.
- 결과: 배포본 HTML·PDF 에 "변경 이력" 없음(목차도 3항목), PDF 13쪽 유지.

---

## 34. 기준 좌표(Fixture) 소스가 실패하면 뒤 도구를 실행하지 않는다 (v1.41.0) — **반영 완료 (docx/PDF 재생성 2026-09-22)**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-22 |
| 대상 | 본편 §1.4 용어 · §5.5 도구 연결 · §7.3 위치 보정 예제 · §12.4 트러블슈팅 · §13.4 문서 정보 |
| 변경 종류 | 동작 변경에 따른 설명 추가 (사용자에게 보이는 판정 변화) |

### 무엇이 바뀌었나

Coordinates(Fixture) 로 기준 위치를 주는 앞 도구가 **실패하면, 그 뒤 도구는 실행되지 않고 NG** 가 된다.
종전에는 기준을 못 받아도 뒤 도구가 그대로 돌았는데, 도구 인스턴스가 사이클 간 재사용되므로
**ROI 가 직전 검사 위치에 그대로 남은 채로** 측정했다. 제품이 없는 화면이라도 그 자리에 엣지가 있으면
값이 나오고, 그 값이 공차에 들면 **AUTO RUN 이 OK 를 내보냈다**(2026-09-22 재현: 패턴 없이 막대 두 개만
있는 이미지가 50.077mm · 스텝 OK).

화면에 나오는 사유 문구는 두 가지다.

| 문구 | 언제 |
|------|------|
| `기준 위치를 주는 도구가 실패하여 건너뜀: <도구> ← <소스>` | 앞 도구가 제품을 못 찾았을 때 |
| `기준 좌표를 받지 못해 건너뜀: <도구> ← <소스>` | 앞 도구는 성공했지만 중심 좌표를 안 내보낼 때 |

앞 도구가 아직 실행되지 않았거나 비활성인 경우는 **종전대로** 통과한다(고정 ROI 운용).

### 매뉴얼 반영

| 절 | 내용 |
|----|------|
| §1.4 핵심 용어 | Fixture 설명에 "기준을 주는 도구가 제품을 못 찾으면 뒤 도구는 실행되지 않고 NG" 한 줄 추가 |
| §5.5 도구 배치·연결 | Coordinates(Fixture) 항목에 "기준을 주는 도구가 실패하면 뒤 도구는 실행되지 않고 NG" 한 문장 추가 |
| §7.3 위치 보정 예제 | 팁 콜아웃 신설 — **Feature Match 도 Result 로 판정 도구에 연결**해 두어야 NG 사유가 최종 판정에 남는다 |
| §12.4 레시피 편집·판정 | 트러블슈팅 항목 신설 — 두 사유 문구의 뜻과 확인 순서(부품 유무·조명·Score Threshold), Fixture 기준으로 쓸 수 있는 도구 종류 |

> **제출본 문체** — 매뉴얼에는 **현재 동작만** 적고 "종전에는 이랬다 / 왜 바꿨다" 는 쓰지 않는다.
> 초안에 들어갔던 배경 설명(직전 검사 위치 ROI 재사용 → 제품 없이도 값이 나옴)은 제출본에서 빼고
> 이 장부와 릴리즈노트에만 남겼다 (2026-09-22 사용자 지적). 본편 v3.0 이 변경 이력 절을 폐지한 것과 같은 원칙이다.
| §13.4 문서 정보 | 대상 소프트웨어 `VMS 1.39.2` → **`VMS 1.41.0`** (v1.40.x 때 갱신이 누락돼 있었다) |

> **기존 레시피 주의** — Fixture 소스가 간헐적으로 실패하던 레시피는 종전에 OK 로 지나가던 사이클이
> 이제 NG 로 잡힌다. **새 판정이 맞다**(기준 없이 직전 자리를 측정한 값이었다). 현장 적용 시 NG 율이
> 갑자기 오르면 그 앞 도구의 매칭 안정성을 먼저 보라.

---

## 35. 원형 그리드 검출이 조명에 흔들리던 문제 (v1.41.1) — **반영 완료 (docx/PDF 재생성 2026-09-22)**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-22 |
| 대상 | 본편 §12.4 트러블슈팅 · §13.4 문서 정보 |
| 변경 종류 | 조치 안내 한 줄 + 대상 SW 버전 |

### 무엇이 문제였나 (사내 기록)

`SimpleBlobDetector` 가 밝기를 **50~220 구간에서 10 씩** 훑어 이진화하는 OpenCV 기본값을 그대로 쓰고 있었다.
조명이 어두워지거나 과노출이면 원·배경 밝기가 그 구간 밖으로 밀려나 blob 이 몇 개씩 빠지고,
원 하나만 빠져도 `FindCirclesGrid` 가 격자를 세우지 못한다. **원의 모양·크기 판별(면적·원형도 필터)이나
캘리브레이션 계산의 문제가 아니었다.**

실촬영 타겟(`D:\original_20260915_174900.png`)을 밝기만 바꿔 26 조건으로 돌린 결과:

| 방식 | 성공 | 1회 소요 |
|------|------|---------|
| 기본값 50~220 step10 (종전) | 13/26 | 318ms |
| 10~250 step10 | 20/26 | 423ms |
| 10~250 step5 | 24/26 | 853ms |
| 백분위 적응형 | 11/26 | 350ms (오히려 나빠짐) |
| **단계적 시도 (채택)** | **25/27** | 정상 조명 ~300ms · 실패 시 0.8~1.7초 |

검출 좌표는 어느 단계에서 찾아도 같았다(중심 간격 355.6~358.6px) — 단계는 "찾느냐" 만 가르고 측정값을 바꾸지 않는다.

### 매뉴얼 반영

| 절 | 내용 |
|----|------|
| §12.4 레시피 편집·판정 | "캘리브레이션에서 패턴을 찾지 못했다" 항목에 **노출·조명 확인** 한 줄 추가 |
| §13.4 문서 정보 | 대상 소프트웨어 `VMS 1.41.0` → **`VMS 1.41.1`** |

제품 화면의 실패 안내에도 같은 취지를 넣었다(행·열 확인 + 노출·조명 확인). 관련: [[project_calibration_circles_grid]]

---

## 36. 저장 점군(.vpc)에 카메라 내부 파라미터 수록 (v1.42.0) — **반영 완료 (docx/PDF 재생성 2026-09-23)**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-23 |
| 대상 | 본편 §13.4 문서 정보 (대상 SW) — 본문 서술 변경 없음 |
| 변경 종류 | 파일 형식 확장 (사용자 조작 절차 변화 없음) |

### 무엇이 문제였나 (사내 기록)

grab 점군은 X/Y 가 뎁스맵 화소, Z 만 mm 다. 화소→mm 환산에 쓰는 fx/fy 를 `PointCloudData.SaveToFile`
이 저장하지 않아, 저장본을 다시 불러오면 `PointCloudCluster` 의 AutoFromCamera 가 꺼지고 수동 배율로
폴백했다("⚠ Auto scale unavailable"). **저장한 점군만으로는 XY 치수를 mm 로 잴 수 없었다** —
GS 3D 시험을 저장 점군으로 대체하려면 배율값을 별도 문서로 제출해야 하는 제약이었다
([[project_3d_vpc_validation]] §3-4).

### 형식 확장 방식 — 후행 블록

색상 뒤에 `VPCX` + 버전 + fx/fy/cx/cy(double×4) 를 **선택적으로** 덧붙인다. 헤더(VPC1)는 그대로 둔다.

- 구버전 로더는 색상까지만 읽고 EOF 를 확인하지 않으므로 **새 파일도 그대로 읽는다**(점군만).
- 새 로더는 블록이 없는 **옛 파일도 그대로 읽는다**.
- 내부 파라미터가 없으면 블록을 안 붙여 **바이트가 옛 형식과 동일**하다.
- 꼬리가 잘린 파일은 내부 파라미터만 포기하고 점군은 살린다(로드 실패로 만들지 않는다).

회귀 테스트 5건(`PointCloudVpcIntrinsicsTests`) — 왕복·옛 파일·바이트 동일·잘린 꼬리 +
**저장→로드 후 AutoFromCamera 가 실제로 mm 치수를 내는지**(핵심). 수정 전 코드에서 3건 실패 확인.

### 매뉴얼 반영

§13.4 대상 소프트웨어 `VMS 1.41.1` → **`VMS 1.42.0`**. 화면 조작 절차가 바뀌지 않아 본문 서술은 그대로다
(Scale Mode = Auto From Camera 설명은 §6 도구 레퍼런스에 이미 있다).

---

## 37. 시퀀스 IO 보드 테스트 버튼 · 화면 연결선과 실행 경로 불일치 (v1.42.1) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-23 |
| 대상 | 본편 §5 시퀀스 편집기 노드 표(Input Check · Output Action) — 서술은 이미 올바름 |
| 변경 종류 | 결함 수정 (매뉴얼 서술과 동작 일치) |

### 무엇이 문제였나 (사내 기록)

실증 PC 에서 IO 보드(PCI-7432) 로 OK/NG 출력을 구성하던 중 확인. 노드 속성 패널의
**[▶ 테스트 출력] · [▶ 테스트 읽기]** 가 노드의 장치(DeviceId)를 보지 않고 늘 메인 PLC 로 갔다.

- PLC 가 없으면 "PLC가 연결되어 있지 않습니다" 로 끝나 보드 출력이 나가지 않았다.
- PLC 가 연결돼 있으면 보드 채널 번호("0")를 **PLC 주소로 해석해 PLC 에 썼다**.
- 무부하 테스트 실행도 보드가 연결되지 않은 보드 노드를 PLC 경로로 흘려보냈다.
- 모니터 패널의 보드 **출력** 행은 입력(DI)을 읽어, 같은 번호의 입력 값(예: 트리거)이 출력 값처럼 보였다.
- ADLink `DO_WriteLine`/`DO_WritePort` 실패는 Debug 로그에만 남아 Release 에서 보이지 않았다.

### 수정

- 테스트 버튼·무부하 실행: 보드 노드는 보드로만 간다(미연결이면 사유 표시, PLC 로 새지 않음).
- 모니터 보드 출력 행: 편집기가 마지막으로 쓴 값 표시(쓴 적 없으면 `—`). 출력 되읽기(DO_ReadLine)는
  공식 헤더로 검증되지 않아 쓰지 않았다([[project_sequence_io_board]] — 공식 샘플·헤더만 신뢰).
- ADLink 출력 쓰기 실패는 예외 → 편집기는 "[테스트 출력 실패] … DO_WriteLine 실패 (에러 n)",
  **AUTO RUN 은 해당 Output Action 노드에서 시퀀스 오류**(로그 + 카메라 상태 Error). 결과 매핑 쓰기 경로는
  종전대로 삼킨다(변경 없음). Advantech 경로는 이번 범위 밖(여전히 무음).

회귀 테스트 5건(`SequenceEditorBoardTestIoTests`) — 보드 ON/OFF 쓰기(PLC 없이) · 보드 미연결 시 PLC 로 새지 않음 ·
쓰기 실패 표시 · 보드 입력 읽기.

### AUTO RUN 점검에서 함께 드러난 결함 — 화면의 선과 실행 경로 불일치

같은 실증 파일(`Process Sequence.seq.json`)에서 **Wait Trigger → Inspection 선은 화면에 있는데
Wait Trigger 의 `nextNodeId` 가 비어** 있었다. 엔진은 참조만 따라가므로 **AUTO RUN 은 트리거마다 검사 없이
시퀀스를 끝내고 처음으로 돌아갔다** — 오류도 로그도 없어 "트리거는 받는데 OK/NG 가 안 나온다" 로만 보였다.

경로: 편집기가 한 노드에서 Next 선을 여러 번 그리게 허용했고(참조는 마지막 선만), 그 선을 지우면
참조가 비어 앞의 선만 화면에 남았다.

- **편집기**: 새 Next(·Repeat) 선이 기존 선을 **대체**한다("기존 연결을 대체했습니다").
- **불러오기·운전 시작 시 보정** (`SequenceLinkReconciler`, VMS.PLC 공용): 참조가 비었거나 그려지지 않은 곳을
  가리키는데 같은 라벨의 선이 정확히 하나면 **보이는 선으로 참조를 채운다**. 참조를 지우지는 않는다(기본 시퀀스의
  Repeat → End 처럼 선 없는 참조 보존). 선이 여럿이면 고르지 않고 알린다. Start 에서 닿는데 다음 노드가 없는
  곳(End 제외)도 알린다.
  - 편집기: 상태줄에 "연결 N건을 화면의 선과 맞춤(저장하면 파일에 반영)" / 문제 요약.
  - AUTO RUN: 시작 시 로그 `시퀀스 연결 보정 — …`(경고) · `시퀀스 연결 문제 — …`(오류). 운전은 계속.

회귀 테스트: `SequenceLinkReconcilerTests` 5건(실증 파일 모양이 보정 전 검사 0회 → 보정 후 1회 · 선 2개는 보고만 ·
Branch False 채움 · 막다른 노드 보고 · 기본 시퀀스 무변경) + `SequenceEditorLinkTests` 2건(선 대체 · 불러오기 보정).

### 현장 확인 (실증 PC)

1. 편집기 모니터 패널에서 장치 연결 → Result OK ON 노드 선택 → [▶ 테스트 출력] → **DO0 실측 ON**
2. 속성에서 ON 체크 해제 → [▶ 테스트 출력] → **DO0 실측 OFF** (체크만 바꾸면 쓰지 않는다 — 버튼을 다시 눌러야 함)
3. 상태줄에 "[테스트 출력 실패] … DO_WriteLine 실패" 가 나오면 에러 코드를 기록
4. VMS AUTO RUN 시작 → 시스템 로그에 `시퀀스 연결 보정` / `시퀀스 연결 문제` 가 없는지(있으면 내용 기록) →
   트리거 1회 = 검사 1회 + OK 면 DO0, NG 면 DO1 실측

### 매뉴얼 반영

§5 Output Action 행 서술은 그대로 맞다. 모니터 패널 설명에 "보드 출력 채널은 되읽을 수 없어 편집기가
마지막으로 쓴 값을 표시" 한 줄 추가를 검토. 체크박스는 설정값이고 [▶ 테스트 출력] 을 눌러야 기록된다는 점도 함께.

---

## 38. WO 완료 시 자동 운전을 사이클 경계에서 정지 (v1.42.2) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-23 |
| 대상 | 본편 §4 AUTO RUN · 작업지시 완료 흐름 (서술 보강 검토) |
| 변경 종류 | 결함 수정 |

### 무엇이 문제였나 (사내 기록)

실증 PC 보고: "WO 마지막 작업에서 판정 전에 완료 다이얼로그가 뜨고, 그 제품은 무조건 NG, 화면에 이미지도 안 올라온다".

WO 완료는 N번째 사이클의 **판정 업로드 응답**으로 온다(Web `IsPlannedQuantityReached`). 업로드는 운전과 비동기라
응답이 도착할 때 엔진은 이미 다음 트리거를 기다리거나 다음 제품을 처리 중이다. 종전에는 그 순간 운전을 **즉시 취소**했다.

- 트리거 대기 중이었다면: 정지 후 들어온 제품은 아무도 응답하지 않아 촬영·판정·출력 없음 → 설비 NG/타임아웃.
- 다음 제품 검사 도중이었다면: 검사는 끝나도 Branch·OK 출력이 취소 → 설비 NG, 사이클 업로드·로컬 이력도 없음.

또한 완료 처리기가 업로드 응답 스레드에서 **동기 Invoke 로 모달 다이얼로그**를 띄워, 업로드 작업이 다이얼로그가 닫힐 때까지 묶였다.

### 수정

- `SequenceEngine.RequestStopAtCycleBoundary()` — 사이클 밖(트리거 대기)이면 대기를 끊고 바로 종료, 사이클 진행 중
  (트리거 충족 또는 검사 시작 이후)이면 판정·출력·Repeat(사이클 집계)까지 수행한 뒤 종료. 보드 대기(취소를 삼킴)·
  PLC 대기(예외) 두 경로 모두 정상 종료.
- `AutoProcessService.StopAfterCycleAsync(timeout)` — 경계 정지 요청 → 운전 루프 종료 대기 → 30초 초과 시 즉시 정지로 전환 →
  일반 정리. 정지 시 **대기 중인 사이클 업로드를 먼저 기다린 뒤**(최대 10초) 사이클 버퍼를 비운다. 수동·자동 정지가 겹쳐도 정리는 한 번.
- WO 완료 처리: 사이클 경계 정지 사용 + 다이얼로그는 비동기로 띄움. **수동 [정지] 는 종전대로 즉시.**
- 로그: `진행 중인 사이클을 마친 뒤 자동 운전을 정지합니다.` → `사이클 경계에서 자동 운전을 정지했습니다.`

회귀 테스트 3건(`SequenceEngineCycleBoundaryStopTests`) — 보드 트리거 대기 중 즉시 정지·검사 없음 / PLC 트리거 대기 중
예외 없이 정지 / 검사 도중 요청 시 OK 출력·사이클 집계 1건 후 정지(다음 트리거 안 받음).

### 남는 것 (VMS 만으로는 못 막음)

정지가 트리거 대기 중에 일어나면 그 뒤 설비가 투입한 제품(계획 초과분)은 검사되지 않는다 — 설비에 "WO 완료" 신호를
주어 투입을 멈추게 하는 연동이 필요(별건 검토).

### 매뉴얼 반영

§4 AUTO RUN 의 작업지시 완료 설명에 "진행 중인 제품까지 판정한 뒤 자동 정지" 한 줄.

---

## 39. 현장 3D 촬영본 검증 — Registration 발산 · 측정 실패 화소 · PlaneFit 합성 중단 (v1.42.3) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-23 |
| 대상 | 본편 §6 3D 도구(Registration · PlaneFit · 3D Geometry) 설명 · §12 문제 조치 (서술 보강 검토) |
| 변경 종류 | 결함 수정 3건 |

### 검증 (사내 기록)

현장 Mech-Mind 촬영본 `.vpc` 10장(2048×1536 격자, v1.42.0 이전 촬영 → X/Y 화소·Z mm)으로 3D 도구 7종을
앱과 같은 `VisionService.ExecuteAll` 경로로 실행하고, VMS 를 거치지 않은 독립 계산값과 대조했다.
장면: 카메라 ≈1.89m, 휜 패널(선형 평면 잔차 5~8mm) 위 금속 프레임 1개, 매 장 위치·각도만 다름.
독립 기준값: 프레임 윗면 높이 86~92mm.

하네스 `VMS.VisionSetup.Tests/Field3DToolValidationDiagnosticTests.cs`(CI 제외).

| 도구 | 결과(수정 후) |
|---|---|
| Filter(voxel 4) | 314만 → 42만점, 0.2초 |
| HeightSlicer → MaskCrop(격자) | 프레임 윗면 밴드만 추출 |
| Cluster | 기본 Tolerance 5 는 금속 점 누락으로 프레임 2~4조각, 30 에서 대부분 1개 |
| PlaneFit | 패널 법선 10장 일정 |
| 3D Geometry 점-평면 | **85.3~92.2mm** (기준값 일치) |
| Registration | 온전한 프레임끼리 회전각 일치(−25.0/−8.7/−31.0° vs 기준 −25.3/−8.7/−31.2°), 부분 프레임은 실패, Coarse(PCA)는 평평한 부품을 뒤집음 |

### 결함과 수정

1. **Registration(ICP) 발산** — `TransformUtils.ICP` 가 행벡터 규약에 열벡터 회전(V·Uᵀ)을 써 회전 방향이 반대였고,
   특이값을 정렬하지 않아 반사 보정이 엉뚱한 축을 뒤집었다. 평면에 가까운 부품은 **순수 평행이동 10px 도 풀지 못했다**
   (기존 테스트는 입체 큐브의 평행이동만 확인). → `SolveRigidTransform`(Kabsch, OpenCV SVD, double).
   ⚠ **Registration 을 쓰던 레시피는 결과가 달라진다 — 새 값이 맞다.**
2. **측정 실패 화소(Z=0)가 3D 점으로 사용** — 격자 점군의 Height Map 이 측정 실패 화소를 `(x, y, 0)` 점으로 넣어
   PlaneFit 평면도 ≈1,900mm, 3D Geometry 수동 점(기본 0,0) = 카메라 거리(1,825mm)를 **성공으로** 냈다.
   → 측정 실패 화소는 "점 없음". 3D Geometry 는 점이 없으면 실패 + 안내("수동 점이 켜져 있어 연결한 점이 쓰이지 않았습니다" 등).
3. **PlaneFit + 다른 도구 오버레이 → Run 전체 중단** — PlaneFit 의 반투명(4채널) 오버레이를 합성하다 예외.
   VisionSetup·VMS 메인에 중복돼 있던 합성 코드를 `OverlayComposer` 로 통합하고 반투명 합성으로 처리.

회귀 테스트 8건(`Field3DDefectRegressionTests`) — 평면 부품 ICP 3건 · 측정 실패 화소 3건 · 오버레이 합성 2건.

### 남은 제안 (사용자 결정)

- Registration 이 신뢰도(Confidence)가 낮아도 성공으로 보고 — 판정 임계 파라미터
- 3D Geometry 의 "수동 점 사용" 기본값이 켜짐이라 연결한 클러스터가 무시됨
- PlaneFit 평면도 = ROI 전체 max−min — GS 기대값은 대상 면만 든 ROI 로
- v1.42.0+ 촬영본(내부 파라미터 有)에서 3D Geometry 가 mm(클러스터 중심)와 화소(평면 좌표)를 섞을 가능성 — 새 촬영본으로 확인

### 매뉴얼 반영

§6 Registration: 위에서 내려다보는 평평한 부품은 거친 정렬(Coarse) 끄기 권장 · 실데이터 Tolerance 는 mm 수준(예: 2).
§6 3D Geometry: 클러스터 중심을 쓰려면 "수동 점 사용" 끄기. §12: "Registration 결과가 엉뚱하다"·"평면도가 비정상적으로 크다" 조치.

---

## 40. VisionSetup 저장 점군의 내부 파라미터 누락 · mm 환산 시 3D Geometry 높이 오류 (v1.42.4) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-23 |
| 대상 | 본편 §5 VisionSetup 3D 저장 · §6 PointCloud Cluster(치수 환산) · 3D Geometry (서술 변경 없음 검토) |
| 변경 종류 | 결함 수정 2건 |

### 무엇이 문제였나 (사내 기록)

v1.42.2 로 촬영한 현장 점군을 받아 보니 **내부 파라미터가 없었다**(파일 47,185,954B = 꼬리 없음).
같은 카메라로 **VMS 에서 저장**하자 들어 있었다(47,185,994B, fx=fy=1795.89, cx 943.71, cy 766.75).

1. **VMS → VisionSetup 공유 프레임(IPC)이 내부 파라미터를 싣지 않았다** — VisionSetup 은 카메라를 VMS 에서
   넘겨받으므로("Grab from VMS"), VisionSetup 에서 저장한 `.vpc` 에는 항상 빠졌다. v1.42.0 기능은 직접 Grab 경로만 확인했었다.
   → `FlagHasIntrinsics(0x04)` + 색상 뒤 32B(double×4). 헤더가 꽉 차 바디 끝에 두었고, 구버전 Reader 는 모르는 플래그·꼬리를
   무시하므로 프로토콜 Version 은 올리지 않았다.
2. **Cluster 치수 환산을 AutoFromCamera 로 켜면 3D Geometry 점-평면 거리가 틀렸다** — 클러스터 중심은 실제 mm
   (47.7, −186.5)인데 PlaneFit 평면은 점군 원좌표(X/Y 화소)라 섞였다. 현장 파일에서 프레임 높이 **55.1mm(정답 90.0mm)**.
   → 점-평면은 클러스터 중심의 원좌표(`SourceGeometry3D.RawPoint`)를 쓴다. 두 클러스터 간 거리는 종전대로 mm.

회귀 테스트: `SharedFrameWriterTests.WriteFrame_RoundTripsPointCloudIntrinsics`(있음/없음 왕복) ·
`Field3DDefectRegressionTests.Geometry3D_PointToPlane_UsesClusterRawCenter_NotMmCenter`(현장 값 → 90mm).

### 현장 검증 (두 번째 촬영)

프레임 높이 89.97mm(Manual·AutoFromCamera 동일, 독립 기준 p50 86.7) · AutoFromCamera 치수 377×250mm(mm/px 1.004,
**캘리퍼 실측 대조 대기**) · 이전 촬영 회차 기준 정합 rotZ −6.9°(기대 −7.2°).

### 매뉴얼 반영

본문 서술 변경 없음(VisionSetup 저장본에도 내부 파라미터가 실린다는 것은 §36 서술과 이제 일치). §12 에 "저장한 점군에서
치수가 mm 로 안 나온다 → v1.42.4 이상에서 다시 촬영·저장" 한 줄 검토.

---

## 41. 도구 하나씩 실행(Run Selected) 시 3D 레시피에서 VisionSetup 멈춤 (v1.42.5) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-28 |
| 대상 | 본편 §6 도구 실행(선택 실행) · §12 트러블슈팅 (서술 변경 없음 검토) |
| 변경 종류 | 결함 수정 1건 |

### 무엇이 문제였나 (사내 기록)

재촬영 점군(`D:\3D Image-1`, 8장)으로 만든 예제 레시피를 VisionSetup 에 Import 하고, 스텝 1-2 의 도구를 하나씩
선택 실행하자 **Frame Cluster 에서 화면이 멈췄다**. 스레드 스택: UI 스레드가 `RunSelectedTool → PointCloudClusterTool →
EuclideanClustering` 에서 CPU 한 코어를 계속 사용(교착 아님).

선택 실행(`VisionService.ExecuteTool`)은 연결된 앞 도구를 먼저 자동 실행하는데, Run All(`ExecuteAll`)과 규칙이 두 곳 달랐다.

1. **앞 도구로 도는 Height Slicer 가 높이(mm) 깊이맵이 아니라 화면용 8bit Height Map(값 0~255)을 받았다** —
   1780~1825mm 로 자르면 마스크가 비어 Mask Crop 이 "coverage 0%" 로 실패하고 점군은 원본 그대로(3,145,728점).
2. **Result 연결의 앞 도구가 실패해도 대상 도구를 건너뛰지 않았다** — Cluster 가 원본 전체를 Tolerance 70 으로
   군집화(격자 한 칸에 수천 점)하느라 끝나지 않았다.

Run All 은 둘 다 처리하므로 헤드리스 Run All 시험에서는 드러나지 않았다.

→ 앞 도구에도 Height Slicer 깊이맵 입력 · Result 연결 건너뛰기(`TrySkipByResultConnection`, Run All 과 같은 판정 함수) ·
소스 주입(`InjectSources`)을 적용. 대상 도구도 같은 건너뛰기 판정을 거친다.

회귀 테스트: `VisionServiceRunSelected3DTests` 2건(앞 Slicer 가 깊이맵을 받아 Crop 이 32점으로 좁힌다 ·
Crop 실패 시 Cluster 를 건너뛰고 Run All 과 같은 메시지) — 수정 전 코드에서 2건 모두 실패 확인.

### 현장 데이터 확인

골든 102949 로 스텝 1-1·1-2 의 모든 도구를 하나씩 실행 — 값이 Run All 과 같다(높이 91.23mm · Crop 32,947점 →
Cluster 32,565점 → Downsample 5,191점 → Registration Confidence 100% · Deviation OK). 사용자 화면 시험 통과.

### 매뉴얼 반영

본문 서술 변경 없음. §12 에 "도구를 하나씩 실행하면 '연결된 도구의 결과가 실패하여 건너뜀' 이 나온다 → 앞 도구의
설정(예: Height Slicer 범위)을 먼저 확인" 한 줄 검토.

---

## 42. 도구 워크스페이스 확대/축소 · 예제 템플릿 층 배치 (v1.42.6) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-28 |
| 대상 | 본편 §5 VisionSetup 도구 워크스페이스 · 예제 템플릿 (그림 재캡처 검토) |
| 변경 종류 | 기능 추가(화면 조작) · 배치 개선 |

### 무엇이 문제였나 (사내 기록)

도구 워크스페이스는 폭 700px 로 고정된 칸이고 스크롤·확대가 없어, 좌표가 칸을 넘은 도구와 연결선은 잘려 보이지 않았다.
예제 템플릿은 도구를 한 줄로(x = 30 + 190×순번) 늘어놓아 **4번째 도구부터 오른쪽이 잘렸다**(도구 4~5개인 템플릿 5종).
템플릿을 여러 번 넣으면 아래로 한 줄씩 쌓여 세로로도 넘쳤다. 사용자 요청(2026-09-28).

### 바뀐 것

- **확대/축소·이동** (`Controls/ZoomPanHost`): 휠 = 마우스 위치 기준 확대/축소(30%~200%) · 빈 곳 왼쪽 드래그 또는 휠 버튼 드래그 = 이동 ·
  오른쪽 아래 도구 모음 [−] 배율 [+] [전체 보기] [100%] · 머리글 안내 "휠: 확대/축소 · 빈 곳 드래그: 이동".
  배율은 화면 표시에만 걸리고 도구 좌표(레시피에 저장되는 X/Y)는 바뀌지 않는다.
- **자동 맞춤**: 스텝을 열거나 템플릿을 만든 직후, 100% 로 다 보이면 그대로 두고 넘칠 때만 축소해 모두 보이게 한다.
  [전체 보기] 도 100% 를 넘겨 키우지는 않는다.
- **템플릿 층 배치** (`RecipeTemplateCatalog.ComputeInsertPositions`): 연결 방향을 따라 위→아래 층(앞 도구에서 몇 단계째인가),
  같은 층은 옆으로 나란히 한 줄 3개까지. 앞 도구가 없는 도구는 첫 연결 대상 바로 위층에 두어 선이 다른 상자를 가로지르지 않게 했다.

테스트: `ZoomPanHostTests` 4건(맞춤·100% 초과 확대 없음·휠 기준점 고정·배율 범위) · `RecipeTemplateCatalogTests` +4건
(외줄 체인 한 열 · 한 층 5개 → 3+2 줄바꿈 · 순환 연결 종료 · **예제 템플릿 전수 — 폭 안·겹침 없음·연결이 위→아래**).
실제 앱 캡처: 하이브리드 얼라인(도구 5개) 층 배치 확인, 종전 한 줄 배치 스텝(x=790 까지)은 열자마자 72% 로 자동 축소되어 5개 모두 보임.

### 매뉴얼 반영

§5 도구 워크스페이스 설명에 확대/축소·이동 조작과 [전체 보기]/[100%] 추가. 예제 템플릿 그림은 새 배치로 재캡처 검토.

---

## 43. 3D 도구 판정 · VMS 본체 3D 검사 · PointCloud Line Fit (v1.42.7) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-28 |
| 대상 | 본편 §5 VisionSetup 3D · §6 3D 도구(판정 항목 · Line Fit 절 신설) · §4 AUTO RUN(3D 카메라) · 부록 파라미터 표 |
| 변경 종류 | 기능 추가 3건 (버전은 사용자 결정으로 1.42.x 유지 — 3D 검증 완료 전) |

### 무엇이 문제였나 (사내 기록)

현장 3D 촬영본으로 3D 도구 활용 가이드(`docs/3d_tools_job_guide.md`)를 쓰다 확인한 제약 3가지.

1. **3D 도구는 값만 내고 OK/NG 를 못 냈다** — 공차 판정이 있는 3D 도구는 PointCloud Deviation 하나. 높이·각도·개수·치수는
   PLC 로 보내 판정해야 했고, **Registration 은 정합이 틀려도(현장 Confidence 0.13) OK** 로 끝났다.
2. **VMS 본체 검사(수동 검사·AUTO RUN)는 3D 레시피를 돌리지 못했다** — 카메라 2D 영상만 넘겨 Height Slicer
   "CV_8UC3 미지원" · Mask Crop "No point cloud" · Plane Fit "HeightMapMetadata 필요" 로 전 도구 NG. 3D 레시피는 VisionSetup 전용.
3. **3D Geometry 의 점-직선 거리를 쓸 수 없었다** — 연산은 있었지만 직선을 내는 도구가 없었다.

### 바뀐 것

1. **판정** (2D Geometry 와 같은 규약 — Enable Judgment + 기준값 ± 공차, 결과 키 JudgmentValue/Low/High/Pass, 기본 꺼짐)
   - 3D Geometry: 거리 연산 Distance3D(mm) / 평면-평면 각도 AngleDeg(°)
   - Plane Fit: 평탄도 ≤ Max Flatness
   - PointCloud Cluster: 개수(Equal/≥/≤/Range) + 치수(보고되는 모든 덩어리의 Length·Width ± 공차). 개수 판정을 켜면 0개도 판정
   - PointCloud Registration: Confidence ≥ Min Confidence (예제 템플릿 pc-deviation · 3d-registration-align 은 0.3 프리셋)
   - 판정만 NG 인 소스(평탄도·치수)는 3D Geometry 가 기하 데이터로 계속 쓴다
   - Cluster Tolerance 슬라이더 최대 50 → 100 (도구 허용 범위와 일치)
2. **본체 3D 검사** — 3D 도구가 있는 스텝이면 촬영 점군을 검사 엔진에 넘기고, 스텝마다 복제본으로 점군·깊이맵(레시피 Height Slicing 범위)·
   높이맵 메타데이터를 세운다(VisionSetup 이 점군을 열 때와 같은 것). 연결 입력 없는 Height Slicer 는 mm 깊이맵. 스텝 후 해제.
   기본 입력 영상은 카메라 2D 영상 그대로.
3. **PointCloud Line Fit** (3D Measurement) — RANSAC 직선 → 인라이어 PCA. 직선 점·방향, 길이·끝점, AngleXY·Elevation,
   직진도 Straightness(인라이어 거리 P99 — 튄 점 한두 개가 정하지 않게), MaxDeviation·RMS. 직진도 판정.
   Distance Threshold ≤ Max Straightness 면 휜 부분이 빠져 직진도가 작게 나오므로 결과 메시지에 경고.
   3D Geometry 점-직선 거리의 점은 클러스터 원좌표(점-평면과 같은 규칙).

### 검증

- 테스트 +34: `ThreeDJudgmentTests` 22 · `InspectionService3DTests` 4 · `PointCloudLineFitToolTests` 8
- 현장 8장(`D:\3D Image-1`): 판정 켠 예제 레시피(높이 90±5mm · 치수 376×252±6mm · Confidence ≥ 0.3) — 7장 OK,
  57° 돌아간 103138 만 Registration 판정 NG(Confidence 0.168, 종전에는 OK 로 표시됐다)
- **본체 엔진 결과가 VisionSetup 과 소수점까지 같다**(높이 89.32~93.75mm · 치수 · 회전 · Confidence · 편차), 103138 은 Deviation 건너뜀
- Line Fit 현장: 골든 프레임 한쪽 — 방향 2.1~4.3°(독립 3.9°) · 길이 363~367(독립 375). 윗면이 폭 95mm 띠라 인라이어 비율 4~37% —
  가는 봉·모서리에 적합
- ⏳ 현장 확인: 실제 3D 카메라로 AUTO RUN 1사이클 · 카메라 2D 영상 해상도 = 깊이 격자(2048×1536) 여부
  (다르면 2D 영상에 직접 그린 ROI 가 3D 좌표와 어긋난다 — VisionSetup 도 같은 조건)

### 매뉴얼 반영

§6 3D 도구 각 절에 Judgment 항목 추가, PointCloud Line Fit 절 신설(파라미터 표는 `extract_tool_params.py` 재실행).
§4 AUTO RUN 에 "3D 카메라 스텝도 검사된다" 한 줄. §12 에서 "3D 레시피는 VisionSetup 에서만" 류 서술이 있으면 삭제.

---

## 44. Shape Match 회전 탐색 결함 2건 (v1.42.8 예정) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-28 |
| 대상 | 본편 §6 Shape Match 절(요령 한 줄) · 도구 도움말(Usage) |
| 변경 종류 | 결함 수정 2건 |

### 무엇이 문제였나 (사내 기록)

GS 시험자료(룰베이스, 패턴 매칭)를 실측 피팅 이미지로 만들다가 발견. Feature Match 는 8장 모두 기대대로였는데
Shape Match 는 **33° 회전 · 비스듬한 2개(13.5°/−125°)를 못 찾았다.**

1. **회전 템플릿의 빈 모서리를 검은색(0)으로 채웠다** (`RotateAround`, `BorderTypes.Constant, 0`) — 흰 종이 배경에서는
   모서리 전체가 불일치가 되어 올바른 각도의 점수가 0.5 아래로 떨어지고, 엉뚱한 종이 무늬가 0.5~0.66 으로 앞섰다.
   회전 캔버스가 없는 0°·180° 만 찾혔다.
2. **각도 간격 2° 에서 학습 이미지조차 점수 0.90 · 배율 1.05** — 거친 탐색 격자가 −180° 부터 (간격×4 = 8°)씩이라
   0° 가 빠졌고(−4°, 4°), 정밀 탐색이 후보의 **좌상단**을 기준으로 ±4px 만 봐서 배율이 바뀌면 템플릿 크기 변화만큼
   (약 11px) 어긋난 자리를 벗어나지 못했다. 기본값 5° 는 거친 격자 20° 가 0° 를 지나 드러나지 않았다.

→ ① 빈 모서리를 **템플릿 테두리 화소의 중앙값(배경 밝기)** 으로 채움. ② 각도 격자를 **0° 기준**(k × 간격, 180 이
배수가 아니면 +180 추가)으로, 정밀 탐색은 후보 **중심**에 각 (각도, 배율) 템플릿을 맞춰 ±(피라미드 배수×2+2)px 탐색,
±180° 를 넘는 각도는 반대편으로 감는다. 판정 규칙·결과 키·각도 부호 규약은 그대로.

회귀 테스트: `ShapeMatchRotationTests` 11건 — 밝은 배경 합성 T 부품 33°/−70°/125° 회전 · 서로 다른 각도 2개 ·
각도 간격 2/5/7° 학습 이미지 자기 매칭(점수 > 0.99, 0°, 배율 1.0) · 각도 격자 · 테두리 중앙값.
모서리를 검은색으로 되돌리면 회전 4건이 실패함을 확인.

### 현장 데이터 확인 (`D:\GS_TestData\PatternMatch`, 실측 2448×2048)

| 이미지 | 수정 전 | 수정 후 |
|---|---|---|
| 학습 이미지 (간격 2°) | 0.904 · 0° · 배율 1.05 | 1.000 · 0° · 배율 1.00 (간격 5°) |
| 33° 회전 | 미검출 | 0.967 · −35° |
| 180° 회전 | 0.941 | 0.959 |
| 비스듬한 2개 | 미검출 | 2개 0.955 / 0.954 · 125° / −15° |
| 흰 피팅으로 가림 | NG | 0.712 (합격선 0.8 이면 NG) |
| 대상 없음 | NG | NG |

각도 부호는 Feature Match 와 반대(Shape Match = 템플릿을 돌린 각도, OpenCV 규약) — 종전과 같다.

### 매뉴얼 반영

§6 Shape Match 절 요령에 "Training Region 은 대상 둘레에 배경이 조금 들어가게 그린다" 한 줄.
본문의 "회전 범위는 ±180° 고정" 서술은 이제 실제와 맞으므로 그대로.

---

## 45. Feature Match 배율 탐색 결함 (v1.42.8 예정) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-28 |
| 대상 | 본편 §6 Feature Match 절 (서술 변경 없음 검토) |
| 변경 종류 | 결함 수정 1건 |

### 무엇이 문제였나 (사내 기록)

§44 와 같은 GS 시험자료 작업에서 발견. 학습 이미지를 학습 중심 기준으로 0.90~1.10 배(0.01 간격) 확대·축소해
찾게 하자(배율 범위 0.9~1.1, 간격 0.01), **1.04 배는 90° 돌아간 엉뚱한 자리(점수 0.61), 1.08~1.10 배는 점수 0.5 안팎으로
위치가 12px 어긋났다.** 배율 간격 0.05 · 피라미드 1~3 단계 어느 조합에서도 여러 배율이 같은 식으로 무너졌다.

원인: 후보 위치를 정하는 투표를 배율 범위의 **중심(1.0) 하나로만** 했다(범위가 ±0.15 를 넘을 때만 나눔). 실물 배율이
Δs 다르면 중심에서 r 떨어진 에지의 표가 Δs·r 만큼 밀리고, 에지가 몰린 쪽(T 자의 위 막대)으로 쏠려 **피크 자체가
중심에서 벗어난다**(1.08 배에서 약 12px). 정련은 후보 둘레 ±8px 만 보므로 진짜 위치에 닿지 못했다.

→ ① **투표 배율 격자** — 모델 반경(코스 px)으로 간격을 정해, 가장 가까운 격자 배율에서도 밀림이 투표 빈 하나
(2 코스 px) 안에 들도록 Min~Max 를 고르게 나눠 투표(최대 9개, 455×349 템플릿·0.9~1.1 이면 5개). 후보는 합친다.
② **정련 창 이동** — 정련 최고점이 창 가장자리에 걸리면 그 자리로 창을 옮겨 다시 정련(최대 3회, 점수가 오를 때만).
판정 규칙·결과 키·설정 항목은 그대로.

회귀 테스트: `FeatureMatchScaleTests` — 밝은 배경 합성 T 부품 0.90/0.94/1.04/1.06/1.08/1.10 배(점수 > 0.9, 배율 ±0.01,
중심 ±2px) · 투표 배율 격자 간격·개수.

### 현장 데이터 확인 (실측 피팅 2448×2048, 배율 0.90~1.10 · 21단계)

| | 수정 전 | 수정 후 |
|---|---|---|
| 점수 0.9 미만인 배율 (21단계 중) | 피라미드 3: 5개 (0.90 · 1.04 · 1.08 · 1.09 · 1.10) / 피라미드 2: 9개 / 피라미드 1: 15개 | 없음 (전 구간 0.974~0.995) |
| 배율 추정 오차 | 최대 0.14 | ±0.002 |

### 매뉴얼 반영

본문 서술 변경 없음 — 배율 범위 안이면 찾는다는 기존 서술이 이제 실제와 맞다.

---

## 46. OCR 언어 데이터·PP-OCR 모델 동봉 + 인식 없음 메시지 (v1.42.9 예정) — **반영 대기**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-09-28 |
| 대상 | 본편 §6 OCR 절(한 줄 추가) · §10 트러블슈팅 검토 |
| 변경 종류 | 결함 수정 2건 (설치 구성 1 · 메시지 1) |

### 무엇이 문제였나 (사내 기록)

GS 룰베이스 시험자료(OCR) 준비 중 발견.

1. **설치본에서 OCR 이 동작하지 않았다.** v1.42.8 MSI 파일 1,306개 중 `tesseract50.dll` · `Tesseract.dll` 은 있으나
   언어 데이터(`tessdata\*.traineddata`)가 없었다 — 개발 PC 빌드 폴더에만 수동으로 넣어 두어 개발 중에는 드러나지 않았다.
   PP-OCR 엔진은 모델(`models\ppocr\` det · rec ONNX + 사전)을 **첫 실행 때 인터넷에서 받는** 구조였는데,
   시험·현장 PC 는 폐쇄망이고, 설치 폴더(Program Files)는 관리자 권한 없이 쓸 수 없어 인터넷이 있어도 실패한다.
   설정 화면의 언어 선택(영 · 한 · 일 · 중 · 영+한)과 실제로 쓸 수 있는 언어가 달랐다.
2. **글자를 하나도 못 읽으면 메시지가 "OCR 실패: Value cannot be null." 로 나왔다.** 판정(NG)은 맞았지만, 오버레이에
   빈 문자열을 그리다 예외가 나서 원래 메시지("문자를 인식하지 못했습니다." / "OCR FAIL: …")를 덮었다.

→ ① **설치본에 OCR 데이터 동봉** — tessdata_best 영 · 한 · 일 · 중(간체) 4종 + PP-OCRv4 det · rec · 사전.
용량(약 70MB) 때문에 저장소에는 넣지 않고, 빌드가 **고정 리비전 URL 에서 한 번 받아 SHA-256 을 검증**한 뒤
`tessdata\` · `models\ppocr\` 로 복사한다(`VMS.VisionSetup.csproj` `EnsureOcrData`, 캐시 `VMS.VisionSetup\OcrData\`).
Release 빌드는 받지 못하거나 해시가 다르면 **빌드 실패** — OCR 데이터 없는 설치본이 나올 수 없다.
CI(GitHub Actions)는 건너뛴다(발행 MSI 는 개발 PC 빌드). 오프라인 개발 PC 는 `-p:SkipOcrData=true`.
PP-OCR 런타임 다운로드는 개발용 대체 경로로 남기되 같은 리비전으로 고정.
② 인식 결과가 비면 오버레이에 `(no text)` 를 그려 예외 없이 판정 메시지를 그대로 둔다.

회귀 테스트: `OcrToolEmptyResultTests` — 빈 인식 결과 오버레이 예외 없음(수정을 되돌리면 ArgumentNullException 으로 실패
확인, 엔진 불필요라 CI 에서도 돈다) · 동봉 tessdata 기본 경로 인식 · 동봉 PP-OCR 모델로 **네트워크 차단 상태** 인식.
빌드 타깃: 손상 캐시 → 삭제 후 재다운로드 · Release + 다운로드 실패 → 빌드 실패 · CI/SkipOcrData → 건너뜀 확인.

### 매뉴얼 반영

§6 OCR 절 첫 단락에 한 줄: "언어 데이터(영어 · 한국어 · 일본어 · 중국어 간체)와 PP-OCR 모델은 설치본에 들어 있어
인터넷 연결 없이 동작합니다." 인식 없음 메시지는 본문에 서술이 없어 변경 없음.

---

## 47. Blob 형상 필터(원형도 · 볼록도) 설정 화면 노출 + 판정 도움말 정정 (v1.42.10 예정) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-12 |
| 대상 | 본편 §6.5 Blob (파라미터 표 · 판정 · 요령 · 패널 그림 `13_Blob.png`) · 부록 B 파라미터 표 |
| 변경 종류 | 설정 화면 누락 1건 · 도움말 정정 2건 · 매뉴얼 오기 정정 |

### 무엇이 문제였나 (사내 기록)

GS 룰베이스 시험자료(Blob, 인쇄 타겟 BL01~05 실촬영) 레시피를 사용자가 VisionSetup 에서 열어 보다가
"Hole 판정은 어떻게 하는 거냐 — 설정 파라미터에 해당 내용이 없다" 고 지적.

1. **`MinCircularity` · `MaxCircularity` · `MinConvexity` 가 필터에 적용되는데 설정 화면에 칸이 없었다.**
   도구 속성 · ToolSerializer · Settings VM 래퍼 · HelpContent 도움말까지 있었고 `BlobToolSettings.xaml` 만 빠져 있었다.
   레시피 JSON 에 저장된 값(시험자료 0.8)이 판정을 좌우하는데 화면에서 보지도 고치지도 못했다 —
   BL05(60° 결손 원, 원형도 0.55)가 NG 인 근거가 이 필터다(필터 0 이면 6개 · 총면적 47,065 px² 로 OK).
   Expert Mode 토글도 Blob 에는 아무것도 더 보여 주지 않는다(Blob XAML 에 Expert 칸 없음).
2. **도움말 2건이 실제 동작과 달랐다.** Enable Judgment — "끄면 블롭 1개 이상이면 항상 Success" 라 했지만
   코드는 `EnableJudgment || UseAreaJudgment || UseCountJudgment` 중 하나만 켜져도 판정한다.
   Use Area Judgment — "첫 번째 블롭의 면적" 이라 했지만 코드는 전체 블롭 총면적(0개면 0)으로 판정한다.
3. **매뉴얼 §6.5 가 화면에 없는 항목을 적고 있었다** — "(Expert) Circularity · Perimeter · AspectRatio · Convexity 필터,
   SortBy · MaxBlobCount". 전문가 모드 칸은 없고, Perimeter · AspectRatio 는 필터에 적용조차 안 된다.
   판정 문단도 2번과 같은 오해("Enable Judgment 를 켜면 면적 AND 개수").

→ `BlobToolSettings.xaml` 에 **Shape Filter** 칸(Area Filter 다음, 기본 펼침): Min Circularity · Max Circularity · Min Convexity.
도움말 2건 정정. 회귀 테스트 `BlobToolShapeFilterTests` — 결손 원 제외(원형도 · 볼록도) · VM 왕복 · 직렬화 왕복 ·
XAML 노출(바인딩 + ParameterName) 3종. Perimeter · AspectRatio 필터 미적용은 그대로(화면에 없으므로 사용자 영향 없음).

### 매뉴얼 반영 (완료)

- §6.5 파라미터 표: Min Area 다음에 "Min Circularity / Max Circularity (0 / 1)" · "Min Convexity (0)" 행 추가,
  "(Expert) …" 행 삭제, Enable Judgment 설명을 실제 동작으로.
- §6.5 판정: "Use Area Judgment · Use Count Judgment 중 켠 판정이 모두 통과해야 OK. 둘 다 끄면 1개 이상 OK · 0개 NG.
  형상 필터로 빠진 덩어리는 개수 · 면적에 들어가지 않는다."
- §6.5 요령 한 줄: 정상품 Circularity 를 보고 조금 낮게 Min Circularity 를 잡으면 이 빠진 불량이 개수 판정으로 걸러진다(예: 0.83~0.88 → 0.8).
- 패널 그림 `13_Blob.png` 재캡처(`--capture-toolpanels`, 571×3096 → 3단 분할).
- 부록 B: `extract_tool_params.py` 전체 재추출 — Blob 3칸 외에 v1.42.3~1.42.7 에서 생긴 Line Fit Search Axis · Edge Selection,
  3D 도구 Judgment 칸, PointCloud Line Fit 절도 표에 들어갔다(본문 서술은 §39~§46 그대로 대기).
  `gen_appendix.py` 설명 사전에 새 칸 16개 설명 추가, 하드코딩된 대상 SW 표기를 현재 본문과 같은 1.42.0 으로(생성기가 1.39.2 로 되돌리던 것).
- docx/PDF 재생성 — 198쪽 · 그림 154장 유지, Blob 절 84~85쪽 육안 확인.

---

## 48. 이상 탐지(Anomaly) 모델 출력 규약 검사 (v1.42.11 예정) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-13 |
| 대상 | 본편 §6 Anomaly 절 판정 문단 |
| 변경 종류 | 결함 수정 1건 (모델 규약 미검사 → 엉뚱한 모델의 그럴듯한 판정 · 미인식 출력의 합격) |

### 무엇이 문제였나 (사내 기록)

GS 딥러닝 시험자료(결함 허용성 ONNX 3종) 작성 중 발견. 분류 모양 모델(입력 [1,3,224,224] → 출력 logits[1,2])을
Detection · Segmentation · Anomaly · Classify 에 지정했더니, 검출·분할은 입력 크기 불일치 오류로 격리됐는데
**Anomaly 는 오류 없이 점수 1.50 · "이상 감지"(NG)** 를 냈다.

`AnomalyOnnxEngine.Detect` 가 ① 이름에 score/map 이 없어도 출력이 하나뿐이면 **모양을 보지 않고 첫 값을 점수로** 썼고,
② 점수·맵 어느 것도 알아보지 못하면 **점수 0 = 정상(OK)** 으로 남겼다 — 엉뚱한 모델을 지정하면 불량이 합격할 수 있는 방향.

→ 출력 규약을 명시적으로 검사: 점수 = 모양 [1] 또는 [1,1](이름에 map 이 아닌 것), 이상 맵 = [1,1,H,W].
맵만 있으면 맵 최댓값을 점수로(anomalib pred_score 정의와 같음). 둘 다 없으면
"이상 탐지 모델 규약이 아닙니다 — 출력 이름[모양]…" 예외 → 도구 결과 "Anomaly 오류: …" NG(다른 도구·다음 이미지는 계속).
회귀 테스트 `AnomalyModelContractTests` 5건(점수형 · 맵형 · 분류 모양 · 알 수 없는 출력 · 도구 수준 메시지),
스텁 ONNX 는 onnx.helper 로 만든 초소형 그래프를 base64 내장. 수정을 되돌리면 4건 실패 확인.

### 매뉴얼 반영 (완료)

§6 Anomaly 판정: "모델은 이상 점수([1] 또는 [1,1]) 또는 이상 맵([1,1,H,W])을 출력해야 하며, 이상 맵만 내는 모델은 맵의 최댓값을 점수로 씁니다.
둘 다 없는 모델(예: 분류 모델)을 지정하면 '이상 탐지 모델 규약이 아닙니다' 오류로 NG 입니다." docx/PDF 재생성(198쪽).

---

## 49. 이상 탐지 학습 스크립트(train_anomaly.py) — 두 경로 모두 VMS 가 읽는 ONNX 로 (v1.42.12 예정) — **반영 완료(별책)**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-13 |
| 대상 | 별책 AI 학습 도구 매뉴얼 사전 준비 표(Anomaly 행). 본편 변경 없음 — GS 범위 밖(AI 학습 도구) |
| 변경 종류 | 결함 수정 (학습 실패 · 산출 모델 VMS 비호환) |

### 무엇이 문제였나 (사내 기록)

v1.42.11(§48) 이후 MLOps 연계 확인 중 발견. 같은 스크립트가 MLOps 워커(`BODA.VMS.MLOps/scripts`)에도 쓰인다.

1. **anomalib 경로가 import 에서 실패** — `FastFlow`(1.x 이름은 `Fastflow`), NumPy 2 에서 imgaug import 실패(`np.sctypes`),
   모델 패키지 import 에 python-dotenv 필요. ImportError 라 조용히 간이 경로로 넘어갔다.
   import 를 넘겨도 anomalib 1.2 `Folder` 는 `name` 필수 · 마스크 없으면 task=classification 필요, Windows 에서 `latest` 심볼릭 링크
   (WinError 1314) · 결과 그림 저장 경로 길이(WinError 206), pandas 3 · matplotlib 3.10 비호환, `engine.export` 는 전처리를 모델에
   넣어 VMS 정규화와 이중이 되고 torchvision 0.21 에서 NotImplementedError.
2. **간이 경로는 학습 자체가 실패** — layer2(6,272차원) · layer3(12,544차원) 특징을 행으로 쌓아 결합 단계에서 차원 불일치.
   통과했더라도 ONNX 는 특징 추출부(`features`[1,D])뿐이고 메모리 뱅크는 별도 `.npy` 라 VMS 가 판정할 수 없었다.

→ anomalib 경로: 클래스 이름 · Folder 인자 · NumPy 2 호환 처리 · Windows 안전(링크 대신 폴더, 결과 그림 콜백 끔) · truststore ·
VMS 와 같은 전처리 변환 · **PatchCore 본체를 직접 ONNX 로**. 간이 경로: 패치 단위 PatchCore(layer2+layer3 동일 격자, 3×3 평균,
그리디 코어셋) — 메모리 뱅크를 ONNX 안에 상수로. 두 경로 모두 출력 `anomaly_map[1,1,S,S]` · `pred_score[1]`, 점수는 학습 때 정한
임계값이 0.5 가 되도록 정규화(AnomalyTool 기본 임계값), 메타 `model_format=anomaly`. `--backend auto|anomalib|simple` 추가.
검증: 실촬영 피팅 기반 소형 데이터(정상 30 · 불량 8)로 두 경로 학습 → VMS AnomalyTool 실행 — 간이 정상 ≤0.463 · 불량 ≥0.860,
anomalib 정상 ≤0.292 · 불량 0.499~0.742(경계 1장), 스크립트 점수와 제품 점수 일치.

### 매뉴얼 반영 (완료)

별책 사전 준비 표 Anomaly 행: `pip install "anomalib[core]>=1.1,<2" "pandas<3" "matplotlib<3.10" python-dotenv …` +
"두 방식 모두 VisionSetup 이상 탐지 도구가 그대로 읽는 ONNX 를 만듭니다".

---

## 50. PP-OCR 엔진 — 공백 문자 · 여러 줄 읽는 순서 (v1.42.13 예정) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-14 |
| 대상 | 본편 §6 OCR 절 (Char Whitelist 행 · 요령 한 줄) · 도움말 CharacterWhitelist |
| 변경 종류 | 결함 수정 2건 |

### 무엇이 문제였나 (사내 기록)

GS 딥러닝 시험자료 OCR(PP-OCR 엔진) 촬영본 10장을 제품으로 읽다 발견.

1. **공백이 사라졌다** — `LOT 261013-A01` → `LOT261013-A01`. PP-OCRv4 인식 모델은 use_space_char=True 로 학습돼 출력 클래스가
   [blank, 사전 6,623자, 공백] 인데, 엔진이 사전 파일 글자만 매핑하고 마지막 번호(공백)를 버렸다(`CtcGreedyDecode`).
   검출이 단어를 따로 잡은 경우에만 OCRTool 이 공백으로 이어 붙여 우연히 공백이 보였다.
   공백이 든 문자열을 정규식으로 검증하면(예: `^LOT \d{6}-A\d{2}$`) PP-OCR 엔진에서는 항상 NG 였다.
2. **두 줄 이상이면 아래 줄부터 나왔다** — 글자 영역을 윤곽선 검출 순서(대체로 아래→위) 그대로 인식.

→ ① 출력 클래스 수 = 사전 + 1 이면 마지막 번호를 공백으로. 화이트리스트를 지정했으면 그 목록에 공백이 있을 때만 허용.
② 인식 전에 읽는 순서로 정렬(`SortReadingOrder` — 위쪽 끝 기준 위→아래, 세로 차이가 두 영역 높이 중 작은 쪽의 절반 미만이면
같은 줄로 보고 왼→오른쪽; PaddleOCR sorted_boxes 와 같은 방식, 고정 10px 대신 높이 비례).
회귀 테스트 `PaddleOcrSpaceAndOrderTests` 6건(정렬 3 — CI 실행, 인식 3 — 동봉 모델 있을 때). 수정 전 6건 모두 실패 확인.
기존 `OcrToolEmptyResultTests` 는 "260928" 포함만 봐서 공백 누락을 잡지 못했다 — 새 테스트는 한 영역으로 검출되는 크기로 그린다.

실촬영 10장 재확인(중앙 ROI): 9장 정답 일치(OCR-A 글꼴 1장 제외 — 글꼴 한계, 시험자료는 글꼴 교체).

### 매뉴얼 반영 (완료)

§6 OCR: Char Whitelist 행 "공백이 들어가는 문자열(예: LOT 261013)은 공백도 넣습니다", 요령 "여러 줄은 위 줄부터, 같은 줄은
왼쪽부터 읽어 한 줄로 이어 붙여(공백 구분) 나옵니다." 도움말 CharacterWhitelist 같은 한 줄. docx/PDF 재생성(198쪽).

---

## 51. 시맨틱 분할(Segmentation) — 클래스별 화소 수 · 면적 비율 · ROI 오버레이 (v1.42.14 예정) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-16 |
| 대상 | 본편 §6 Segmentation 절 (요령 한 줄) |
| 변경 종류 | 결함 수정 2건 |

### 무엇이 문제였나 (사내 기록)

GS 딥러닝 시험자료 시맨틱 분할(DeepLabV3, 입력 512, 2448×2048 실촬영 6장)을 제품으로 돌리다 발견.

1. **화소 수 · 비율이 엉터리였다** — `SegmentationOnnxEngine.Segment` 가 클래스별 화소 수를 모델 출력 해상도(512×512)에서
   세고, `SegmentationTool` 은 비율 분모로 원본 크기로 되돌린 라벨맵(2448×2048)을 썼다. 배경 비율 0.046, 클래스 비율 합 약 0.05,
   메시지 "foreground 29284/5013504 px" 처럼 분자·분모 단위가 달랐다. `Class{i}_Pixels` 도 원본 기준이 아니었다.
2. **ROI 를 쓰면 오버레이가 엉뚱한 자리에 그려졌다** — 라벨맵은 ROI 크기인데 `BuildOverlay` 가 화면 전체 크기로 늘려 겹쳤다.

→ ① 화소 수를 입력(ROI) 이미지 크기로 되돌린 라벨맵에서 센다 — 비율 합 1. ② ROI 를 쓰면 라벨맵을 ROI 자리에 놓고 바깥은
배경 클래스로 채워 겹친다(`PlaceLabelMap`, RF-DETR-seg 도구와 같은 방식).
회귀 테스트 `SegmentationPixelCountTests` 3건(전체 화면 화소 수·비율 합 · ROI 화소 수·비율 · ROI 오버레이 위치, Identity 스텁 ONNX
input[1,3,32,32]). 수정 전 3건 모두 실패 확인(화소 합 1,024 = 32², ROI 밖 화소 색 변함).

GS 시험자료 6장 재산출: 클래스별 화소 수가 사람이 그린 정답의 0.97~1.04 배, 비율 합 1.

### 매뉴얼 반영 (완료)

§6 Segmentation 요령 "Class{i}_Pixels 는 검사 이미지(ROI 를 쓰면 ROI 영역) 크기 기준 화소 수이고, Class{i}_AreaRatio 는 그 영역 안
비율이라 모든 클래스를 더하면 1 입니다. ROI 를 쓰면 오버레이도 ROI 자리에만 그려집니다." docx/PDF 재생성(201쪽).
198→201쪽은 Word 판 차이다 — Windows 복구 후 Word 16.0.20430 으로 v1.42.13 docx 를 그대로 다시 그려도 201쪽이 나온다(글꼴은 같다).

## 52. MLOps 학습 스크립트 — 폐쇄망 워커 학습 · 이상 탐지 클래스 이름 (v1.42.15) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-19 |
| 대상 | 본편 §9 학습 작업 표(사전학습 가중치) · §9.8 사전학습 미러 · §12.6 검토 |
| 변경 종류 | 결함 수정 3건 + 규칙 변경 (VMS #541 · #542, MLOps #39 · #40) |

### 무엇이 문제였나 (사내 기록)

GS 딥러닝 데이터셋(이상 탐지 · 인스턴스 분할 · 분류)을 dev PC 학습 워커로 학습하다 발견. 워커는 학습을 항상 오프라인
(HF_HUB_OFFLINE=1)으로 돌린다. 워커 조건(인터넷 차단 · 빈 캐시 · 미러를 폴더로 전달)으로 재현.

1. **이상 탐지** — anomalib 이 백본(timm resnet18)을 Hugging Face 에서 받다 `LocalEntryNotFoundError`. 또 ONNX 에 클래스 이름
   (`names`)이 없어 학습이 끝나도 모델 등록이 "names 없음" 으로 실패할 구조였다.
2. **인스턴스 분할(RF-DETR)** — 미러 폴더를 받으면 첫 후보(2XLarge)를 고르고 폴더를 체크포인트로 열다 `PermissionError`.
3. **분류** — torchvision 이 가중치를 인터넷에서 받아 폐쇄망에서는 `URLError`.

→ 세 스크립트 모두 `--pretrained` 에 미러 폴더(또는 파일)를 주면 그 가중치를 쓰고 인터넷에 나가지 않는다.
분할은 체크포인트 이름(rf-detr-seg-medium.pt)에서, 분류는 torchvision 파일 이름(resnet18-f37072fd.pth)에서 모델 크기 · 구조를 읽는다.
이상 탐지 ONNX 에 names = {0: 'good', 1..: 시험 폴더 이름순} 기록. 서버 규칙: 이상 탐지 미러 **필수**, 분류 **선택**(전에는 "쓰지 않음").

확인: dev PC 워커 실전 — 이상 탐지 44초 AUROC 0.985 · RF-DETR Medium 3에폭 · 분류 50에폭 검증 정확도 1.0, 모두 Candidate 등록.

### 매뉴얼 반영 (완료)

- §9 학습 작업 표 "사전학습 가중치" 행: "train_dfine · train_rfdetr_seg 는 필수 … 분류 · 이상탐지는 쓰지 않습니다" →
  "검출(D-FINE) · 인스턴스 분할 · 이상 탐지는 필수, 분류는 선택(인터넷 없는 워커면 필요)".
- §9.8 사전학습 미러: 올릴 파일 이름 규칙 한 줄 — 분할 rf-detr-seg-<크기>.pt, 분류 torchvision 원래 이름(resnet18-f37072fd.pth),
  이상 탐지 timm model.safetensors(백본 칸과 같은 구조).
- 이상 탐지 모델 계열 클래스는 good, defect 순서(시험 폴더 이름순)로 만든다.

반영: `docs/manuals/src/09_mlops.html` — §9 학습 작업 표 사전학습 가중치 행, §9.8 스크립트별 올릴 파일 목록(4줄), §9.9 [새 모델] 이상탐지 클래스 순서 한 문장.
타사 라이브러리 이름 없이 파일 이름 예시로만 적었다. docx/PDF 재생성 202쪽(201→202, §9.8 목록), 그림 154장 유지 — 167·169·170쪽 렌더 확인.

## 53. MLOps 모델 계열 이름 변경 버튼 (MLOps #41) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-19 |
| 대상 | 본편 §9.9 모델 레지스트리 (항목 한 줄) |
| 변경 종류 | 기능 추가 (MLOps 화면) |

### 무엇이 바뀌었나 (사내 기록)

GS 데이터셋 학습 중 같은 작업 유형의 모델 계열이 중복으로 만들어졌는데, 학습 결과가 들어간 계열은 버전 · 학습 작업이 걸려 지울 수 없고
서버의 이름 변경 API(PATCH /api/models/{id})는 화면에 연결돼 있지 않았다. 모델 상세 머리에 [이름 변경] 아이콘 + 대화상자를 붙였다
(Engineer · Admin). 이름만 바뀌고 버전 · 작업 · 바인딩은 계열 ID 로 이어진다. 삭제 아이콘(버전 없는 계열만)은 원래 있었으나 매뉴얼에 없던 것을 함께 적었다.

### 매뉴얼 반영 (완료)

§9.9 목록에 "계열 이름 변경 · 삭제" 항목 한 줄. docx/PDF 재생성 202쪽(변화 없음), 그림 154장 유지 — 170쪽 렌더 확인.

## 54. 비격자 점군(저장 .vpc) — Height Map 생성 · Mask Crop 좌표 (리포트 3-1 · 3-2, v1.42.16) — **매뉴얼 변경 없음**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-20 |
| 대상 | 본편 §5 3D 메뉴(Generate Height Map) · §6 PointCloud Mask Crop — 서술 그대로 |
| 변경 종류 | 결함 수정 (VisionSetup · 본체 3D 검사) |

### 무엇이 바뀌었나 (사내 기록)

`docs/gs/guides/3d_vpc_tool_validation.md` 의 결함 2건.

- **3-1** [Generate Height Map] 이 비격자 점군에서 아무 일도 하지 않았다 — 뷰모델이 `IsOrganized` 가 아니면 조용히 반환.
  서비스는 이미 정사투영을 지원했으므로 조기 반환을 걷어냈고, 비격자 .vpc 를 **열 때도** 높이 맵을 만든다
  (점군이 바뀔 때의 자동 생성은 격자 점군 전용 그대로 — 도구 실행마다 다시 만들면 Mask Crop 이 기준으로 쓰는 격자가 바뀐다).
- **3-2** Mask Crop 이 비격자 점군의 XY(mm)를 마스크 화소와 1:1 로 보아 왼쪽 아래 귀퉁이만 남겼다(리포트 실측 11,433 → 2,123점,
  coverage 100% 로 성공처럼 보임). 정사투영 격자(원점 · 칸 크기)를 높이 맵 메타데이터에 남기고, **지금 높이 맵이 정사투영 맵이고
  마스크가 그 맵과 같은 크기일 때** 그 격자로 점을 마스크 화소에 넣는다. 그 밖(격자 점군, 격자 점군을 잘라 비격자가 된 점군)은 예전 그대로.
  결과 메시지에 `ortho grid` 가 붙는다.

본체 검사(`Set3DInput`)도 같은 서비스 함수로 높이 맵을 만들므로 함께 적용된다.

### 매뉴얼 반영

없음. 매뉴얼은 [Generate Height Map] · Mask Crop 을 점군 종류 구분 없이 설명하고 있었고, 이제 동작이 그 서술과 맞는다.
(2026-10-20 v1.42.16 반영 때 §13.4 문서 정보의 대상 소프트웨어만 VMS 1.42.16 으로 고쳤다 — 본문 서술은 그대로.)

## 55. MLOps 학습 워커 0.1.2 — 설치 파일 이름 · 폐쇄망 설치 방법 (MLOps 6c6d8ba) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-20 (MLOps 변경은 2026-10-14) |
| 대상 | 본편 §2.4 학습 워커 (GPU PC) 3·4단계 · §13.4 대상 소프트웨어 |
| 변경 종류 | 문서 정정 (MLOps 0.1.2 반영 누락) |

### 무엇이 바뀌었나 (사내 기록)

MLOps 0.1.2(2026-10-14)에서 워커 설치 패키지가 바뀌었는데 매뉴얼은 0.1.1 그대로였다.

- 설치 파일 이름 `BODA-VMS-TrainWorker-0.1.1.msi` → `-0.1.2.msi`.
- 폐쇄망: 매뉴얼은 "wheel 번들이 동봉된 `-offline.msi`" 라고 했지만 그런 MSI 는 없다. torch CUDA wheel(약 2.5GB)이
  Windows Installer 파일 한도 2GB 를 넘어 wheel 을 MSI 에 넣지 않고, `BODA-VMS-TrainWorker-<버전>-offline\` 폴더(MSI + `wheels\` +
  `install-offline.cmd`)로 배포한다. `install-offline.cmd` 는 관리자 명령 프롬프트에서 실행하며 wheel 을
  `%ProgramData%\BODA VMS TrainWorker\wheels` 로 복사한 뒤 `WHEELBUNDLE` 속성으로 같은 MSI 를 설치한다.
  워커는 패키지 목록이 바뀌면 그 폴더에서 venv 를 다시 맞추므로 지우면 안 된다.

### 매뉴얼 반영 (완료)

§2.4 3단계 파일 이름, 4단계 폐쇄망 문장 교체. §13.4 대상 소프트웨어 MLOps 0.1.2(머리글 줄 포함, `gen_appendix.py` 도 같이).
docx/PDF 재생성 203쪽(202 → 203, §2.4 문장이 길어져 한 쪽 밀림), 그림 154장 유지 — 15쪽 · 203쪽 렌더 확인.

## 56. 그림 속 개발 PC 이름 · 사용자 폴더 가림 (학습 워커 그림 2장) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-20 |
| 대상 | 본편 §2.4 그림 4 · 별책 §2 (웹에서 학습하기) |
| 변경 종류 | 그림 수정 (본문 변경 없음) |

### 무엇이 바뀌었나 (사내 기록)

v1.42.16 반영 중 본편 15쪽 그림 4 에서 개발 PC 이름과 Windows 사용자 폴더가 그대로 보이는 것을 발견했다. 고객 · 시험기관에 나가는 문서라
원본 PNG 에서 일반 값으로 바꿨다(MLOps 매뉴얼의 같은 그림은 이미 가려 둔 상태였다). 바탕색으로 덮고 같은 크기의 글자로 다시 썼다.

| 그림 | 바꾼 곳 | 바꾼 값 |
|------|---------|---------|
| `screenshots/mlops/worker_install_wizard.png` (본편 그림 4 · 별책) | 워커 이름 칸 | `GPU-PC-01` |
| 〃 | 파이썬 경로의 사용자 폴더 | `C:\Users\guest\…` (원래 이름과 폭이 같아 뒤 글자가 밀리지 않는다) |
| `screenshots/mlops/worker_card.png` (별책) | 카드 제목 · 장비 이름 | `GPU-PC-01` |

다시 캡처하면 가림도 사라지므로 다시 칠할 것 — **docx 에서 가리지 말고 PNG 에서** 가린다(생성기를 다시 돌리면 docx 위 도형은 사라진다).

### 매뉴얼 반영 (완료)

본편 docx/PDF 재생성(203쪽 유지, 15쪽 렌더 확인), 별책 배포본 HTML · PDF 재생성(13쪽 유지, 배포본에 담긴 그림 2장이 새 PNG 와 바이트까지 같음 확인).

## 57. 별책 v1.4 — SAM 모델 파일 준비 소절 · 남은 옛 문서 정리 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-20 |
| 대상 | 별책 §2 (본편 변경 없음) |
| 변경 종류 | 문서 정리 (옛 문서의 고유 내용을 별책으로 옮김) |

### 무엇이 바뀌었나 (사내 기록)

docs 정리(VMS #550) 때 판단을 미룬 6건을 정리했다.

- 옛 `VMS_SAM_Segmentation_Manual.md` 에만 있던 MobileSAM 모델 준비 절차를 별책 §2 「SAM 모델 파일 준비 (설치 담당자)」로 옮기고,
  이 문서와 이를 9곳 참조하던 `VMS_Labeling_Training_Manual.md` 를 지웠다. 옛 문서의 "리포에 동봉" 설명은 틀렸다 —
  모델은 git 에도 MSI 에도 없고, MSI 에는 `scripts\export_mobile_sam.py` 만 들어간다. 스크립트는 체크포인트가 출력 폴더에 없으면 인터넷에서 받는다.
- `manual_regression_v1.2.md`(사문서) 삭제 — `gs_compliance_overview` §4.2 를 현행 `field_install_checklist.md` 기준으로 고쳤다(시험이 읽는 §5.10 은 그대로).
- `deployment_scenario_guide.md` 삭제 — 고유 내용(B 에서 동봉 Web 금지 · ClientIndex 중복 금지 · A→B 전환)을 `msi_build_guide.md` §13.6 으로 옮겼다.
- `docs/design/robot-finishing-product-feasibility-review.*` 는 RoboTeach 리포로 옮겼고(RoboTeach #33), 발송한 `GS인증_업체문의_초안.md` 는 지웠다.

### 매뉴얼 반영 (완료)

별책 v1.4(표지 문서 버전 · 변경 이력), 배포본 HTML · PDF 재생성(13쪽 유지, 12쪽 렌더 확인).

## 58. PointCloud Registration — Coarse 초기 맞춤 180° 뒤집힘 수정 (v1.42.17) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-20 |
| 대상 | 본편 §6 PointCloud Registration 파라미터 표 (Enable Coarse Alignment 한 줄) |
| 변경 종류 | 결함 수정 (VisionSetup · 본체 3D 검사) |

### 무엇이 바뀌었나 (사내 기록)

기본으로 켜진 Coarse(PCA) 초기 맞춤이 현장 Mech-Mind 사각 프레임에서 평면 내 140~175° 뒤집힌 자세를 골랐다(온전한 프레임 7장 중 5장).
PCA 축 부호 4조합은 이미 시험했지만 ICP 전의 평균 거리로만 골라, 180° 돌려도 모양이 비슷한 부품에서는 뒤집힌 쪽이 앞서고
ICP 가 그 자리에서 수렴했다. 또 "회전 없이 그대로" 는 후보에 없어 Coarse 를 켜면 끈 것보다 나빠질 수 있었다.

새 경로 `TransformUtils.RegisterWithCoarse`: "그대로" + PCA 4후보를 샘플로 짧게 맞춘 뒤, "그대로"(항상) + 상위 PCA 후보만 본 ICP 까지 돌려
신뢰도(inlier 비율)가 가장 높은 결과를 쓴다. 신뢰도가 3%p 안에서 비슷하면 회전이 작은 쪽. 현장 19장 진단(`RegistrationCoarseFieldDiagnosticTests`):
온전한 프레임은 모두 Coarse OFF 와 1° 안에서 같은 자세 · 신뢰도는 1%p 이상 낮아지지 않음, 기준 대비 52° 돌아간 Scan-9 는 OFF 13% → 52.9° · 67%.
일부만 찍힌 프레임(OFF 신뢰도 6~26%)은 결과가 달라지며 정답 자세를 알 수 없다. 정합 시간은 2~4배.

### 매뉴얼 반영 (완료 — v1.42.17, 101쪽 렌더 확인)

`docs/manuals/tools_prose.json` 의 Registration 파라미터 "Enable Coarse Alignment" 설명을 다음으로 바꾸고 6장 · docx/PDF 재생성:
"켬 — 회전 없이 맞춘 자세와 주축을 맞춘 자세를 함께 맞춰 보고 신뢰도가 높은 쪽을 씁니다. 정합 시간이 2~4배 늘어납니다(3만 점 원본 기준 약 3초, §59). 사이클 시간이 빠듯하면 앞에 Filter(VoxelGrid)를 두세요.
구 · 정육면체처럼 완전 대칭인 물체는 자세를 가를 수 없습니다."

## 59. ICP 최근접 탐색 KD-트리 — 3D 정합 속도 (v1.42.17) — **매뉴얼 변경 없음**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-20 |
| 대상 | (본문 변경 없음 — §58 반영 문구의 시간만 갱신) |
| 변경 종류 | 성능 개선 (VisionSetup · 본체 3D 검사) |

### 무엇이 바뀌었나 (사내 기록)

ICP 가 반복마다 소스 점 전부의 최근접 기준점을 전수 비교(N·M)로 찾던 것을 KD-트리(`PointKdTree`)로 바꿨다. 기준 점군은 ICP 내내
그대로라 트리를 한 번 만들고 반복마다 질의한다. 정확한 최근접이고 동점이면 전수 비교처럼 번호가 작은 점을 고르므로 대응점이
한 점도 달라지지 않는다 — 현장 19장의 정합 각도 · 신뢰도가 바꾸기 전과 같다. 같은 함수를 쓰는 Confidence 계산 · Coarse 후보 평가도 빨라졌다.

| 측정 (dev PC) | 전 | 후 |
|---|---|---|
| 원본 3만 3천 점 ICP 단독 (Scan-6) | 97.1 초 | 0.86 초 |
| 원본 3만 3천 점 Coarse+ICP (Scan-6) | 280.9 초 | 2.8 초 |
| 복셀 4mm 19장 합계 — Coarse 끔 / 새 Coarse | 23.1 / 91.2 초 | 3.3 / 16.2 초 |

### 매뉴얼 반영

없음. §58 의 반영 대기 문구에 시간(약 3초)을 넣었다.

## 60. Multi-Step Align — 기준 단위 기록 · 단위 불일치 실패 (v1.42.17) — **반영 완료**(그림 제외)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-20 |
| 대상 | 본편 §6.4 Multi-Step Align 파라미터 표 (Ref A/B · [현재 두 점을 기준으로 등록] 행) · 설정 패널 그림 |
| 변경 종류 | 결함 수정 (VisionSetup · 본체 검사) |

### 무엇이 바뀌었나 (사내 기록)

Multi-Step Align 은 실행할 때마다 두 스텝 모두 캘리브레이션(또는 스텝 Resolution)이 있으면 mm, 아니면 px 로 합성하는데,
기준을 등록할 때의 단위는 저장하지 않았다. 기준을 px 로 잡은 뒤 캘리브레이션을 넣으면(또는 반대) 기준 · Baseline · Max ΔXY 와
현재값이 다른 단위인데도 경고 없이 Δ · 로봇 보정량 · 판정을 냈다. 형제 도구 Match Align 은 JudgmentUnit 이 있어 이 문제가 없었다.

- 도구에 `ReferenceUnit`("mm" · "px", 빈 값 = 기록 없는 옛 레시피) — [현재 두 점을 기준으로 등록] 이 그때 단위를 기록한다.
- 실행 단위가 기록과 다르면 "단위 불일치" 로 실패하고 Δ 를 내지 않는다(결과 키 `Unit` · `ReferenceUnit` 은 남김).
- 옛 레시피(기록 없음)는 예전처럼 단위를 따지지 않는다 — 업데이트로 판정이 갑자기 바뀌지 않게. 다시 등록하면 기록된다.
- 설정 패널에 "기준 단위" 안내 줄, 도움말(사용법 · Max ΔXY) 갱신, 레시피 저장 · 불러오기에 포함.

### 매뉴얼 반영 (완료 — v1.42.17, 87쪽. 설정 패널 그림은 다음 재캡처 때)

`docs/manuals/tools_prose.json` 의 Multi-Step Align 파라미터 "Ref A X/Y · Ref B X/Y · [현재 두 점을 기준으로 등록]" 설명 끝에 덧붙인다:
"등록할 때의 단위(mm · px)가 함께 기록되어, 나중에 캘리브레이션을 넣거나 빼서 단위가 바뀌면 '단위 불일치' 로 실패합니다 — Baseline · Max ΔXY 를 새 단위로 맞추고 다시 등록하세요."
설정 패널 그림 `v3/tools/12_Multi-Step_Align_split.png` 는 "기준 단위" 줄이 하나 늘어나므로 다음 툴 패널 재캡처 때 함께.

## 61. v1.42.17 반영 — §6 두 줄 · 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-20 |
| 대상 | 본편 §6 PointCloud Registration · §6.4 Multi-Step Align · §13.4 문서 정보 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.42.17(#552 · #553 · #554)과 함께 반영 대기 두 건(§58 · §60)을 본문에 넣었다. `tools_prose.json` 을 고치고, 6장 HTML 은
이 PC 에 PIL 이 없어 생성기(`gen_tools_chapter.py`)를 돌리지 못해 **같은 문구를 생성기 규칙(html.escape)대로 `src/06_tools.html` 에 직접** 넣었다
(json 과 HTML 의 문구 일치를 스크립트로 확인). 대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전을 1.42.17 로.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 204쪽(203 → 204) · 그림 154장 · 경고 0, 101쪽(Registration) 렌더 확인. 제품설명서 docx 재생성.

## 62. VMS 본체 촬영에 스텝 3D 스캔 설정 적용 — **반영 완료**(v1.42.18)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §5 VisionSetup — 스텝 Camera Settings 설명 (`src/05_visionsetup.html` 52행) |
| 변경 종류 | 결함 수정 (VMS 본체 촬영) |

### 무엇이 바뀌었나 (사내 기록)

스텝의 Camera Settings 는 2D(노출 · 게인)와 3D(점군 후처리 · 뎁스 범위)로 나뉘는데, VMS 본체의 촬영 경로
(`CameraViewModel.GrabOnceAsync` — 수동 Grab · AUTO RUN grabFunc · VisionSetup 의 촬영 요청, 라이브 루프)는
2D 만 넣고 3D 는 넣지 않았다. VisionSetup 의 Acquire · Live 만 3D 를 넣었으므로, 거기서 맞춘 후처리 · 뎁스 범위가
자동 운전에서는 빠진 채로 찍혔다(카메라에 마지막으로 들어가 있던 값으로 찍힘).

- `CameraViewModel.ApplyStepCameraSettingsAsync` 한 곳에서 2D(카메라 설정 유지면 건너뜀) + 3D 를 넣는다. Grab · 라이브가 이것을 쓴다.
- `InspectionStep.ToScan3DSettings()` — VisionSetup 획득과 VMS 촬영이 같은 변환을 쓴다.
- AUTO RUN 의 스텝 전환(StepChange → CurrentStepIndex → SelectedStep)은 이미 2D 노출을 따라가고 있었다. 3D 도 같은 스텝 값을 쓴다.
- 3D 를 "카메라 설정"(CameraDefault) + 범위 미사용으로 둔 스텝은 카메라를 건드리지 않는다 — 앞 스텝이 넣은 값이 남는다(2D 유지 모드와 같은 규칙).

### 매뉴얼 반영 (완료 — v1.42.18, §65)

`src/05_visionsetup.html` 52행 끝 문장 "여기 값은 Acquire · Live 때 카메라에 적용되고 레시피에 저장됩니다." 를
"여기 값은 레시피에 저장되고, VisionSetup 의 Acquire · Live 와 VMS 의 촬영(Grab · 자동 운전) 때 카메라에 적용됩니다." 로 바꾼다.
그림 변경 없음.

## 63. Match Align · Multi-Step Align 공용 계산 추출 — **매뉴얼 변경 없음**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 없음 (내부 정리) |
| 변경 종류 | 리팩터링 — 동작 변화 없음(판정 메시지 끝 공백 1개 제거만) |

### 무엇이 바뀌었나 (사내 기록)

두 얼라인 도구가 같은 식을 두 벌 들고 있었다 — 2점 강체 정합(두 점 벡터 회전 → Δθ, 중심 이동 → ΔX/ΔY, 길이 비 → ScaleRatio),
로봇 2x2 변환(RobotDX/DY/DTheta), 반경 · 각도 판정(JudgmentRadial/Pass · "판정 NG/OK" 메시지). §60 단위 기록 때처럼 한쪽만 고쳐지는 일을 막으려고
`VisionTools/PatternMatching/AlignMath.cs` 로 모았다(`IAlignOutputSettings` 를 두 도구가 구현). 결과 키 이름(Point1X ↔ PointAX)은
레시피 · PLC 매핑이 참조하므로 그대로 두었다.

추출 전후 출력 비교: Match Align(1점 · 2점 × 학습/수동 기준 × mm/px × 판정 4조합 × 로봇 × 오버레이)과 Multi-Step Align
(판정 4조합 × 로봇 × 오버레이 × 기준 단위 3종)을 Resolution 0 · 0.05 에서 돌린 358개 조건의 메시지 · 결과 키 · 오버레이 픽셀이 바이트 단위로 같다.
이 비교 뒤에 하나만 고쳤다 — 위치만 NG 일 때 메시지 끝에 공백 하나가 남던 것(`TrimEnd` 가 각도 부분에만 걸렸다). 판정 · 결과 키 · 숫자는 그대로다.

### 매뉴얼 반영

없음.

## 64. Anomaly 자동 임계값 — ROI 영역으로 채점 — **반영 완료**(v1.42.18 — 설정 패널 그림은 다음 재캡처 때)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §6 Anomaly 파라미터 표 — Auto Threshold Calibration 행 (`src/06_tools.html` 569행 · `tools_prose.json`) |
| 변경 종류 | 결함 수정 (판정 임계값) + 도움말 · 매뉴얼 문구 정정 |

### 무엇이 바뀌었나 (사내 기록)

[Calibrate Threshold] 는 정상 이미지 폴더의 점수 분포(평균 + k × 표준편차)로 Anomaly Threshold 를 정한다.
그런데 `AnomalyTool.CalibrateThresholdAsync` 는 UseROI 와 무관하게 **원본 전체**로 점수를 매겼고, 검사(Execute)는 **ROI 안**만 채점한다.
ROI 를 쓰는 레시피에서는 임계값이 검사 점수와 다른 눈금으로 잡혀 과검 · 미검이 났다
(2026-10-16 GS 딥러닝 시험자료에서 발견 — 시험자료는 칸 크롭 이미지 + ROI 미사용으로 피해 갔다).

- UseROI 면 정상 샘플도 Execute 와 같은 규칙(음수 크기 정규화 + 이미지와 겹치는 부분)으로 ROI 를 잘라 채점한다.
  `VisionToolBase.ClipRectToImage` 로 GetAdjustedROI 와 같은 자르기를 쓴다.
- Fixture 로 ROI 가 옮겨진 뒤(HasFixtureBaseROI)라면 마지막 실행 위치가 아니라 **기준 자세 ROI**(FixtureBaseROI)로 채점한다.
- ROI 가 이미지와 겹치지 않는 장은 건너뛰고(종전 GetROIImage 는 이때 원본 전체를 돌려줌), 전부 건너뛰면 실패 + "검사와 같은 화각 · 크기의 원본 이미지를 넣으세요" 안내. 임계값은 그대로 둔다.
- ROI 일부가 이미지 밖인 장은 겹친 부분만 채점하고(Execute 와 같음) 보고에 장 수를 적는다.
- 결과 보고 줄에 채점 영역(`ROI (x,y w×h) 영역으로 채점` / `이미지 전체로 채점`)이 나온다.
- ROI 미사용 레시피는 종전과 같다.
- 도움말(CalibrationSigma)의 "계산된 값은 제안일 뿐, Anomaly Threshold 에 반영해야" 는 틀린 설명이었다 — 버튼을 누르면 바로 들어간다. 정정하고 ROI 문단을 더했다. 설정 패널 안내 문구에도 한 문장 추가.
- 시험: `AnomalyCalibrationRoiTests` 5건(점수 = 평균 밝기 스텁으로 ROI 안팎 밝기를 달리 둠 — 캘리브레이션 임계값 = 같은 이미지의 Execute 점수로 낸 mean+1σ). 수정 전 코드에서 5건 모두 실패.

### 매뉴얼 반영 (완료 — v1.42.18, §65)

§6 Anomaly 파라미터 표 Auto Threshold Calibration 행 설명(`src/06_tools.html` · `tools_prose.json` 같은 문장)
"정상 이미지 폴더의 점수 분포로 임계값을 제안(평균 + k × 표준편차). 제안값을 Anomaly Threshold 에 직접 반영해야 합니다" 를
"정상 이미지 폴더의 점수 분포로 임계값을 계산해 Anomaly Threshold 에 넣습니다(평균 + k × 표준편차). ROI 를 쓰면 같은 ROI 영역으로 채점하므로, 폴더에는 검사와 같은 크기로 찍은 원본 이미지를 넣습니다" 로 바꾼다.
설정 패널 그림은 안내 문구가 한 줄 늘어남(다음 재캡처 때).

## 65. v1.42.18 반영 — §5 Camera Settings · §6 Anomaly · 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §5 VisionSetup Camera Settings · §6 Anomaly 파라미터 표 · §13.4 문서 정보 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.42.18(#556 · #557 · #558 · #559)과 함께 반영 대기 두 건(§62 · §64)을 본문에 넣었다. §62 는 `src/05_visionsetup.html` 한 문장,
§64 는 `tools_prose.json` 을 고치고 `gen_tools_chapter.py` 로 6장을 다시 만들었다(이번에는 생성기를 돌렸다 — gsdl venv 의 기반 Python 이
복구 뒤 `C:\Program Files\Python312` 로 바뀌어 venv 가 깨져 있어, 같은 3.12.10 시스템 Python 에 `PYTHONPATH=venv\Lib\site-packages` 로 실행).
생성기 출력은 §61 에서 손으로 넣은 Multi-Step 행의 `&#x27;` 를 `'` 로 쓰는 것 말고는 같다(화면 동일).
대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전을 1.42.18 로. #557 · #558 은 매뉴얼 변경 없음.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 204쪽(변동 없음) · 그림 154장 · 경고 0. docx 본문에 새 문장 2개와 "VMS 1.42.18" 이 들어간 것을 document.xml 에서 확인. 제품설명서 docx 재생성.

## 66. IO 보드 · 결과 출력 실패를 드러냄 (Advantech DAQNavi · 시퀀스 결과 매핑) — **반영 완료**(v1.42.19)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §2 설치 — 드라이버 표 Advantech 행 (`src/02_install.html` 16행) · §12 문제 조치 — IO 칩 행 · "판정 신호가 PLC 에 안 들어감" 행 (`src/12_troubleshooting.html` 49~52행) |
| 변경 종류 | 결함 수정 (출력 실패 무음) |

### 무엇이 바뀌었나 (사내 기록)

출력 신호가 설비에 안 가도 VMS 가 성공으로 알던 경로 세 곳을 막았다.

1. **Advantech DAQNavi 호출의 반환 코드** — `DaqNaviReflection` 의 WriteBit · WriteAny · ReadBit · ReadAny 가 ErrorCode 를 버리고,
   메서드를 못 찾으면 `?.Invoke` 로 아무것도 하지 않았다. 이제 `InvokeChecked` 한 곳에서 메서드 없음 · 오류 코드(0xE… 대역)를 예외로 올린다
   (경고 0xA… 대역은 통과). 메서드 찾기는 `(int, int, data)` 3인자 오버로드를 고른다 — `GetMethod(name)` 은 오버로드가 있으면 모호성 예외로
   로드 전체가 실패했다. WriteBit 의 data 형식(byte/bool)은 SDK 판의 시그니처를 따른다.
2. **Advantech 연결** — ADLink 처럼 `IIoBoardDiagnostics.LastError` 를 남긴다. I/O 메서드 4개가 없거나, DeviceInformation 을 못 만들거나,
   `Initialized` 가 false(보드 번호 불일치)면 연결 실패. **DAQNavi 가 없으면 조용히 Mock 보드로 바꾸던 팩토리 폴백을 없앴다** — 이제 연결 실패 +
   System Log `[IoBoard]` 에 "Automation.BDaq4.dll(DAQNavi) 이 없거나…". 시뮬레이션은 ADLink 와 같이 Description 의 `[MOCK]` 표식으로만.
3. **시퀀스 검사 결과 매핑 쓰기** (`SequenceEngine.WriteToolResultsAsync`, PLC · IO 보드 공통) — 쓰기 예외를 Debug 로그만 남기고 넘겼다.
   이제 매핑을 끝까지 시도한 뒤 실패가 있으면 Inspection 노드 오류로 올린다 → AutoProcessService 가 System Log 에
   "시퀀스 'Inspect' 노드 오류 — 검사 결과 출력 실패 N건 — …" (Error) + 카메라 상태 Error + 재시도 지연. 그 사이클은 미완성이라 WO 수량에 세지 않는다.

- ADLink 는 쓰기 실패를 이미 예외로 올리고 있었다(읽기 오류는 Debug 로그만 — 현장 검증된 경로라 이번에 건드리지 않음).
- 시험: `DaqNaviReflectionTests` 12건(가짜 ErrorCode enum · 오버로드 · out 인자 · 드라이버 예외 · 팩토리 · DAQNavi 없는 연결),
  `SequenceEngineIoBoardTests` 2건 추가(결과 출력 실패 → SequenceError, 뒤 매핑도 씀 / 성공 시 오류 없음 — 앞 건은 수정 전 실패).
- 실제 Advantech 보드 검증은 못 함(dev PC 에 DAQNavi · 보드 없음) — 현장 DO 실측 때 확인.

### 매뉴얼 반영 (완료 — v1.42.19, §68)

- §2 드라이버 표 Advantech 행 비고 "미설치 시 시뮬레이션 보드로 동작합니다" → "미설치 시 보드가 연결되지 않습니다(System Log 에 사유)".
- §12 "상태바 IO 칩이 빨강" 행에 한 문장: "Advantech 는 "DAQNavi 이 없거나" → 드라이버 설치, "보드 BID#n 를 열지 못했습니다" → Advantech Navigator 의 보드 번호와 마법사 6 단계 Board ID 를 맞춥니다."
- §12 "판정 신호가 PLC 에 안 들어감" 행 앞에 한 문장: "System Log 에 "검사 결과 출력 실패" 가 있으면 그 줄의 도구 · 주소로 쓰기가 실패한 것입니다 — 그 사이클은 오류로 멈추고 생산 수량에 세지 않습니다."

## 67. Anomaly 히트맵을 ROI 영역에만 표시 · 이상 맵 해제 — **매뉴얼 변경 없음**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 없음 (§6 Anomaly 의 Show Heatmap 설명 "이상 영역을 시각화" 와 이제 일치) |
| 변경 종류 | 결함 수정 (표시) · 메모리 |

### 무엇이 바뀌었나 (사내 기록)

- ROI 를 쓰면 추론은 ROI 안에서 하는데, 그 영역의 이상 맵을 **화면 전체 크기로 늘려** 덮어 이상 위치가 엉뚱한 곳에 보였다(§64 작업 중 발견).
  이제 맵을 ROI 크기로 맞춰 ROI 영역에만 합성한다. ROI 가 이미지와 겹치지 않으면(추론도 원본 전체로 했으므로) 전체에 겹친다. 판정 · 점수는 그대로.
- `Execute` 가 이상 맵 Mat 과 ROI 크롭 헤더를 해제하지 않아 검사마다 네이티브 메모리가 남던 것도 finally 에서 해제.
- 시험: `AnomalyHeatmapRoiTests` 3건(ROI 밖 화소 원본 유지 · ROI 미사용 전체 · 반복 실행 점수 동일) — 첫 건은 수정 전 실패.

### 매뉴얼 반영

없음.

## 68. v1.42.19 반영 — §2 드라이버 표 · §12 문제 조치 두 줄 · 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §2 설치 드라이버 표 · §12 문제 조치(IO 칩 행 · 판정 신호 행) · §13.4 문서 정보 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.42.19(#561 · #562)와 함께 반영 대기 §66 을 본문에 넣었다(`src/02_install.html` 한 칸 · `src/12_troubleshooting.html` 두 문장).
문구의 따옴표 부분은 실제 로그 문구("(DAQNavi) 이 없거나" · "보드 BID#n 를 열지 못했습니다" · "검사 결과 출력 실패")와 맞췄다.
대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전을 1.42.19 로. #562 는 매뉴얼 변경 없음(§67).
생성기는 재생성한 gsdl venv 로 돌렸다(6장 출력 변화 없음).

### 매뉴얼 반영 (완료)

docx/PDF 재생성 204쪽(변동 없음) · 그림 154장 · 경고 0. docx 본문에 새 문장 3개와 "VMS 1.42.19" 를 document.xml 에서 확인. 제품설명서 docx 재생성.

## 69. Classify 양품 클래스(OK Classes) 판정 — **반영 완료**(v1.42.20)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §6 Classify — 파라미터 표 · 판정 문단 (`tools_prose.json` → `gen_tools_chapter.py`) · 설정 패널 그림 `33_Classify.png` · 부록 파라미터 전체표(`extract_tool_params.py`) |
| 변경 종류 | 기능 추가 (판정 규칙) |

### 무엇이 바뀌었나 (사내 기록)

Classify 판정이 "Top-1 신뢰도 ≥ 임계값" 하나뿐이라, 불량 클래스로 자신 있게 분류될수록 OK 가 됐다(2026-10-16 GS 딥러닝 시험자료 결함 ① —
시험자료는 판정 열 대신 ClassName 대조로 피해 갔다). 사용자 결정(10-21): 양품 클래스 목록 · 확신 없는 양품은 NG · 빈 목록은 종전 동작.

- 새 파라미터 `OkClassesText`(콤마 구분, 여러 개). 지정하면 판정 = **양품 클래스로 분류 AND 신뢰도 ≥ Confidence Threshold**.
  불량 클래스면 메시지 끝 " — 불량 클래스", 양품이지만 신뢰도 미달이면 " — 신뢰도 부족". 클래스 이름 비교는 대소문자 무시.
- 비어 있으면 종전처럼 신뢰도만(옛 레시피 판정 불변). 설정 패널에 노란 경고 "양품 클래스가 지정되지 않아 신뢰도만으로 판정합니다 …".
- 고른 이름이 Class Names 에 없으면(오타 · 모델 교체) 추론 전에 실패 + "설정의 OK Classes 를 다시 고르세요".
- 설정 패널 Classification 구역에 OK Classes 체크박스 목록(Class Names 순서로 기록) + 물음표 도움말. Confidence Threshold 도움말 · 도구 Usage 갱신.
- 5종 세트: 도구(+Clone) · ToolSerializer · ClassifyToolSettingsViewModel(OkClassOptions) · XAML · HelpContent.
- 시험: `ClassifyOkClassesTests` 11건(종전 판정 유지 · 양품 OK · 불량 클래스 NG · 신뢰도 부족 NG · 대소문자/여러 개 · 모르는 이름 · 직렬화 왕복과 옛 레시피 · Clone · VM 왕복 2 · 도움말).
- GS 시험자료 `D:\GS_TestData\DeepLearning\Classification` 재산출(OK Classes = OK): 22장 판정이 정답과 일치(OK 10 = OK, 불량 12 = NG). 이전 산출본은 `_backup_Classification_20261021_before_okclasses`. README 갱신 — VMS 1.42.20 이상 필요.

### 매뉴얼 반영 (완료 — v1.42.20, §70)

`tools_prose.json` Classify 항목을 고치고 `gen_tools_chapter.py` · `extract_tool_params.py` 재실행:
- Confidence Threshold 행 설명 "Top-1 신뢰도가 이 값 이상이면 PASS" → "가장 확률이 높은 클래스의 신뢰도가 이 값보다 낮으면 NG".
- 새 행 "OK Classes | (비어 있음) | 양품으로 볼 클래스(여러 개). 지정하면 그 클래스로 분류되고 신뢰도도 임계값 이상일 때만 OK — 양품 · 불량을 가르는 검사라면 반드시 지정".
- 판정 문단 → "OK Classes 를 지정하면 양품 클래스로 분류되고 신뢰도가 Confidence Threshold 이상일 때 OK, 그 밖은 NG(불량 클래스 · 신뢰도 부족). 지정하지 않으면 신뢰도만으로 판정합니다."
- 설정 패널 그림 `33_Classify.png` 재캡처(OK Classes 구역 추가).

## 70. v1.42.20 반영 — §6 Classify 표 · 판정 문단 · 패널 그림 · 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §6 Classify · 그림 `tools/33_Classify.png` · §13.4 문서 정보 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.42.20(#564)과 함께 반영 대기 §69 를 넣었다. `tools_prose.json` Classify 항목(Confidence Threshold 행 · OK Classes 행 신설 · 판정 문단)을 고치고
`gen_tools_chapter.py` 로 6장 재생성. 패널 그림은 Debug 빌드 `VMS.VisionSetup.exe --instance capture1420 --capture-toolpanels <scratch>` 로 다시 찍어
`34_Classify.png`(캡처 순번은 도구 추가로 하나 밀림)를 `33_Classify.png` 로 교체 — 606×1513(종전 1299, OK Classes 구역 · 노란 경고 추가) — 길어져서 `gen_tools_chapter.py` 가 2단 그림 `33_Classify_split.png`(신규, 1236×757)를 만들고 6장이 그것을 참조한다(다른 2단 그림 10장과 같이 커밋). 격리 인스턴스라 실제 레시피는 건드리지 않음.
부록 파라미터 전체표는 바뀌지 않는다 — `extract_tool_params.py` 는 Label 이 있는 파라미터 컨트롤만 읽는데, OK Classes 는 체크박스 목록이라
FeatureMatch · Geometry3D · OCR 의 단독 물음표 파라미터처럼 부록에 없다(기존 관례). 대상 소프트웨어 · 제품설명서 1.42.20.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 204쪽(변동 없음) · 그림 154장 · 경고 0. docx 본문에 새 문장 3개와 "VMS 1.42.20" 을 document.xml 에서 확인. 제품설명서 docx 재생성.

## 71. 검사 중 신호 (같은 PC 학습 워커 정지용, #566) — **반영 완료**(§9.8, v1.44.0)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | §9 MLOps — 워커 쪽(3-c)이 들어온 뒤 |
| 변경 종류 | 기능 추가 (MLOps 연동 규약) |

### 무엇이 바뀌었나 (사내 기록)

- 사용자 결정(2026-10-21): 소규모 현장은 라인 PC 한 대에 런타임 · MLOps 서버 · 학습 워커를 함께 둘 수 있다. 대신 VMS 가 검사하는 동안 워커는 학습하지 않고, 학습 중 검사가 시작되면 학습을 중단해 대기열로 되돌린다.
- VMS 는 AUTO RUN(`AutoProcessService` 시작~정지)과 Roller 연속 검사(`RollerInspectionService` Start~Stop) 동안 명명 Mutex `Global\BODA.VMS.InspectionActive` 핸들을 쥔다. 규약은 `VMS.Core.Contracts` 의 `InspectionActivitySignal`(패키지 1.43.0)이며 워커는 `IsActive()` 로 확인한다.
  - 존재가 신호다. 여러 인스턴스가 각자 쥐어도 마지막 핸들이 닫힐 때만 사라지고, VMS 가 비정상 종료하면 운영체제가 닫는다.
  - 신호를 못 만들어도 검사는 막지 않는다(System Log 경고).
- 함께 고친 것: AUTO RUN 시작이 중간에 실패하면(예: 트리거 주소 오류) 서비스가 운전 중 상태로 남아 다음 시작이 무시되던 것을 정리한다(정지 절차를 돌리고 예외를 그대로 올린다).
- 시험: Contracts `InspectionActivitySignalTests` 6건(규약 이름 고정 · 보유 중/해제 후 · 두 보유자 · 확인이 수명을 늘리지 않음 · 생성 실패 시 null), VMS `InspectionActivitySignalHoldTests` 5건(AUTO RUN 보유 · 중복 시작 · 시작 실패 해제 · Roller · 신호 없어도 검사).

### 매뉴얼 반영

대기. 워커 쪽이 들어오면 §9 의 배치 설명에 "라인 PC 겸용이면 검사 중에는 학습이 멈추고, 검사가 끝나면 대기열에서 다시 시작한다" 한 줄.

## 72. v1.43.0 반영 — 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | §13.4 문서 정보 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.43.0(#566 검사 중 신호)은 VMS 화면 · 조작 변화가 없어 본문은 그대로다. §71 의 §9 한 줄은 MLOps 워커 쪽(3-c)이 들어온 뒤 넣는다(대기 유지).
대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전만 1.43.0 으로.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 204쪽(변동 없음) · 그림 154장 · 경고 0. docx 본문의 "VMS 1.43.0" 을 document.xml 에서 확인. 제품설명서 docx 재생성(v1.43.0 확인).

## 73. VMS 운전에 추론 장치 설정 적용 (#568) — **반영 완료**(v1.43.1)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §5 Inference Settings 문단 |
| 변경 종류 | 결함 수정 |

### 무엇이 바뀌었나 (사내 기록)

- `system_config.json` 의 `onnxExecutionProvider` · `tensorRTCachePath` · `tensorRTFp16` 은 VisionSetup 만 시작할 때 읽었다. 검사 추론을 하는 VMS 본체는 이 키를 읽지 않아
  AUTO RUN 이 설정과 무관하게 Auto(CUDA → DML → CPU), TensorRT 캐시 · FP16 은 기본값으로 돌았다(검사 중 신호 #566 검토 중 발견). 티칭 때 본 속도 · 결과가 운전과 다를 수 있었다.
- 읽기 규칙을 `OnnxSettingsService.ApplySaved()` 한 곳으로 모으고(VisionSetup `LoadAIConfig` 의 중복 파싱 제거) VMS 본체도 시작할 때 부른다. System Log 에 "추론 장치 설정: …" Info 한 줄.
- VMS 는 시작할 때만 읽는다 — VisionSetup 에서 바꾼 뒤에는 VMS 를 다시 시작해야 운전에 반영된다.
- 시험: `OnnxSettingsApplyTests` 4건(세 키 읽기 · 키 없음/빈 캐시 경로는 현재값 유지 · 파일 없음/깨짐 · 정적 속성 반영).

### 매뉴얼 반영

대기. §5 Inference Settings 문단 끝 "변경은 다음 모델 로드부터 적용됩니다." 뒤에 "VMS 운전에도 같은 설정이 쓰이며, VMS 는 시작할 때 읽으므로 바꾼 뒤에는 VMS 를 다시 시작하세요." 한 문장.

## 74. v1.43.1 반영 — §5 Inference Settings · 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §5 Inference Settings 문단 · §13.4 문서 정보 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.43.1(#568)과 함께 반영 대기 §73 을 넣었다. `src/05_visionsetup.html` Inference Settings 문단 끝에 "VMS 운전에도 같은 설정이 쓰이며, VMS 는 시작할 때 읽으므로 바꾼 뒤에는 VMS 를 다시 시작하세요." 한 문장.
대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전 1.43.1. §71(#566) 은 MLOps 워커 쪽 3-c 후 §9 한 줄 — 대기 유지.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 204쪽(변동 없음) · 그림 154장 · 경고 0. docx 본문에 새 문장과 "VMS 1.43.1" 을 document.xml 에서 확인. 제품설명서 docx 재생성.

## 75. WPF AI 학습 도구 제거 · MLOps 일원화 (#570) — **반영 완료**(v1.44.0)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 본편 §1 · §2 · §5 · §6 · §7 · §9.8 · 10장 · §13.4, 그림 `v3/vs/dlg_SynthData.png`(재캡처) · `71_msi_weboption.png`(릴리즈 MSI 로 재캡처 예정), 제품설명서 §2.2 · §3, 별책 폐기 |
| 변경 종류 | 기능 제거 (MLOps 로 일원화) |

### 무엇이 바뀌었나 (사내 기록)

- 사용자 결정(2026-10-21): 딥러닝 라벨링 · 학습은 MLOps 로 일원화하고 WPF AI 학습 도구와 "서버 없는 단독 학습" 을 접는다. 워커는 별도 MSI 로 배포.
  MLOps 쪽 선행 조건(PP-OCR 내보내기 · SynthData zip 업로드 #45, 클래스 덧붙이기 #48, 모델 돌려 보기 #49)을 채운 뒤 제거.
- 제거: `VMS.DeepLearning` 프로젝트(sln · slnf · 빌드 순서 참조) · 학습 스크립트(`VMS.DeepLearning/scripts` · `VMS.VisionSetup/scripts`, 원본은 MLOps `scripts/` — 내용 동일 확인) ·
  인스톨러 `AiTools` Feature · `INSTALLAITOOLS` · 설치 마법사 체크박스 · `-p:ExcludeAiTools=true` 인증 빌드(일반 MSI 가 곧 제출본) ·
  VisionSetup Tools ▸ Deep Learning 메뉴 · OCR Synth Data 학습 카드/[Generate & Train]/PaddleOcrTrainingService(→ MLOps 업로드 안내 카드) ·
  쓰이지 않던 VisionSetup 라벨링 · 학습 코드(AnnotationView/ViewModel · AnnotationService · TrainingService · Models/Annotation) ·
  WPF 앱만 쓰던 VMS.Core 코드(ModelUpload/DatasetDownload VM · ILabelingDialogService · DatasetRegistryClient · TrainingExportClasses · AnnotationService · TrainingService · RegistryTaskType · Models/Annotation · ModelRegistryClient 업로드 메서드) 와 그 시험.
- 남긴 것: 수확 `<Exclude>` 두 줄(빌드 PC 의 옛 출력물 방어), `VMS.Core.Contracts` 의 학습 규약(TrainingOutputParser · TrainingArgumentBuilder · TrainingConfig — MLOps 워커가 씀).
- 도움말: Detection · Classify · Anomaly · RF-DETR-seg 의 "VMS.DeepLearning 에서 학습" 을 "MLOps 에서 학습 · [레지스트리…]" 로. 템플릿 갤러리 문구 2곳.
- 업그레이드: 메이저 업그레이드가 옛 제품을 통째로 지우므로 AI 학습 도구를 포함했던 PC 에서도 파일 · 레지스트리 마커가 함께 사라진다.

### 매뉴얼 반영

본문 src 는 이 PR 에서 고쳤다(10장 재작성 · 9.8 한 줄 = §71 반영). 릴리즈 때 `71_msi_weboption.png` 를 릴리즈 MSI 로 다시 찍고(`tools/capture-msi-weboption.ps1`, 체크박스 하나), docx/PDF · 제품설명서를 재생성한다(그림 3장 감소 예상: 06_deeplearning_full · ModelUpload · DatasetDownload).

## 76. v1.44.0 반영 — AI 학습 도구 제거(§1 · §2 · §5 · §6 · §7 · §9.8 · 10장 · §13.4) · 설치 그림 · 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | §75(#570) 의 본문 src 전부 · §71(#566) 의 §9.8 한 줄 · 그림 `71_msi_weboption.png` 재캡처 · §13.4 문서 정보 · 머리글 · 제품설명서 §2.2 · §3 · 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.44.0(#570)과 함께 반영 대기 §75 · §71 을 docx/PDF 로 냈다. 설치 구성 선택 그림은 릴리즈 MSI(`VMS-1.44.0.msi`)를 `tools/capture-msi-weboption.ps1` 로 띄워 다시 찍었다
(715×557 동일 크기, 체크박스 하나 — 설치 전 단계에서 창만 닫으므로 시스템 변경 없음). 대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전 1.44.0.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 202쪽(204 → 202) · 그림 151장(154 → 151: `06_deeplearning_full` · `ModelUpload` · `DatasetDownload` 삭제) · 경고 0.
docx 본문에서 "VMS 1.44.0" · "딥러닝 모델 준비" · "OCR 합성 데이터로 학습하기" · §9.8 워커 문장 확인, "VMS.DeepLearning" · "AI 학습 도구" · "INSTALLAITOOLS" 0건. 제품설명서 docx 재생성(v1.44.0, 학습 도구 행 없음).

## 77. 모델 식별자 규약을 Contracts 로 — **매뉴얼 변경 없음**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 없음 |
| 변경 종류 | 구조 정리 (MLOps 연동 규약) |

### 무엇이 바뀌었나 (사내 기록)

- `DlModelIdentity`(검사 결과의 `DlModelVersion` 에 싣는 `mv:{32자}` · 50자 상한 · 경로 힌트)를 `VMS.Core` → `VMS.Core.Contracts` 로 옮겼다. 네임스페이스(`VMS.Core.Services`)가 같아 VMS 사용처는 그대로.
- MLOps 는 같은 규칙을 `ModelVersionTag` 로 따로 들고 있었다(§0-g ①). 한쪽만 바뀌면 모니터링의 모델별 불량률 집계가 조용히 빈다 — Contracts 1.45.0 을 받으면 MLOps 쪽 사본을 지우고 `DlModelIdentity.TryReadVersionId` 를 쓴다.
- 시험: `DlModelIdentityTests.Wire_format_is_pinned` — 알려진 GUID 의 바이트 단위 형식 · 공백 허용 · 대문자 16진 허용 · 접두 대문자(`MV:`) · 하이픈 형식 거부.

### 매뉴얼 반영

없음.

## 78. Hikrobot 카메라 노출 · 게인 적용 경로 정리 — **매뉴얼 변경 없음**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 없음 (Hikrobot 은 매뉴얼 하드웨어 호환 목록에 없고, 배포판에 SDK 미포함) |
| 변경 종류 | 결함 수정 (조건부 컴파일 코드) |

### 무엇이 바뀌었나 (사내 기록)

- `HikCameraAcquisition` 은 `HIK_AVAILABLE` 이 정의될 때만 컴파일된다(현재 어디서도 정의 안 함 · MvCamCtrl.NET 참조 없음). 그래서 `ApplyCameraParameters` 가 노출 · 게인을 스텝 설정으로 옮긴 뒤 없어진
  `CameraInfo.ExposureTime` · `Gain` 을 읽는 것이 숨어 있었다 — SDK 를 켜는 순간 빌드가 깨진다.
- 연결 때 한 번 넣던 그 메서드를 지우고, 다른 제조사와 같은 계약 `ApplySettingsAsync(exposureUs, gain)` 를 구현했다 — VMS 촬영 · VisionSetup 촬영 직전에 스텝 설정이 들어온다.
  ExposureAuto · GainAuto 를 끄고 ExposureTime(µs) · Gain(dB) float 노드에 쓴다. 게인 실패는 전체 실패로 치지 않는다(Basler · Mech-Eye 와 같은 규칙). 쓰지 않던 `_camera` 필드 제거.
- 확인: SDK 모양을 흉내 낸 스텁(MvCamCtrl.NET 의 쓰는 멤버만)과 `HIK_AVAILABLE` 로 임시 프로젝트를 만들어 컴파일 — 고치기 전 판은 위 네 줄에서만 CS1061, 고친 판은 오류 0. 실제 SDK · 카메라 실기 확인은 Hikrobot 현장이 생길 때.

### 매뉴얼 반영

없음.

## 79. v1.45.0 반영 — 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | §13.4 문서 정보 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.45.0 은 #572(모델 식별자 규약 Contracts 이전, §77) · #573(Hikrobot 노출 · 게인 경로, §78) 로 둘 다 매뉴얼 변경 없음 — 본문은 그대로다.
대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전만 1.45.0 으로. VMS.Core.Contracts 1.45.0 을 로컬 피드에 pack(MLOps 가 ModelVersionTag 를 지우고 DlModelIdentity 를 쓴다).

### 매뉴얼 반영 (완료)

docx/PDF 재생성 202쪽(변동 없음) · 그림 151장 · 경고 0. docx 본문의 "VMS 1.45.0" 을 document.xml 에서 확인. 제품설명서 docx 재생성(v1.45.0).

## 80. MLOps 양품 샘플 비율을 재시작해도 이어 세기 — **매뉴얼 변경 없음**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | 없음 (§4 이미지 저장 설정의 "양품 샘플 비율(N 장에 1 장)" 서술과 이제 일치) |
| 변경 종류 | 결함 수정 (백로그 §0-h "OK 샘플 첫 장 즉시 전송") |

### 무엇이 바뀌었나 (사내 기록)

- `OkSampler` 가 센 수를 메모리에만 두어, VMS 를 다시 켤 때마다 0 부터 세고 재시작마다 첫 양품을 바로 보냈다. 하루에 여러 번 켜고 끄는 라인은 양품 사진이 정한 비율보다 많이 쌓였다.
- 센 수를 큐 폴더의 `state/ok_sampler.json` 에 이어 둔다(통계 `stats.json` 과 같은 하위 폴더 — 큐 폴더 바로 아래 두면 드레인이 큐 항목으로 읽어 지운다).
  쓰기는 고른 장 · 50 장마다 · 종료(Dispose) 때만 — 검사마다 디스크를 건드리지 않는다. 비정상 종료 때는 최대 49 장 덜 센 채로 이어지며, 고른 장은 바로 기록하므로 같은 자리에서 다시 고르지 않는다.
  처음 세는 라인(파일 없음 · 깨진 파일)은 예전처럼 첫 양품을 바로 한 장 보낸다. 토글이 꺼져 있는 동안은 세지 않는다(그대로).
- Support Package 의 `mlops_upload_queue.txt` 에 "양품 샘플러 (ok_sampler.json)" 한 줄.
- 시험: 재시작 이어 세기 · 고른 장 즉시 기록 · 50 장마다 기록 · 파일 없음/깨짐 · 업로더 종료 시 기록(드레인 대상 밖) 5건.

### 매뉴얼 반영

없음.

## 81. v1.45.1 반영 — 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-21 |
| 대상 | §13.4 문서 정보 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.45.1 은 #575(MLOps 양품 샘플 비율 이어 세기, §80 — 매뉴얼 변경 없음) 하나라 본문은 그대로다. 대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전만 1.45.1 로.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 202쪽(변동 없음) · 그림 151장 · 경고 0. docx 본문의 "VMS 1.45.1" 을 document.xml 에서 확인. 제품설명서 docx 재생성(v1.45.1).

## 82. 시퀀스 "WO 완료 시" 분기 — 설비에 WO 완료 신호 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | §5.10 시퀀스 편집기(노드 표 · 절차) · §4 작업지시 완료 문단 |
| 변경 종류 | 기능 추가 (백로그 §0-q 추천 1순위, v1.42.2 "계획 초과품 미검사" 후속) |

### 무엇이 바뀌었나 (사내 기록)

- WO 완료는 Web 이 판정해 업로드 응답 · SignalR 로 알려 오고, 그 소식이 오면 AUTO RUN 은 사이클 경계에서 멈춘다(v1.42.2). 시퀀스는 WO 상태를 볼 수 없고 정지 때 실행할 노드도 없어, 설비는 완료를 모른 채 계획 초과 제품을 계속 넣었고 그 제품은 검사 없이 지나갔다.
- 노드 `WorkOrderComplete`(팔레트 "WO Complete", 연두색 깃발): 운전 흐름과 따로 두는 진입점. 뒤에 Output Action · Delay · End 만 한 줄로 잇는다.
- 실행 시점: `StopAfterCycleAsync(workOrderCompleted: true)` 정리 단계 — 결과 신호(OK/NG 등)를 지운 **뒤**, PLC 를 끊기 **전**. 같은 주소를 완료 신호로 써도 지워지지 않는다. 10초 한도. 경계 타임아웃(30초)으로 즉시 정지된 경우에도 실행. 수동 [정지] · 오류 정지 · AUTO RUN 이 아닐 때(Web 수동 완료 등)는 실행하지 않는다.
- 규칙 위반(진입점 2개 · 허용 외 노드 · 되돌아가는 연결)은 출력 전에 전체를 확인해 아무것도 내보내지 않고 System Log 오류. 운전 흐름에서 진입점으로 들어오는 선은 End 처럼 끝나고, 운전 시작 시 연결 점검이 오류로 알린다.
- 편집기: 진입점은 하나만 추가 · 진입점으로 들어가는 연결 거부 · 저장 시 규칙 위반을 상태줄에 경고 · 속성 패널 안내 · 도움말 `SequenceNode_WorkOrderComplete`.
- System Log: 성공 "WO 완료 신호를 설비에 보냈습니다 (시퀀스 'WO 완료 시' 분기)." · 감사 로그 `WorkOrderCompleteBranch`.
- 시험 7건(`WorkOrderCompleteBranchTests`).

### 매뉴얼 반영 (완료 2026-10-22 — §5.10 노드 표 행 · 절차 한 항목 · §4.3 WO 칩 한 줄. dlg_Sequence.png 재캡처는 생략)

- §5.10 노드 표에 행 추가: "WO Complete — 작업지시 완료로 자동 운전이 멈출 때 한 번만 실행되는 별도 시작점. 뒤에 Output Action · Delay 를 이어 설비에 완료 신호(펄스: ON → Delay → OFF). 운전 흐름과 잇지 않으며 하나만 둡니다. 수동 정지 · 오류 정지에서는 실행되지 않습니다."
- §5.10 절차에 한 줄: 레벨 신호로 쓰면 Start 다음에 그 출력을 OFF 하는 Output Action 을 둔다.
- §4 작업지시 완료 문단(계획 수량 도달 → 자동 정지)에 "시퀀스에 WO Complete 를 두면 이때 설비에 완료 신호가 나갑니다(§5.10)" 한 줄.
- 그림: dlg_Sequence.png 는 팔레트 맨 아래에 항목이 하나 늘 뿐이라 재캡처 선택.

## 83. Web 끊김 중 사이클 결과 보존 · WO 해제 후 이전 WO 집계 방지 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | §12 문제 조치(업로드 큐 행) — 한 줄 |
| 변경 종류 | 결함 수정 2건 (Web 부분 사용 검토에서 발견, 백로그 §0-q) |

### 무엇이 바뀌었나 (사내 기록)

1. **Web 레시피 ID 를 모르는 사이클이 버려지던 것** — 사이클 업로드는 `CurrentRecipeId > 0` 일 때만 했고, 0 이면 업로드도 큐 저장도 하지 않았다(`InspectionService.FlushCycleResultAsync`). 기동 · 레시피 전환 순간 Web 이 끊겨 있으면 ID 가 0 으로 남아, Web 이 돌아와도 그 사이 검사 이력 · WO 수량이 영영 빠졌다(로컬 이력에만 남음).
   - `ParameterSyncService.DesiredRecipeName` — 운전 레시피 이름(MainViewModel `EnsureWebParamCacheAsync` 가 설정).
   - `UploadForPendingRecipeAsync` — 목록에 이름이 있으면 그 ID 로 바로 올리고, 목록을 못 받았으면 큐 파일에 `pendingRecipeName` 을 달아 넣는다. 목록을 받아 봤는데 이름이 없으면(Web 에 없는 레시피) 예전처럼 올리지 않는다 — 큐 맨 앞을 막지 않기 위해.
   - 드레인: `pendingRecipeName` 항목은 보내기 전에 이름 → ID(없으면 목록을 한 번 새로 받음). Web 이 안 되면 멈추고 다음 tick, Web 은 되는데 이름이 없으면 `NotRegisteredGrace`(30분) 동안 기다렸다 `rejected\`. `pendingRecipeName` 은 `WhenWritingNull` 이라 ID 로 바뀐 뒤에는 Web 으로 나가지 않는다.
   - 1분 주기 동기화: `CurrentRecipeId == 0` 이면 이름으로 다시 찾아 파라미터까지 받는다 — 이후 사이클은 바로 올라간다.
   - 한계: ID 를 모르는 동안은 파라미터 연동 측정값을 모으지 못하므로(코드 → 판정이 캐시 기준) 큐에 쌓이는 것은 판정(OK/NG) · 추적 필드 · 피처뿐이다. SPC 측정값은 그 구간만 빈다.
2. **WO 해제 뒤 이전 WO 로 집계** — `SelectedWorkOrder = null`(WO 완료 · 해제)일 때 `LotIdText` 만 비우고 `WorkOrderIdText` 는 남겨, 업로드 컨텍스트(`syncService.WorkOrderId`)에 이전 WO 가 남았다. 이제 함께 비운다.
- 시험: `PendingRecipeUploadTests` 5건(Web 끊김 → 이름으로 큐 → 복구 후 ID 로 전송 · Web 에 없는 레시피는 큐에 안 넣음 · 이름을 알면 바로 전송 · 이름 없음 유예 후 rejected · 주기 재연결). 시험용 `ParameterSyncService` 내부 생성자(HttpMessageHandler · 큐 폴더 · 타이머 끔).

### 매뉴얼 반영 (완료 2026-10-22 — §12 업로드 큐 행 한 문장, §8 은 서술 그대로)

- §12 "결과가 서버에 안 올라감" 행(`upload_queue\` · `rejected\`)에 한 문장: "Web 에 등록되지 않은 레시피 이름으로 쌓인 결과는 30분 뒤 `rejected\` 로 옮겨집니다 — 레시피를 Web 에 등록했는지 확인하세요."
- §8 오프라인 복구 행은 서술 그대로(이제 레시피 연결 전 구간도 포함).

## 84. 생산 관리 스위치 — 작업자 로그인 필수 · 작업지시 선택 필수 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | §3 시스템 설정 마법사 2단계(표 두 행 · 그림) · §4 운전 순서 문단 |
| 변경 종류 | 기능 추가 (사용자 결정 2026-10-22 "스위치 두 개") |

### 무엇이 바뀌었나 (사내 기록)

- Web 주소를 넣으면(작업자 로그인 서비스가 생기면) AUTO RUN 에 작업자 로그인 + WO 선택이 항상 필수였다(`CanStartStop`). 업로드 경로와 Web API 는 WO · 작업자 없이도 받으므로(Web 은 WO 가 없으면 수량 집계만 건너뛴다) 막는 곳은 이 게이트 하나였고, Web 의 레시피 파라미터 · 생산 이력 · 품질 · 설비 관리만 쓰려는 라인은 운전할 수 없었다.
- `system_config` 루트 `requireOperatorLogin` · `requireWorkOrder` — 둘 다 기본 `true`(종전 동작). 단독 모드에서는 무시. VMS · AppSetup 두 모델에 같은 키(병합 저장이라 서로 지우지 않음).
- WO 목록은 작업자 로그인으로 조회하므로 WO 필수는 로그인 필수일 때만 의미 — AppSetup 에서 로그인을 끄면 WO 필수도 꺼지고 비활성, 저장 · 로드 모두 `로그인 && WO` 로 정규화.
- VMS `ProductionGate`(record struct) — `CanStartStop` · `CanOperateCamera` · `CanGrabCamera` · `CameraOperateBlockReason` · `CanLeadOrAbove` · `CanSupervisor` 공용. 로그인 필수를 끄면 작업자 역할(Lead · Supervisor) 메뉴 제한도 걸지 않는다 — 단독 모드처럼 시스템 사용자 권한(`StartStopGate`)만. 작업자는 원하면 로그인할 수 있고 그때는 결과에 작업자가 실린다(헤더 로그인 칩 · 작업지시 버튼은 Web 연동이면 그대로 보임).
- WO 를 골랐다면 필수 여부와 관계없이 Planned · InProgress 여야 한다(종전과 같음 — 완료 · 마감 WO 로 올리면 수량이 오르지 않는다).
- WO 없이 운전하면 WO 수량 · 완료 자동 정지 · "WO 완료 시" 시퀀스 분기(§82)는 동작하지 않는다(정상).
- 시험: `ProductionGateTests` 7건 · `ProductionGateSettingsTests` 4건(AppSetup).

### 매뉴얼 반영 (완료 2026-10-22 — §3.3 표 두 행 + 컨트롤 그림 2장 · 2단계 전체 그림 재캡처(격리 인스턴스 기본값) · §4.3 순서 문단 · AUTO RUN 조건 · Grab/Live 툴팁 · External Tools 2곳 · §4.9 구분 문단)

- §3 2단계 표: "생산 관리 — 작업자 로그인 필수" · "작업지시 선택 필수" 두 행(그림 `as_ctl` 컨트롤 캡처 — `--capture-controls`, 2단계 전체 그림 `--capture-fullpage` 재캡처). 설명: "끄면 해당 항목 없이 AUTO RUN 할 수 있습니다. 작업지시는 작업자 로그인 후에 고르므로, 로그인을 끄면 작업지시 필수도 꺼집니다. 작업지시 없이 운전하면 작업지시 수량은 집계되지 않습니다."
- §4 헤더 칩 순서 문단("작업자 로그인 → 작업지시 선택 → 레시피 확인 → 검사 시작") 뒤에 한 줄: "시스템 설정의 생산 관리에서 작업자 로그인 · 작업지시 선택을 필수에서 뺄 수 있습니다(§3) — 그때는 해당 단계를 건너뛰고 [AUTO RUN] 을 누릅니다."
- §4 단독 모드 절(Web 미사용)과 구분: 단독은 Web 기능 전체가 꺼지고, 생산 관리 스위치는 Web 기능은 그대로 두고 운전 조건만 바꾼다.

## 85. v1.46.0 반영 — 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | §13.4 문서 정보 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.46.0 은 #577(시퀀스 "WO 완료 시" 분기, §82) · #578(Web 끊김 중 사이클 결과 보존 · WO 해제 후 이전 WO 집계 방지, §83) · #579(생산 관리 스위치, §84). 세 건의 본문 반영은 §82 · §83 · §84 에 대기로 남기고, 이번에는 대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전만 1.46.0 으로.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 202쪽(변동 없음) · 그림 151장 · 경고 0. docx 본문의 "VMS 1.46.0" 을 document.xml 에서 확인. 제품설명서 docx 재생성(v1.46.0).

## 86. v1.46.0 본문 반영 — §82 · §83 · §84 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | §3.3 · §4.3 · §4.5 · §4.6 · §4.9 · §4.12 · §5.10 · §12 |
| 변경 종류 | 매뉴얼 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.46.0 의 세 건(§82 WO Complete · §83 업로드 큐 · §84 생산 관리 스위치)을 본문에 반영했다. 2단계 그림은 `VMS.AppSetup.exe --instance mancap146 --capture-controls / --capture-fullpage` 로 다시 찍었다 — dev PC 기본 인스턴스 `system_config.json` 에 두 스위치가 `false` 로 저장돼 있어 기본 인스턴스로 찍으면 꺼진 채로 나온다. 격리 인스턴스(설정 없음)라 2단계 전체 그림의 값도 기본값(BODA Vision System · 192.168.0.1 · Client Index 1 · Web SSO 해제)으로 바뀌었다. 표의 기존 컨트롤 그림(OP102 등)은 그대로 둠.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 204쪽(+2, 2단계 표 두 행 · 전체 그림 길어짐) · 그림 151장 · 경고 0 · docx media 214→216(컨트롤 그림 2장). 새 문장 6종을 document.xml 에서 확인, 22쪽 표 렌더 육안 확인.

## 87. 레시피 이름이 Web 과 맞지 않을 때 직전 레시피로 결과가 올라가던 결함 — **매뉴얼 변경 없음**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | — (System Log 문구만) |
| 변경 종류 | 결함 수정 (Web 부분 사용 검토 조사 3, 백로그 §0-q) |

### 무엇이 바뀌었나 (사내 기록)

- `MainViewModel.EnsureWebParamCacheAsync` 는 운전 레시피 이름이 Web 목록에 없거나, 목록을 못 받았거나(Web 끊김), `LoadRecipeAsync` 가 실패하면 그냥 돌아와 `ParameterSyncService.CurrentRecipeId` 와 파라미터 캐시가 **직전 레시피 것으로 남았다**. 그 상태의 사이클은 `FlushCycleResultAsync` 가 직전 레시피 ID 로 업로드(Web 이력 · WO 레시피 줄 집계가 엉뚱한 레시피로)하고, `RecordLocalInspection` 은 Recent Inspections 에 직전 Web 레시피 이름을 찍었다. 판정은 이 캐시를 쓰지 않아 OK/NG 는 영향 없음.
- 이름 매칭을 서비스로 옮김: `ParameterSyncService.LinkRecipeByNameAsync(name)` → `RecipeLinkResult`(Linked · AlreadyLinked · NotOnWeb · WebUnavailable · LoadFailed · NoRecipe · Superseded). 목록에 없으면 한 번 새로 받아 본다(Web 에 막 추가된 레시피). 연결하지 못하면 `ClearCurrentRecipe()` 로 ID 0 · 캐시 비움 → #578 의 이름 큐 경로를 탄다(Web 끊김 = 이름으로 큐, 미등록 = 올리지 않음). 1 분 주기 `TryResolveDesiredRecipeAsync` 가 이름으로 다시 연결한다.
- 경합: 레시피를 바꾸거나 비울 때마다 세대 번호(`_recipeGeneration`)를 올리고, 파라미터 응답은 받기 시작한 세대가 그대로일 때만 반영한다. 주기 동기화(`SyncAsync`)가 직전 레시피를 받기 시작한 뒤 레시피를 바꾸면 그 응답이 바꾼 연결을 덮어 되살리던 틈, 빠르게 두 번 바꿀 때 먼저 시작한 호출의 실패가 나중 연결을 지우던 틈을 막는다(`Superseded`).
- 연결을 다시 맞추지 않던 경로 3곳에 호출 추가: 사이드 패널 [New] · [Import] · 운전 레시피 [Delete](→ NoRecipe 로 비움).
- System Log: 미등록 "… Web 레시피 목록에 없습니다 — 검사 결과가 Web 에 올라가지 않고 …" · Web 끊김 "Web 레시피 목록을 받지 못했습니다 — Web 이 연결되면 '…' 으로 다시 찾고, 그 사이 검사 결과는 보관했다가 올립니다." · 파라미터 실패 "… 1 분 뒤 다시 시도합니다." · 직전 연결 해제 "직전 Web 레시피(Web ID n) 연결을 끊었습니다 …".
- 시험: `RecipeLinkTests` 8건(미등록 · Web 끊김 → 새 이름으로 큐 · 파라미터 실패 후 주기 재연결 · 목록 갱신 후 발견 · 같은 레시피 재요청 무로드 · 레시피 없음 · 주기 동기화 경합 · 연속 전환 경합).

### 매뉴얼 반영

없음 — 매뉴얼은 "작업지시를 고르면 그 레시피로 Web 파라미터가 연결된다" 는 정상 동작만 서술한다.

## 88. PLC Recipe Change 가 Web 레시피를 Index 로 고르던 결함 — **매뉴얼 변경 없음**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | — |
| 변경 종류 | 결함 수정 (Web 부분 사용 검토 조사 4, 백로그 §0-q) |

### 무엇이 바뀌었나 (사내 기록)

- `App.xaml.cs` `recipeChangeByIndexFunc` 는 PLC Index 로 로컬 레시피(`RecipeService.GetRecipeList()` = 레시피 폴더 `Directory.GetFiles` 순)를 열고, Web 연결은 `SyncRecipesAsync` 후 **Web 목록의 같은 Index**(`/api/parameters/sync/recipes/{clientIndex}` — ORDER BY 없는 DB 순, 다른 PC 레시피 포함)로 `LoadRecipeAsync` 했다. 두 목록 순서가 다르면 로컬은 B 를 검사하면서 Web 은 X 에 연결돼, B 의 결과가 X 로 올라갔다. 같은 순서로 등록하고 Web 에만 있는 레시피가 없으면 우연히 맞아 드러나지 않는다. 이 경로는 `DesiredRecipeName` 도 갱신하지 않아, Web 끊김 중 결과가 직전 레시피 이름으로 큐에 갔다(#578 · #582 경로 밖).
- 이제 로컬 레시피를 연 뒤 `MainViewModel.RelinkWebRecipeAsync()`(= `EnsureWebParamCacheAsync` → `LinkRecipeByNameAsync`, §87)로 **이름**으로 연결한다. 로컬을 Index 로 여는 동작은 그대로.
- `LinkRecipeByNameAsync` 는 다른 이름으로 바꿀 때 목록 · 파라미터를 받기 **전에** 직전 연결을 비운다. 시퀀스는 Dispatcher 호출을 기다리지 않고 다음 트리거로 가므로, 받는 몇 초 사이에 끝난 사이클이 직전 레시피 ID 로 올라가던 틈 — 이제 그 사이클은 새 이름으로 큐(Web 끊김) 또는 목록에 있는 ID 로 바로 전송.
- 시험: `RecipeLinkTests` +2(전환 중 직전 연결 즉시 해제 · Web 목록 순서 무관).

### 매뉴얼 반영

없음 — §5.10 Recipe Change "Index 를 읽어 레시피를 전환" 서술은 그대로 맞다.

## 89. v1.46.1 반영 — 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | §13.4 문서 정보 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.46.1 은 #582(레시피 이름이 Web 과 맞지 않을 때 직전 레시피로 결과가 올라가던 결함, §87) · #583(PLC Recipe Change 가 Web 레시피를 Index 로 고르던 결함, §88) — 둘 다 매뉴얼 변경 없음. 대상 소프트웨어(§13.4 · 머리글 · `gen_appendix.py`)와 제품설명서 제품 버전만 1.46.1 로.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 204쪽(변동 없음) · 그림 151장 · 경고 0. docx 본문의 "VMS 1.46.1" 을 document.xml 에서 확인. 제품설명서 docx 재생성(v1.46.1).

## 90. 마법사를 마치지 않은 설정 파일이면 마법사를 띄움 · Web 서버 키가 없으면 Web 미사용 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | §2.2 "설치 후 처음 실행하면" · §3 도입 "최초 실행 자동" · §4.1 시작 |
| 변경 종류 | 결함 수정 (Web 부분 사용 검토 조사, 백로그 §0-q) |

### 무엇이 바뀌었나 (사내 기록)

- VMS 런타임 `SystemConfiguration.WebServerUrl` 기본값이 `http://localhost:5292` 라, `system_config.json` 에 `webServerUrl` 키가 없으면 Web 연동 모드(작업자 로그인 · 작업지시 필수, 하트비트 · 업로드 대상 localhost)로 운전했다. 같은 파일을 읽는 `SystemConfigReader` · `WebSsoConfig` · `StartupHealthCheck` 는 키가 없으면 빈 값(미사용)으로 봐서 앱마다 해석이 갈렸다.
- 키가 빠지는 실제 경로: VisionSetup `OnnxSettingsService.Save` 는 파일이 없으면 ONNX 키만 든 새 파일을 만든다. 새 PC 에서 마법사보다 VisionSetup 을 먼저 열어 ONNX 설정을 저장하면, VMS 최초 실행 감지(`TryLaunchInitialSetup` — 파일 존재만 봄)를 지나 마법사 없이 시작했다(Release 는 securityMode 도 없어 보안 정책 오류로 멈추지만, 환경 변수 `BODA_VMS_SECURITY_MODE` 를 둔 PC 는 그대로 진행). 손으로 편집하다 키를 지운 경우도 같다.
- 수정: ① `SystemConfigReader.IsSetupCompleted()` — 파일이 있고 `webServerUrl` 키가 있으면(값이 빈 단독 모드 포함) 마법사를 마친 파일. 마법사는 이 키를 항상 쓴다. 최초 실행 감지가 이것을 보고, 마치지 않은 파일이면 "시스템 설정이 끝나지 않았습니다 …" 안내 후 마법사 실행 · VMS 종료(마법사는 SystemConfigMerge 로 기존 키를 보존). ② `SystemConfiguration.WebServerUrl` 기본값 빈 문자열 — 마법사를 띄우지 못했을 때(AppSetup.exe 없음 등) localhost 대신 Web 없이 운전하고 System Log 경고 "시스템 설정 파일에 Web 서버 설정이 없습니다 …".
- 마법사가 저장한 파일(키 있음)은 동작 변화 없음.
- 시험: `SystemConfigReaderTests` +4(HasKey) · `ConfigurationServiceIntegrationTests` +2(키 없음 = 빈 값 · 마법사 값 유지).

### 매뉴얼 반영 (완료 2026-10-22 — 아래 문장 그대로, v1.46.2 매뉴얼)

- §2.2 "설치 후 처음 실행하면" 문단 끝에: "설정 파일이 있어도 마법사를 끝까지 저장하지 않은 것이면 \"시스템 설정이 끝나지 않았습니다\" 안내와 함께 마법사가 열립니다."
- §3 도입 "최초 실행 자동" 항목: "(설정 파일이 없으면)" → "(설정 파일이 없거나 마법사를 마치지 않았으면)".
- §4.1 시작 항목: "설정 파일이 없으면" → "설정 파일이 없거나 마법사를 마치지 않았으면", 안내 문구 두 가지 병기.

## 91. 보안 정책이 Web 연동을 막으면 상태바에 "Web 차단" 표시 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | §4.7 상태바 표 Web 행 · §12 "Web 이 빨강" 행 |
| 변경 종류 | 결함 수정 (Web 부분 사용 검토 조사, 백로그 §0-q) |

### 무엇이 바뀌었나 (사내 기록)

- Production 모드 + 원격 http `webServerUrl` 이면 `InsecureUrlGuard.Check` 가 웹 서비스 생성자마다 예외를 던져 전부 null 이 됐다. `MainViewModel` 은 `_operatorAuthService == null` 을 단독 모드로 보므로 상태바 Web 칩이 회색 "단독 모드 (Web 미사용)" — 설정 잘못이 의도된 구성처럼 보였다. 시작 때 경고 창(ParameterSyncService 생성 실패 catch)은 떴지만 닫으면 화면에 단서가 없었다.
- 수정: App 이 웹 서비스를 만들기 전에 `InsecureUrlGuard.Check` 를 한 번 돌려, 막히면 `webIntegrated = false`(서비스 생성 생략 — 생성자마다 실패하던 것 정리) + System Log 오류 + 경고 창(문구에 작업자 로그인 · 작업지시 추가) + `MainViewModel.SetWebBlocked(사유)`. VM: `IsWebBlocked` · `WebBlockedReason`, `IsStandaloneMode` 는 차단이면 false. 상태바: 빨간 점 · 빨간 글자 "Web 차단 (보안 정책 — https 필요)" · 툴팁 = 사유. 좌석 임대(`LicenseClient`) 조건도 `webIntegrated` 로(차단 때 생성 실패 반복 제거).
- 동작은 그대로: 웹 서비스가 없으므로 작업자 로그인 · 작업지시 없이 운전하고 결과는 로컬 이력에만 남는다(차단 시 AUTO RUN 을 막을지는 별도 판단).
- 시험: VM 하네스가 없어(WPF) 빌드 + 기존 시험으로 확인. 실화면은 Production + 원격 http 인스턴스로 확인 필요.

### 매뉴얼 반영 (완료 2026-10-22 — 아래 문장 그대로, v1.46.2 매뉴얼)

- §4.7 상태바 표 Web 행: "… · 단독 모드 (Web 미사용)(회색 — 고장 아님)" 뒤에 " · **Web 차단 (보안 정책 — https 필요)**(빨강 — Production 모드에서 원격 http 주소, 칩에 마우스를 올리면 사유)".
- §12 "VMS 상태바 Web 이 빨강" 행 ③: "시작 시 \"Web 연동 경고\" 창이 떴다면 이 경우입니다" → "상태바가 \"Web 차단\" 이고 시작 시 \"Web 연동 경고\" 창이 떴다면 이 경우입니다".

## 92. v1.46.2 반영 — §90 · §91 본문 · 대상 SW · 제품설명서 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-22 |
| 대상 | §2.2 · §3 · §4.1 · §4.7 · §12 · §13.4 · 머리글 · 제품설명서 제품 버전 |
| 변경 종류 | 릴리즈 반영 |

### 무엇이 바뀌었나 (사내 기록)

v1.46.2 는 #585(마법사를 마치지 않은 설정 파일이면 마법사, §90) · #586(보안 정책 차단 시 상태바 "Web 차단", §91). 두 건의 본문을 반영하고 대상 소프트웨어 · 제품설명서 제품 버전을 1.46.2 로. §12 "Web 이 빨강" 행 제목에도 "Web 차단" 을 병기했다.

### 매뉴얼 반영 (완료)

docx/PDF 재생성 204쪽(변동 없음) · 그림 151장 · 경고 0. 새 문장("시스템 설정이 끝나지 않았습니다" · "마법사를 마치지 않았으면" · "Web 차단 (보안 정책") 과 "VMS 1.46.2" 를 document.xml 에서 확인. 제품설명서 docx 재생성(v1.46.2).

## 93. YOLOv8-seg 를 도구 팔레트 · 예제 템플릿에서 숨김 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-23 |
| 대상 | §5 결과 판정 표 · 예제 템플릿 표 · §6.11 Deep Learning(YOLOv8-seg 절 삭제 · RF-DETR-seg · Segmentation · Mask Crop 문구) · §7.9 그림 · §10 도입 · §13 부록 B 파라미터 표 · 제품설명서 팔레트 39종 |
| 변경 종류 | 기능 정리 (GS 시험 범위 결정) |

### 무엇이 바뀌었나 (사내 기록)

- GS 재신청 범위 검토(2026-10-23)에서 YOLOv8-seg 는 시험 모델이 없어(학습하려면 AGPL 프레임워크 필요, 시험 모델은 Apache-2.0 / BSD 계열만 쓰기로 함) **시험 범위 제외 + 팔레트 숨김**으로 사용자 결정. 인스턴스 분할은 RF-DETR-seg 가 같은 일을 한다.
- 코드: `MainViewModel.InitializeToolTree` 에서 항목 삭제. `RecipeTemplateCatalog` 의 `pc-dl-detect` 를 `RfdetrSegTool`(OutputMaskImage 켬)으로 교체 + 다이어그램 PNG 재생성. 도움말(RF-DETR-seg · Mask Crop) · Mask Crop 설정 패널 안내 문구에서 YOLOv8-seg → RF-DETR-seg.
- 남긴 것: `YoloSegTool` 클래스 · 직렬화 · `VisionService.CreateTool` · 설정 패널 · 도움말 — 이 도구가 든 기존 레시피를 열고 실행하기 위해. `GetAvailableTools` 에도 남겨 직렬화 왕복 테스트가 계속 순회한다.
- 시험: `ToolPaletteCategoryTests.Palette_HidesYoloSeg_ButLegacyRecipesStillLoad`(팔레트 · 템플릿에 없음 + 직렬화 왕복 · 생성 가능).
- 매뉴얼 생성기: `extract_tool_params.py` CORE 에서 YOLO Segmentation 삭제 → `_tool_params.json` 41 → 40 도구(YOLO 행만 빠짐, 나머지 동일 확인). `gen_tools_chapter.py` ORDER · `tools_prose.json` 에서 삭제.

### 매뉴얼 반영 (완료 2026-10-23 — 다음 릴리즈 매뉴얼)

- §5 결과 판정 표: "Detection · Segmentation · YOLOv8-seg · RF-DETR-seg" → "Detection · Segmentation · RF-DETR-seg".
- §5 예제 템플릿 표 · §7.9 그림 캡션: "YOLOv8-seg(마스크 출력) → Mask Crop → Cluster" → "RF-DETR-seg(마스크 출력) → …", 그림 `templates/pc-dl-detect.png` 교체.
- §6.11: YOLOv8-seg 절 삭제(패널 그림 31_YOLOv8-seg 빠짐). RF-DETR-seg 절 — "YOLOv8-seg 와 하는 일은 같고 …" 문장을 "Output Mask Image 를 켜면 인스턴스 합집합 마스크가 다음 도구로 넘어가 PointCloud Mask Crop 과 연결할 수 있습니다(3D 객체 검출)." 로, 결과 값을 키 목록으로, 템플릿 안내 한 줄 추가. Segmentation · Mask Crop 의 YOLOv8-seg 언급 → RF-DETR-seg.
- §10 도입: 딥러닝 검사 도구 목록에서 YOLOv8-seg 삭제. §13 부록 B: YOLO Segmentation 표 삭제.
- 제품설명서: 팔레트 "15 카테고리 · 40종" → 39종, TP-11 Deep Learning 5종.
- docx/PDF 재생성 203쪽(−1) · 그림 150장(−1) · 경고 0. document.xml 에 YOLOv8-seg 도구 언급 없음(Detection 의 "YOLOv8/v11 형식도 자동 판별" 은 검출 모델 형식 설명이라 유지).

## 94. Ensemble 팔레트 추가 · 6장 PointCloud Line Fit · Ensemble 절 · VisionSetup 그림 재캡처 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-23 |
| 대상 | §1 도구 수 · §5 메인 화면 그림 · 메뉴 바 행 · 판정 규칙 표 · 템플릿 갤러리 그림 · §6.10 PointCloud Line Fit 절 · §6.12 Ensemble 절 · §7.3 그림 캡션 · 제품설명서 팔레트 40종 |
| 변경 종류 | 기능 보완 + 매뉴얼 · 제품 불일치 정리 (GS 재신청 검토) |

### 무엇이 바뀌었나 (사내 기록)

- **Ensemble 이 팔레트에 없었다** — 도구 · 설정 화면 · 도움말 · 매뉴얼 부록(Judgment)은 있었고 `GetAvailableTools` 에도 Deep Learning 으로 올라 있었지만 `InitializeToolTree` 에만 빠져, 새로 놓을 수 없고 이 도구가 든 레시피를 불러와야만 썼다(GS 시험자료 Ensemble 레시피가 그 경로). 팔레트 Judgment 에 Result 다음으로 추가하고 `GetAvailableTools` 도 Judgment 로 옮김.
- 반대쪽 누락도 발견: `GetAvailableTools` 에 PointCloud Deviation 이 없어 직렬화 왕복 테스트가 이 도구를 돌지 않았다 → 추가(왕복 통과).
- 시험: `Palette_ListsEveryAvailableTool_ExceptHidden` — 팔레트 도구 집합 = 지원 도구 집합 − YOLOv8-seg(숨김). 앞으로 한쪽에만 넣으면 실패한다.
- 매뉴얼 불일치 2건: ① 6장에 PointCloud Line Fit 절이 없었다(v1.42.7 추가 때 `gen_tools_chapter.py` ORDER · `tools_prose.json` 누락, 부록 표에만 있음 — 6장 도구 절 38개). ② §5 메인 화면 그림 `vs/full_main_scene.png` 가 v1.44.0 이전 캡처라 없어진 "Deep Learning" 메뉴가 보였고 메뉴 바 행에도 적혀 있었다. 템플릿 갤러리 그림 `vs/dlg_TemplateGallery.png` 에는 #588 에서 바꾼 YOLOv8-seg 다이어그램이 남아 있었다.
- 캡처: Debug VisionSetup `--instance mancap` (기본 인스턴스 system_config 복사 — 카메라 등록이 없으면 레시피 로드 시 "미등록 카메라 참조" 경고 창이 떠 캡처가 멈춘다). 툴 패널 `--capture-toolpanels`(기존 그림과 바이트 동일 확인), 메인 화면 `--capture-fullpage` + 1/2 축소 — 옛 iPhone 캡처 레시피가 노트북 초기화로 없어 GS PatternMatch 레시피(스텝 1 Feature Match, PM02 회전 피팅)로 장면을 바꿈, 템플릿 갤러리 `--capture-dialogs`.

### 매뉴얼 반영 (완료 2026-10-23 — 다음 릴리즈 매뉴얼)

- §1: "39 종의 비전 도구" → "40 종" (두 곳).
- §5 메뉴 바 행: "… Sequence · Deep Learning · Batch Test..." → "… Sequence · Batch Test...". 메인 화면 그림 교체(GS PatternMatch 장면). 판정 규칙 표에 Ensemble 행 추가. 템플릿 갤러리 그림 교체.
- §6.10 3D Measurement 에 "PointCloud Line Fit — 3D 직선 피팅" 절(패널 그림 29_PointCloud_Line_Fit, 2단), §6.12 Judgment 에 "Ensemble — 딥러닝 판정 결합" 절(패널 그림 36_Ensemble) 추가. 쓰지 않는 31_YOLOv8-seg.png 삭제.
- §7.3 그림 캡션: "캡슐 하나를 학습하고 실행한 상태" → "피팅을 학습하고, 약 33° 돌아간 피팅을 찾은 상태".
- 제품설명서: 팔레트 15 카테고리 · 40종, TP-12 Judgment "Result / Ensemble (2종)".
- docx/PDF 재생성 205쪽(+2) · 그림 152장(+2) · 경고 0. 새 절 p110(Line Fit) · p118~119(Ensemble) 렌더 확인, document.xml 에 "Sequence · Deep Learning" · YOLOv8-seg 없음.

## 95. v1.47.0 대상 소프트웨어 · 동봉 Web 1.10.4 비밀번호 변경 메뉴 · MLOps 0.1.5 표기 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-23 |
| 대상 | 표지 · §2.2 · §2.3 · §2.4 · §8.1 · §13.4 · 제품설명서 |
| 변경 종류 | 버전 표기 + Web 메뉴 경로 (GS 재신청 제출 버전 정리) |

### 무엇이 바뀌었나 (사내 기록)

- VMS 1.47.0 = #588(YOLOv8-seg 숨김) · #589(Ensemble 팔레트) — feat 2건이라 MINOR.
- 동봉 Web 1.10.4 (Web #161): 사용자 메뉴(오른쪽 위 이름)에 [비밀번호 변경] 추가. 비밀번호 변경 화면 · API 는 2026-08-11 부터 있었지만 들어가는 길이 임시 비밀번호 로그인 시 자동 이동뿐이어서, §2.3 "첫 로그인 후 admin 비밀번호를 바꾸라" 는 안내를 따를 화면 경로가 없었다(주소 직접 입력만 가능). 1.10.4 에는 버전 없이 머지돼 있던 Web #158(MLOps 운영 결과 조회 401)도 포함.
- MLOps 표기가 0.1.2 에 머물러 있었다(서버 · 워커 0.1.5 는 2026-10-22 dev PC 반영).

### 매뉴얼 반영 (완료 2026-10-23)

- 표지 부제 · §13.4: 문서 날짜 2026-09-17 → 2026-10-23, 대상 SW VMS 1.47.0 · BODA.VMS.Web 1.10.4 · BODA.VMS.MLOps 0.1.5 (문서 버전 3.0 유지).
- §2.2: 예시 설치 파일 `VMS-1.39.2.msi` → `VMS-1.47.0.msi` (두 곳).
- §2.3 서명 키 경고: "첫 로그인 후에는 admin 비밀번호를 바꾸고(오른쪽 위 사용자 이름 → [비밀번호 변경], §8.1), …".
- §2.4: 학습 워커 설치 파일 `BODA-VMS-TrainWorker-0.1.2` → `0.1.5` (MSI · -offline 폴더).
- §8.1 비밀번호 변경: 첫 문장 "화면 오른쪽 위의 사용자 이름을 누르고 [비밀번호 변경] 을 고르면 언제든 비밀번호를 바꿀 수 있습니다." 추가.
- 제품설명서: 제품 버전 v1.47.0.
- docx/PDF 재생성 205쪽 · 그림 152장 · 경고 0. document.xml 에 1.10.3 · 0.1.2 · 1.39.2 없음.
- 산출 파일명은 그대로 `VMS_사용자매뉴얼_v2.0.docx/pdf`(문서 버전 3.0 과 다름 — 제출 파일명 변경은 사용자 판단).

## 96. 매뉴얼 산출 파일명 v2.0 → v3.0 — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-23 |
| 대상 | 산출 파일명만 (본문 변경 없음) |
| 변경 종류 | 제출 파일명 정리 |

- 표지 · 머리글 · §13.4 의 문서 버전은 3.0(2026-09-17 전면 개편)인데 산출 파일은 `VMS_사용자매뉴얼_v2.0.docx/pdf` 그대로였다(`gen_user_manual.js` 의 `MANUAL_OUT` 기본값). 사용자 결정으로 `VMS_사용자매뉴얼_v3.0.docx/pdf` 로 바꿈 — git mv(내용 동일, v1.47.0 기준 205쪽), 생성기 기본값 · README 산출물 표 갱신.
- 이 절 이전 기록의 `v2.0` 파일명은 당시 이름이라 그대로 둔다.

## 97. 도구 팔레트 이름 "Detection (YOLO)" → "Detection" (v1.47.1) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-23 |
| 대상 | §5 메인 화면 그림 · §6.11 Detection 절 제목 · 표지 · §2.2 · §13.4 · 제품설명서 |
| 변경 종류 | 제품 화면 문구 (GS 제출본 원칙 — 타사 제품명 금지) |

### 무엇이 바뀌었나 (사내 기록)

- 시험자료 재배치 확인 캡처에서 도구 팔레트에 "Detection (YOLO)" 가 보였다. 기본 학습 백본은 D-FINE 이고, 제품 화면에 타사 제품명을 쓰지 않는 원칙(§29 · §30)과도 어긋난다.
- 팔레트(`MainViewModel.InitializeToolTree`) · 표시 이름(`VisionService.GetToolDisplayName`) → "Detection". 함께: 예제 템플릿 "DL 객체 검출 판정" 설명의 "YOLO 객체 검출" → "딥러닝 객체 검출", Detection 설정 화면 Dot Cluster 툴팁 "YOLO가 검출한" → "검출한", AI 도우미 도구 표의 표시 이름. 검색 키워드 "YOLO" 와 모델 형식 설명(ONNX 규약 "D-FINE / YOLOv8·v11 자동 판별")은 형식 이름이라 유지(§93 과 같은 기준).
- 도구 인스턴스 기본 이름은 원래 "Detection" — 레시피 파일 · 시험자료에는 영향 없음. 숨긴 YOLOv8-seg(옛 레시피 호환)는 그대로.
- 시험: `Palette_ToolNames_DoNotCarryThirdPartyModelNames`. `ToolPaletteCategoryTests` 를 `VisionServiceSingleton` 컬렉션에 넣음(MainViewModel 이 싱글턴을 쓴다).

### 매뉴얼 반영 (완료 2026-10-23)

- §6.11 절 제목 "Detection — 딥러닝 객체 검출 (D-FINE · YOLO)" → "Detection — 딥러닝 객체 검출"(`tools_prose.json`). 패널 그림은 재캡처 결과 픽셀 동일 — 파일 이름만 `29_Detection_YOLO.png` → `29_Detection.png`.
- §5 메인 화면 그림 `vs/full_main_scene.png` 재캡처(같은 GS PatternMatch 장면, 팔레트 "Detection", 시험자료 레시피 층 배치 반영).
- 표지 · §13.4 대상 SW VMS 1.47.1, §2.2 예시 `VMS-1.47.1.msi`, 제품설명서 v1.47.1.
- docx/PDF 재생성 205쪽 · 그림 152장 · 경고 0. document.xml 에 "Detection (YOLO)" · "D-FINE · YOLO)" 없음.

## 98. 화면 캡처 보강 — 도구별 실행 예 40장 · 검사 운전 · VisionSetup 조작 · 기능 목록 대응표 (v1.47.1) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-24 |
| 대상 | §4.4 · §4.5 · §4.9 · §5.2 · §5.3 · §5.4 · §5.5 · 6장 도구 40절 · §13.4(신설) · §13.5 · 표지 날짜 |
| 변경 종류 | 그림 · 설명 보강 (SW 동작 변경 없음) |

### 무엇이 바뀌었나 (사내 기록)

- 사용자 요청: "각 항목에 대한 화면캡쳐, 기능 설명" 을 확실히. 6장은 도구마다 기본 상태 설정 패널 그림뿐이었고, §4.4 · §4.5 · §5.2~§5.5 는 그림이 없었으며, §4 메인 화면 그림은 이미지 · 집계가 빈 상태였다.
- **6장 "실행 예" 40장** — GS 시험 레시피 · 이미지를 실제로 실행한 화면(이미지 뷰 · Run Results · 그 레시피의 Tool Settings). 도구마다 패널 그림 바로 아래, 캡션에 그 실행의 결과 값. 합성 이미지 예제(Polar Unwrap · Photometric Stereo · 3D 합성 불량)는 캡션에 "합성" 표기. 생성기 `gen_tools_chapter.py` 의 `SCENES`.
- **§4 검사 운전** — 단독 모드에서 Measure 레시피를 [Open] → [Inspect] 로 7 장(OK 4 · NG 3) 검사한 상태: §4.4 KPI 스트립, §4.5 카메라 화면 + 조작 상자(NG 배지 · 결과 그림 · Run Results · NG History), §4.9 전체 화면. §4.5 에 "카메라 없이 이미지 파일로 검사하기" 절차 4 단계 추가(코드 확인: [Grab] 은 검사하지 않음, [Inspect] 가 KPI · NG History 갱신).
- **§5** — 메뉴 · 툴바(§5.2), Steps 표 + Camera Settings(§5.3), 점군 Point Cloud 탭(§5.4), 연결 3종이 보이는 작업 공간 · ROI 표시 편집(§5.5).
- **§13.4 기능 목록 — 설명 위치** 신설: 체크리스트 '기능 리스트' 65 항목 → 설명 절. 문서 정보는 §13.5 로.
- 캡처 도구(DEBUG 전용): VisionSetup `--capture-scenes`(env `VMS_CAPTURE_SCENES` 장면 목록 JSON — 레시피 · 스텝 · 이미지/.vpc · 도구 · post · showRoi · tab), VMS `--capture-inspect`(env `VMS_CAPTURE_RECIPE` · `VMS_CAPTURE_IMAGES`). VMS `CameraViewModel.OpenImage` 의 파일 표시 부분을 `LoadImageFile` 로 분리(동작 동일). 자르기 `pipeline/crop_tool_scenes.py` · `pipeline/crop_manual_figs.py`.
- 캡처 환경: `--instance mancap`(webServerUrl 빈 값 = 단독 모드, 운영 Web 무접촉), 3D 레시피용 카메라 `gs-mechmind-3d` 를 mancap system_config 에 등록(없으면 재연결 창에서 멈춤), 레시피는 시험자료 사본(`D:\Temp\mancap_scenes\recipes`)으로 실행 — 동결본 `D:\GS_TestData` 무변경.

### 캡처 중 발견 (→ §99 v1.47.2 에서 둘 다 수정)

- **합성 오버레이의 OK/NG 배지 겹침** — Geometry · Ensemble · PointCloud Cluster · PointCloud Deviation 은 자기 판정 배지를 같은 자리(18, 31)에 그린다. 한 스텝에 이런 도구가 둘 이상이면 Run All · VMS 검사 합성 이미지에 **마지막 도구의 배지만** 남아, 스텝이 NG 인데 이미지 배지는 OK 로 보일 수 있다(예: Measure 레시피 MS04 — Hole Pitch NG, 마지막 Block Angle OK → 배지 OK, 헤더 배지는 NG). 매뉴얼 그림은 마지막 장을 배지와 판정이 일치하는 MS05 로 찍었다.
- **Run Results 에 목록 값이 형식 이름으로 표시** — "Edges=System.Collections.Generic.List…", "TopN=…", "CaliperResults=…" 처럼 목록형 결과 값이 .NET 형식 이름으로 보인다(VisionSetup `FormatResultValue` · VMS `CameraViewModel.UpdateToolRunResults`).

### 매뉴얼 반영 (완료 2026-10-24)

- docx/PDF 재생성 **235쪽 · 그림 200장**(+48) · 경고 0, docx 24.7MB.

## 99. 결과 이미지 판정 글자 쌓기 · Run Results 목록 값 표시 (v1.47.2) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-24 |
| 대상 | §4.5 · §5.6 · 6장 실행 예 그림(35장 재캡처) · Ensemble 실행 예 캡션 · §4.4/§4.5/§4.9 그림 재캡처 · 표지 · §2.2 · §13.5 대상 SW · 제품설명서 |
| 변경 종류 | SW 동작 변경(표시만 — 판정 · 결과 값 · 기대 결과표 불변) |

### 무엇이 바뀌었나 (사내 기록)

- §98 캡처 중 발견한 결함 2건을 사용자 결정으로 수정, v1.47.2.
- **판정 글자 겹침** — 이미지 왼쪽 위에 판정 글자를 그리는 도구(Geometry 판정 배지 · Classify · Anomaly · Ensemble · OCR 인식 문자열 · Code Reader 등급/GS1 · Multi-Step Align 요약 상자)가 모두 (10, 30) 근처에 그려, 한 스텝 합성 이미지(VisionSetup Run All · VMS 검사)에 마지막 도구 것만 남았다. §98 의 "PointCloud Cluster · Deviation" 은 잘못 적은 것 — 두 도구는 왼쪽 위 배지를 그리지 않는다.
  - 도구가 그린 머리표 영역을 `VisionResult.HeaderRegions` 에 남기고(`VisionToolBase.PutHeaderText` · `AddHeaderRegion`), 새 합성기 `CompositeOverlayBuilder`(VisionService · InspectionService 공용)가 둘째 도구부터 머리표를 앞 것 아래로 4 px 간격으로 옮겨 붙인다.
  - 판정 테두리(Classify · Ensemble, `VerdictFrameThickness`)는 합성 이미지에서 도구별 테두리 대신 **스텝 판정 색**(ResultTool 이 있으면 그 판정) 하나로 다시 그린다.
  - 겹침이 풀리며 드러난 것: 이미지 글꼴(Hershey)은 ASCII 만 그려 Ensemble 문구의 `×` 와 Consensus 한글 문구가 `?` 로 찍혔다 → 머리표 글자의 흔한 기호를 ASCII 로 바꾸고(`ToOverlayAscii`), Consensus 는 이미지용 영문 문구를 따로 둔다(결과 메시지는 그대로 — 기대 결과표가 메시지를 쓴다).
- **Run Results 목록 값** — 목록형 결과 값이 `System.Collections.Generic.List…` 로 보였다. 공용 포맷터 `ResultValueFormatter`(VisionSetup Run Results · VMS 카메라 Run Results): 실수 소수 3자리, 목록은 앞 4 개 `[a, b, …] (n개)`, 글자로 못 바꾸는 항목의 목록은 개수만(`Detections=1개`), 튜플은 항목마다 포맷(`TopN=[(3, 1.000), …]`).
- 시험: `CompositeOverlayBuilderTests` 10 · `ResultValueFormatterTests` 8. 전체 테스트(진단 제외) 통과.
- **GS 시험자료 영향 없음** — v1.47.2 코드로 `VMS_GS_VERIFY` 2D 22 묶음 375 행 모두 일치. 기대 결과표는 판정 · 값 · 메시지만 쓰고 오버레이 · 화면 표시 문자열은 쓰지 않는다.

### 매뉴얼 반영 (완료 2026-10-24)

- §5.6 실행과 결과 보기에 두 항목 추가(판정 글자가 실행 순서대로 쌓임 · 테두리는 스텝 판정 색 / Run Results 값 표시 규칙과 예), §4.5 에 "VisionSetup 과 같음(§5.6)" 한 문장.
- 6장 실행 예 재캡처(42장 중 35장 변경 — Run Results 목록 값, Ensemble 판정 글자 5 줄 쌓임), Ensemble 캡션에 쌓임 · 테두리 설명.
- §4 검사 운전 재캡처 — 마지막 장을 MS04(구멍 간격 NG · 블록 각도 OK)로 바꿔 배지 두 개가 쌓인 모습, §4.5 캡션 보강. 합격 4 · 불량 3 구성 · KPI 캡션 불변.
- 대상 SW 1.47.2(표지 · §2.2 예시 파일명 · §13.5), 제품설명서 제품 버전 v1.47.2.
- docx/PDF 재생성 **235쪽 · 그림 200장** · 경고 0, docx 24.7MB.

## 100. Web 화면 재캡처 — Web 1.10.4 기준 (v1.47.2) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-25 |
| 대상 | 8장 Web 그림 37장 재캡처 · §8.1 비밀번호 변경 그림 2장 추가 · 표지 · §13.5 문서 날짜 |
| 변경 종류 | 그림 교체 · 추가(SW 동작 변경 없음) |

### 무엇이 바뀌었나 (사내 기록)

- 8장 Web 그림은 2026-09-16(Web 1.10.3) 캡처였다. 그 뒤 Web 변경 중 화면이 달라진 것은 #161 사용자 메뉴 [비밀번호 변경](1.10.4) 하나 — 본문은 v1.47.0 때 고쳤지만 그림이 없었다. 나머지 변경은 서버 쪽 수정.
- Web 화면 30개 대 매뉴얼 대조: `/outbound-orders` · `/warehouse-items` 는 메뉴에 연결이 없고(스마트글라스 기능 꺼짐) 매뉴얼에서 빠진 것이 맞다. 나머지는 8.1~8.25 절에 모두 있다.
- 재캡처 방법: MSI 동봉 Web 1.10.4 (`VMS.MasterSetup/WebPayload`) 를 임시 폴더에 복사해 포트 5599 로 띄움(운영 서비스 5292 는 건드리지 않음) · 운영 DB 읽기 전용 스냅샷 + `tools/demo-seed/gen_demo_data.py`(캡처일이 일요일이라 휴무 규칙만 끈 사본) · `demo_live_sim.py` 로 가상 라인 가동 · 실라인 #01 은 임시 DB 에서 비활성 · `tools/webcap/cap_manual_v3_pages.mjs` / `cap_manual_v3_dialogs.mjs`(출력 경로 환경변수화, 사용자 메뉴 장면 추가).
- 키가 1420 px 을 넘는 전체 페이지 그림은 기존처럼 위 1250 px 만 남김.
- **SW 라이선스 그림(w53)은 기존 것 유지** — 이 PC 의 `C:\ProgramData\BODA\VMS\license.lic` 가 없어 새 캡처는 "미설치" 상태로 나온다. 본문 설명(정상 설치 상태)과 맞는 기존 그림을 둔다(머리말의 Web 버전 표기만 1.10.3).

### 매뉴얼 반영 (완료 2026-10-25)

- 8장 그림 37장 교체(머리말 Web 1.10.4 · 시연 데이터 날짜), §8.1 "비밀번호 변경" 에 사용자 메뉴 그림 · 비밀번호 변경 화면 그림 추가.
- 표지 · §13.5 문서 날짜 2026-10-25.
- docx/PDF 재생성 **236쪽 · 그림 202장** · 경고 0, docx 24.6MB.

## 101. SW 라이선스 화면 재캡처 — Web 1.10.4 기준 (v1.47.2) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-26 |
| 대상 | §8.24 SW 라이선스 그림 1장 · 표지 · §13.5 문서 날짜 |
| 변경 종류 | 그림 교체(SW 동작 변경 없음) |

### 무엇이 바뀌었나 (사내 기록)

- §100 에서 남겨 둔 w53 — dev PC(운영 서버)에 라이선스 LIC-2026-0006 을 설치한 뒤 Web 1.10.4 임시 서버(5599)로 다시 찍었다.
  머리말 Web 버전 1.10.3 → 1.10.4, 라이선스 ID 0003 → 0006. 화면 구성 · 본문 설명은 같다.
- 캡처: `tools/webcap/cap_w53.mjs` (로그인 → `/admin/license` 1장).

### 매뉴얼 반영 (완료 2026-10-26)

- §8.24 그림 교체, 표지 · §13.5 문서 날짜 2026-10-26.
- docx/PDF 재생성 **236쪽 · 그림 202장** · 경고 0.

## 102. 동봉 Web PDF 보고서 라이브러리 교체 · Web 페이로드 스테이징 정리 (v1.47.3) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-29 |
| 대상 | 표지 · §2.2 예시 파일명 · §13.5 대상 SW(VMS 1.47.3 · Web 1.11.0) · 제품설명서 v1.47.3 |
| 변경 종류 | 버전 표기만(화면 · 본문 설명 변경 없음) |

### 무엇이 바뀌었나 (사내 기록)

- **Web 1.11.0 (Web #162 · #163)**: PDF 보고서 라이브러리를 QuestPDF → PDFsharp · MigraDoc(MIT) 로 교체.
  QuestPDF Community 등급은 연 매출 100만 USD 미만 사업자 조건이라 회사 조건에 맞지 않았다(2026-10-29 확인).
  보고서 구성 · 항목 · 색 규칙은 같다(KPI · 라인별 OEE · 파레토 · 교대별, 쪽 번호). 글꼴은 서버 Windows 의 맑은 고딕.
  주간 보고서 제목이 한 줄에 들어가도록 머리글 제목 칸을 넓혔다.
- **VMS #598**: `tools/stage-web-payload.ps1` 이 publish 전에 `%TEMP%oda-web-payload-publish` 를 비운다.
  `dotnet publish -o` 는 기존 파일을 지우지 않아 Web 이 뺀 패키지(QuestPDF.dll · QuestPdfSkia.dll · qpdf.dll)가
  WebPayload → MSI 까지 남을 뻔했다.
- 매뉴얼 §8.15 PDF 리포트는 웹 화면 그림 · 보고서 구성 설명이라 그대로 맞다(라이브러리 이름은 매뉴얼에 없음).

### 매뉴얼 반영 (완료 2026-10-29)

- 표지 · §13.5 문서 날짜 2026-10-29, 대상 SW VMS 1.47.3 · Web 1.11.0, §2.2 예시 `VMS-1.47.3.msi`, 제품설명서 v1.47.3.
- docx/PDF 재생성 **236쪽 · 그림 202장** · 경고 0.

## 103. GS 제출 범위 정리 — 기본 구성 · 제품명 BODA VMS (v1.48.0) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-10-30 |
| 대상 | 전 장 (장 구성 변경: 9 · 10장 삭제, 11~13장 → 9~11장) · 표지 · 그림 약 70장 · 제품설명서 |
| 변경 종류 | 인증 범위 밖 기능 설명 삭제 · 제품명 · 화면 변경 반영 (SW v1.48.0) |

### 무엇이 바뀌었나 (사내 기록)

- **TTA 2026-09-30 요청**: 판매용 정식 제품명 · 버전을 미리 확정하고, 범위에서 제외한 기능은 프로그램과 제출 매뉴얼에서도
  시험대상 기능으로 보이지 않게. 결정(사용자): 제품명 **BODA VMS** · 버전 **v1.48.0**, 제외 기능은 **라이선스 확장 옵션**
  (3D 카메라 촬영 · 로봇 연동 · MLOps 연동 — 옵션 없는 기본 구성 라이선스에서 메뉴 · 설정이 보이지 않음), 생산 관리 웹은 하나의 제품.
- SW: #601 확장 옵션 · #602 제품명 · 버전 표시(VMS 상태 표시줄 · 로그인 · AppSetup · VisionSetup 창 제목 · 동봉 웹 "BODA VMS v…",
  Web #164) · #603 OCR Synth Data 메뉴 · VMS 3D 탭 · Save 3D 숨김, 템플릿 배지 "점군 데이터 필요" · #604 기본 설치 폴더 BODA VMS.
- 매뉴얼 본문(#603): 9장 MLOps · 10장 딥러닝 모델 준비 → `docs/manuals/extension/`(제출 제외), 2.4 MLOps 설치 · 3.6 로봇 단계 ·
  10.6 MLOps 조치 삭제, 전 장에서 MLOps 연동 · AI 학습 · 3D 카메라 실촬영 · 핸드아이 · 멀티뷰 · 로봇 연동 설명 삭제. 라이선스 카드
  "확장 옵션 — 기본 구성" 행. 저장 점군(.vpc) 3D 검사 · ONNX 추론 도구는 그대로.
- 그림(이번): 기본 구성(`VMS_LICENSE_OPTIONS=none`, DEBUG) · v1.48.0 으로 다시 찍음 — AppSetup 6장(단계 "N of 6") · 고급 설정 토글,
  VMS 메인 · 컨트롤 · 이미지 저장 창 · 검사 운전 3장, VisionSetup 메인 · 장면 43장(6장 실행 예 · §5) · 도구 패널 7종 · 템플릿 갤러리,
  설치 창 70/71, 시스템 구성도(학습 플랫폼 · 로봇 삭제), 웹 화면(제품 버전 표시), 표지 그림.
  6장 실행 예는 직전 캡처와 실행 결과가 장면마다 같아 캡션 값 그대로.
- 캡처 도구 수정: AppSetup 캡처 장면의 카메라 — 3D 카메라 옵션이 없으면 2D(Basler) 카드. `tools/capture-msi-weboption.ps1 -WelcomeOut`.
- 제품설명서: 제품명 BODA VMS · v1.48.0, 적용 범위(4 구성 요소 · 하나의 설치 파일 · 학습 기능 없음), AS-04 IO 보드 · AS-06 보안 · 라이선스 ·
  VS-08 3D 데이터.

### 매뉴얼 반영 (완료 2026-10-30)

- 표지(제품 BODA VMS v1.48.0) · 머리글 · §11.5 문서 날짜 2026-10-30, 대상 소프트웨어 BODA VMS v1.48.0.
- docx/PDF 재생성 **214쪽 · 그림 183장** · 경고 0.

## 104. PLC 연동 · 라인스캔(롤러 검사) 시험범위 제외 · v1.48.1 (매뉴얼 v3.1 · 제품설명서 v1.1) — **반영 완료**

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-11-02 |
| 대상 | 1 · 2 · 3 · 4 · 5 · 6 · 7 · 9 · 10 · 11장 · 표지 · 그림 약 140장 · 제품설명서 |
| 변경 종류 | 인증 범위 밖 기능 설명 삭제 · 화면 변경 반영 (SW v1.48.1) |

### 무엇이 바뀌었나 (사내 기록)

- **TTA 11월 메일**: 실제 PLC 연동을 범위에 넣으려면 장비 · 시험환경이 필요하고, 빼면 다른 제외 기능처럼 프로그램 · 제출 문서에서 정리할 것.
  운영체제 표기를 시험 대상 OS 로 통일할 것. 제품설명서 작성일 · 문서 이력 · 신청 기업 · 작성자/연락처 기입.
  결정(사용자 2026-11-02): PLC 연동 제외, 롤러 검사(라인스캔)도 반입 장비로 시험할 수 없어 제외, 버전 v1.48.1 로 다시 확정.
- SW: #609 확장 옵션 `plc` · `line-scan` — 기본 구성에서 AppSetup PLC 단계 건너뜀(5단계), VMS 상태 표시줄 PLC 칸 · Roller Inspection 숨김,
  시퀀스 에디터 IO 보드만(새 노드 = 첫 IO 보드, Reset 신호 · PLC 모니터 표 숨김, "I/O Monitor", "장치 연결"), 도구 설정 PLC Output 숨김,
  시퀀스 노드 · Result 도구 도움말 IO 보드 문구. release/1.48.1: AppSetup IO 보드 단계에 남아 있던 개발 안내("Mock 구현 · Phase 3") 교체,
  백업 · 지원 패키지 · 자동 백업 창 ProductVersion 기본값 1.2.0 → 설치된 버전, 설치 마법사 배너 "BODA Vision System" → "BODA VMS".
- 매뉴얼 본문: 3.5 PLC 단계 · 5.6 PLC Output · 4.6 Roller Inspection → `docs/manuals/extension/plc.html`(제출 제외). 3장 단계 번호 · 교차 참조(§3.6→§3.5 등),
  1 · 2장 PLC · 라인스캔 표기, 1.3 운영체제 Windows 10 IoT Enterprise LTSC 2021 (x64)(시험 PC 와 같게, 구성도 제목에서는 OS 뺌), 4.7 상태바 PLC 칸, 5.10 시퀀스 IO 보드 기준, 6장 Align · 3D Geometry · Result 의 PLC 문장, 7장 예제, 9 · 10장, 11.3 결과 값 이름.
  시스템 구성도 IO 보드 상자.
- 그림: 기본 구성 · v1.48.1 — AppSetup 5장(Step N of 5) · 컨트롤, VMS 메인 · 사이드 패널 · 검사 운전 · 백업/지원 패키지/자동 백업/보존 창,
  VisionSetup 도구 패널 40종(PLC Output 없음) · 실행 예 장면 · 메인 · 시퀀스 편집기, 웹 39장(버전 v1.48.1), 설치 창 70/71(새 배너), 표지 · 제품설명서 그림.
- 제품설명서 v1.1: 문서 정보(작성일 · 신청 기업 · 작성자/연락처), 문서 이력, AS-03 PLC · OP-04 Roller 삭제(번호 당김), 하드웨어 표 IO 보드, 운영체제 Windows 10 IoT Enterprise LTSC 2021 (x64)(시험 PC = 실증 PC), 웹 = 구성 요소.

### 매뉴얼 반영 (완료 2026-11-02)

- 표지 · 머리글 · §11.5 문서 버전 3.1 (2026-11-02), 대상 소프트웨어 BODA VMS v1.48.1, §2.2 예시 `VMS-1.48.1.msi`.
- 산출물 이름 `VMS_사용자매뉴얼_v3.1.docx/.pdf` · `VMS_제품설명서_v1.1.docx`.
- docx/PDF 재생성 **211쪽 · 그림 181장** · 경고 0.

## 105. 제출 매뉴얼 ↔ 구현 전수 대조 — 본문을 지금 동작에 맞춤 (v1.48.1 유지) (매뉴얼 v3.2 · 제품설명서 v1.2) — **반영 완료**(남은 그림 · 실행 확인은 아래)

2026-11-21 ~ 22. 제출 매뉴얼 v3.1 의 서술을 코드와 한 문장씩 대조해(동결 기준 v1.48.1 재게시판 · 동봉 Web 1.12.0) 불일치 193건을 찾았고,
좁은 것은 코드를 매뉴얼에 맞췄다(VMS PR #634 · #636, Web PR #169). 나머지는 본문을 지금 동작에 맞췄다. 제품 버전은 1.48.1 그대로다.
대조 · 처리 기록: `D:\Temp\gs_manual_audit\`(00_종합 · 01 ~ 09 대조 · fix\ 코드 처리표 · doc\ 장별 개정 결과).

### 본문 반영 (2026-11-22)

- 머리말 · 1 ~ 3장(38곳): 지원 카메라 표(실제 연결은 Basler, 그 밖은 시뮬레이션), 동봉 Web 접속 범위(모든 주소 · 5292 · 방화벽 규칙),
  방법 B 의 `-AllowLanAccess`, 설정 마법사 단계 수와 라이선스 순서, 제거 경로(Windows 설정 → 앱), 업그레이드 때 설치 구성,
  VMS Admin · Local Fallback 비밀번호, [Finish] 없이 닫을 때 즉시 적용되는 것, 지문 불일치 규칙.
- 4장(47곳): 수동 [Inspect] 는 판정 배지 · Run Results 만(생산 집계 제외), 검사 이미지 보존 정리 시점, 카메라 설정 권한 전제,
  권한 표(화면에 대응 기능이 없는 행 삭제), Pass 체크박스, NG History · Run Results · 작업자 로그인 실패 문구.
- 5 · 7장(48곳): 도구 40종, Steps 표 Resolution 입력, Color Extract [Pick from Image], Detection NG Classes, [디폴트 생성] 흐름,
  I/O Monitor, SLM Recipe Bot 전제, 7장 화면 라벨, 5.6 판정 규칙 표 Detection 행 단서.
- 6장 · 부록(약 150곳, 생성 원본 `tools_prose.json` · `_tool_params.json` · 생성 스크립트): Use ROI 결과 이미지(바깥은 검게),
  판정 서술(Cluster · Plane Fit · 3D Geometry · Registration), Expert Mode 전용 칸 표기 `(Expert)`, 11.1 단축키 2행,
  11.2 분류 · 이름을 팔레트 순서로, 11.3 결과 값 이름을 실제 키로(18행), 11.4 기능 행 10개.
  `_tool_params.json` 은 손으로 26줄 추가 — `extract_tool_params.py` 를 다시 돌리면 사라진다.
- 8장(22곳): 비전 클라이언트 [보기], 대시보드 갱신, 작업 지시(상태 · 수정 · LOT · 삭제 · 500건), NG 알람 심각도, 종료 사유, 모니터링 설정.
- 9 · 10장(21곳): 이미지 보존, 시뮬레이션 영상 조치, 로그인 실패 문구, rejected 보관함, Web 관리자 비밀번호 재설정 절차, 서비스 시작 유형.
- 제품설명서 본문(14곳): AVX2 필수 · 메모리 16GB 이상 권장, 기능 이름을 화면 글자로, Web 기능 17행.
- 확장 별책(20곳, 제출 제외): `mlops.html` · `deeplearning.html` · `plc.html` · `README.md`.

### 남은 것

- docx/PDF 재생성, 문서 버전 · 날짜 표기(표지 · §11.5 · 제품설명서) — 코드 PR 머지 · 최종 빌드 뒤.
- 그림 재캡처 약 30장 — 목록은 `doc\M1` ~ `M6` 의 "재캡처 필요".
- 실행 확인이 필요한 문장(Web 관리자 비밀번호 재설정 절차, 동봉 Web 로그 폴더, 빌드 PC 의 카메라 SDK 포함 여부 등) — 장별 결과 파일 "확인 못 한 것".
- 사내판(`docs/manuals/internal`)에 같은 옛 문장이 남은 곳 — 장별 결과 파일 "다른 장 · 다른 문서에 영향".

### 매뉴얼 반영 (2026-11-22 ~ 23)

- 표지 · 머리글 · §11.5 문서 버전 3.2 (2026-11-22), 대상 소프트웨어 BODA VMS v1.48.1 그대로. 제품설명서 1.2.
- 산출물 이름 `VMS_사용자매뉴얼_v3.2.docx/.pdf` · `VMS_제품설명서_v1.2.docx`(v3.1 · v1.1 파일은 이름을 바꿔 대체).
- docx/PDF 재생성 **223쪽 · 그림 181장** · 경고 0. 화면 시인성 수정(#638) · 웹 화면 결함 수정(Web #169) 뒤 2차 재캡처(WPF 62장 · 웹 38장) 반영.
- 그림: WPF 35장(AppSetup 2단계 · 조작 상자 · VisionSetup 메인/창 4 · 도구 패널 12 + 분할 2 · 실행 예 11 · 구성도), 웹 39장(Web #169 코드, 화면 버전 v1.48.1, 작업 지시는 진행 중 필터 장면).
  KPI · 메인 전체 화면(`inspect_kpi.jpg` · `inspect_full.jpg`)은 생산 집계가 보이는 종전 그림 유지 — 수동 검사는 집계에 들어가지 않아 캡처 도구로는 0 만 찍힌다.
- 2.3 방법 B 에 https 설치 절차(Web #170 — 실기 확인 전), 4.12 권한 표는 코드의 권한 목록과 같게 유지(일치 테스트).
- 처음에 찍지 못한 그림 3장도 반영했다(2026-11-23): 설치 구성 선택 `71_msi_weboption.png` 는 따로 찍었고,
  IO 보드 단계 `as/Window_P6_IOConfiguration.png`(#634 의 새 칸 이름) 는 DEBUG 캡처가 머리줄의 캡처 인스턴스 배지를 숨기도록 고쳐 다시 찍었다(1920×1640 그대로).
  시퀀스 편집기 `vs/dlg_Sequence.png` 는 DEBUG 캡처가 [디폴트 생성] 흐름 · Wait Trigger 선택 · I/O Monitor 패널이 열린 장면을 만들도록 고쳐 다시 찍고(3200×1800 그대로, 저장 · 장치 연결 없음),
  5.10 그림 캡션을 그림에 맞췄다. docx/PDF 재생성 223쪽 · 그림 181장 · 경고 0.
  캡처 기록 `D:\Temp\gs_manual_audit\doc\R1_WPF_재캡처.md` · `R2_Web_재캡처.md` · `D:\Temp\gs_manual_audit\fix\J_캡처도구_색선택.md`.

## 106. 로컬 검사 이력 — 행 수 상한 · 1 시간마다 보존 정리 — **반영 대기**(GS 동결 v1.48.1 뒤, 다음 매뉴얼 개정 때)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-11-24 |
| 대상 | 4.3(검사 이력 보존 안내) · 9장 데이터 보존 표 |
| 변경 종류 | 동작 변경 (SW — v1.48.1 다음 빌드부터) |

### 무엇이 바뀌었나 (사내 기록)

- 종전에는 VMS 를 시작할 때만 보존 기간으로 한 번 지워서, 재시작 없이 몇 달씩 도는 라인에서는 보존 기간도 지켜지지 않고 `inspection_history.db` 가 계속 커졌다.
- 이제 **VMS 시작 2 분 뒤 한 번 + 켜 둔 동안 1 시간마다** 정리한다. 보존 기간 안이라도 **200 만 건(약 2 GB)을 넘으면 가장 오래된 것부터** 지운다.
  건수 상한은 화면에 없고 `system_config.json` 의 `inspectionHistory.maxRows`(1 만 ~ 5,000 만)로 바꾼다. 5 초에 1 사이클이면 기본값에서는 보존 기간(90 일)이 먼저 적용되고, 1 초에 1 사이클이면 약 23 일분이 남는다.
- Retention Settings 미리보기의 "삭제 예정" 에 건수 상한으로 지울 건수도 들어간다. 지운 건수는 감사 로그(System · InspectionHistoryRetention)에 남는다 — 시작 회차는 항상, 1 시간 회차는 지운 것이 있을 때만.
- 설계 `docs/design/local-inspection-history-spec.md` §5. 사내 매뉴얼 11.2 표는 이번 PR 에서 고쳤다.

### 매뉴얼 반영 (대기)

- 4.3 "보존 기간(기본 90 일)과 …" 문장 뒤에: 정리는 시작 2 분 뒤 · 1 시간마다, 200 만 건을 넘으면 오래된 것부터 지움(설정 파일 `inspectionHistory.maxRows`).
- 9장 데이터 보존 표 "VMS 검사 이력 DB" 행 기본 보존 "90 일 · 최대 200 만 건".

## 107. 인증 범위 밖 표시 · 보안 동작 · 부록 약어/찾아보기 · 제품설명서 25051 보강 (v1.48.1 유지) (매뉴얼 v3.3 · 제품설명서 v1.3) — **반영 완료**(그림 재캡처 · 실기 확인은 아래)

| 항목 | 내용 |
|------|------|
| 날짜 | 2026-12-07 |
| 대상 | 1 · 2 · 3 · 4 · 5 · 7 · 8 · 9 · 10 · 11장 · 표지 · 제품설명서 |
| 변경 종류 | 인증 범위 표시 · 보안 동작 변경 반영(코드 PR 머지 전 선반영) · 부록 추가 · 제품설명서 보강 |

### 무엇이 바뀌었나 (사내 기록)

- 사용자가 데스크탑 앱으로 만든 보완 문서(제품설명서 "v1.2" · 매뉴얼 "v3.2 보완안", 옛 판 v1.1 · v3.1 기준)를 저장소 v1.2 · v3.2 에 대조해 검토했고(scratchpad `gs_docs_review.md`), 권고대로 일부만 원본에 병합했다. 번호가 겹치므로 **매뉴얼 3.3 · 제품설명서 1.3** 으로 올렸다.
- 사용자 결정(2026-12-07): 제품 버전 1.48.1 그대로. SLM Recipe Bot · 웹 영어 전환 · Basler 외 카메라 · Advantech IO 보드 · 별도 서버/여러 서버 · 다중 인스턴스 · VisionServer · GPU 추론은 코드를 고치지 않고 문서에 **"인증 범위 밖"** 으로 적는다.
- 보안 세 가지는 코드를 고쳤다 — 문서는 고친 동작으로 쓴다: VMS PR #650(데스크톱 로그인 5회 연속 실패 → 15분 잠금, 재시작해도 유지, 비밀번호를 새로 정하면 풀림 · 비밀번호 규칙 3종 8자 / 2종 10자 · local-admin 초기 비밀번호 없음), BODA.VMS.Web 보안 PR(작업자 PIN 5회 → 15분 잠금, 관리자가 PIN 을 다시 정하면 풀림 · 초기 admin 비밀번호를 첫 시작에 admin 을 만든 뒤 설정 파일에서 지움).
- 기능 리스트(65/70/75행)와 제품설명서 6장 번호 체계 개편은 사용자 결정 대기라 손대지 않았다(§11.4 · 6장 UI 라벨 표 그대로).

### 매뉴얼 반영 (2026-12-07)

- §1.3 권장 사양: AVX2 · FMA 필수(미지원 CPU 는 동작 보장 안 함), 설치 공간 907MB(dev PC build 7 실측), 여유 공간 1GB 미만 Health Check 경고, 런타임 버전(.NET 8.0.32 · VC++ 14.51.36247.0), 시험 구성 카메라 Basler acA2440-20gc(pylon 26.07.2) · IO 보드 PCI-7432, Chrome 64비트, 화면 언어 행. GPU 문장은 "CPU 로 추론(GPU 는 범위 밖)".
- §1.6 신설 — 인증 범위 밖 기능 · 장비 표와 그 밖의 범위 밖(PLC · 로봇 · 롤러/라인스캔 · 3D 카메라 실촬영 · AI 학습 · 다국어). 해당 절마다 "(인증 범위 밖, §1.6)": §1.1 · §2.1 · §2.3 방법 B · §2.4 · §3.1 · §3.3 Vision Server URL · §3.4 Manufacturer · §3.5 Vendor · §5.2 툴바 · §5.12 Inference Settings · SLM Recipe Bot · §7.7 · §8.2 언어 전환 · §8.25 · §8.27 · §9.5.
- 보안 동작: §2.3 방법 A(Web Admin 비밀번호 규칙, 첫 시작 뒤 설정 파일에서 지워짐) · 방법 B(표시된 비밀번호를 기록), §3.3 표(Web 서버 초기 구성 · VMS Admin · Local Fallback — 기본 비밀번호 없음, 규칙 위반 시 "비밀번호 규칙" 창 · 저장 안 됨, local-admin 미설정 안내), §4.3 작업자 로그인(PIN 5회 → 15분, 안내 문구), §4.11 User Management(규칙 · 비밀번호 변경으로 잠금 해제), §4.12 「시스템 사용자 로그인 · 비밀번호 규칙」 신설, §8.9 PIN 연속 실패 잠금(키오스크 문구), §10.2 작업자 · 시스템 사용자 로그인 문제 행, §10.5 Web 관리자 비밀번호 재설정(서버가 두 값을 스스로 지움).
- 부록(`gen_appendix.py`): §11.5 문서 정보(문서 이름 · 발행 주식회사 바심 · 주소 · 연락처 · 제공 형태 · 문서 이력 — "설치 폴더 Docs" 문장은 MSI 에 PDF 가 없어 넣지 않음), §11.6 약어 57개(본문에 나오는 것만, .vpc 는 "제품 고유 형식", RF-DETR 풀이 정정, NVIDIA 등 회사명 제외), §11.7 찾아보기 145개(생성 때 절 번호가 본문에 있는지 검사).
- 표지 · 머리글 · §11.5 문서 버전 3.3 (2026-12-07), 표지 발행 "주식회사 바심". 산출물 `VMS_사용자매뉴얼_v3.3.docx/.pdf`(v3.2 파일은 이름을 바꿔 대체). docx/PDF **234쪽 · 그림 181장** · 경고 0.

### 제품설명서 반영 (v1.3)

- 1 개요 재작성(라이브러리 이름 문장 빼고 "모델 학습 안 함"), 1.2 용도 · 대상 사용자 · 사전 지식, 2.3 인증 범위 밖, 3 구성(Web 서비스 BodaVmsWeb · TCP 5292), 4.1 요구 사양 + 인증 시험 HW 표, 4.2 의존 SW 버전 표, 4.4 성능 · 용량(처리 시간 · 메모리 수치는 넣지 않음 — PROC/TACT 표시로 설명), 4.5 적용 표준(제품명 없이), 5.1 설치 주체 · 5.2 인증 시험 구성 · 5.3 절차(라이선스 먼저), 6장 AS-04 · AD-01 설명 · 웹 메뉴 주석, 7.4 인터페이스 · 화면 언어, 8 보안 · 9 신뢰성 · 10 유지보수 · 11 공급자 · 12 제약사항, 문서 이력 1.3.
- 데스크탑 작성분에서 고친 문장: 동봉 Web "127.0.0.1 에만 바인딩" → 모든 주소 · 방화벽 규칙, 라이선스 "실행을 허가" → 실행을 막지 않음 · 기본 구성 라이선스 먼저, "범위 밖 값은 저장되지 않는다" → 라인 번호는 다음 단계 불가 · 자동 백업 값은 끝값으로 맞춤, "AVX2 미지원이면 실행되지 않는다" → 동작 보장 안 함, "권한 거부 시도는 감사 로그" → 매뉴얼 §4.12 문장, VC++ "재배포 패키지" → 런타임 DLL 동봉, 검사 이미지 "시작 시 정리" → 시작 2분 뒤 · 하루 한 번 + 웹 사진 90일, 메모리 최소 8GB · 데이터 10GB(근거 없음) 삭제, 업데이트 서버 호스트 이름 삭제.

### 남은 것

- 그림 재캡처: #650 이 바꾼 화면 글자 — 설정 마법사 2단계(Initial Admin Passwords 카드 안내 · Web Admin 비밀번호 도움말), User Management(입력란 아래 규칙 안내). 코드 PR 머지 · 다음 빌드 뒤. → **§109 에서 완료(12-07)**
- 시험 PC 재측정: 설치 공간 · .NET · VC++ 런타임 · pylon · PCIS-DASK · Chrome 버전.
- 실기 확인: 웹 키오스크 잠금 문구, Web 감사 로그 "계정 잠금" 필터에 작업자 잠금이 나오는지, Web DB 백업 복구 절차(제품설명서 9.3), 웹 초기 비밀번호가 설정 파일에서 지워지는지.
- §106(#648 로컬 검사 이력 건수 상한)은 아직 반영하지 않았다 — 다음 시험 빌드에 들어가면 4.3 · 9.2 표 반영.

## 108. VMS 로그인 실패 안내 — 잠금 규칙 표시 · Web SSO 거절과 연결 실패 구분 (VO-21) — **반영 완료**(docx/PDF 는 §109 와 함께, 2026-12-07)

build 8 실기(dev PC, 12-07)에서 Web SSO 모드 `admin` 으로 5번 틀렸을 때 Web 에서는 잠금이 걸렸는데(감사 로그 Lockout) 로그인 창은 매번 "Web 인증에 실패했습니다. 네트워크 단절 시에는 비상 계정 'local-admin' 만 로그인 가능합니다." 만 보여, 네트워크 문제처럼 읽혔다. 사용자 결정(12-07): 몇 번째 실패인지(1/5)는 보이지 않고(계정 존재 노출) 규칙만 알린다(①안).

### 화면 문구 (VMS 로그인 창)

| 경우 | 문구 |
|---|---|
| 로컬 계정 · local-admin — 없는 사용자 / 틀린 비밀번호 | "사용자명 또는 비밀번호가 올바르지 않습니다. 같은 계정으로 5번 연속 틀리면 15분 동안 잠깁니다." |
| Web SSO — Web 이 거절(401: 틀림 · 잠김 · 승인 대기 · 없는 계정) | "사용자명 또는 비밀번호가 올바르지 않습니다. 같은 계정으로 5번 연속 틀리면 15분 동안 잠깁니다. 잠긴 동안과 Web 승인 대기 중에도 이 안내가 나옵니다." |
| Web SSO — 로그인 횟수 제한(429) | "로그인 시도가 너무 잦습니다. N초 뒤 다시 시도하세요." (Retry-After 없으면 "1분쯤 뒤") |
| Web SSO — 서버에 닿지 못함(네트워크 · 시간 초과 · 5xx) | "Web 서버에 연결할 수 없습니다. 네트워크 단절 시에는 비상 계정 'local-admin' 만 로그인 가능합니다." |
| Web SSO — 그 밖의 응답(404 등) | "Web 서버가 로그인 요청에 예상하지 못한 응답을 보냈습니다. 잠시 뒤 다시 시도하고, 계속되면 관리자에게 알리세요." |

잠김 안내("5번 연속 틀려 이 계정이 잠겼습니다. N분 뒤 …")는 그대로(로컬 계정 · local-admin 만).

### 매뉴얼 반영

- §4.12 시스템 사용자 로그인 · 비밀번호 규칙 — "로그인 실패" 문구 교체 + 횟수를 보이지 않는다는 한 문장, Web SSO 줄 아래 로그인 창 안내 표(4행) 추가.
- §10.2 "시스템 사용자 로그인이 안 됨" 행 — Web SSO 거절 · 연결 실패 조치 두 문장.
- 그림 변화 없음(로그인 창 그림은 오류 문구 없는 상태).

## 109. 그림 재캡처 — 설정 마법사 2단계 · User Management (v1.48.1 build 10) — **반영 완료**

#650 이 바꾼 화면 글자를 그림에 반영했다. 다시 찍는 중 User Management 창이 기본 크기(880×720)에서 [Delete User] 를 잘라 보이는 것을 발견(VO-22) — #655 로 기본 높이를 800 으로 올린 뒤(작업 영역이 작은 PC 는 작업 영역 높이가 상한) 그 화면으로 찍었다. 사전 릴리스 build 10.

### 그림

- `screenshots/v3/as/FullPage_P2_ApplicationSettings.png` (§3.3) — Initial Admin Passwords 카드 안내("대문자 · 소문자 · 숫자 · 특수문자 가운데 3종을 섞으면 8자 이상, 2종이면 10자 이상이어야 합니다. … local-admin 비밀번호를 한 번도 정하지 않으면 비상 계정으로 로그인할 수 없습니다."). 기본 구성(`VMS_LICENSE_OPTIONS=none`) · 새 격리 인스턴스(기본값 화면)로 찍음 — 이 PC 라이선스대로 찍으면 고급 설정 줄에 "MLOps 모델 레지스트리" 가 붙어 본문과 달라진다.
- `screenshots/v3/vms/dlg_UserManagement.png` (§4.11) — 어두운 제목줄(VM-25) · Password · New Password 아래 규칙 안내 · 기본 높이 800 에서 [Delete User] 까지 보이는 화면(`--instance mancap --capture-dialogs`).
- 본문 글은 바꾸지 않음(§4.11 은 #651 에서 규칙 안내를 이미 적었다).

### 산출물

- docx/PDF 재생성(§108 의 §4.12 로그인 창 안내 표 · §10.2 포함): **234쪽 · 그림 181장 · 경고 0**. 검수: 22 · 49 · 56쪽 렌더 확인.
- 캡처 스크립트 `D:\Temp\mancap_b9\capture_b9.ps1`(설정 마법사 `--capture-fullpage`, VMS `--capture-dialogs`, 환경변수 `VMS_LICENSE_OPTIONS=none`).

## 110. 도구별 ROI 모양 · GS 기능 리스트 70 항목 (v1.48.1 build 11) — **반영 완료**

GS 신청 기능 리스트를 KTR 양식 70 항목(`5_KTR_기능리스트__주_바심_BODA_VMS_v1.48.1_70항목.xlsx`)으로 확정하고, 제품설명서 · 매뉴얼 · 사전 체크리스트를 같은 번호로 맞췄다. 16번 "ROI 5종" 을 코드와 대조하다 원 · 타원 · 다각형 ROI 가 레시피에 저장되지 않는 결함(VS-38)을 찾아 VMS #659 로 고쳤다(사전 빌드 build 11).

### 기능 리스트 (원본 `pipeline/feature_list.json`)

- KTR 70 항목 = 저장소 체크리스트 탭 65 항목 + 66 ~ 70(VMS 관리자 도구: 백업 · 복원, 데이터 보존, 검사 이미지 저장, 상태 점검 · 지원 패키지, 데스크톱 감사 로그). 1 ~ 65 는 16번 말고 글자까지 같았다.
- 16번 상세: "도구별 검사 영역을 사각형 · 회전 사각형 · 원 · 타원 · 다각형으로 지정(5종 ROI)하고 레시피에 저장 …" + ※ 모양대로 검사하는 도구 목록(§5.5 표).
- 63번 상세: "웹은 연속 실패 시 잠금" → "데스크톱 · 웹 모두 같은 계정으로 5회 연속 실패 시 15분 잠금"(#650).
- xlsx 는 `pipeline/_gen_feature_list_xlsx.py` 로 채운다 — KTR 양식(`--ktr`, 저장소 `docs/gs/`) · 사전 체크리스트 '기능 리스트' 탭(`--checklist`, 저장소 밖 `GS시험인증_사전_체크리스트.xlsx`, 갱신 전 사본 `D:\50_Documents\VMS_개발\GS인증\xlsx_backup\…_before_70항목_20261207.xlsx`). 서식은 두고 내용만 바꾼다.

### 매뉴얼

- §5.5 ROI 그리기 — 그린 모양이 레시피에 저장되고 Fixture 로 ROI 가 옮겨 가면 모양도 함께 옮겨 간다는 문장 + **도구별 ROI 모양 표**(회전 사각형 / 원 · 타원 · 다각형을 도구마다 어떻게 쓰는지).
- §11.4 기능 목록 — 75 행(체크리스트 65 + VMS 메인 화면 10)을 기능 리스트 70 항목 번호로 바꿈. 번호 열 추가. 70 항목에 없는 VMS 메인 행(레시피 · Sync Parameters · 3D 데이터 · 이미지 뷰)은 관련 항목(12 · 52 · 39 · 14 · 15)의 설명 절에 합쳤다. `gen_appendix.py` 가 JSON 을 읽고 번호별 설명 절(FUNC_SECS)만 갖는다.
- §11.5 문서 이력 3.3 줄에 도구별 ROI 모양 · 기능 목록 70 항목 추가.

### 제품설명서 (v1.3 유지)

- 6장: 6.1 기능 리스트(70 항목, 기능 리스트와 같은 번호 · 내용) 신설, 화면별 기능(UI 라벨) 표는 6.2 ~ 6.5 로 이동(번호만 바뀜). 문서 이력 1.3 줄에 한 문장 추가.

### 산출물

- 매뉴얼 docx/PDF **235쪽 · 그림 181장 · 경고 0**(§5.5 표로 1쪽 증가). 검수: 63쪽(§5.5 표) · 224쪽(§11.4).
- 제품설명서 docx/PDF **31쪽**(6.1 표 7쪽). 검수: 11 · 12쪽.

## 111. 판정 이미지 저장 — 저장할 이미지 선택 (VMS #662, 미발행) — **반영 완료**(2026-12-16)

로컬 판정 이미지 저장이 결과 그래픽이 그려진 화면 이미지만 남겨, 다시 검사하거나 학습 데이터로 쓸 원본이 없었다. Image Save Settings 에 [저장할 이미지] 를 넣었다. 기본값은 종전과 같은 "판정 화면" 이라 기존 설치는 동작이 바뀌지 않는다.

### 화면 · 동작

- Image Save Settings → 저장 카드, 양품 · 불량 체크 아래 **[저장할 이미지]** 콤보: "판정 화면 (결과 그래픽 포함)" · "원본 (카메라 이미지 그대로)" · "둘 다 (원본은 이름 끝 _original)".
- 둘 다: 같은 `{날짜}\{OK|NG}` 폴더에 `NG_Cam1_….png` 와 `NG_Cam1_…_original.png` 가 짝으로 남는다. 파일 수 · 용량은 약 2 배.
- 예시 파일명 칸이 둘 다일 때 두 이름을 함께 보인다.
- 검사 이력(§4.10)의 사진은 주 이미지(판정 화면, 원본만 고르면 원본)다.
- Web 전송(§4.6 Web 연동)은 이 설정과 상관없이 판정 화면이다. 학습 데이터 수집(확장 옵션)은 원래부터 원본이다.

### 매뉴얼에 고칠 곳

- §4.6 Image Save Settings 표 "저장" 행에 [저장할 이미지] 한 문장(세 값 · `_original` 짝 이름).
- 그림 `screenshots/v3/vms/dlg_ImageSave.png` 재캡처(저장 카드에 콤보 1행 추가).
- GS 시험 빌드에 넣을 경우에만 제출 매뉴얼 · 기능 리스트 68번(검사 이미지 저장 설정) 상세 문구 — "양품/불량 이미지 저장 여부·경로·형식…" 에 원본 선택를 함께 본다.

### 반영 (2026-12-16)

- §4.6 표 "저장" 행: 설정 항목에 "저장할 이미지" 추가 + 세 값(판정 화면 · 원본 · 둘 다)과 `_original` 짝 이름 · 용량 약 2 배. "Web 연동" 행: Web 으로 보내는 사진은 이 설정과 상관없이 판정 화면.
- §4.10 검사 이력: 보이는 사진은 판정 화면, 원본만 고른 경우에만 원본.
- §11.5 문서 이력 3.3 줄 끝에 "검사 이미지 저장 — 저장할 이미지 선택(§4.6)"(`gen_appendix.py`). 문서 버전 · 날짜는 3.3 (2026-12-07) 그대로.
- 그림 `dlg_ImageSave.png`(그림 26) 재캡처 — master 8b08de2 DEBUG VMS `--instance mancap --capture-dialogs` + `VMS_LICENSE_OPTIONS=none`(기본 구성 — MLOps 카드 없음). 캡처기가 넣는 예시 값(OK · NG 저장, 30 일, NG Web 전송)은 예전 그림과 같고 저장할 이미지는 기본값 "판정 화면".
- 산출물: 매뉴얼 v3.3 docx/PDF **235쪽 · 그림 181장 · 경고 0**(쪽수 변화 없음). 검수 43쪽(그림 26) · 44쪽(§4.6 표).
- 남은 것: 기능 리스트 68번 상세 문구(KTR 기능 리스트 · 제품설명서 6.1 · 사전 체크리스트 탭)는 바꾸지 않음 — "양품/불량 이미지 저장 여부·경로·형식·보존 기간…" 이 지금도 맞는 서술이라 필요할 때만.

## 112. OCR 커스텀 인식 모델 — 레지스트리 참조 · 모델 안의 문자 사전 · 없는 파일은 실패 (VMS #666, 미발행) — **반영 완료**(2026-12-18)

MLOps 에서 학습한 PP-OCR 인식 모델(MLOps #77)을 OCR 도구가 받아 쓰게 했다. 기본 구성(GS 제출 범위)에서 보이는 변화는 ③ 하나다 — ① ② 는 확장 옵션(MLOps)이다.

### 화면 · 동작

- ① (확장 옵션 MLOps) OCR 도구 → PP-OCR ONNX → **Custom Rec Model** 칸 옆에 레지스트리 고르기 버튼. `model://{모델}@{버전|단계}` 가 들어가고, 레시피를 열 때 VMS · Vision Setup 이 미리 받아 둔다(DL 도구의 Model Path 와 같은 방식). `@production` 이 새 버전으로 바뀌면 다음 레시피 열기 때 그 모델로 바뀐다.
- ② 인식 모델에 문자 사전이 들어 있으면(ONNX metadata `character` — MLOps 가 학습할 때 넣는다) **Custom Dict File 보다 그 사전을 쓴다.** 모델과 다른 사전은 글자를 한 칸씩 밀어 읽으면서 오류를 내지 않기 때문이다. 사전이 없는 모델은 종전대로 Dict 칸(비우면 기본 사전).
- ③ **Custom Det Model · Custom Rec Model · Custom Dict File 에 지정한 파일이 없으면 OCR 이 실패한다**("OCR 실패: OCR 커스텀 파일이 없습니다: …" 또는 "… 파일이 없습니다"). 종전에는 기본 모델 · 기본 사전으로 조용히 대신 읽어, 학습한 모델 대신 기본 모델이 검사하는 것을 알아챌 수 없었다. 칸을 비운 경우(기본 모델)는 그대로다.
- 도움말(?) 문구: Custom Rec Model · Custom Dict File 항목에 위 내용.

### 매뉴얼에 고칠 곳

- §6.7 OCR 설정 표의 "Custom Det Model · Custom Rec Model · Custom Dict File" 행(본문 1624행 부근): "비우면 기본 모델" 뒤에 "지정한 파일이 없으면 기본 모델로 대신하지 않고 실패" 한 문장. 그림 변경 없음(버튼은 MLOps 옵션에서만 보인다).
- ① ② 는 GS 제출 매뉴얼 범위 밖(확장 옵션) — 확장 옵션 매뉴얼을 따로 낼 때 넣는다.

## 113. OCR — ROI 를 한 줄로 읽기 (Read ROI as One Line) (VMS #667, 미발행) — **반영 완료**(2026-12-18)

PP-OCR ONNX 엔진에 "글자 검출 없이 ROI 전체를 한 줄로 인식" 옵션을 넣었다. 기본은 꺼짐이라 기존 레시피 동작은 그대로다(이 키가 없는 레시피는 종전대로 검출 → 인식).

### 화면 · 동작

- OCR 도구 → OCR Engine = PP-OCR ONNX → Max Side Length 아래 **[Read ROI as One Line]** 체크박스 (Expert, PP-OCR 일 때만 보임).
- 켜면 ROI 영역을 그대로 인식 모델에 넣는다. 결과는 한 덩어리(Words 1개)이고 글자 상자는 ROI 전체다. Max Side Length 는 쓰지 않는다.
- 쓰는 곳: 위치가 고정된 S/N · Lot 처럼 ROI 하나가 글자 한 줄일 때. 여러 줄이면 줄마다 도구를 둔다. 기울어진 줄은 회전 ROI 로 맞춘다. ROI 가 세로로 1.5 배 넘게 길면 종전과 같이 90° 돌려 읽는다.
- 이유: 검출 단계(기본 모델)가 대비가 낮은 타각에서 글자를 놓치거나 한 줄을 조각내고, 검출 상자를 넓혀 잘라 학습 크롭과 모양이 달라진다. 합성 S/N 300줄 실측 — 검출 → 인식 66.0%, 이 옵션(ROI ≈ 라벨 상자) 85.3%, ROI 가 글자 높이의 15% 넉넉하면 80.0%, 30% 면 68.7%. 그래서 도움말에 "라벨링 때와 비슷한 여백으로 ROI 를 그린다" 를 넣었다.
- 도움말(?) "RecognizeWholeRoi" 항목 신설.

### 매뉴얼에 고칠 곳

- §6.7 OCR 설정 표: Max Side Length 행 뒤에 "Read ROI as One Line (Expert) — 꺼짐 — PP-OCR 전용. 검출 없이 ROI 를 한 줄로 읽음(고정 위치 S/N · Lot, 한 줄당 도구 하나)" 한 행.
- §7.6 OCR 예제: 고정 위치 문자열이면 이 옵션을 켜고 ROI 를 글자 줄에 맞춰 그리는 요령 한 문단(선택).
- 그림: OCR 설정 화면을 Expert 로 찍은 그림이 있으면 체크박스 1행 추가로 재캡처.

## 114. OCR 결과 값 MinConfidence · MLOps 모니터링 신뢰도 집계에 OCR 포함 (VMS #668, 미발행) — **반영 완료**(2026-12-18)

OCR 도구 결과 값에 **MinConfidence** 를 넣었다 — 읽은 줄 가운데 가장 낮은 신뢰도(0~100, Confidence 와 같은 단위). 한 글자도 못 읽었으면 이 값은 없다(Confidence 는 종전대로 0). 판정 규칙(Confidence Threshold 는 평균 Confidence 와 비교)은 바꾸지 않았다.

### 화면 · 동작

- 결과 값 목록(파라미터 연결 · 결과 창)의 맨 끝에 MinConfidence 가 보인다(일괄 시험 CSV 도 맨 끝 열 — 기존 열 위치는 그대로). 엔진(Tesseract · PP-OCR ONNX)과 상관없이 나온다.
- 쓰는 곳: 여러 줄을 읽는 도구에서 한 줄만 흐려져도 평균에는 묻힌다 — 가장 약한 줄을 따로 보거나 Web 파라미터로 올릴 때.
- (확장 옵션 MLOps) PP-OCR ONNX 에 Custom Rec Model 을 지정한 OCR 도구는 이 값/100 을 DL 신뢰도로 검사 결과에 싣는다. Custom Rec Model 이 `model://` 참조면 그 모델 버전으로 이어져 MLOps 모니터링 화면의 모델별 신뢰도 평균에 잡힌다. Tesseract · 내장 모델은 싣지 않는다(학습한 모델이 아니고, 넣으면 같은 스텝의 DL 도구 신호를 가린다).

### 매뉴얼에 고칠 곳

- §6.7 OCR "결과 값" 줄: 끝(VerificationPass 뒤)에 MinConfidence 추가, "가장 낮은 줄 신뢰도(0~100) — 아무것도 못 읽으면 없음" 한 마디.
- 모니터링 연동은 GS 제출 매뉴얼 범위 밖(확장 옵션) — 확장 옵션 매뉴얼을 따로 낼 때 넣는다.

### 반영 기록 — §112 · §113 · §114 함께 (2026-12-18)

- §6.7 OCR 설정 표: Custom Det/Rec Model · Custom Dict File 행에 "지정한 파일이 없으면 기본 모델로 대신 읽지 않고 OCR 이 실패" 한 문장(§112 ③), Max Side Length 행 다음에 Read ROI as One Line (Expert) 행(§113).
- §6.7 결과 값 줄 끝에 MinConfidence(§114), 팁 목록에 "Read ROI as One Line 은 글자 줄에 맞춰 ROI 를 그린 뒤 켜세요" 한 줄.
- 부록 §11 OCR 파라미터 표에 Read ROI as One Line 행(_tool_params.json 에 손으로 한 줄 — extract_tool_params.py 를 다시 돌리면 손으로 다듬은 항목이 사라지므로 돌리지 않음), 문서 이력 3.3 줄에 (§6.7) 항목.
- 그림 변경 없음: 18_OCR.png 는 Expert Mode 꺼짐 · Tesseract 화면이라 새 체크박스가 보이지 않는다. §7.6 예제 문단(선택)은 넣지 않음.
- 산출물: 매뉴얼 v3.3 docx/PDF **235쪽 · 그림 181장 · 경고 0**(쪽수 변화 없음). 검수 113쪽(§6.7 표) · 114쪽(결과 값 · 팁) · 214쪽(부록 표).

## 115. MLOps 모델 참조 — 후보 · 폐기 버전은 라인에 내려가지 않음 (VMS #669, 미발행)

확장 옵션(MLOps 연동)의 변경이다. MLOps 서버가 라인에는 스테이징 · 운영 버전만 내주게 됐고(MLOps PR #78 — 후보 · 폐기는 거절), 라인 쪽이 그 답을 따르게 했다. 학습이 끝나면 후보 버전이 사람 없이 생기므로, 사람이 한 번은 승격한 버전만 검사에 쓰이게 하려는 것이다.

### 화면 · 동작

- VisionSetup 모델 선택 창([레지스트리에서 선택]): [지금 운영 중인 버전] 아래 단계 목록이 production(운영) · staging(테스트 라인) 둘이다 — **candidate(후보)가 없어졌다.**
- 같은 창 [특정 버전 고정]: 후보 · 폐기 버전은 목록에 "(라인에 못 내림)" 으로 보이고, 고르면 [선택] 이 눌리지 않으며 아래 상태 줄에 "vN 은 후보 단계라 라인에 내려가지 않습니다 — MLOps 에서 스테이징으로 올린 뒤 고르세요." 가 나온다.
- 이미 `model://…@candidate` 가 든 레시피는 그 참조를 풀지 못한다(시스템 로그 "모델 참조 준비 실패 … 후보 단계는 따라갈 수 없습니다").
- 번호로 고정한 버전을 MLOps 에서 후보로 내리거나 폐기하면, 레시피를 다시 불러올 때 그 도구는 모델이 준비되지 않은 것으로 보고 불합격 처리한다. **캐시에 파일이 남아 있어도 쓰지 않는다** — 종전에는 캐시본으로 이어 갔다. 시스템 로그에 서버가 말한 이유가 그대로 나온다(예: "v7 은(는) 아직 후보(Candidate) 단계라 라인에 내려가지 않습니다. 모델 상세에서 스테이징(Staging)으로 승격한 뒤 다시 받으세요.").
- 운영 추종(`@production`) 레시피인데 MLOps 에서 운영 버전을 내리기만 하고 새 운영 버전을 올리지 않았으면, 레시피를 다시 불러올 때 같은 식으로 모델이 준비되지 않은 것으로 본다(시스템 로그 "… 운영(Production) 단계에 올라와 있는 버전이 없습니다 …"). 종전에는 캐시에 남은 옛 운영 모델로 이어 갔다. 고정한 버전을 MLOps 에서 지운 경우도 같다. **운영 모델을 바꿀 때는 내리지 말고 새 버전을 운영으로 올린다.**
- 서버에 닿지 못할 때(꺼짐 · 네트워크)와 서버에 그 모델 계열이 아예 없을 때(서버를 새로 설치했거나 주소가 틀림)는 종전과 같다 — 캐시에 있는 모델로 검사를 이어 간다.

### 매뉴얼에 고칠 곳

- GS 제출 매뉴얼 본문 변경 없음(MLOps 는 확장 옵션).
- 확장 옵션 매뉴얼을 낼 때: 모델 선택 창 설명의 단계 목록에서 candidate 삭제, "후보 버전은 스테이징으로 올려야 라인에서 쓴다" 한 문단, 문제 해결 표에 "모델을 받지 못함 — 버전이 후보 · 폐기 단계" 한 행. MLOps 사용자 매뉴얼(4.x 스테이지 · 문제 해결)에는 MLOps PR #78 에서 반영했다.
- 그림: 모델 선택 창 그림이 있으면 단계 목록이 둘인 것으로 재캡처.

## 116. MLOps 로 올리는 사진에 모델 버전 태그 (VMS #672, 미발행)

확장 옵션(MLOps 연동)의 변경이다. 라인이 MLOps 데이터 풀로 올리는 사진(NG 전부 + 양품 1/N 표본)에는 지금까지 판정 · 레시피 · 카메라 · 스텝 태그만 실렸다. 여기에 **그 판정을 한 딥러닝 모델 버전**을 하나 더 싣는다 — 검사 이력에 싣는 것과 같은 식별자다. MLOps 쪽에서 그 사진을 사람이 라벨링하면 "라인은 NG 라고 했는데 사람이 보니 양품" (과검) · "라인은 OK 라고 했는데 사람이 보니 불량" (미검)을 **모델 버전별로** 셀 수 있게 하려는 것이다. 버전을 바꾼 앞뒤의 사진이 한데 섞이면 그 숫자가 어느 모델의 것인지 알 수 없다.

### 화면 · 동작

- VMS 화면 · 설정은 바뀌지 않는다. 로컬에 저장하는 판정 이미지와 Web 업로드의 파일 이름 · 폴더도 그대로다.
- MLOps [수집 사진] 화면에서 라인이 올린 사진의 태그에 `mv:` 로 시작하는 것이 하나 더 보인다 (예: `verdict:ng` · `recipe:ProductA` · `camera:Cam A` · `step:2` · `mv:0f8fad5b…`).
- 실리는 때: 그 스텝의 딥러닝 도구가 `model://` 참조로 MLOps 레지스트리의 모델을 쓰고 그 참조가 버전으로 풀렸을 때. 모델 파일 경로를 직접 지정한 도구 · 딥러닝 도구가 없는 스텝의 사진에는 실리지 않는다 (종전과 같은 태그).
- 한 스텝에 모델 도구가 여럿이면 검사 이력과 같은 하나가 실린다 — 가장 자신 없는 판정을 낸 도구(신뢰도를 낸 도구가 없으면 실행 순서상 첫 모델 도구)의 버전.
- 이미 대기열에 쌓여 있던 사진(전송 전)은 종전 태그 그대로 올라간다.

### 매뉴얼에 고칠 곳

- GS 제출 매뉴얼 본문 변경 없음(MLOps 는 확장 옵션).
- 확장 옵션 매뉴얼을 낼 때: "MLOps 로 올리는 사진에 붙는 태그" 표에 `mv:` 한 줄과 "실리는 때" 한 문장.

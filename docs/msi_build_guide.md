# MSI 빌드 가이드 (BODA Vision AI)

문서 버전: v1.7
대상 빌드: master @ 2026-09-08 (v1.30.0+)
범위: `VMS.MasterSetup` 프로젝트로 BODA VMS MSI 인스톨러 생성

> 코드 서명 (Authenticode) 은 별도 문서 — [gs_msi_code_signing_guide.md](gs/guides/gs_msi_code_signing_guide.md) (PR24) 참고.

---

## 1. 산출물 개요

| 항목 | 값 |
|---|---|
| 인스톨러 형식 | Windows MSI |
| 제품명 | BODA VMS (2026-10-30 전: BODA Vision System) |
| 제조사 | VASIM |
| 기본 설치 경로 | `C:\Program Files (x86)\VASIM\BODA VMS\` (32비트 패키지). **옛 폴더 `VASIM\BODA Vision System` 에 설치된 PC 를 업그레이드하면 그 폴더를 유지** — §6.3 |
| UpgradeCode (고정) | `A70E988A-739F-4CDC-BE08-EBFE03DACA32` |
| 단축키 | 데스크탑 "BODA VMS" + 시작 메뉴 "VASIM\BODA VMS" |
| 빌드 도구 | WiX Toolset 6.0.2 (NuGet) |
| Codepage / Language | 949 / 1042 (Korean) |

---

## 2. 사전 요구

| 도구 | 버전 | 비고 |
|---|---|---|
| .NET 8 SDK | 8.0.x | `dotnet --version` 확인 |
| WiX Toolset | 6.0.2 | `dotnet build` 가 NuGet 으로 자동 복원, 별도 MSI 설치 불필요 |
| Visual Studio 2022 또는 VS Build Tools | 2022 | C++ AVX2 (NativeVision) 빌드용 |
| Windows | 10 / 11 또는 windows-2025 | WiX 6 는 Windows 전용 |

CI runner 는 `windows-2025` 사용 (.github/workflows/build.yml).

---

## 3. 로컬 빌드 — 권장 절차

### 3.1 단일 명령 (가장 간단)
```bash
dotnet build VMS.sln -c Release
```
솔루션 전체를 Release 로 빌드하면 의존성 순서에 따라:
1. VMS.Core / VMS.PLC / VMS.Camera / VMS.VisionSetup
2. VMS (메인 런처)
3. **VMS.MasterSetup → MSI 생성**

### 3.2 MSI 프로젝트만 빌드
```bash
dotnet build VMS.MasterSetup/VMS.MasterSetup.wixproj -c Release
```
ProjectReference 가 VMS 본체 빌드를 트리거하므로 사실상 (3.1) 과 동일한 결과.

> **주의**: Web payload 스테이징(§13.2) 직후에는 `-t:Rebuild` 필수 — payload 파일은
> 증분 빌드 입력으로 추적되지 않아 일반 빌드가 이전 MSI 를 그대로 둘 수 있다.

### 3.3 빌드 산출물
```
VMS.MasterSetup/bin/Release/VMS-<버전>.msi     # 예: VMS-1.4.6.msi
```
파일명의 버전은 `Directory.Build.props` 의 `$(Version)` 을 따름
(wixproj `OutputName` — v1.4.6 부터. 이전 버전 산출물명은 `VMS.MasterSetup.msi`).

용량 확인:
```powershell
Get-Item "VMS.MasterSetup\bin\Release\*.msi" | Select Name, @{N='SizeMB'; E={[math]::Round($_.Length/1MB, 2)}}
```

### 3.4 빌드 후 정리 (필요 시)
```bash
dotnet clean VMS.sln -c Release
```

---

## 4. CI 빌드 — GitHub Actions

### 4.1 자동 실행 조건
`.github/workflows/build.yml` 이 매 push / PR 마다 실행:
- master / main / `feat/**` / `fix/**` 브랜치 push
- master / main 대상 PR
- `workflow_dispatch` 수동 트리거

### 4.2 artifact 다운로드
1. GitHub repo → Actions 탭
2. 해당 워크플로우 run 선택
3. 페이지 하단 **Artifacts** 섹션
4. `BODA-VMS-installer-{git-sha}` 다운로드 (30일 보관 — PR16)

artifact 파일명에 git SHA 가 포함되어 어느 커밋 빌드인지 추적 가능.

### 4.3 Build Summary
CI run 의 Summary 탭에 다음이 출력됩니다:
- Configuration: Release
- Runner: windows-2025
- .NET 버전
- MSI 파일명 + 크기 (MB)
- artifact 이름 + 보관 기간

---

## 5. 프로젝트 구조

### 5.1 `VMS.MasterSetup/VMS.MasterSetup.wixproj`
```xml
<Project Sdk="WixToolset.Sdk/6.0.2">
  <ItemGroup>
    <ProjectReference Include="..\VMS\VMS.csproj" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="WixToolset.UI.wixext" Version="6.0.2" />
  </ItemGroup>
</Project>
```
간결한 SDK-style 프로젝트 — WixToolset.Sdk 가 컴파일 / 링크를 자동.

### 5.2 `VMS.MasterSetup/Package.wxs`
WiX 정의 — 4 Fragment 구성:
| Fragment | 역할 |
|---|---|
| Package (root) | 제품명 / Manufacturer / UpgradeCode / MajorUpgrade / Feature / UI |
| Directory Structure | `ProgramFiles6432Folder\VASIM\BODA VMS` (옛 폴더 업그레이드는 LEGACYDIR* 검색으로 유지) |
| AppFiles ComponentGroup | `<Files Include="$(var.VMS.TargetDir)**" />` — VMS 빌드 출력 자동 수집 |
| WebServer Feature | 동봉 BODA.VMS.Web (`WebPayload\` + `BodaVmsWeb` 서비스 demand 등록 + 방화벽 5292/TCP — §13) |
| DesktopShortcutComp | 데스크탑 "BODA VMS" 단축키 + HKCU 키 (KeyPath, 키 이름은 옛 `Software\VASIM\BODA Vision System` 유지) |
| StartMenuShortcutComp | 시작 메뉴 "VASIM\BODA VMS" 단축키 + RemoveFolder on uninstall |
| AppSetup/VisionSetup 시작 메뉴 | "BODA VMS 설정 마법사" / "Vision Setup" 시작 메뉴 단축키 |

### 5.3 파일 자동 수집
```xml
<Files Include="$(var.VMS.TargetDir)**" />
```
- `$(var.VMS.TargetDir)` = VMS 프로젝트의 `bin/Release/net8.0-windows7.0/` 경로
- ProjectReference 로 자동 정의됨
- 모든 .exe / .dll / 설정 / 네이티브 DLL (OpenCV / OnnxRuntime / NativeVision 등) 일괄 포함

> **주의**: VMS 본체 빌드 후 이 단계가 실행되므로 VMS.csproj 의 의존성 (VMS.VisionSetup / VMS.AppSetup / VMS.PLC / VMS.Camera / VMS.Core / VMS.DeepLearning) 이 모두 포함됨.

---

## 6. 커스터마이징

### 6.1 버전 변경
버전 소스는 **`Directory.Build.props` 의 `<Version>` 단 한 곳**이다. wixproj 가
`$(Version)` 을 WiX preprocessor 변수 `BuildVersion` 으로 전달하고, `Package.wxs` 는
`Version="$(var.BuildVersion)"` 으로 받는다 — Package.wxs 를 수동으로 고칠 일은 없다.
절차는 [release_manual_procedure.md](release_manual_procedure.md) ① 참조.

**같은 버전 다시 빌드(수정판)** — 버전 표기를 그대로 두고 수정만 다시 배포할 때는 `Directory.Build.props`
의 `<BuildRevision>` 을 1 올린다. 파일 버전 넷째 자리(예 1.48.1.**2**)로만 들어가 지원 패키지
`ProductVersion: 1.48.1 (build 2)` 줄과 파일 속성에서 빌드를 구분한다. 화면 · 설치 창 · 제어판 버전은 그대로.
`Package.wxs` 의 `MajorUpgrade AllowSameVersionUpgrades="yes"` 가 같은 버전 설치본도 지우고 교체하므로
덮어 설치하면 된다(이 설정 전 판에서는 제품이 두 줄로 등록되고 파일 버전이 같은 DLL 이 안 바뀔 수 있었다).
새 버전으로 올릴 때는 `<BuildRevision>` 을 0 으로 되돌린다.

### 6.2 제조사 / 제품명
`Package.wxs` line 4-5:
```xml
<Package Name="BODA VMS" Manufacturer="VASIM" ... />
```
OEM 배포 시 동시 변경 + NOTICE / LICENSE 표기 정책 확인 필요 (gs/guides/gs_distribution_policy.md §4.2).

### 6.3 설치 경로
`Package.wxs` line 27:
```xml
<Directory Id="INSTALLFOLDER" Name="VASIM\BODA VMS" />
```
설치 시 UI 의 InstallDir 다이얼로그로 사용자가 다른 경로 선택 가능 (WixUI_InstallDir).

**옛 폴더 유지 (2026-10-30, 제품명 변경)** — `AppSearch` 가 `[ProgramFilesFolder]` · `[ProgramFiles64Folder]` 의
`VASIM\BODA Vision System\VMS.exe` 를 찾으면 `INSTALLFOLDER` 를 그 폴더로 바꾼다
(`SetInstallFolderLegacy*` — 마법사에서는 폴더 화면 기본값으로만, 마법사 없는 설치(인앱 업데이트 · /passive · /qn)는 실행 단계에서).
옮기지 않는 이유: ① `Web\appsettings.Production.json`(Jwt 키 · DB 경로)은 MSI 파일이 아니라 설치 폴더에만 있어
새 폴더로 가면 Web 이 시작되지 않는다 ② 이미 배포된 구버전의 인앱 업데이트 스크립트는 옛 경로의 VMS.exe 를 다시 실행한다.
새 기본 폴더는 신규 설치에만 적용된다. 옛 폴더를 지정 경로로 바꿔 설치한 PC 는 검색에 걸리지 않으므로 업그레이드 마법사에서 원래 폴더를 직접 고른다.

### 6.4 단축키 추가 / 제거
새 단축키 추가는 별도 ComponentGroup 정의 후 Feature 에 ComponentRef 추가. 제거는 RegistryValue + Component 제거.

### 6.5 추가 파일 포함
일반 케이스는 VMS 프로젝트의 빌드 출력에 자동 포함. 빌드 출력 밖 파일 (예: 사전 학습 ONNX 가중치) 포함 시:
```xml
<ComponentGroup Id="ExtraFiles" Directory="INSTALLFOLDER">
  <Files Include="external_dir\**\*.onnx" />
</ComponentGroup>
```
+ Feature 에 `<ComponentGroupRef Id="ExtraFiles" />` 추가.

---

## 7. 트러블슈팅

| 증상 | 원인 | 해결 |
|---|---|---|
| `error WIX0103: Unable to load .wixproj` | WiX SDK 미설치 | `dotnet restore` 재실행 (NuGet 으로 자동 복원) |
| MSI 가 0KB / 빌드는 성공 | VMS 본체 빌드 실패 후 wixproj 가 빈 TargetDir 참조 | 솔루션 전체 빌드부터 다시 시도, 본체 오류 먼저 해결 |
| `error WIX5051: Files matched 0 files` | `$(var.VMS.TargetDir)` 가 비어있음 | VMS.csproj 가 net8.0-windows7.0 TargetFramework 로 출력했는지 확인 |
| `error 1316: A network error occurred while attempting to read from C:\\Users\\...` 설치 시점 | 동일 UpgradeCode 의 다른 버전 캐시 충돌 | 기존 제품을 ProductCode 로 제거(§8.3 — UpgradeCode 로 ProductCode 찾기) 후 재시도 |
| 한글 설치 화면 글자 깨짐 | Codepage / Language 불일치 | Package.wxs 의 `Codepage="949" Language="1042"` 유지 확인 |
| SmartScreen 차단 (외부 배포) | 미서명 MSI | [gs_msi_code_signing_guide.md](gs/guides/gs_msi_code_signing_guide.md) 절차 적용 |
| 단축키 생성 안 됨 | RegistryValue KeyPath 누락 | KeyPath="yes" 확인 |
| 업그레이드 시 이전 설치본 제거 안 됨 | UpgradeCode 가 변경되었거나 Version 미증가 | UpgradeCode 는 영구 고정, Version 만 증가 |

---

## 8. 검증

### 8.1 MSI 메타데이터 확인 (PowerShell)
```powershell
$wi = New-Object -ComObject WindowsInstaller.Installer
$db = $wi.GetType().InvokeMember("OpenDatabase", "InvokeMethod", $null, $wi,
    @((Resolve-Path "VMS.MasterSetup\bin\Release\VMS-*.msi").Path, 0))
$view = $db.GetType().InvokeMember("OpenView", "InvokeMethod", $null, $db,
    @("SELECT * FROM Property WHERE Property='ProductVersion' OR Property='Manufacturer' OR Property='ProductName' OR Property='UpgradeCode'"))
$view.GetType().InvokeMember("Execute", "InvokeMethod", $null, $view, $null)
while ($true) {
    $rec = $view.GetType().InvokeMember("Fetch", "InvokeMethod", $null, $view, $null)
    if ($rec -eq $null) { break }
    "{0} = {1}" -f
        $rec.GetType().InvokeMember("StringData", "GetProperty", $null, $rec, @(1)),
        $rec.GetType().InvokeMember("StringData", "GetProperty", $null, $rec, @(2))
}
```

### 8.2 설치 dry-run (실제 설치 X)
```powershell
msiexec /a "VMS.MasterSetup\bin\Release\VMS-1.4.6.msi" TARGETDIR="C:\Temp\msi-extract" /qb
```
관리 설치 (administrative install) — MSI 내용을 추출만 하고 실제 시스템 변경 없음.

### 8.3 정식 설치 / 제거
```powershell
# 설치 (조용한 모드)
msiexec /i "VMS-1.4.6.msi" /qb

# UI 표시 설치
msiexec /i "VMS-1.4.6.msi"

# 제거 — 설치한 것과 같은 MSI 파일이 있으면
msiexec /x "VMS-1.4.6.msi" /qb

# 제거 — MSI 파일 없이: UpgradeCode 로 설치된 제품의 ProductCode 를 찾아 넘긴다
#   (/x 는 ProductCode 나 MSI 경로만 받는다. UpgradeCode 를 넘기면 "이 작업은 설치된 제품에만 유효" 오류)
$upgrade = "{A70E988A-739F-4CDC-BE08-EBFE03DACA32}"
$wi = New-Object -ComObject WindowsInstaller.Installer
$products = @($wi.GetType().InvokeMember("RelatedProducts", "GetProperty", $null, $wi, @($upgrade)))
$products                                   # 보통 하나 — 둘 이상이면 하나씩 확인
foreach ($pc in $products) { msiexec /x $pc /qb }
```
ProductCode 는 빌드마다 새로 만들어지므로(Package 의 ProductCode 자동) 문서에 고정값을 적지 않는다.

---

## 9. 운영 설치 후 보안 모드 설정 (필수)

**RELEASE 빌드 MSI 는 보안 모드가 명시되지 않으면 부팅 중단**합니다 (PR #123 의
`SecurityLoadPolicy.RequireExplicit` 정책, PR P5-A 에서 활성화). 운영 PC 설치 직후
다음 중 **반드시 한 가지** 설정 — 누락 시 VMS 시작 시 "보안 정책 오류" 메시지박스 표시 후 종료.

### 9.1 권장 — 시스템 환경변수 (관리자 PowerShell)
```powershell
# 운영 (Production): HTTPS 강제 + 엄격한 인증서 검증
[Environment]::SetEnvironmentVariable("BODA_VMS_SECURITY_MODE", "Production", "Machine")

# 또는 setx 명령 (재부팅 또는 새 세션부터 반영)
setx BODA_VMS_SECURITY_MODE Production /M
```

장점:
- system_config.json 손상 / 누락 시에도 보안 모드 유지 (자동 다운그레이드 차단)
- AppSetup wizard 재실행해도 보안 모드는 환경변수가 우선

### 9.2 대안 — system_config.json
AppSetup wizard 의 **Security Mode 페이지(마지막 단계)** 에서 선택 시 자동 기록 (기본 Production).
구버전 wizard 로 생성한 config 에는 이 키가 없음 — wizard 재실행 후 저장하거나 수동 편집:
```json
{
  "securityMode": "Production",
  ...
}
```
경로: `%LocalAppData%\BODA VISION AI\system_config.json`

### 9.3 QA / 디버깅 임시 우회
운영 빌드를 QA 환경에서 일시적으로 Development 모드로 띄우려면:
```powershell
$env:BODA_VMS_RELAX_SECURITY = "1"   # 현재 세션만
# 또는 setx BODA_VMS_RELAX_SECURITY 1
```
설정 시 `SecurityLoadPolicy.WarnOnFallback` 으로 강제 — system_config.json 누락도 허용.
**운영 PC 에는 절대 설정 금지** (인증 다운그레이드 사유).

### 9.4 결정 검증
설치 + 환경변수 설정 후 VMS 시작:
- 정상 시작 → 보안 모드 결정됨
- 시작 시 "보안 정책 오류" 메시지박스 표시 → 9.1 또는 9.2 설정 누락. 환경변수는 새 PowerShell 세션 또는 재부팅 후 반영됨.
- 시작 후 헬스 체크 UI 의 SecurityOptions 항목 메시지 확인:
  - `Mode=Production, Source=Environment` 또는 `Source=ConfigFile` → 정상
  - `Source=FallbackOnError` → Development 폴백 발생 (Warn) → 9.1 / 9.2 명시 권장

### 9.5 Loopback(오프라인 단일 PC) 예외

Production 모드는 http:// URL 을 거부하지만, **loopback 호스트(`localhost` / `127.0.0.0/8` / `[::1]`)는 예외로 허용**한다.
Web 서버가 같은 PC 의 Kestrel(HTTP) 로 동작하는 오프라인 단일 PC 구성에서 트래픽이 PC 밖으로
나가지 않고, 인터넷 없는 환경에선 공인 인증서 발급도 불가능하기 때문. 허용 시 감사 로그에
`InsecureHttpLoopbackAllowed` 로 기록된다.

- 허용: `http://localhost:5292`, `http://127.0.0.1:5292`
- 거부(기존과 동일): 사설망 포함 원격 http (예: `http://192.168.0.10:5292`), hosts 파일 별칭

---

## 10. Web SSO 통합 운영 (선택 — 단일 사용자 계정)

VMS Admin/Manager 인증을 BODA.VMS.Web 으로 위임해 **단일 사용자 계정** 으로 운영. 비밀번호 동기화 부담 / 감사 추적 단절 해소. **설계 문서**: [`docs/gs/guides/SSO_Migration_Plan.md`](gs/guides/SSO_Migration_Plan.md).

### 10.1 활성 조건
- BODA.VMS.Web 이 운영 가동 중 (단일 PC 운영 시 Windows Service 자동 시작 권장)
- VMS 와 Web 간 통신 가능 (`http(s)://<host>:5292` — `system_config.json:webServerUrl`)
- Web 측 admin 계정에 운영자 등록 완료

### 10.2 활성 절차
1. **VMS.AppSetup wizard** Page 2 → "Web SSO (Single Sign-On)" 카드 → "Web SSO 활성" 체크
2. wizard 저장 → `system_config.json` 에 `"webSso": { "enabled": true, "webServerUrl": "..." }` 기록
3. VMS 재시작 → 다음부터 모든 username/password 로그인이 Web 으로 위임

### 10.3 비상 local-admin 운영
**Web 도달 불가 시 유일한 진입점**. SSO 활성 후에도 별도 시드 계정 `local-admin` 이 항상 존재.

| 항목 | 값 / 정책 |
|------|----------|
| 초기 비밀번호 | **없음** — 시드 때는 정해지지 않은 상태라 로그인되지 않는다. 설정 마법사 2 단계에서 정한다. 예전 판의 `vasim1234` 가 남은 PC 는 그 비밀번호로 로그인이 거부되고 마법사에서 새로 정하라고 안내한다 |
| 비밀번호 규칙 | 대문자 · 소문자 · 숫자 · 특수문자 3종 8자 이상 또는 2종 10자 이상 (Web 과 같다) |
| 연속 실패 잠금 | 5회 연속 실패 → 15분 잠금 (모든 로컬 계정 공통, 비밀번호를 새로 정하면 풀린다) |
| 허용 권한 | `StartStop`, `ViewStatistics`, `RestartWebService` (키오스크 운영 + 진단 + Web 재시작) |
| 거부 권한 | `ManageUsers`, `EditRecipe`, `SystemConfiguration` 등 운영 데이터 변경 전체 |
| 사용 로그 | `AuditCategory.Authentication / Success` 에 `IsLocalFallback=true (restricted permissions apply)` 명시 |
| 거부 로그 | `AuditCategory.Authorization / Denied` + "Web SSO 로그인 후 수행하세요" 안내 |

### 10.4 운영 첫 가동 시 — local-admin 비밀번호 정하기 (필수)
1. 설정 마법사 2 단계의 **Local Fallback Admin 비밀번호** 에 비밀번호를 넣고 저장 (비워 두면 저장 완료 창이 "비상 계정을 쓸 수 없다" 고 알린다)
2. SSO 활성 + 운영 PC 재시작
3. **VMS 로그인 화면 → username `local-admin` + 마법사에서 정한 비밀번호** 로 1회 로그인해 폴백 진입 확인
4. 이후 일반 사용자는 Web admin 계정으로 로그인, local-admin 은 Web 도달 불가 시 응급 진입용

### 10.5 운영 검증
- AppSetup 저장 후 `system_config.json` 확인: `"webSso": { "enabled": true, "webServerUrl": "..." }`
- VMS 시작 → 로그인 화면에서 SSO 모드 안내 (PR4 의 `IsWebSsoEnabled` 표시 — UI 향후 보강)
- Web admin 자격으로 로그인 → 성공 → 감사 로그에 "Web SSO ok, Role=..., Grade=..." 기록
- Web Service 일시 중지 → 일반 admin 로그인 시 "local-admin 만 로그인 가능" 안내
- local-admin 로그인 → 운영 데이터 변경 시도 → 거부 + AuditLog 기록

### 10.6 비활성화 / 롤백
- AppSetup wizard 재실행 → "Web SSO 활성" 체크 해제 → VMS 재시작
- 기존 로컬 사용자 계정 그대로 사용 가능 (PR3 가 admin 시드 보존)
- 마이그레이션 PR 시퀀스 (#128 / #129 / #130 / #131 / 본 #132) 의 어떤 단계 후에도 SSO=false 로 즉시 복원 가능

---

## 11. 초기 admin 비밀번호 설정 (필수 — Option C, 2026-06-04)

**디폴트 admin 비밀번호 자동 시드가 제거**되었습니다 (VMS/Web 둘 다). 약한 디폴트 (admin/admin / admin/admin123) 가 GS 보안성 위반 + 양쪽 시스템 비밀번호 불일치 운영 부담 해소.

| 시스템 | 시드 동작 |
|--------|----------|
| VMS UserService | InitializeDatabase 가 local-admin 만 자동 시드. 정규 admin 은 AppSetup wizard 의 PasswordBox 또는 운영자 명시 호출 필요 |
| BODA.VMS.Web | Initial:AdminPassword 환경변수 미설정 + DB 에 admin 없으면 부팅 차단 (InvalidOperationException) |

### 11.1 신규 install 절차

#### VMS 데스크탑
**AppSetup wizard Page 2 → "Initial Admin Passwords" 카드** 에서 2 PasswordBox 입력:
- **VMS Admin 비밀번호**: 정규 admin 계정 — VMS 단독 운영 / SSO 비활성 환경에서 사용
- **Local Fallback Admin 비밀번호**: 비상 폴백 — Web 도달 불가 시에만 사용 (제한 권한)

**규칙**: 최소 8 자, **12 자 이상 권장**. 양쪽 비밀번호는 **다르게 설정** (한쪽 침해가 다른쪽까지 미치지 않도록).

저장 직후 BCrypt 해시로 DB 기록 + 평문 메모리에서 즉시 폐기.
`BodaVision.db` 가 아직 없는 신규 install(설치 직후 VMS 미실행)에서도 wizard 가 DB 를
직접 생성 후 시드하므로, 설치 → wizard 1회 실행만으로 admin 준비가 끝난다.
저장 완료 메시지의 "✓ admin 계정 초기 시드 완료" 로 시드 여부를 확인할 수 있다.

#### BODA.VMS.Web 서버
**Windows Service 설치 직후 (또는 첫 가동 전)** 환경변수 설정:

```powershell
# 운영 (관리자 PowerShell)
setx Initial__AdminPassword "<12자+ 강한 비밀번호>" /M

# 선택 — username 변경시
setx Initial__AdminUsername "<username>" /M

# 또는 개발/QA
dotnet user-secrets set Initial:AdminPassword <비밀번호> --project BODA.VMS.Web/BODA.VMS.Web
```

미설정 시 Windows Service 가 InvalidOperationException 으로 부팅 차단 → 이벤트 뷰어 / Serilog 로그에 다음 메시지:
```
초기 admin 계정이 DB 에 없고 Initial:AdminPassword 가 미설정.
다음 중 하나로 명시:
  - 운영: setx Initial__AdminPassword "<강한 비밀번호>" /M
  ...
```

### 11.2 기존 install 호환 (마이그레이션)

이미 admin 계정이 DB 에 존재하는 환경은 본 변경의 영향 zero — 기존 비밀번호 그대로 사용. 운영자가 권장 시점에 비밀번호 변경:

| 시스템 | 변경 방법 |
|--------|----------|
| VMS admin | VMS 로그인 → 사용자 관리 UI → "비밀번호 변경" |
| VMS local-admin | 동일 (사용자 관리 UI) 또는 AppSetup wizard 재실행 후 LocalAdminPasswordBox 입력 |
| Web admin | Web UI → 사용자 관리 → "비밀번호 변경" |

### 11.3 비밀번호 정책 권장

- 최소 12 자 (운영 환경)
- 대/소문자 + 숫자 + 특수문자 3 종 이상
- 사전 단어 / 디폴트 패턴 (admin, password, 1234, qwerty 등) 금지
- 90 일마다 변경 권장 (GS 보안성 권고)
- 양쪽 시스템 별도 — **동기 금지** (역할/사용 빈도 다름)

### 11.4 검증

- VMS 시작 → 입력한 admin 비밀번호로 로그인 → 정상
- 옛 admin123 시도 → 실패 (기존 install 아닌 경우)
- Web 시작 → /health 200 → admin 으로 로그인 → 정상
- 환경변수 미설정 상태로 Web 재시작 → 부팅 차단 → 이벤트 로그 확인

---

## 12. 다중 인스턴스 운용 (선택 — 한 PC 두 라인)

설비 PC 한 대에서 VMS 를 두 라인으로 운용할 때의 설치 후 구성 절차.
설계 배경: [multi-instance-support.md](design/multi-instance-support.md)

### 12.1 개념

- 인스턴스는 `--instance <이름>` 인자로 구분한다 (이름: 영문/숫자/하이픈/밑줄 1~32자).
- 인자 없이 실행하면 **기본 인스턴스** — 기존 단일 라인 설치와 완전히 동일하게 동작.
- 인스턴스별 데이터 위치: `%LocalAppData%\BODA VISION AI\instances\<이름>\`
  (설정 · 레시피 · 사용자 DB · 감사 로그 · 업로드 큐 전부 분리)
- VMS 에서 External Tools 로 여는 Vision Tool Setup / System Setup 은
  같은 인스턴스를 자동으로 상속한다 (환경변수 `BODA_VMS_INSTANCE`).

### 12.2 구성 절차

1. **바로가기 2개 생성** — 설치된 `VMS.exe` 를 대상으로:
   - `BODA VMS` : 인자 없음 (기본 인스턴스, 1번 라인)
   - `BODA VMS - line2` : 대상 뒤에 ` --instance line2` 추가
2. **2번 인스턴스 초기 구성** — `VMS.AppSetup.exe --instance line2` 실행
   (헤더에 `인스턴스: line2` 배지가 보이는지 확인) →
   2번 라인의 카메라 / ClientIndex / PLC / 비밀번호 구성 후 저장.
3. 각 바로가기로 VMS 실행 — 각자 자기 카메라에만 연결되고,
   Web 서버에는 서로 다른 라인(ClientIndex)으로 표시된다.

### 12.3 주의사항

- **카메라를 겹치게 등록하지 말 것** — 같은 카메라 IP 를 두 인스턴스에 등록하면
  GigE 제어 채널 특성상 나중에 뜬 쪽이 연결에 실패한다.
- **ClientIndex 는 인스턴스마다 다르게** — 매뉴얼 §5.5 라인 번호 규칙 그대로.
- **NIC 대역폭은 공유** — GigE 패킷 크기 / 인터패킷 딜레이는 두 인스턴스의
  카메라 수 합산 기준으로 튜닝.
- 잘못된 인스턴스 이름(한글/공백 등)으로 실행하면 시작 시 오류 메시지와 함께
  종료된다 — 조용히 기본 인스턴스로 뜨지 않는다(카메라 공유 사고 방지).

---

## 13. Web 서버 동봉 (선택 Feature — v1.5.7)

MSI 하나로 VMS + BODA.VMS.Web 서버를 함께 설치하는 구성. 기존 스크립트 설치
(`Install-Web-Offline.ps1`)는 **Web 단독 업데이트** 경로로 계속 유지된다.

### 13.1 구조

| 항목 | 값 |
|---|---|
| Feature | `WebServer` ("BODA VMS Web 서버") — 새 설치는 기본 포함, `INSTALLWEB=0` 으로 제외. **업그레이드(인앱 업데이트 · 같은 버전 교체 포함)는 이전 설치의 구성을 따른다** — 이전 설치에 `WebServiceComp` 가 있으면 포함, 없으면 제외 유지(ComponentSearch, v1.48.1 이하에서 올릴 때도 동작). 명령줄 `INSTALLWEB=0/1` 이 우선. 설치된 PC 에서 같은 MSI 를 다시 실행하면 복구 · 제거만 있으므로(ARPNOMODIFY) 나중에 Web 을 넣으려면 제거 후 재설치 또는 새 버전 MSI 를 전체 UI 로 실행해 체크 |
| 설치 위치 | `<설치 폴더>\Web\` (신규 `C:\Program Files (x86)\VASIM\BODA VMS\Web\`, 옛 설치본은 `…\BODA Vision System\Web\`) |
| Windows Service | `BodaVmsWeb` — **demand(수동) 등록 + 미시작** (아래 13.3) |
| 방화벽 | 인바운드 5292/TCP 규칙 (Firewall.wixext, 제거 시 자동 정리). 프로필은 전부, **허용 원격 주소 = `WEBFWREMOTE`** — 새 설치 기본 `LocalSubnet`(같은 서브넷만). 라우팅된 대역(다른 VLAN 의 사무실 브라우저 · 라인 PC 등)이 붙어야 하면 `msiexec /i VMS-x.y.z.msi WEBFWREMOTE="LocalSubnet,10.20.0.0/16"`(쉼표로 여럿, `*` = 모든 주소). 설치한 값은 `HKLM\SOFTWARE\VASIM\BODA VMS\Web\FirewallRemoteAddresses`(32비트 보기 — WOW6432Node)에 남아 **다음 설치 · 인앱 업데이트가 그대로 쓴다**(명령줄 값이 우선). 이 방식 이전 버전(모든 주소)에서 올리면 저장값이 없어 `*` 를 유지한다 — 좁히려면 그 PC 에서 한 번 `WEBFWREMOTE=LocalSubnet` 으로 설치. 확인: `Get-NetFirewallRule -DisplayName "BODA VMS Web*" \| Get-NetFirewallAddressFilter` |
| 페이로드 | `VMS.MasterSetup\WebPayload\` (self-contained publish, .gitignore 대상) |

payload 는 릴리즈 빌드 전 `tools/stage-web-payload.ps1` 이 채운다. **payload 가 없으면
Web 미포함 MSI 로 빌드된다** (경고만 출력 — CI 는 Web 리포 접근 불가라 항상 이 모드).
즉 CI artifact MSI 는 Mech-Eye SDK 에 이어 Web 서버도 없는 빌드다 — 현장 배포 금지 사유 추가.

### 13.2 릴리즈 빌드 절차

```powershell
.\tools\stage-web-payload.ps1        # Web 리포 publish → WebPayload 스테이징 (동봉 버전 출력)
dotnet build VMS.MasterSetup\VMS.MasterSetup.wixproj -c Release -t:Rebuild
```

`-t:Rebuild` 필수 — payload 파일은 MSBuild 증분 빌드 입력으로 추적되지 않아,
스테이징 후 일반 빌드는 재링크를 건너뛰고 **이전 MSI 를 그대로 둘 수 있다** (크기로 검증).

크기 확인: Web 포함 시 **약 1,130MB** (Web 미포함 1,055MB — 1,100MB 미만이면 payload 누락 의심.
201MB 원본이 CAB 압축으로 약 +73MB 로 줄어든다).
릴리즈 노트에 동봉 Web 버전을 병기한다 (스테이징 스크립트가 출력).

### 13.3 초기 구성 — AppSetup 마법사 (설치 후 필수)

MSI 는 파일 + 서비스 등록만 한다. Web 앱은 `Jwt:Key`/admin 시드 없이는 부팅을 거부하므로
(Option C, §11) 서비스는 **demand 로 등록만** 되고 시작되지 않는다 — 구성 전 재부팅 크래시
루프 방지. 구성은 마법사가 담당한다:

1. 시작 메뉴 → "BODA VMS 설정 마법사 (AppSetup)" → Page 2 → **"Web 서버 초기 구성 (이 PC)"** 카드
2. Web admin 비밀번호 입력 (8자 이상, 12자 권장) → **[초기 구성 실행]** → UAC 승인
3. 마법사가 수행: `Jwt:Key` 무작위 생성 → `Web\appsettings.Production.json` 작성 →
   데이터 폴더(`C:\ProgramData\BODA\VMS`) 생성 → 서비스 **auto 전환 + 시작** → `/health` 응답 확인
4. 완료 후 `http://localhost:5292` 에서 admin 로그인 확인

- 업그레이드(같은 버전 수정판 포함)도 서비스를 demand 로 다시 등록한다. 설치 전 서비스가 **자동 시작**이었으면
  MSI 가 `StartServices` 뒤에 지연 자동(`delayed-auto`) 전환 + 시작을 되돌린다(`WebSvcRestoreAutoStart` ·
  `WebSvcRestoreStart`, 설치 전 값은 `WEBSVCPREVSTART` = 서비스 레지스트리 `Start`). 수동 · 사용 안 함이던
  서비스는 그대로 둔다. 인앱 업데이트 부트스트래퍼(`UpdateInstallService`)의 복원과 같은 정책이라,
  릴리스 페이지에서 받은 MSI 를 직접 설치해도 Web 이 꺼진 채 남지 않는다(1.48.1 build 2 부터).
- 재구성(덮어쓰기)은 거부된다 — 발급된 토큰 무효화 방지. 비밀번호 재설정은 `Reset-AdminPassword` 도구 사용.
- MSI 제거 시 서비스·파일은 제거되지만 **DB 와 appsettings.Production.json 은 보존**된다
  (MSI 미관리 파일 — 재설치 시 그대로 이어받음).

### 13.4 기존 스크립트 설치 현장 마이그레이션

⚠ 서비스명이 같으므로(`BodaVmsWeb`) **기존 서비스를 지우지 않고 MSI 를 설치하면
ServiceInstall 충돌로 설치가 실패/롤백된다.** 순서:

1. 기존 설치 제거: `.\Uninstall-Web.ps1 -ServiceName BodaVmsWeb` (또는 `sc.exe delete BodaVmsWeb`)
2. 계정·토큰 유지가 필요하면 기존 `appsettings.Production.json` 백업
   (기본 `C:\Deploy\BodaVmsWeb\appsettings.Production.json`)
3. MSI 설치 (WebServer Feature 포함)
4. 백업한 설정을 `<설치 폴더>\Web\` 에 복사
   → 마법사 카드가 "구성 완료" 로 표시됨 → 서비스 시작만 확인
   (백업이 없으면 카드에서 새로 구성 — DB 가 이미 있으면 admin 시드는 무시되고 기존 계정 유지)

DB(`C:\ProgramData\BODA\VMS\BodaVision.db`)는 양쪽 방식이 같은 경로를 쓰므로 그대로 유지된다.
구버전 온라인 스크립트(`Install-Web.ps1`, 서비스명 `BODA-VMS-Web`, DB `%LocalAppData%`) 설치는
드물지만, 같은 요령으로 제거 후 DB 를 `C:\ProgramData\BODA\VMS` 로 이동한다.

### 13.5 Web 단독 업데이트

Web 핫픽스마다 1.2GB MSI 를 재발행하지 않는다 — 기존 오프라인 스크립트로 파일만 교체:

```powershell
.\Install-Web-Offline.ps1 -SourcePath <새 publish> -InstallPath "<설치 폴더>\Web"
```

(스크립트는 설정/DB 를 보존하고 서비스 중지 → 동기화 → 재시작한다. 이때 스크립트가
서비스를 재등록하므로 이후 MSI 업그레이드 전에는 다시 13.4 절차를 따른다.)

### 13.6 구성 시나리오 — 올인원(A) / 서버 분리(B)

VMS 는 DB 에 직접 닿지 않고 `system_config.json` 의 `webServerUrl` 하나로 Web 과 통신한다. DB 는 Web 이 도는 PC 에만 있으므로
Web 을 어디에 두느냐가 곧 구성이다. 두 구성 모두 같은 MSI 하나로 설치한다(사용자 절차는 매뉴얼 §2.3 방법 A/B).

| | A. 올인원 (단일 PC) | B. 서버 분리 |
|---|---|---|
| 현장 PC | VMS + 동봉 Web + DB | VMS 만 (동봉 Web 미가동) |
| webServerUrl | `http://localhost:5292` | `https://<서버>` — 원격 http 는 `InsecureUrlGuard` 가 막는다 |
| MSI | 기본 설치 → 마법사 "Web 서버 초기 구성" (13.3) | 기본 설치 후 초기 구성을 실행하지 않거나 `INSTALLWEB=0` |

- **B 에서 동봉 Web 서비스를 켜지 말 것** — 현장 PC 에 별도 DB 가 생겨 데이터가 서버와 갈라진다. 기본값(미시작)을 두면 안전하다.
- B 의 각 현장 PC 는 AppSetup `ClientIndex` 를 **서로 겹치지 않게** 준다 — Web 이 라인을 가르는 키이고, VMS 는 자기 번호의 레시피만 내려받는다.
- **A → B 전환**: 현장 PC 의 Web 서비스를 멈춘 상태에서 `C:\ProgramData\BODA\VMS\BodaVision.db` 와 `-wal` · `-shm` 을 함께 서버로 복사 →
  현장 PC 의 `BodaVmsWeb` 서비스 중지 · 비활성화 → AppSetup 에서 `webServerUrl` 만 서버 주소로 바꾼다.
- Web 만 업데이트할 때: A 는 13.5 단독 업데이트(또는 다음 MSI), B 는 서버에서 `Production_Deploy_Runbook` 배포만 하면 모든 현장에 반영된다.

---

## 14. AI 학습 도구 Feature (v1.31.0 ~ v1.43.x, 제거됨)

2026-10 에 VMS.DeepLearning(WPF 라벨링 · 학습 앱)과 학습 스크립트를 제품에서 제거했다 — 라벨링 · 학습 · 등록은 BODA VMS MLOps 로 일원화.
인스톨러의 `AiTools` Feature · `INSTALLAITOOLS` 속성 · 설치 마법사 체크박스 · `-p:ExcludeAiTools=true` 인증 빌드(`VMS-<버전>-cert.msi`)도
함께 없앴다. 이제 일반 릴리즈 MSI 에 학습 도구 파일이 들어가지 않으므로 인증 제출용으로 따로 빌드할 필요가 없다.

- 업그레이드: 이전 판에서 AI 학습 도구를 포함해 설치한 PC 도 메이저 업그레이드가 옛 제품을 통째로 제거하므로
  `VMS.DeepLearning.*` · `scripts\` · 레지스트리 마커(`AiToolsInstalled`)가 함께 사라진다.
- 빌드 PC 방어: `AppFiles` 수확의 `<Exclude>` 두 줄(`VMS.DeepLearning.*`, `scripts\**`)은 남겨 두었다 — 개발 · 빌드 PC 의
  VMS 출력 폴더에 옛 빌드 산출물이 남아 있어도 MSI 에 섞이지 않게 한다(§ `win-x64\` 잔재와 같은 방어).
- 학습 PC: MLOps 학습 워커 설치 패키지(MLOps 리포 `src/BODA.VMS.MLOps.TrainWorker.Setup`)를 따로 설치한다.

### 14.1 무인 설치

```
msiexec /i VMS-<버전>.msi INSTALLWEB=0                  # Web 서버 제외 (검사 전용 PC)
msiexec /i VMS-<버전>.msi INSTALLWEB=1                  # Web 이 빠진 PC 를 올리면서 Web 추가 (업그레이드 때만 — 기본은 이전 구성 유지)
```

## 15. 관련 문서

| 문서 | 내용 |
|---|---|
| [gs_msi_code_signing_guide.md](gs/guides/gs_msi_code_signing_guide.md) | Authenticode 코드 서명 운영 절차 |
| [gs_distribution_policy.md](gs/guides/gs_distribution_policy.md) | 라이선스 / 배포 채널 / EULA |
| [field_install_checklist.md](field_install_checklist.md) | 현장 설치 실행 체크리스트 (현행) |
| [gs_compliance_overview_v1.0.md](gs/guides/gs_compliance_overview_v1.0.md) | GS 인증 보안 정책 종합 |
| [SSO_Migration_Plan.md](gs/guides/SSO_Migration_Plan.md) | VMS ↔ Web SSO 통합 마이그레이션 설계 (PR1~5) |
| [multi-instance-support.md](design/multi-instance-support.md) | 다중 인스턴스(한 PC 두 라인) 설계 |
| `.github/workflows/build.yml` | CI 빌드 / artifact 정의 |
| `VMS.MasterSetup/Package.wxs` | MSI 구조 정의 |

---

## 변경 이력
| 버전 | 날짜 | 변경 |
|---|---|---|
| v1.0 | 2026-06-01 | 초안 — 로컬 / CI 빌드 절차, 프로젝트 구조, 커스터마이징, 트러블슈팅, 검증 |
| v1.1 | 2026-06-04 | §9 운영 설치 후 보안 모드 설정 절차 추가 (PR P5-A 의 RequireExplicit 활성화 대응) |
| v1.2 | 2026-06-04 | §10 Web SSO 통합 운영 절차 추가 (SSO PR1~5: 단일 사용자 계정 + local-admin 폴백) |
| v1.3 | 2026-06-04 | §11 초기 admin 비밀번호 설정 절차 추가 (Option C: VMS/Web 양쪽 디폴트 시드 제거, 운영자 명시 입력 필수) |
| v1.4 | 2026-07-09 | §12 다중 인스턴스 운용(한 PC 두 라인) 절차 추가 — --instance 바로가기 / AppSetup 인스턴스별 구성 / 주의사항 |
| v1.5 | 2026-08-06 | §13 Web 서버 동봉 추가 — WebServer Feature(payload 스테이징·INSTALLWEB=0) / AppSetup 초기 구성 카드 / 스크립트 설치 마이그레이션 / Web 단독 업데이트 경로 |
| v1.10 | 2026-11-16 | §8.3 · §7 조용한 제거 명령 정정 — `/x` 에 UpgradeCode 대신 MSI 경로 또는 RelatedProducts 로 찾은 ProductCode |
| v1.9 | 2026-10-21 | §14 AI 학습 도구 Feature · 인증 빌드(ExcludeAiTools) 제거 — MLOps 로 일원화 |
| v1.8 | 2026-09-10 | §14 AI 학습 도구 기본 제외 전환(INSTALLAITOOLS 기본값 제거 + 업그레이드 선택 기억 레지스트리 마커 AiToolsMarkerComp + 마커 없던 v1.33 이하 첫 업그레이드용 파일 폴백 AITOOLS_PREVFILE→SetProperty) |
| v1.7 | 2026-09-08 | §14 AI 학습 도구 Feature(AiTools·INSTALLAITOOLS=0) + GS 인증 제출 빌드(-p:ExcludeAiTools=true → VMS-x.y.z-cert.msi) / 관련 문서는 §15 로 |

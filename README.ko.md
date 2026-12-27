# AppLayout

[日本語](README.md) · [English](README.en.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · **한국어** · [Español](README.es.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Português (Brasil)](README.pt.md)

AppLayout은 Windows 창의 위치와 크기를 저장하고 저장된 배치로 되돌리는 앱입니다. 여러 모니터와 최대화된 창을 지원합니다.

앱 정보에서 Microsoft Store에 평점을 남기거나 GitHub에서 기능을 요청하고 버그를 신고할 수 있습니다.

## 다운로드

[GitHub Releases에서 최신 버전 다운로드](https://github.com/nekomimiyks/AppLayout/releases/latest)

`AppLayout-Setup.exe`를 실행한 뒤 시작 메뉴에서 AppLayout을 엽니다. 설정은 JSON 파일로 백업하고 복원할 수 있습니다.
설치 프로그램에서 바탕 화면 바로 가기를 만들 수 있습니다. 설정에서 자동 업데이트 확인을 켜면 GitHub의 새 버전 알림을 받을 수 있습니다. 업데이트 버튼을 누르면 설치 프로그램이 시작됩니다.

## 시작하기

1. 저장할 창을 원하는 위치로 옮기고 크기를 조절하세요.
2. AppLayout 목록에서 해당 행을 **ON**으로 전환하면 배치가 저장됩니다.
3. 「배치 실행」을 눌러 저장된 배치로 돌아갑니다. 「배치 사용」을 켜 두면 자동으로 복원됩니다.

해당 행을 **OFF**로 전환하면 등록이 해제됩니다. 「편집」에서 좌표나 창 일치 규칙을 바꾸고 「설정 열기」에서 표시 언어를 선택할 수 있습니다.

디스플레이 구성별로 배치를 저장할 수 있습니다. 모니터를 연결하거나 분리한 뒤 구성이 갱신되면 창을 원하는 위치에 놓고 해당 행을 **ON**으로 전환하세요. 같은 구성으로 돌아오면 저장된 배치가 선택됩니다. 백업에는 모든 구성이 포함됩니다. 기존 배치는 업데이트 후 처음 감지된 구성으로 이전됩니다.

편집 화면에서 실행 경로를 직접 입력하거나 찾아보기로 EXE 파일을 선택한 뒤 확정해 저장하세요. 실행 중인 앱의 경로가 다르면 현재 경로를 사용할 수 있습니다. 로그인하면 열린 창을 먼저 배치하고, 첫 배치 확인 후 약 10초 뒤에도 실행되지 않은 등록 앱을 시작합니다.

시작할 때 최소화된 등록 창을 저장한 위치와 크기로 한 번만 복원합니다. 최소화 상태를 유지하려면 설정에서 ‘시작 시 최소화 유지’를 켜세요. 이후 직접 최소화한 창은 다시 열리지 않습니다.

## 분할 배치

분할 배치는 최대 18열 × 18행을 지원합니다. 다시 시작한 후 분할 배치를 열면 모니터별로 저장된 앱이 표시됩니다.

![분할 배치](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/ko/split.png)

1. 메인 창이나 시스템 트레이에서 ‘분할 배치’를 엽니다. Ctrl + Alt + Z를 누르면 현재 앱이 선택된 상태로 열립니다.
2. 모니터를 선택하고 왼쪽에서 행 수, 아래에서 열 수를 지정합니다. 2행 4열로 설정하면 8개 영역이 됩니다.
3. 셀 안쪽에서 이웃한 셀까지 드래그하면 셀이 합쳐집니다. 목록에서 앱을 영역으로 끌어 놓으면 창이 바로 이동합니다.
4. 경계선은 기본적으로 고정됩니다. ‘경계선 이동’을 켜면 마우스로 너비와 높이를 조절할 수 있습니다.
5. 왼쪽 목록에서 앱을 선택하면 해당 영역이 강조됩니다. 선택만으로 창이 이동하지는 않습니다.
6. 병합된 영역을 줄이려면 점선을 따라 남길 칸을 드래그하세요. 위 그림에서 코드 편집기의 오른쪽 가장자리를 점선 왼쪽으로 끌면 왼쪽 칸만 남습니다.
7. 앱을 다른 영역으로 옮기거나 ‘배정 해제’를 누르면 빈 영역이 원래 칸으로 나뉩니다. 기본 창의 앱 등록은 유지됩니다.
8. ‘배치 및 저장’을 선택합니다. 모두 미등록 앱이면 ‘한 번만 배치’도 가능합니다. Ctrl + Z로 직전 작업을 취소하고 Esc로 원래 배치로 돌아갑니다.

## 설정 백업 및 복원

기존 PC에서 설정을 열고 **설정 백업**을 선택해 JSON 파일을 저장합니다. 새 PC로 복사한 뒤 **백업에서 복원**을 선택합니다. 자동 배치를 다시 켜기 전에 모니터를 확인하세요.

## 스크린샷

![기본 화면(어두운 모드)](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/ko/main-dark.png)

![기본 화면(밝은 모드)](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/ko/main-light.png)

![설정 및 백업](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/ko/settings-backup.png)

오른쪽 아래의 AppLayout 정보에서 실행 중인 버전과 개발자가 공개한 앱의 링크를 볼 수 있습니다. Microsoft Store 앱을 열 수 없으면 기본 브라우저에서 목록을 엽니다.


## 소스에서 빌드

Windows의 PowerShell에서 다음 명령을 실행하세요. Windows의 .NET Framework 컴파일러가 `AppLayout.exe`를 생성합니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## 라이선스

[MIT License](LICENSE) · [개인정보 처리방침](docs/PRIVACY.md)

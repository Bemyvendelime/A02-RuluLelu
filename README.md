# Campus War 2026 · 우주 산타와 여섯 개의 선물

**RuluLelu** · A조 (대회 저장소 A02) | 1인 교대 또는 2인 협동 3D 퍼즐 플랫포머

첫 지구 배달에서 브레이크 대신 선물 발사 버튼을 눌렀습니다. 불시착한 두 외계인 산타가 서로 **몸의 일부를 떼어 주고받으며** 섬 도시에 흩어진 선물 여섯 개를 되찾아야 합니다. 마지막 선물을 챙긴 뒤 둘이 함께 UFO에 돌아오면 이륙합니다.

[전체 플레이 영상 · 1분 42초](https://github.com/Codex-Community-Korea/A02-RuluLelu/releases/download/orbit-v1/A02-RuluLelu-Gameplay.mp4) · [철문과 분수대 퍼즐 · 31초](https://github.com/Codex-Community-Korea/A02-RuluLelu/releases/download/orbit-v1/A02-RuluLelu-Puzzles.mp4) · [GitHub Releases](https://github.com/Codex-Community-Korea/A02-RuluLelu/releases/tag/orbit-v1)

## 실행과 조작

**심사용 Orbit 빌드**에 섬 도시가 포함되어 있습니다. 운영체제에 맞는 ZIP 전체를 풀고 아래 파일을 실행하세요. Unity 설치, 환경변수 설정, API 키가 필요 없습니다.

| 다운로드 | 실행 파일 |
| --- | --- |
| [Windows x64](https://github.com/Codex-Community-Korea/A02-RuluLelu/releases/download/orbit-v1/Two-Santas-Orbit-Windows-x64.zip) | `Two Santas/Two Santas.exe`를 데이터 폴더와 함께 둡니다. |
| [macOS · Apple Silicon](https://github.com/Codex-Community-Korea/A02-RuluLelu/releases/download/orbit-v1/Two-Santas-Orbit-Mac.zip) | `Two Santas Orbit.app` |

**혼자라면** 게임 시작 후 화면을 클릭하고 `Tab`으로 산타를 바꾸세요. 한 산타가 발판을 밟은 채로 기다리는 동안 다른 산타를 움직일 수 있습니다.

**둘이라면** 같은 사설망에서 호스트가 `L`을 누릅니다. 두 번째 컴퓨터의 Chrome 또는 Edge에서 호스트 화면의 주소를 열고 6자리 PIN을 입력하세요. 게스트는 설치 없이 초록 산타를 조작합니다.

| 하고 싶은 일 | 입력 |
| --- | --- |
| 이동 · 시점 · 점프 | WASD · 마우스 · Space |
| 점토를 최대 20kg 건네기 · 펀치로 최대 15kg 가져오기 | B · F |
| 눕기와 일어서기 · 목표 방향 확인 | G · C |
| 조작 교대 · 빨강과 초록 직접 선택 | Tab · 1과 2 |
| 구간 선택 · 체크포인트 재시도 · 일시정지 | M · R · Esc |

### 심사위원 추천 구간

두 산타는 각각 100kg으로 시작합니다. 먼저 **횡단보도**에서 점토를 한 번 건네고 두 저울의 바늘을 비교해 보세요. 공원 철문이 조금만 열렸다면 어느 쪽으로 체중을 더 옮겨야 할까요?

시작 화면에서 **M**을 누르면 아래 구간부터 바로 체험할 수 있습니다. 구간을 선택하면 이전 진행 상황이 초기화됩니다.

- **04 분수 광장 · 희미한 소리** — 분수 앞을 걸어 보세요. 발밑에서 빈 소리가 나는 곳을 찾았다면, 점프하는 높이와 착지할 때의 몸무게를 바꿔 보세요.
- **10 시소와 크레인** — 가벼운 산타를 시소로 날려 보내고, 끊어진 다리 너머로 점토를 건네세요. 먼저 건너간 산타가 크레인으로 강판 두 장을 이어야 다시 만날 수 있습니다.

[전체 조작법과 11개 구간 공략](two-santas/README.md)

### 실행이 어려울 때

- 게스트 화면이 끊기면 화질을 **빠르게**로 바꾸세요. 기기 간 통신이 차단된 행사장에서는 개인 핫스폿을 쓰거나 `L`로 방을 닫고 한 대에서 교대로 플레이할 수 있습니다. 연결은 HTTP를 사용하므로 신뢰하는 사설망에서만 방을 여세요.
- 공개 소스에는 구매한 도시 원본이 없습니다. 해당 패키지가 없으면 설원 코스가 열리므로 심사에는 위 Orbit 빌드를 사용하세요. 패키지 보유자는 [Unity 빌드 안내](two-santas/README.md#modern-island-city-설치와-씬-선택)를 따라 도시를 열 수 있습니다.

## 제작 기록

- **개발 환경** — Unity 프로젝트의 버전 표기는 6000.3.0f1입니다. Mac과 Windows 배포본은 Unity 6000.7.1f1에서 빌드했습니다. 저장소에 기록된 첫 게임 코드 커밋은 12월 20일 오전 11시 7분입니다. 저장소의 제작 기록은 행사 당일 작업부터 시작합니다.
- **당일 작업** — 팀은 이동과 펀치를 시험한 뒤 체중의 역할을 바꿨습니다. 평소에는 체중을 보존하고 폭염 구간에서만 감소시킵니다. 이제 같은 몸무게도 철문을 지날 때와 친구를 시소로 날릴 때 쓸모가 달라집니다.
- **Codex 활용** — OpenAI Codex(GPT-6)로 체중 전달과 퍼즐 판정을 구현하고, 두 산타의 입력을 자동으로 재현하는 테스트를 작성했습니다. 철문 앞에서 점토가 도착하기 전에 통과하는 경우, 분수 옆에서 제자리 점프로 바닥이 깨지는 경우를 따로 검사했습니다. 게임 실행 중 OpenAI 모델이나 API를 호출하지 않습니다.
- **검증** — Unity EditMode 106개와 PlayMode 29개를 통과했습니다. Mac에서 두 산타를 자동 조작해 선물 여섯 개 회수와 UFO 귀환을 확인했습니다. Windows x64 빌드는 생성 및 ZIP 무결성 검사를 마쳤습니다.

| GitHub 계정 | 기여 |
| --- | --- |
| `minseok1232-svg` | 체중 규칙, 섬 도시 퍼즐, LAN 협동, UFO 연출, 빌드 통합과 검증 |
| `treeia7453` | 초기 타이틀과 오프닝, 반죽 산타 캐릭터와 동작, 음원 수집 |
| `singsingseeweed` | 설원 시제품의 체중 관리, 쿠키와 질량 공, 자동 시점, Windows 빌드 |

## 외부 자료

| 라이브러리·에셋 | 출처 | 라이선스 | 사용 범위 |
| --- | --- | --- | --- |
| Minipoly by Stylarts · Modern Island City URP | [Leartes Studios · Cosmos](https://cosmos.leartesstudios.com/) | [Cosmos 구매 라이선스](https://cosmos.leartesstudios.com/legal/digital-asset-licensing-contract) | 섬 도시의 건물, 공원, 도로, 대교와 바다 |
| 배경음악 2곡과 효과음 12개 | [제작자와 개별 원본 링크](two-santas/docs/audio-credits.md) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 일반·폭염 구간 음악, 점토·쿠키·선물 등의 효과음 |
| Unity 패키지 | [Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@latest/) · [URP](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest/) · [Test Framework](https://docs.unity3d.com/Packages/com.unity.test-framework@latest/) | [Unity Companion License](https://unity3d.com/legal/licenses/unity_companion_license) | 키보드와 마우스 입력, 3D 렌더링, 자동 테스트 |

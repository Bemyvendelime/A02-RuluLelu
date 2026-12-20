# 두 산타 시작 화면과 그림 오프닝

이 패치는 기존 Unity 게임 앞에 시작 화면과 6장 그림 오프닝을 추가합니다.

- 게임 시작: 6장 오프닝 이후 기존 GameRoot의 SnowRun 시작
- 오프닝은 그림만 표시하며 자막, 장 번호, 버튼, 진행 표시와 마우스 커서를 숨깁니다.
- 이야기 다시 보기: 오프닝을 본 뒤 제목 화면 복귀
- 자동 넘김: 장당 4.5초, Space/Enter/오른쪽 화살표로 다음 장, 왼쪽 화살표로 이전 장
- P: 자동 넘김 켜기/끄기, Esc: 오프닝 건너뛰기
- 설정: 전체 음량 저장 및 창/전체 화면 전환
- 메뉴: 마우스, 방향키와 Enter, 게임패드 십자키와 A 지원

Assets 폴더를 기존 two-santas 프로젝트의 Assets에 합칩니다. GameRoot.cs의 시작 경로가 변경됩니다. 기존 GameRoot를 별도로 수정했다면 BeginCourse 메서드와 OpeningMenu 연결 부분만 병합하세요.

그림 원본은 Resources/Opening에 포함됩니다. Story.png는 원본 6컷 시트를 런타임에서 잘라 표시하므로 별도 이미지 생성이나 동영상 재생 플러그인이 필요 없습니다. 한국어 글꼴은 실행 컴퓨터의 시스템 글꼴을 사용합니다.

빌드 도구: TwoSantas.EditorTools.OpeningBuild.Windows. 기존 SnowBuild.Windows에서도 메뉴는 표시됩니다. OpeningBuild는 그림의 무압축/최대 2048 텍스처 설정도 적용합니다.

게임 코스는 기존 설정을 따릅니다. 로컬에 Modern Island City 패키지가 없으면 기존 설원 코스로 연결됩니다. 도시 에셋은 이 패치에 포함되지 않습니다.

자동 검증용 기존 실행 인자(-santaTour, -santaSurvival, -santaCapture, -santaLoopback, -atelier 계열)는 메뉴를 건너뜁니다. 직접 코스를 시작해야 할 때는 -skipOpening 인자를 사용할 수 있습니다.

# 두 산타의 소리 후보

빵 나눔, 눈밭 움직임, 손짓과 협동 퍼즐에 어울리는 효과음 20개와 배경음악 2곡입니다. 게임의 재생 코드는 그대로 유지했습니다.

- [12초 데모](TwoSantas-Demo.wav)에서 눈밭 걷기, 쿠키 먹기, 빵 나눔, 구르기, 손짓, 구간 완료 순으로 들을 수 있습니다. 게임 동작에 맞춰 편집한 예시입니다.
- [장면별 미리듣기](TwoSantas-Listen.html)를 내려받아 브라우저로 열면 음원을 하나씩 비교할 수 있습니다. 배경음악은 첫 18초만 들려줍니다.
- [게임용 효과음](../../Assets/_Game/Audio/SFX)은 44.1 kHz 모노 WAV입니다. [효과음 원본](../../Art/Source/Audio)과 [배경음악 원곡](../../Assets/_Game/Audio/Music)도 포함했습니다.
- [파일별 출처표](Sound-Guide.csv)에 제작자, 원문, GitHub 다운로드 주소, 편집 구간, 길이, 원본 SHA-256을 기록했습니다. 표의 파일 경로는 이 프로젝트의 `two-santas` 폴더를 기준으로 합니다.

## 소리 배치

눈 맵의 빵 나눔은 손에서 떨어지는 순간과 다른 산타가 받는 순간 사이에 0.58초를 둡니다. 데모에서는 각각 4.25초와 4.83초에 들립니다. 자유 투척에서는 실제로 짝꿍이 받아야 받기 효과음을 재생하는 편이 좋습니다.

| 번호 | 동작 | 음원 | 제작자 | 제안 |
| --- | --- | --- | --- | --- |
| 1 | 빵 던지기 | [pluck 001](../../Assets/_Game/Audio/SFX/01_toss.wav) | [Kenney](https://kenney.nl/assets/interface-sounds) | 나눔 키를 누르는 순간 짧게 톡. 손을 떠나는 시점을 알려 줍니다. |
| 2 | 짝꿍이 받기 | [Twinkle wink](../../Assets/_Game/Audio/SFX/02_catch.wav) | [MLaudio](https://freesound.org/people/MLaudio/sounds/511485/) | 눈 맵에서는 0.58초 뒤에 반짝. 자유 투척은 실제로 받아 낸 순간에만 울립니다. |
| 3 | 쿠키 한입 | [Crunching a cookie](../../Assets/_Game/Audio/SFX/03_bite.wav) | [Morgan169](https://freesound.org/people/Morgan169/sounds/362024/) | 음식을 주워 먹을 때만 바삭하게. 빵을 주고받을 때의 소리와 구별됩니다. |
| 4 | 배가 불러올 때 | [maximize 001](../../Assets/_Game/Audio/SFX/04_grow.wav) | [Kenney](https://kenney.nl/assets/interface-sounds) | 한입 먹은 직후에 작게 덧붙입니다. 몸무게가 늘어나는 쪽 산타에게만 들려주세요. |
| 5 | 배가 줄어들 때 | [minimize 001](../../Assets/_Game/Audio/SFX/05_shrink.wav) | [Kenney](https://kenney.nl/assets/interface-sounds) | 빵을 건넨 산타의 배가 쏙 들어가는 동작에 맞춥니다. |
| 6 | 눈밭 걸음 A | [footstep snow 000](../../Assets/_Game/Audio/SFX/06_snow_a.wav) | [Kenney](https://kenney.nl/assets/impact-sounds) | 가벼운 산타의 첫걸음. 다음 걸음에는 B를 써서 반복감을 줄입니다. |
| 7 | 눈밭 걸음 B | [footstep snow 001](../../Assets/_Game/Audio/SFX/07_snow_b.wav) | [Kenney](https://kenney.nl/assets/impact-sounds) | 왼발과 오른발에 번갈아 쓰고, 두 산타의 재생 높이를 조금 다르게 잡습니다. |
| 8 | 눈을 깊이 밟을 때 | [Footsteps crunching in the snow](../../Assets/_Game/Audio/SFX/08_snow_heavy.wav) | [Nimlos](https://freesound.org/people/Nimlos/sounds/432285/) | 실제 눈을 밟은 녹음에서 한 걸음만 뽑았습니다. 무거워진 산타에게 어울립니다. |
| 9 | 데굴데굴 구르기 | [cloth1](../../Assets/_Game/Audio/SFX/09_roll.wav) | [Kenney](https://kenney.nl/assets/rpg-audio) | 코트 자락이 스치는 소리입니다. 구르기 시작할 때 한 번만 재생합니다. |
| 10 | 배부터 착지 | [impactSoft heavy 000](../../Assets/_Game/Audio/SFX/10_land.wav) | [Kenney](https://kenney.nl/assets/impact-sounds) | 착지 순간에 푹신한 충격음을 냅니다. 구르기 끝에 약하게 섞어도 좋습니다. |
| 11 | 1  만세 | [Tiny bells jingling](../../Assets/_Game/Audio/SFX/11_cheer.wav) | [Reitanna](https://freesound.org/people/Reitanna/sounds/323731/) | 양손이 가장 높이 올라갈 때 짧게 방울을 울립니다. |
| 12 | 2  저기 봐 | [click 001](../../Assets/_Game/Audio/SFX/12_point.wav) | [Kenney](https://kenney.nl/assets/interface-sounds) | 검지가 뻗는 순간 한 번만 딸깍. 방향을 가리키는 동작을 살립니다. |
| 13 | 3  안 돼 | [error 002](../../Assets/_Game/Audio/SFX/13_no.wav) | [Kenney](https://kenney.nl/assets/interface-sounds) | 손가락을 좌우로 흔드는 동안 작게 두 번. 연속 입력 시 소리가 겹치지 않게 합니다. |
| 14 | 4  알겠어 | [confirmation 001](../../Assets/_Game/Audio/SFX/14_yes.wav) | [Kenney](https://kenney.nl/assets/interface-sounds) | 엄지를 들어 올릴 때 짧게 응답합니다. 전달 성공의 반짝임보다 작게 둡니다. |
| 15 | 저울이 맞을 때 | [metalLatch](../../Assets/_Game/Audio/SFX/15_scale.wav) | [Kenney](https://kenney.nl/assets/rpg-audio) | 목표 무게에 처음 도달한 순간 저울이 잠기는 소리로 씁니다. |
| 16 | 오븐 타이머 | [Small bell, single ping](../../Assets/_Game/Audio/SFX/16_oven.wav) | [steffcaffrey](https://freesound.org/people/steffcaffrey/sounds/452379/) | 빵이 구워지거나 준비가 끝나는 순간에 한 번만 울리는 맑은 종입니다. |
| 17 | 화덕 옆에서 | [Fire crackling and popping](../../Assets/_Game/Audio/SFX/17_fire.wav) | [jmehlferber](https://freesound.org/people/jmehlferber/sounds/370938/) | 장작이 타는 소리입니다. 화덕에 가까워질 때만 작게 키우고 반복 경계는 겹쳐 주세요. |
| 18 | 선물 열기 | [Unwrapping a Christmas present](../../Assets/_Game/Audio/SFX/18_gift.wav) | [escortmarius](https://freesound.org/people/escortmarius/sounds/141123/) | 선물 포장을 푸는 소리 중 종이가 크게 바스락거리는 부분입니다. |
| 19 | 메뉴 책장 넘기기 | [bookFlip1](../../Assets/_Game/Audio/SFX/19_page.wav) | [Kenney](https://kenney.nl/assets/rpg-audio) | 시작 화면에서 페이지가 넘어가는 동작에 맞춥니다. |
| 20 | 구간 완료 | [jingles PIZZI01](../../Assets/_Game/Audio/SFX/20_clear.wav) | [Kenney](https://kenney.nl/assets/music-jingles) | 두 산타가 함께 목표를 달성했을 때만 짧은 현악 팡파르를 들려줍니다. |
| 21 | 눈 마을과 대기실 | [Wintery loop](../../Assets/_Game/Audio/Music/Wintery_loop.wav) | [Emma_MA](https://opengameart.org/content/wintery-loop) | 피아노와 목관이 들리는 잔잔한 겨울 곡입니다. 두 산타가 조작을 익히는 첫 장면에 추천합니다. |
| 22 | 바쁜 협동 구간 | [Happy synths loop with slight christmas feeling](../../Assets/_Game/Audio/Music/Christmas_synths.ogg) | [3xBlast](https://opengameart.org/content/happy-synths-loop-with-slight-christmas-feeling) | 빠른 신스와 종소리가 어울리는 160 BPM 곡입니다. 시간에 쫓기는 구간에만 써 보세요. |

## 이용 조건

선정한 음원 22개의 원출처에서 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)을 확인했습니다. 상업적 이용과 편집이 가능하며 저작자 표기는 선택 사항입니다. 이 안내는 선정한 음원에만 해당합니다. 같은 저장소에 다른 조건의 파일도 있습니다.

- [Kenney 오디오 출처 기록](https://github.com/Mcamento8/open-game-sfx-index/blob/main/ATTRIBUTION.md)
- [Christmas Soundboard의 파일별 이용 조건](https://github.com/mayerwin/christmas-soundboard/blob/main/CREDITS.md)
- [OpenGameArt 음악 파일 목록](https://github.com/zuujis-cc0/opengameart-music-77/blob/main/MANIFEST.tsv)

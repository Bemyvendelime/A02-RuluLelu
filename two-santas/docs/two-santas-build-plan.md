# 두 산타의 집 탈출: 구현 계획서

> **For agentic workers:** superpowers 스킬이 있으면 superpowers:subagent-driven-development 또는 superpowers:executing-plans로 작업을 하나씩 진행한다. 없으면 작업 1부터 순서대로 하고, 각 단계의 체크박스(`- [ ]`)를 채운다.

**Goal:** 두 사람이 한 화면에서 서로 때려 질량을 주고받으며 5분 안에 집을 탈출하는 3D 협동 퍼즐 게임을 만든다.

**Architecture:** 퍼즐 판정은 Unity에 의존하지 않는 순수 C#(`Core`)이 정수 질량으로 처리하고, 물리와 그림은 그 결과를 따라간다. 맵은 에디터에서 손으로 놓지 않고 `HouseData.cs`의 좌표표를 읽어 코드로 생성한다. 장치끼리는 방마다 하나씩 있는 신호판(`Signals`)으로만 연결한다.

**Tech Stack:** Unity 6.3 LTS, C#, URP, Input System, Unity Test Framework. 외부 에셋 없음.

## 첫 시제품 진행 기록

- 작업 1~4를 구현하고 사용자 요청에 따라 [물리 실험실](../README.md)을 추가했다. 두 사람이 직접 확인하는 첫 단계에서 대기한다.
- 실험실에서만 설명과 슬라이더를 노출한다. 게임의 시작 수치는 아래 표를 따른다. 연습장에서는 두 산타가 좁은 공간에서 서로 지나갈 수 있다.
- 브라우저 테스트 13개와 Mono에서 실행한 C# 테스트 50개가 통과했다. C# 컴파일에는 이 Mac에 설치된 Unity 6.7 참조 어셈블리를 사용했다. 프로젝트 목표 버전은 6.3 LTS다.
- Unity 에디터 라이선스가 없어 ProjectSetup 실행, Unity Test Runner의 EditMode와 PlayMode 및 실제 플레이 검증은 비워 두었다. 단계별 커밋은 로컬 검증 기준으로 기록했다.

## 목차

1. 시작 전에 사람이 할 일
2. Global Constraints
3. 게임 규칙
4. 맵 디자인
5. 코드 구조
6. Review Focus
7. 작업 순서 (작업 1~10)
8. 사람이 확인하는 지점

---

## 1. 시작 전에 사람이 할 일

1. Unity Hub에서 **Unity 6.3 LTS**를 설치하고 라이선스를 활성화한다.
2. Hub에서 **Universal 3D** 템플릿으로 `two-santas` 프로젝트를 만들고, 한 번 연 뒤 에디터를 닫는다. 에디터가 열려 있으면 명령줄 테스트가 실행되지 않는다.
3. 이 파일을 프로젝트 폴더의 `docs/two-santas-build-plan.md`에 넣는다.
4. 환경 변수 `UNITY`에 Unity 실행 파일 경로를 넣는다.
5. 코딩 도구를 프로젝트 폴더에서 열고 이렇게 시킨다.

```text
docs/two-santas-build-plan.md를 처음부터 끝까지 읽고 작업 1부터 순서대로 구현해.
각 작업은 테스트가 통과하면 커밋하고, "사람 확인" 지점에서는 멈추고 나에게 알려줘.
```

---

## 2. Global Constraints

- Unity 6.3 LTS를 쓰고, 제작 도중 버전을 올리지 않는다.
- PC 한 대, 한 화면, 2인용. 온라인, 저장, 점수, 추가 스테이지, 1인 플레이는 만들지 않는다.
- 목표 플레이 시간 5분: 지하실 1분, 부엌 앞칸 1분, 부엌 뒤칸 1분, 굴뚝 1분 30초, 여유 30초.
- 게임 안에 글로 된 설명을 넣지 않는다. 안내는 모양, 색, 움직임, 소리로 한다.
- 두 산타의 질량 합은 언제나 6이다. 퍼즐 판정은 `Rigidbody.mass`가 아니라 `MassPool`의 정수만 읽는다.
- 씬은 `Assets/_Game/Main.unity` 하나이고, 안에는 `GameRoot` 오브젝트 하나만 둔다. 나머지는 실행할 때 코드로 만든다.
- 맵 좌표는 `HouseData.cs`에만 적는다. 다른 파일에 좌표를 쓰지 않는다.
- 모델, 소리, 텍스처는 코드로 만든다. PEAK는 분위기만 참고하고 캐릭터와 소품을 따라 만들지 않는다.
- 단위는 m, 초. `x` 오른쪽, `y` 위, `z` 안쪽. 중력은 `(0, -20, 0)`.
- 네임스페이스는 `TwoSantas.Core`, `TwoSantas.Game`. 코드 이름은 영어, 주석은 한국어.

---

## 3. 게임 규칙

### 질량

한 대 맞으면 맞은 쪽의 질량 1이 때린 쪽으로 넘어간다. 맞은 쪽이 0이면 질량은 넘어가지 않는다.

| 질량 | 몸 반지름 | 이동 속도 | 점프 높이 | 특징 |
|---|---|---|---|---|
| 0 | 0.30 | 2.0 (공중) | 없음 | 중력 없이 초당 1.2로 상승 |
| 1, 2 | 0.35 | 5.0 | 2.5 | 빠름 |
| 3 | 0.45 | 4.5 | 1.5 | 굴뚝 목을 지나는 가장 큰 몸 |
| 4, 5 | 0.60 | 3.5 | 0.8 | 저울의 초록 눈금 |
| 6 | 0.80 | 2.5 | 0.3 | 바닥 스위치를 누름 |

키는 항상 1.6이다. 질량 6이면 지름과 키가 같아 공처럼 보인다. 크기는 0.2초에 걸쳐 바뀐다.

### 조작

| 동작 | 게임패드 | 키보드 1P (빨강) | 키보드 2P (초록) |
|---|---|---|---|
| 이동 | 왼쪽 스틱 | WASD | 방향키 |
| 점프 | 아래 버튼 (A) | Space | 오른쪽 Shift |
| 펀치 | 왼쪽 버튼 (X) | F | . |
| 잡기 | 오른쪽 버튼 (B) | G | / |

첫 번째 게임패드는 빨강, 두 번째는 초록이다. 키보드는 게임패드가 있어도 항상 함께 작동한다. 진행자 키는 R(구역 다시 시작)과 N(다음 구역)이다.

### 펀치

- 중심 사이 거리 1.5 이내, 바라보는 방향에서 좌우 60도 이내인 친구를 자동으로 맞힌다. 친구가 없으면 같은 범위의 상자를 맞힌다.
- 수평 거리가 0.3보다 가까우면 방향을 따지지 않는다.
- 간격은 0.4초. 맞으면 0.4초 동안 래그돌이 되고 수평으로 약 0.5 밀린다.
- 줄에 매달림, 고리를 잡음, 굴뚝에 낌 상태에서는 질량만 바뀌고 래그돌과 밀림이 없다.
- 굴뚝에 낀 친구는 방향과 상관없이 거리 2.5까지 맞힐 수 있다. 낀 산타는 때릴 수 없다.

### 잡기

- 우선순위는 레버, 도르래 고리, 장식 줄 순서다. 몸 중심에서 1.0 이내면 잡는다.
- 이미 당긴 레버는 후보에서 빠진다.
- 줄에 매달리면 스틱 위아래로 초당 2씩 오르내리고, 매달린 채 때릴 수 있다.
- 자동으로 잡아 주는 줄은 산타가 스스로 놓으면, 그 산타가 반경 밖으로 나갔다 올 때까지 다시 잡아 주지 않는다.
- 매달린 상태에서 점프를 누르면 놓는다. 잡기를 누르면 가까운 레버를 당기고, 레버가 없으면 놓는다.

### 산타 상태

| 상태 | 조작 | 다음 상태로 가는 조건 |
|---|---|---|
| `Normal` | 전부 | 맞으면 `Ragdoll`, 잡으면 `Hanging` 또는 `OnHook` |
| `Ragdoll` | 없음 | 0.4초 뒤 `Normal` |
| `Hanging` | 오르내림, 펀치, 놓기 | 놓으면 `Normal` |
| `OnHook` | 놓기 | 자루가 떨어지면 `Launched` |
| `Launched` | 없음 | 굴뚝 목에 닿으면 `Stuck` |
| `Stuck` | 없음 | 질량이 3 이하가 되면 지붕으로 튀어나와 `Normal` |
| `Parked` | 없음 | 출구에 먼저 도착해 기다림. 둘 다 도착하면 다음 방 |

---

## 4. 맵 디자인

### 공통

- 모든 방의 깊이는 `z = -1.5 ~ 1.5`. 앞면에는 보이지 않는 벽, 뒷면에는 보이는 벽을 둔다.
- 아래 표의 `x`, `y`는 시작~끝 범위이고 방 왼쪽 아래 바닥이 `(0, 0)`이다. 표에 `z`가 없으면 깊이 전체를 차지한다.
- 글자 그림은 배치를 이해하기 위한 것이다. 표와 다르면 표가 맞다.
- 방은 월드에서 `x`로 100씩 떨어뜨려 놓고, 한 번에 하나만 만든다.
- 카메라는 방마다 고정. 시야각 35도, 아래로 12도 기울이고 `frame` 범위가 16:9 화면에 다 들어오는 거리로 물러난다.
- 부엌 앞칸과 뒤칸은 같은 방이며 카메라도 하나다. 이어지는 순간에 화면 전환이 없다.

### 구역별 시작값

| 구역 | 빨강 질량 | 초록 질량 | 빨강 시작 위치 (발) | 초록 시작 위치 (발) |
|---|---|---|---|---|
| `Basement` | 3 | 3 | (1.8, 0) | (2.9, 0) |
| `KitchenFront` | 4 | 2 | (1.2, 0) | (2.4, 0) |
| `KitchenBack` | 6 | 0 | (9.0, 0) | (9.8, 3.0) |
| `Chimney` | 0 | 6 | (2.0, 0) | (6.0, 0) |

질량 시작값은 R과 N을 눌렀을 때만 적용한다. 정상 진행으로 들어오면 앞 구역의 질량을 그대로 가져온다.

### 4-1. 지하실: 규칙을 발견한다

```text
  ┌────────────────────────────────────────────┐ 천장 2.2
  │▓▓        ┌──┐                        ║     │
  │▓▓ R  G   │상│        [저울 4~5]      문 출구│
  │▓▓        │자│        ‾‾‾‾‾‾‾‾‾‾      ║     │
  └────────────────────────────────────────────┘
   0        3.9 4.9      7.2   8.7      11   12
```

`frame`: x -0.5~12.5, y -0.5~2.7

| id | 종류 | x | y | 설정 |
|---|---|---|---|---|
| floor | 벽 | 0~12 | -0.5~0 | |
| ceiling | 벽 | 0~12 | 2.2~2.7 | |
| wall_left | 벽 | -0.5~0 | 0~2.2 | |
| wall_right | 벽 | 12~12.5 | 0~2.2 | |
| junk | 벽 | 0~1.0 | 0~2.2 | 부술 수 없는 상자 더미 모양 |
| crate_low | 상자 | 3.9~4.9 | 0~1.1 | 한 대에 부서짐 |
| crate_high | 상자 | 3.9~4.9 | 1.1~2.2 | 한 대에 부서짐 |
| scale | 저울 | 7.2~8.7 | 바닥 | 위에 선 질량의 합이 4~5로 1초 유지되면 신호 `scale_ok` |
| door_exit | 문 | 11.0~11.3 | 0~2.2 | `scale_ok`로 열리고 계속 열림 |
| exit | 출구 | 11.4~12.0 | 0~2.2 | 다음: `KitchenFront` |

**풀이:** 상자를 부수려고 때리다 옆 친구가 맞는다 → 질량이 바뀌는 걸 본다 → 한 명이 4나 5가 되어 저울에 선다. 둘이 함께 서면 6이라 열리지 않는다.

**막힘 방지:** 천장이 낮아 떠오른 친구도 바닥에서 바로 때릴 수 있다.

### 4-2. 부엌: 띄워 보내고, 역할을 바꾼다

```text
                                  ┌──────────────┐ 8.2
                                  │ 덕트  (레버B) │→ 출구
  ┌──────────────┬─┬──────────────┴─[환풍구]─────┘ 6.0
  │          ┊   작은문 (레버A) ┊      ↑ ↑     │
  │          ┊   ├─┤         ┊      바람     │ 4.0
  │          줄  │벽│         줄             │
  │          ┊   ├─┤         ┊             ├──┤ 2.0
  │ R G [빨강6]┊  아래문       ┊  [초록6]    ║출구│
  └──────────────┴─┴──────────────────────────┘
  0    3.1 4.9 6.2 7.75 8.25  9.8 11.1 12.9  15.2 16
        앞칸                        뒤칸
```

`frame`: x -0.5~16.5, y -0.5~8.5

| id | 종류 | x | y | 설정 |
|---|---|---|---|---|
| floor | 벽 | 0~16 | -0.5~0 | |
| wall_left | 벽 | -0.5~0 | 0~6.4 | |
| wall_right | 벽 | 16~16.5 | 0~6.4 | |
| ceiling_l | 벽 | 0~13.5 | 6.0~6.4 | |
| ceiling_r | 벽 | 14.5~16.0 | 6.0~6.4 | |
| divider | 벽 | 7.75~8.25 | 2.0~4.0 | |
| duct_left | 벽 | 13.1~13.5 | 6.4~8.2 | |
| duct_top | 벽 | 13.1~16.5 | 8.2~8.5 | |
| duct_end | 벽 | 16.2~16.5 | 6.4~8.2 | |
| fireplace_top | 벽 | 15.2~16.0 | 2.0~6.0 | 벽난로 윗부분 모양 |
| pad_red | 스위치 | 3.1~4.9 | 바닥 | **빨강** 질량 6일 때 신호 `pad_red` |
| garland_1 | 장식 줄 | 6.2 | 0.5~6.0 | |
| hatch | 문 | 7.75~8.25 | 4.0~6.0 | `pad_red`가 켜진 동안만 열림 |
| door_low | 문 | 7.75~8.25 | 0~2.0 | `lever_a`로 열리고 계속 열림 |
| lever_a | 레버 | 8.9 | 5.2 | 신호 `lever_a` |
| garland_2 | 장식 줄 | 9.8 | 0.5~6.0 | |
| pad_green | 스위치 | 11.1~12.9 | 바닥 | **초록** 질량 6일 때 신호 `pad_green` |
| fan | 바람 | 10.5~15.2 | 3.0~6.0 | `pad_green` 동안 질량 0을 x=14.0으로 초당 2로 당김 |
| shutter | 문 | 13.5~14.5 | 6.0~6.4 | `pad_green`이 켜진 동안만 열림 |
| lever_b | 레버 | 15.0 | 7.2 | 신호 `lever_b` |
| door_duct | 문 | 15.6~15.8 | 6.4~8.2 | `lever_b`로 열리고 계속 열림 |
| door_fire | 문 | 15.2~15.4 | 0~2.0 | `lever_b`로 열리고 계속 열림 |
| exit_duct | 출구 | 15.8~16.2 | 6.4~8.2 | 다음: `Chimney` |
| exit_fire | 출구 | 15.4~16.0 | 0~2.0 | 다음: `Chimney` |

**앞칸 풀이:** 빨강이 6을 모아 스위치에 선다 → 작은 문이 열린 동안 떠오른 초록이 벽을 넘는다 → 레버 A를 당긴다 → 아래 문이 열려 빨강이 걸어 들어온다.

**뒤칸 풀이:** 초록이 줄을 타고 내려와 빨강을 여섯 대 때린다 → 초록이 스위치에 선다 → 환풍기가 빨강을 덕트로 빨아들인다 → 빨강이 레버 B를 당기면 두 출구가 열린다.

**구역 전환:** 두 산타의 중심이 모두 `x > 8.25`가 되면 현재 구역을 `KitchenBack`으로 바꾼다. `KitchenBack`에서 다시 시작하면 `lever_a`가 켜진 상태로 방을 만든다.

**막힘 방지:** 어느 쪽이 잘못 떠올라도 자기 칸의 줄을 타고 내려와 질량을 되돌린다.

### 4-3. 굴뚝: 둘 다 나간다

```text
                     자루  ┊줄                      10.5 위로 가면 날아감
         ┌─────────────┐ ┊ (레버C) ┌───────────┐ 지붕 6.5
         │▓▓▓▓▓▓▓▓▓▓▓▓└┐ ┌┘▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓│ 목: 폭 1.0
         │▓▓▓▓▓▓▓▓▓▓▓│    │▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓│ 5.7
         │▓▓▓▓▓▓▓▓▓▓▓│    │▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓│ 폭 2.0
         ├───────────┘    └────────────────────┤ 2.2
         │   R         (고리)         G         │ 벽난로
         └─────────────────────────────────────┘
         0           3    5                    8
```

`frame`: x -0.5~8.5, y -0.5~11.0

| id | 종류 | x | y | 설정 |
|---|---|---|---|---|
| floor | 벽 | 0~8 | -0.5~0 | |
| wall_left | 벽 | -0.5~0 | 0~6.5 | |
| wall_right | 벽 | 8~8.5 | 0~6.5 | |
| brick_l | 벽 | 0~3 | 2.2~6.5 | 윗면이 지붕 |
| brick_r | 벽 | 5~8 | 2.2~6.5 | 윗면이 지붕 |
| neck_l | 벽 | 3~3.5 | 5.7~6.5 | |
| neck_r | 벽 | 4.5~5 | 5.7~6.5 | |
| sky_l, sky_r | 투명 벽 | -0.5~0, 8~8.5 | 6.5~11.0 | 지붕 밖으로 떨어지지 않게 함 |
| funnel | 바람 | 3~5 | 3.0~6.5 | 항상 질량 0을 x=4.0으로 초당 1로 당김 |
| hook | 도르래 고리 | 4.4 | 1.2 | 질량 1 이상만 잡음 |
| garland_roof | 장식 줄 | 4.9 | 6.5~8.5 | 반경 1.2에 들어온 질량 0을 자동으로 잡아 줌 |
| lever_c | 레버 | 5.5 | 7.4 | 신호 `sack_drop`. 자루가 되돌아오면 다시 당길 수 있음 |
| sack | 선물 자루 | 3.4 | 7.2 → 0.5 | `z = 1.0`, 충돌 없음, 무게 8 |
| stuck_point | 위치 | 4.0 | 5.6 (발) | 낀 산타의 머리가 지붕 위로 나옴 |
| pop_point | 위치 | 2.2 | 6.5 (발) | 빠져나온 산타가 착지하는 곳 |
| fly_away | 구역 | 0~8 | 10.5 이상 | 3초 뒤 그 산타의 굴뚝 시작 위치로 돌아옴 |

**풀이:** 질량 0인 산타가 굴뚝으로 떠올라 지붕 줄에 매달린다 → 남은 산타가 고리를 잡는다 → 지붕에서 레버 C를 당긴다 → 자루가 떨어지며 아래 산타가 초당 9로 솟구친다 → 목에 낀다 → 위에서 세 대 때리면 질량 3이 되어 뽕 하고 빠진다 → 3 대 3으로 썰매를 타고 떠난다.

**막힘 방지:** 고리를 잡은 사람이 없을 때 레버를 당기면 자루만 떨어졌다가 3초 뒤 올라온다. 이 방의 풀이는 빨강과 초록이 바뀌어도 똑같이 작동해야 한다.

---

## 5. 코드 구조

```text
Assets/_Game/
  Main.unity                     GameRoot 하나만 있는 씬
  Scripts/Core/                  순수 C#, UnityEngine 참조 금지
    TwoSantas.Core.asmdef
    Ids.cs                       SantaId, AreaId
    MassPool.cs                  질량 합 6 유지, 펀치 처리
    MassStats.cs                 질량별 크기와 속도
    Judge.cs                     저울, 스위치, 굴뚝 목 판정
    Timers.cs                    HoldTimer, HintTimer
    PadSlots.cs                  게임패드와 산타 짝짓기
    AreaInfo.cs                  구역 순서와 시작 질량
  Scripts/Game/
    TwoSantas.Game.asmdef        Core, Unity.InputSystem 참조
    Santa/    SantaState.cs, Santa.cs, SantaMotor.cs, SantaPunch.cs,
              SantaGrab.cs, PunchTargeting.cs
    Input/    InputFrame.cs, ISantaInput.cs, DeviceSantaInput.cs, PadWatcher.cs
    Props/    Signals.cs, IGrabbable.cs, Crate.cs, WeighScale.cs, MassPad.cs,
              SlideDoor.cs, Lever.cs, Garland.cs, PullZone.cs, ExitZone.cs,
              PulleyHook.cs, GiftSack.cs, ChimneyNeck.cs, FlyAwayZone.cs
    Level/    RoomSpec.cs, HouseData.cs, RoomBuilder.cs, Room.cs
    Flow/     GameRoot.cs, GameFlow.cs, CameraRig.cs, ScreenFader.cs, HintDirector.cs
    Look/     Palette.cs, LowPolyMesh.cs, SantaVisual.cs, PropVisuals.cs, SfxSynth.cs
  Editor/
    TwoSantas.Editor.asmdef
    ProjectSetup.cs, BuildScript.cs
  Tests/EditMode/                TwoSantas.Tests.Edit.asmdef
  Tests/PlayMode/                TwoSantas.Tests.Play.asmdef, FakeInput.cs, TestArena.cs
```

### 한 프레임의 흐름

```text
ISantaInput.Read() → SantaPunch → MassPool.TryPunch() → Changed 이벤트
                   → SantaGrab  → Lever / Garland / PulleyHook
                   → SantaMotor → Rigidbody
MassPool.Changed   → 몸 크기, 속도, 소리
MassPad·WeighScale·Lever → Signals.Set() → SlideDoor·PullZone·GiftSack
ExitZone(둘 다)    → GameFlow → RoomBuilder.Build(다음 방)
```

### 물리 원칙

- 산타의 본체는 캡슐 `Rigidbody` 하나다. 평소에는 회전을 잠그고 `SantaMotor`가 속도를 정한다.
- 모든 산타의 `Rigidbody.mass`는 1로 고정한다. 게임 질량과 섞지 않는다.
- 래그돌일 때만 본체 회전 잠금을 푼다. 팔, 다리, 머리, 모자는 충돌체 없는 작은 `Rigidbody`를 관절로 이어 흔들리게 하는 장식이다.
- `Hanging`, `OnHook`, `Launched`, `Stuck`, `Parked`에서는 본체를 kinematic으로 바꾼다.

### 테스트 명령

아래 두 명령을 이 문서에서 `EDIT(필터)`, `PLAY(필터)`라고 부른다. Windows PowerShell에서는 `"$UNITY"` 대신 `& "$env:UNITY"`를 쓴다.

```bash
"$UNITY" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter "<필터>" -testResults TestResults/edit.xml -logFile TestResults/edit.log
"$UNITY" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter "<필터>" -testResults TestResults/play.xml -logFile TestResults/play.log
```

`-runTests`와 `-quit`을 함께 쓰지 않는다. 결과는 xml의 `failed="0"`으로 확인하고, xml이 없으면 log에서 컴파일 오류를 찾는다.

---

## 6. Review Focus

기획서에 직접 적혀 있지 않지만 시연에서 실제로 일어나기 쉬운 상황이다. 각각 담당 작업에 테스트가 있다.

1. **문이 닫히는 순간 산타가 문틀에 있음:** 끼이거나 튕기지 않고, 산타가 빠져나갈 때까지 문이 열려 있다. (작업 5)
2. **벽이나 천장에 붙은 채 몸이 커짐:** 벽을 뚫거나 방 밖으로 튀지 않는다. (작업 3)
3. **둘이 같은 순간 서로를 때림:** 합은 6으로 유지되고 둘 다 래그돌이 된다. (작업 4)
4. **시연 중 첫 번째 게임패드가 빠짐:** 두 번째 게임패드는 계속 초록이고, 빨강은 키보드로 이어 할 수 있다. (작업 2)
5. **화면 전환, 발사, 끼임 도중 R을 누름:** 이전 방의 물체나 상태가 남지 않고 구역 시작값으로 돌아간다. (작업 9)

---

## 7. 작업 순서

### 작업 1: 프로젝트 준비와 질량 규칙

**Files:** Create `Scripts/Core/` 중 `Ids.cs`, `MassPool.cs`, `MassStats.cs`, 모든 asmdef, `Editor/ProjectSetup.cs`, `.gitignore`. Test `Tests/EditMode/MassPoolTests.cs`, `MassStatsTests.cs`

**Interfaces, Produces:**

```csharp
public enum SantaId { Red, Green }
public enum AreaId { Basement, KitchenFront, KitchenBack, Chimney }

public sealed class MassPool {
    public const int Total = 6;
    public MassPool(int red, int green);        // 합이 6이 아니거나 음수면 ArgumentException
    public int Get(SantaId id);
    public bool TryPunch(SantaId attacker);     // 상대가 0이면 false, 변화 없음
    public void Set(int red, int green);        // 생성자와 같은 검사
    public event System.Action Changed;         // 값이 실제로 바뀐 뒤에만 호출
}
public readonly struct MassStats {
    public readonly float Radius, MoveSpeed, JumpHeight, RiseSpeed;  // RiseSpeed는 0일 때만 1.2
    public const float Height = 1.6f;
    public static MassStats For(int mass);      // 0~6 밖이면 ArgumentOutOfRangeException
}
```

- [x] `Packages/manifest.json`에 `com.unity.inputsystem`과 `com.unity.test-framework`가 있는지 보고, 없으면 `ProjectSetup`에서 `PackageManager.Client.Add`로 추가하고 요청이 끝날 때까지 기다린다.
- [x] Git 저장소를 만들고 Unity용 `.gitignore`(`Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`, `TestResults/`)를 넣는다.
- [x] `ProjectSetup.Run()`을 만든다. 중력 `(0,-20,0)`, Active Input Handling은 Input System, 씬 `Main.unity` 생성과 빌드 목록 등록까지 한다. `GameRoot` 클래스는 빈 `MonoBehaviour`로 먼저 만든다.
- [ ] `"$UNITY" -batchmode -quit -projectPath . -executeMethod TwoSantas.EditorTools.ProjectSetup.Run -logFile -`를 실행한다. 종료 코드 0이고 `Main.unity`가 생겨야 한다.
- [x] 실패하는 테스트를 쓴다.

```csharp
[Test] public void Punch_MovesOneToAttacker() {
    var p = new MassPool(3, 3);
    Assert.IsTrue(p.TryPunch(SantaId.Red));
    Assert.AreEqual((4, 2), (p.Get(SantaId.Red), p.Get(SantaId.Green)));
}
[Test] public void Punch_OnZero_ChangesNothingAndStaysSilent() {
    var p = new MassPool(6, 0); int calls = 0; p.Changed += () => calls++;
    Assert.IsFalse(p.TryPunch(SantaId.Red));
    Assert.AreEqual(6, p.Get(SantaId.Red)); Assert.AreEqual(0, calls);
}
[Test] public void Constructor_RejectsWrongTotal() =>
    Assert.Throws<System.ArgumentException>(() => new MassPool(3, 4));
[TestCase(0, 0.30f, 2.0f, 0f, 1.2f)]
[TestCase(1, 0.35f, 5.0f, 2.5f, 0f)]
[TestCase(2, 0.35f, 5.0f, 2.5f, 0f)]
[TestCase(3, 0.45f, 4.5f, 1.5f, 0f)]
[TestCase(4, 0.60f, 3.5f, 0.8f, 0f)]
[TestCase(5, 0.60f, 3.5f, 0.8f, 0f)]
[TestCase(6, 0.80f, 2.5f, 0.3f, 0f)]
public void Stats_MatchDesign(int m, float r, float speed, float jump, float rise) {
    var s = MassStats.For(m);
    Assert.AreEqual((r, speed, jump, rise), (s.Radius, s.MoveSpeed, s.JumpHeight, s.RiseSpeed));
}
```

- [ ] `EDIT(Mass)` → 컴파일 실패 또는 FAIL을 확인한다.
- [ ] 두 클래스를 구현하고 `EDIT(Mass)` → PASS.
- [x] 커밋: `feat: 질량 규칙과 프로젝트 설정`

### 작업 2: 퍼즐 판정과 입력 배정

**Files:** Create `Core/Judge.cs`, `Timers.cs`, `PadSlots.cs`, `AreaInfo.cs`, `Game/Input/*`. Test `Tests/EditMode/JudgeTests.cs`, `TimerTests.cs`, `PadSlotsTests.cs`

**Interfaces, Produces:**

```csharp
public static class Judge {
    public static bool ScaleOk(int sum);        // 4 또는 5
    public static bool PadPressed(int mass);    // 6
    public static bool FitsNeck(int mass);      // 3 이하
}
public sealed class HoldTimer {                 // 조건이 끊기면 0부터 다시
    public HoldTimer(float required);
    public bool Tick(bool condition, float dt); // required 이상 이어지면 true
}
public sealed class HintTimer {
    public HintTimer(float delay = 40f);
    public void NotifyProgress();
    public bool Tick(float dt);                 // 마지막 진전 뒤 delay가 지나면 true
}
public sealed class PadSlots {                  // 빈 자리 중 빨강부터 채움
    public void Added(int deviceId);
    public void Removed(int deviceId);
    public int? DeviceFor(SantaId id);
}
public static class AreaInfo {
    public static (int red, int green) StartMasses(AreaId area);
    public static AreaId? Next(AreaId area);    // Chimney 다음은 null
}
public struct InputFrame { public UnityEngine.Vector2 Move; public bool Jump, Punch, Grab; } // 버튼은 누른 프레임만 true
public interface ISantaInput { InputFrame Read(); }
```

- [x] 실패하는 테스트를 쓴다.

```csharp
[TestCase(3, false)] [TestCase(4, true)] [TestCase(5, true)] [TestCase(6, false)]
public void Scale_OnlyGreenZone(int sum, bool ok) => Assert.AreEqual(ok, Judge.ScaleOk(sum));
[TestCase(5, false)] [TestCase(6, true)]
public void Pad_NeedsSix(int m, bool ok) => Assert.AreEqual(ok, Judge.PadPressed(m));
[TestCase(3, true)] [TestCase(4, false)]
public void Neck_FitsThreeOrLess(int m, bool ok) => Assert.AreEqual(ok, Judge.FitsNeck(m));

[Test] public void HoldTimer_ResetsWhenBroken() {
    var t = new HoldTimer(1f);
    Assert.IsFalse(t.Tick(true, 0.75f)); Assert.IsFalse(t.Tick(false, 0.25f));
    Assert.IsFalse(t.Tick(true, 0.75f)); Assert.IsTrue(t.Tick(true, 0.25f));
}
[Test] public void Hint_AppearsAfter40s_AndResetsOnProgress() {
    var t = new HintTimer();
    Assert.IsFalse(t.Tick(39f)); t.NotifyProgress();
    Assert.IsFalse(t.Tick(39f)); Assert.IsTrue(t.Tick(1f));
}
[Test] public void UnpluggingFirstPad_KeepsSecondOnGreen() {
    var s = new PadSlots(); s.Added(10); s.Added(20); s.Removed(10);
    Assert.IsNull(s.DeviceFor(SantaId.Red)); Assert.AreEqual(20, s.DeviceFor(SantaId.Green));
    s.Added(30); Assert.AreEqual(30, s.DeviceFor(SantaId.Red));
}
[Test] public void Areas_StartValuesSumToSix() {
    foreach (AreaId a in System.Enum.GetValues(typeof(AreaId))) {
        var (r, g) = AreaInfo.StartMasses(a); Assert.AreEqual(6, r + g);
    }
    Assert.AreEqual((0, 6), AreaInfo.StartMasses(AreaId.Chimney));
    Assert.IsNull(AreaInfo.Next(AreaId.Chimney));
}
```

- [ ] `EDIT(Judge|Timer|PadSlots)` → FAIL 확인 후 구현, 다시 실행해 PASS.
- [x] `PadWatcher`가 `InputSystem.onDeviceChange`를 `PadSlots`에 전달하고, `DeviceSantaInput(SantaId, PadSlots)`가 3장 조작표대로 게임패드와 키보드 입력을 합친다. 이동은 길이 1로 제한하고 스틱 데드존은 0.2로 한다.
- [x] 커밋: `feat: 퍼즐 판정, 타이머, 입력 배정`

### 작업 3: 산타 이동, 떠오르기, 몸 크기

**Files:** Create `Game/Santa/SantaState.cs`, `Santa.cs`, `SantaMotor.cs`. Test `Tests/PlayMode/FakeInput.cs`, `TestArena.cs`, `SantaMotorTests.cs`

**Interfaces:**
- Consumes: `MassPool`, `MassStats`, `ISantaInput`
- Produces:

```csharp
public enum SantaState { Normal, Ragdoll, Hanging, OnHook, Launched, Stuck, Parked }
public sealed class Santa : MonoBehaviour {
    public static Santa Create(SantaId id, MassPool pool, ISantaInput input, Vector3 feet);
    public SantaId Id { get; }  public MassPool Pool { get; }  public int Mass { get; }
    public SantaState State { get; }
    public Vector3 Feet { get; }  public Vector3 Center { get; }   // Feet + (0, 0.8, 0)
    public Vector3 Facing { get; }                                 // 수평 단위 벡터, 시작값 +x
    public void SetState(SantaState next);
    public void Teleport(Vector3 feet);                            // 속도도 0으로
    public event System.Action<SantaState> StateChanged;
}
// 테스트 도구
public sealed class FakeInput : ISantaInput { public InputFrame Next; public InputFrame Read(); } // 버튼은 읽은 뒤 자동으로 false
public static class TestArena {
    public static (Santa red, Santa green, MassPool pool) Make(int red, int green, float ceiling = 20f);
}
```

`TestArena`는 폭 20의 바닥, 좌우 벽, 천장을 만들고 빨강을 `(-0.5,0,0)`, 초록을 `(0.5,0,0)`에 둔다. `[TearDown]`에서 만든 오브젝트를 모두 지운다.

- [x] 실패하는 PlayMode 테스트를 쓴다.

| 테스트 | 조건 | 통과 기준 |
|---|---|---|
| `MassZero_Rises` | 6:0, 1초 | 초록 발 높이 1.2 ± 0.15 |
| `MassZero_RestsUnderCeiling` | 6:0, 천장 2.2, 3초 | 초록 발 높이 0.6 ± 0.05 |
| `MassThree_JumpHeight` | 3:3, 점프 | 최고 발 높이 1.5 ± 0.15 |
| `Six_WalksSlower` | 6:0, 빨강 오른쪽 1초 | 이동 거리 2.5 ± 0.3 |
| `Regain_FallsDown` | 6:0에서 1초 뒤 `Set(5,1)`, 2초 | 초록 발 높이 0 ± 0.05 |
| `Growing_AgainstWallAndCeiling_StaysInside` | 천장 2.2, 빨강을 왼쪽 벽에 붙이고 `Set(6,0)`, 1초 | 캡슐이 벽, 바닥, 천장 안쪽에 있음 (오차 0.05) |

- [ ] `PLAY(SantaMotorTests)` → FAIL 확인.
- [x] 구현한다. 점프 초기 속도는 `sqrt(2 * 20 * JumpHeight)`. 스틱 위아래는 `z` 이동이다. 질량 0은 `useGravity = false`이고 수직 속도 1.2. 캡슐 반지름은 0.2초 동안 목표값으로 보간하고, 벽과 겹치면 `Physics.ComputePenetration`으로 안쪽으로 밀어 넣는다.
- [ ] `PLAY(SantaMotorTests)` → PASS. 커밋: `feat: 산타 이동과 떠오르기`

### 작업 4: 펀치와 래그돌 (첫 시제품)

**Files:** Create `Santa/PunchTargeting.cs`, `SantaPunch.cs`, `Look/Palette.cs`, `LowPolyMesh.cs`, `SantaVisual.cs`, `Flow/CameraRig.cs`. Modify `GameRoot.cs`. Test `Tests/EditMode/PunchTargetingTests.cs`, `Tests/PlayMode/SantaPunchTests.cs`

**Interfaces, Produces:**

```csharp
public static class PunchTargeting {
    public const float Range = 1.5f, StuckRange = 2.5f, HalfAngle = 60f;
    public static bool CanHit(Vector3 from, Vector3 facing, Vector3 to, bool targetStuck);
}
public interface IPunchable { Vector3 ClosestPoint(Vector3 from); void OnPunched(Santa by); }  // 상자용
public sealed class SantaPunch : MonoBehaviour { public event System.Action<bool> Landed; }    // true = 질량 이동
public sealed class CameraRig : MonoBehaviour { public void Frame(Rect area); }
public static class LowPolyMesh { public static Mesh Sphere(); public static Mesh Box(Vector3 size); public static Mesh Cone(); } // 면마다 각진 음영
public sealed class SantaVisual : MonoBehaviour { public void Bind(Santa santa); }
```

- [x] `PunchTargeting` 테스트를 쓴다.

```csharp
static readonly Vector3 O = Vector3.zero, R = Vector3.right;
[Test] public void Hits_InFront() => Assert.IsTrue(PunchTargeting.CanHit(O, R, new Vector3(1.4f, 0, 0), false));
[Test] public void Misses_TooFar() => Assert.IsFalse(PunchTargeting.CanHit(O, R, new Vector3(1.6f, 0, 0), false));
[Test] public void Misses_Behind() => Assert.IsFalse(PunchTargeting.CanHit(O, R, new Vector3(-1f, 0, 0), false));
[Test] public void Hits_DirectlyAbove() => Assert.IsTrue(PunchTargeting.CanHit(O, R, new Vector3(0.1f, 1f, 0), false));
[Test] public void Hits_StuckBehindWithinLongRange() => Assert.IsTrue(PunchTargeting.CanHit(O, R, new Vector3(-2f, -1f, 0), true));
```

- [x] PlayMode 테스트를 쓴다.

| 테스트 | 조건 | 통과 기준 |
|---|---|---|
| `Punch_TransfersAndRagdolls` | 3:3, 빨강 펀치 | 4:2, 초록 `Ragdoll`, 0.5초 뒤 `Normal`이고 똑바로 섬 |
| `ThreePunches_FloatFriend` | 3:3, 0.6초 간격으로 세 번, 매번 초록 앞으로 이동 | 6:0, 2초 뒤 초록 발 높이 1 이상 |
| `Cooldown_BlocksSpam` | 매 프레임 펀치, 0.3초 | 질량 이동은 한 번 |
| `SimultaneousPunch_KeepsTotal` | 서로 마주 보고 같은 프레임에 펀치 | 3:3, 둘 다 `Ragdoll` |
| `PunchingZero_PushesOnly` | 6:0, 천장 2.2에서 초록을 때림 | 6:0 유지, 초록 `Ragdoll` |

- [ ] `EDIT(PunchTargeting)`과 `PLAY(SantaPunchTests)` → FAIL 확인.
- [x] 구현한다. 같은 프레임의 펀치는 모두 대상을 정한 뒤 한꺼번에 처리하고, 질량이 넘어가는지는 그 프레임이 시작될 때 맞는 쪽의 질량이 1 이상인지로 정한다. 밀림은 수평 속도 1.25로 0.4초 준다.
- [x] `SantaVisual`을 만든다. 공 모양 몸통, 짧은 팔다리, 흔들리는 모자를 붙인다. 빨강은 둥근 방울 모자, 초록은 별 모자다. 몸통 너비는 캡슐 반지름을 따라간다. 맞으면 0.1초 납작해졌다가 돌아온다.
- [x] `GameRoot`가 폭 10, 천장 8의 빈 방과 두 산타, 카메라를 만들게 한다.
- [ ] 두 테스트 → PASS. 커밋: `feat: 펀치 시제품`
- [ ] **사람 확인 1로 간다. 통과하기 전에는 작업 5를 시작하지 않는다.**

### 작업 5: 퍼즐 장치

**Files:** Create `Props/Signals.cs`, `IGrabbable.cs`, `Crate.cs`, `WeighScale.cs`, `MassPad.cs`, `SlideDoor.cs`, `Lever.cs`, `Garland.cs`, `PullZone.cs`, `ExitZone.cs`, `Santa/SantaGrab.cs`. Test `Tests/EditMode/SignalsTests.cs`, `Tests/PlayMode/PropTests.cs`

**Interfaces, Produces:**

```csharp
public sealed class Signals {                        // 없는 이름은 false
    public bool Get(string name);
    public void Set(string name, bool on);
    public event System.Action<string, bool> Changed; // 값이 바뀔 때만
}
public interface IGrabbable {
    int Priority { get; }                            // Lever 0, PulleyHook 1, Garland 2. 작을수록 먼저
    Vector3 ClosestPoint(Vector3 from);
    bool CanGrab(Santa santa);
    void Grab(Santa santa);
}
// 아래는 "클래스.멤버" 표기다. 각 클래스(MonoBehaviour) 안에 선언한다. bounds는 월드 기준 범위
public void Crate.Init(Bounds bounds);
public void WeighScale.Init(Bounds bounds, Signals s, string emit);
public void MassPad.Init(Bounds bounds, Signals s, string emit, SantaId owner);
public void SlideDoor.Init(Bounds bounds, Signals s, string listen, bool latched);
public void Lever.Init(Vector3 point, Signals s, string emit);    public void Lever.Rearm();
public void Garland.Init(Vector3 bottom, Vector3 top, float autoCatchRadius = 0f);
public void PullZone.Init(Bounds zone, float targetX, float speed, Signals s, string listen); // listen이 null이면 항상 켜짐
public void ExitZone.Init(Bounds zone);              public event Action<Santa> ExitZone.Entered;
```

- [ ] 실패하는 테스트를 쓴다.

| 테스트 | 조건 | 통과 기준 |
|---|---|---|
| `Crate_BreaksInOnePunch` | 친구가 범위 밖, 상자 앞에서 펀치 | 상자 충돌체가 사라짐 |
| `FriendIsHitBeforeCrate` | 친구와 상자가 모두 범위 안 | 친구가 맞고 상자는 그대로 |
| `Scale_OpensAtFourHeldOneSecond` | 4:2, 빨강만 저울에 1.2초 | 신호 켜짐 |
| `Scale_IgnoresBothTogether` | 3:3, 둘 다 저울에 2초 | 신호 꺼짐 |
| `Pad_OnlyCountsOwner` | 0:6, 초록이 빨강 스위치에 1초 | 신호 꺼짐 |
| `Pad_SurvivesShortBounce` | 6:0, 빨강이 0.2초 떴다가 다시 섬 | 신호 계속 켜짐 |
| `Door_Latched_StaysOpen` | 신호 켰다가 끔, `latched: true` | 문 계속 열림 |
| `Door_WaitsForSantaInDoorway` | 산타가 문틀에 있을 때 신호 끔 | 0.5초 뒤에도 열림, 산타가 나간 뒤 0.5초 안에 닫힘 |
| `Lever_BeatsGarland` | 레버와 줄이 모두 반경 안, 잡기 | 레버 신호 켜짐, 상태 `Normal` |
| `Garland_HangClimbRelease` | 6:0, 초록이 줄을 잡고 아래로 이동 후 점프 | `Hanging`, 발이 줄 아래 끝에서 멈춤, 점프 뒤 `Normal` |
| `Garland_PunchWhileHanging` | 줄 아래 끝의 초록이 옆의 빨강을 여섯 번 때림 | 0:6, 초록은 계속 `Hanging` |
| `PullZone_MovesOnlyMassZero` | 6:0, 둘 다 바람 안에 1초 | 초록만 목표 `x`로 가까워짐 |

- [ ] `EDIT(Signals)`과 `PLAY(PropTests)` → FAIL 확인.
- [ ] 구현한다. 문은 0.4초에 걸쳐 위로 올라간다. 스위치는 산타가 떠난 뒤 0.3초가 지나야 꺼진다. 저울은 위에 선 산타의 질량 합을 바늘 각도로 보여 주고 4~5 눈금을 초록으로 칠한다.
- [ ] PASS 확인 후 커밋: `feat: 퍼즐 장치`

### 작업 6: 맵 생성기와 지하실

**Files:** Create `Level/*`, `Flow/GameFlow.cs`, `ScreenFader.cs`. Modify `GameRoot.cs`. Test `Tests/EditMode/HouseDataTests.cs`, `Tests/PlayMode/BasementTests.cs`, `CameraRigTests.cs`

**Interfaces, Produces:**

```csharp
public enum PropKind { Wall, InvisibleWall, Crate, Scale, Pad, Door, Lever, Garland, PullZone, Exit,
                       Hook, Sack, FlyAway, Point }
public sealed class PropSpec {
    public string Id; public PropKind Kind;
    public Vector2 Min, Max;                  // 점 종류는 Min == Max
    public string Emit, Listen; public bool Latched;
    public SantaId? Owner; public float TargetX, Speed, AutoCatch;
}
public sealed class RoomSpec { public Rect Frame; public IReadOnlyList<PropSpec> Props; }
public static class HouseData {
    public static RoomSpec For(AreaId area);                 // 부엌 두 구역은 같은 RoomSpec
    public static Vector2 Spawn(AreaId area, SantaId id);
}
public sealed class Room {
    public Transform Root { get; }  public Signals Signals { get; }  public Rect WorldFrame { get; }
    public T Get<T>(string id) where T : Component;
    public Vector3 SpawnPoint(AreaId area, SantaId id);
}
public static class RoomBuilder { public static Room Build(AreaId area); }
public sealed class GameFlow : MonoBehaviour {
    public AreaId Area { get; }  public Room Room { get; }  public Santa Red { get; }  public Santa Green { get; }
    public void StartAt(AreaId area, bool useStartMasses);
    public event System.Action<AreaId> AreaChanged;
}
```

- [ ] 실패하는 테스트를 쓴다.

```csharp
[Test] public void EveryListenedSignalHasAnEmitter() {
    foreach (AreaId a in System.Enum.GetValues(typeof(AreaId))) {
        var props = HouseData.For(a).Props;
        var emits = props.Where(p => p.Emit != null).Select(p => p.Emit).ToHashSet();
        foreach (var p in props.Where(p => p.Listen != null))
            Assert.IsTrue(emits.Contains(p.Listen), $"{a}/{p.Id} → {p.Listen}");
    }
}
[Test] public void IdsAreUniquePerRoom() {
    foreach (AreaId a in System.Enum.GetValues(typeof(AreaId)))
        CollectionAssert.AllItemsAreUnique(HouseData.For(a).Props.Select(p => p.Id));
}
[Test] public void BasementNumbersMatchDesign() {
    var scale = HouseData.For(AreaId.Basement).Props.Single(p => p.Id == "scale");
    Assert.AreEqual((7.2f, 8.7f), (scale.Min.x, scale.Max.x));
}
```

| PlayMode 테스트 | 조건 | 통과 기준 |
|---|---|---|
| `Camera_ShowsWholeFrame` | 세 방 각각, 화면비 16:9 | `frame` 네 모서리의 viewport 좌표가 모두 0~1 |
| `Basement_SolvedByScale` | 빨강 4로 저울에 1.2초 | `door_exit` 열림 |
| `Basement_NextRoomNeedsBoth` | 빨강만 출구 도착 | 빨강 `Parked`, 구역 그대로 |
| `Basement_CarriesMasses` | 4:2로 둘 다 출구 도착, 1.5초 | 구역 `KitchenFront`, 질량 4:2 |

- [ ] `EDIT(HouseData)`과 `PLAY(BasementTests|CameraRig)` → FAIL 확인.
- [ ] 4장의 표를 `HouseData.cs`에 그대로 옮긴다. 세 방을 모두 적는다. 굴뚝 전용 장치(`Hook`, `Sack`, `FlyAway`)는 작업 8 전까지 `RoomBuilder`가 빈 오브젝트로 만든다.
- [ ] `GameFlow`를 만든다. 방 전환은 0.25초 어두워짐, 이전 방 파괴, 새 방 생성, 0.25초 밝아짐 순서다. `y < -3`으로 떨어진 산타는 질량을 유지하고 구역 시작 위치로 돌아온다.
- [ ] PASS 확인 후 커밋: `feat: 맵 생성기와 지하실`

### 작업 7: 부엌

**Files:** Modify `GameFlow.cs`, `RoomBuilder.cs`. Test `Tests/PlayMode/KitchenTests.cs`

**Interfaces:** Consumes 작업 5의 장치, 작업 6의 `GameFlow.StartAt`, `Room.Get<T>`

- [ ] 실패하는 테스트를 쓴다.

| 테스트 | 조건 | 통과 기준 |
|---|---|---|
| `Front_FloaterCrossesWhilePressed` | 6:0, 빨강이 `pad_red`에 섬, 초록이 떠오른 뒤 오른쪽 이동 | 초록 중심 `x > 8.25` |
| `Front_HatchClosedWithoutPad` | 6:0, 빨강이 스위치 밖 | 초록이 `x < 7.75`에 머묾 |
| `Front_LeverLetsRedIn` | `lever_a` 당김, 빨강 오른쪽 이동 | 빨강 중심 `x > 8.25`, 구역 `KitchenBack` |
| `Back_SixPunchesSwapRoles` | 초록이 `garland_2` 아래 끝, 빨강이 옆에 있음, 여섯 번 펀치 | 0:6 |
| `Back_FanLiftsRedIntoDuct` | 0:6, 초록이 `pad_green`에 섬, 8초, 빨강 입력 없음 | 빨강 발 `y > 6.4` |
| `Back_LeverOpensBothExits` | 덕트에서 `lever_b` 당김 | `door_duct`, `door_fire` 모두 열림 |
| `Back_StepOffKeepsDuctSolvable` | 빨강이 덕트에 들어간 뒤 초록이 스위치를 떠남 | 빨강이 덕트 안에 남아 `lever_b`를 당길 수 있음 |
| `WrongFloater_CanRecover` | 앞칸에서 0:6, 빨강이 `garland_1`을 타고 내려와 초록을 한 번 때림 | 1:5, 빨강이 놓으면 바닥에 섬 |

`Back_FanLiftsRedIntoDuct`에서 빨강은 `(11.0, 0)`에서 시작한다.

- [ ] `PLAY(KitchenTests)` → FAIL 확인 후 구현한다. `KitchenBack`으로 시작할 때 `Signals.Set("lever_a", true)`를 방 생성 직후 호출한다.
- [ ] PASS 확인 후 커밋: `feat: 부엌 퍼즐`

### 작업 8: 굴뚝과 결말

**Files:** Create `Props/PulleyHook.cs`, `GiftSack.cs`, `ChimneyNeck.cs`, `FlyAwayZone.cs`. Modify `RoomBuilder.cs`, `GameFlow.cs`. Test `Tests/PlayMode/ChimneyTests.cs`

**Interfaces, Produces:**

```csharp
public void PulleyHook.Init(Vector3 point);          public Santa PulleyHook.Holder { get; }
public void GiftSack.Init(Vector3 top, Vector3 bottom, PulleyHook hook, Lever lever, ChimneyNeck neck, Signals s, string listen);
public void ChimneyNeck.Init(Vector3 stuckFeet, Vector3 popFeet);
public void ChimneyNeck.Launch(Santa santa);         // Launched → Stuck → Normal 전체를 담당
public event Action<Santa> ChimneyNeck.Popped;
public void FlyAwayZone.Init(float minY);            public event Action<Santa> FlyAwayZone.Entered;
public event System.Action GameFlow.Escaped;         // 빠져나와 착지한 뒤 한 번
```

- [ ] 실패하는 테스트를 쓴다.

| 테스트 | 조건 | 통과 기준 |
|---|---|---|
| `Floater_ReachesRoofGarland` | 0:6, 빨강이 `x=4`까지 이동 후 입력 없음, 10초 | 빨강 `Hanging`, 발 `y >= 6.5` |
| `Hook_RejectsMassZero` | 0:6, 빨강이 고리 옆에서 잡기 | 빨강 `Normal`, `Holder == null` |
| `Lever_WithoutHolder_Rewinds` | 고리가 빈 채 `lever_c` 당김, 4초 | 자루 원위치, 레버 다시 당길 수 있음 |
| `Launch_EndsStuck` | 초록이 고리를 잡음, 레버 당김, 2초 | 초록 `Stuck`, 발 `(4.0, 5.6)` ± 0.05 |
| `ThreePunches_Pop` | 이어서 빨강이 세 번 때림 | 두 번까지 `Stuck`, 세 번째에 풀림, 질량 3:3, 1.5초 뒤 초록 발 `y` 6.5 ± 0.1 |
| `Stuck_CannotPunch` | 낀 초록이 펀치 | 질량 변화 없음 |
| `SwappedRoles_AlsoEscape` | 6:0으로 같은 과정, 빨강과 초록 반대 | `Escaped` 한 번 |
| `FlyAway_ReturnsToHearth` | 빨강이 줄을 놓고 `y > 10.5`, 3.5초 | 빨강 발이 굴뚝 시작 위치 ± 1.0, 질량 그대로 |

- [ ] `PLAY(ChimneyTests)` → FAIL 확인 후 구현한다. 발사는 먼저 `x`를 4.0으로 맞추며 초당 9로 `stuck_point`까지 올린다. 빠질 때는 0.8초 포물선으로 `pop_point`에 내려놓는다.
- [ ] 결말을 만든다. `Escaped` 1초 뒤 썰매가 지붕을 스쳐 두 산타를 태우고 화면 오른쪽 위로 날아가며, 걸린 시간을 `분:초` 숫자로만 보여 준다. 10초 뒤 첫 화면으로 돌아간다.
- [ ] PASS 확인 후 커밋: `feat: 굴뚝과 탈출 결말`

### 작업 9: 시연 안전장치

**Files:** Create `Flow/HintDirector.cs`. Modify `GameFlow.cs`, `GameRoot.cs`. Test `Tests/PlayMode/DemoSafetyTests.cs`

**Interfaces, Produces:** `void GameFlow.RestartArea()`, `void GameFlow.SkipArea()`, `void GameFlow.ShowTitle()`, `enum FlowPhase { Title, Playing, Fading, Ending }`, `FlowPhase GameFlow.Phase { get; }`, `string HintDirector.HighlightedId { get; }`

힌트는 아직 끝나지 않은 첫 물건을 반짝이게 한다.

| 구역 | 순서 |
|---|---|
| `Basement` | `crate_low` → `scale` |
| `KitchenFront` | `pad_red` → `lever_a` |
| `KitchenBack` | `garland_2` → `pad_green` → `lever_b` |
| `Chimney` | `hook` → `lever_c` |

- [ ] 실패하는 테스트를 쓴다.

| 테스트 | 조건 | 통과 기준 |
|---|---|---|
| `Restart_ResetsAreaValues` | 굴뚝에서 질량 3:3으로 바꾸고 R | 구역 `Chimney`, 질량 0:6, 시작 위치 |
| `Restart_DuringLaunchOrStuck_IsClean` | `Launched`와 `Stuck` 각각에서 R | 둘 다 `Normal`, 방 오브젝트 하나, 산타 둘 |
| `Restart_DuringFade_IsClean` | 화면이 어두워지는 중 R을 두 번 | 1초 뒤 `Playing`, 방 하나, 산타 둘 |
| `Skip_VisitsEveryAreaThenEnds` | N 네 번, 매번 전환 완료 대기 | 구역 순서가 `AreaInfo.Next`와 같고 마지막은 `Ending` |
| `Hint_After40s_PointsAtFirstUnfinished` | 부엌 앞칸에서 40초 무입력 (`Time.timeScale = 10`) | `HighlightedId == "pad_red"` |
| `Title_StartsOnAnyPunch` | 첫 화면에서 빨강 펀치 | 구역 `Basement`, `Playing` |

- [ ] `PLAY(DemoSafetyTests)` → FAIL 확인 후 구현한다. 첫 화면은 두 산타가 서로 때리는 장면과 펀치 버튼 그림만 보여 준다. `Fading` 중에 들어온 R과 N은 마지막 하나만 기억했다가 전환이 끝난 뒤 처리한다.
- [ ] 진전으로 치는 일은 상자 파괴, 신호가 켜짐, 구역 변경이다. 이때 `HintTimer.NotifyProgress()`를 부른다.
- [ ] PASS 확인 후 전체 테스트 `EDIT(TwoSantas)`, `PLAY(TwoSantas)`도 PASS. 커밋: `feat: 시연 안전장치`
- [ ] **사람 확인 2로 간다.**

### 작업 10: 그래픽, 소리, 빌드

**Files:** Create `Look/PropVisuals.cs`, `SfxSynth.cs`, `Editor/BuildScript.cs`. Modify `Palette.cs`, `SantaVisual.cs`, `RoomBuilder.cs`. Test `Tests/EditMode/SfxSynthTests.cs`

**Interfaces, Produces:** `enum Sfx { Punch, Inflate, Deflate, Float, Switch, Door, Crate, Launch, Stuck, Pop, Bells }`, `static AudioClip SfxSynth.Make(Sfx kind)`, `static void BuildScript.BuildForHost()`

색은 `Palette.cs`에만 둔다.

| 대상 | 색 | 조명 |
|---|---|---|
| 빨강 산타 | `#D8382E` | |
| 초록 산타 | `#2F9E56` | |
| 수염, 눈 | `#FFF6E9` | |
| 지하실 | 벽 `#4A4458`, 바닥 `#5B4636` | 어두운 푸른빛, 저울 위 전등 하나 |
| 부엌 | 벽 `#F2C98A`, 가구 `#B5653A` | 따뜻한 노란빛 |
| 굴뚝과 지붕 | 벽돌 `#A5483A`, 눈 `#E8F1FA` | 푸른 밤, 줄 전구의 따뜻한 빛 |

- [ ] `PropVisuals`를 만든다. 각진 면의 로우폴리로 통일하고, 가구는 산타보다 크게 보이게 한다. 장식은 충돌체 없이 `z > 1.0`에만 놓아 길을 가리지 않는다.
- [ ] 스위치에는 주인 산타의 모자 모양(방울 또는 별)을 크게 새긴다. 색을 구분하지 못해도 누구 것인지 알 수 있어야 한다.
- [ ] 모든 산타의 발밑에 진한 원형 그림자를 둔다. 떠 있을 때도 바로 아래 바닥에 보인다.
- [ ] 소리 테스트를 쓴다. 모든 `Sfx`에 대해 클립 길이가 0.05~1.5초, 최대 진폭이 0 초과 0.9 이하, 두 번 만들면 샘플이 같아야 한다. `EDIT(SfxSynth)` → FAIL 확인 후 사인파, 잡음, 음높이 변화로 구현해 PASS.
- [ ] 질량이 늘면 `Inflate`, 줄면 `Deflate`를 낸다. 재생 음높이는 질량 0일 때 1.4, 6일 때 0.7로 직선 보간한다. `Pop`은 가장 크게 들리게 한다.
- [ ] `BuildScript.BuildForHost()`가 현재 운영체제용 실행 파일을 `Builds/`에 만들게 한다. 실행: `"$UNITY" -batchmode -quit -projectPath . -executeMethod TwoSantas.EditorTools.BuildScript.BuildForHost -logFile -` → 종료 코드 0, 실행 파일 생성.
- [ ] 전체 테스트 PASS 확인 후 커밋: `feat: 그래픽, 소리, 빌드`
- [ ] **사람 확인 3으로 간다.**

---

## 8. 사람이 확인하는 지점

자동 테스트는 규칙이 맞는지만 알려 준다. 재미와 시간은 사람이 확인한다.

### 사람 확인 1: 펀치가 재미있는가 (작업 4 뒤)

- [ ] 처음 보는 두 사람에게 설명 없이 1분 동안 하게 한다.
- [ ] 1분 뒤 "때리면 무슨 일이 생겨요?"에 둘 다 맞게 답한다.
- [ ] 원하는 곳에 멈춰 설 수 있다.

통과하지 못하면 3장의 펀치 간격, 밀림, 래그돌 시간과 크기부터 조정한다.

### 사람 확인 2: 5분 안에 끝나는가 (작업 9 뒤)

- [ ] 처음 하는 세 팀이 도움 없이 끝까지 간다.
- [ ] 세 팀 모두 5분 안에 끝난다. 구역별 시간을 적는다.

| 문제 | 먼저 바꿀 것 |
|---|---|
| 전체가 5분을 넘음 | 덕트 길이를 줄임 |
| 한 구역에서 40초 넘게 멈춤 | 힌트 시간을 25초로 줄이고, 그 물건을 더 밝게 함 |
| 떠오르는 시간이 지루함 | 상승 속도를 1.2에서 1.8로 올림 |

맵이나 수치를 바꾸면 이 문서의 표와 관련 테스트도 함께 바꾼다.

### 사람 확인 3: 시연 준비가 됐는가 (작업 10 뒤)

- [ ] 실제 시연 PC에서 빌드한 실행 파일로 처음부터 끝까지 한다.
- [ ] 게임패드 두 개가 빨강과 초록으로 제대로 연결된다.
- [ ] 도중에 게임패드를 뽑았다 꽂아도 이어서 할 수 있다.
- [ ] R과 N이 모든 구역에서 작동한다.
- [ ] 3m 떨어져서도 누가 무겁고 누가 가벼운지 보인다.

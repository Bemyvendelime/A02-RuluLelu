# 산타 공방

Blender 4.5에서 `TwoSantas.blend`를 연다. 빨강은 Cranberry, 초록은 Spruce 컬렉션이다. 모자, 수염, 손, 장화 등 움직이는 부위별로 피벗을 나눴다. Unity가 직접 관절과 체형을 움직인다. 중심점과 부모 이름은 유지하고 안쪽 메시를 편집한다. 수정한 모디파이어는 적용하고 기본 색상은 Principled BSDF의 Base Color로 지정한다.

## 편집 후 Unity로 내보내기

이 폴더에서 다음 명령을 실행한다. Blender가 PATH에 없다면 실행 파일의 전체 경로를 쓴다.

```sh
blender -b TwoSantas.blend --python-exit-code 1 -P export_costumes.py
```

두 FBX와 음영용 색상표를 `Assets/_Game/Resources/Tailor`에 함께 쓴다. 세 파일 모두 반영한다. 색상표는 최대 42색이고 밉맵과 텍스처 압축을 끈다. Unity에서 플레이하거나 빌드할 때는 Blender가 필요 없다.

## 원본 재생성

`tailor.py`는 초기 모델을 만드는 스크립트다. macOS 또는 Linux에서 `EXPORT=1 blender -b -P tailor.py`는 **편집한 blend 파일까지 덮어쓴다.** 직접 수정한 모델은 위의 내보내기 명령을 쓴다.

시작 화면용 배경은 초기 모델과 `postcard.py`로 렌더한다. 왼쪽은 Unity의 제목, 메뉴 공간으로 남겨 둔다.

```sh
STUDIO="$PWD/../Assets/_Game/Resources/Opening/Parcel.png" blender -b -P tailor.py
```

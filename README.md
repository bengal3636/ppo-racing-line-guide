# PPO Racing Line Guide

Unity ML-Agents와 PPO를 활용해 레이싱 트랙의 주행 동선을 학습하고, 학습된 경로를 플레이어의 시각적 가이드로 제공한 학사 연구 프로젝트입니다.

![레이싱 게임 플레이 화면](docs/images/gameplay-hero.jpg)

> 이 저장소는 채용 포트폴리오 검토를 위한 공개용 사본입니다. 원본 연구 프로젝트의 핵심 코드·최종 모델·학습 설정·익명화된 결과만 포함하며, Unity Asset Store 원본 파일과 대용량 학습 로그는 포함하지 않습니다.

## 한눈에 보기

| 항목 | 내용 |
|---|---|
| 개발 기간 | 2024년 |
| 개발 환경 | Unity 2023.2.17f1, C# |
| 강화학습 | Unity ML-Agents release_21, PPO |
| 학습 규모 | 1,000,046 steps |
| 최종 모델 | `Assets/Basic.onnx` |
| 핵심 기능 | 체크포인트 기반 자율 주행, reward shaping, 노면 물리, AI 경로 시각화, 사용자 기록 비교 |
| 사용자 실험 | 20명, 가이드 적용 전후 평균 기록 비교 |

## 문제와 접근

낯선 레이싱 트랙을 처음 접한 사용자는 최적의 진입 방향과 코너링 지점을 시행착오로 익혀야 합니다. 이 프로젝트는 PPO 에이전트가 학습한 고보상 주행 동선을 흰색 경로로 시각화하고, 이를 플레이어가 실시간으로 참고할 수 있는 가이드로 전환합니다.

```mermaid
flowchart LR
    A[Unity 레이싱 환경] --> B[13차원 벡터 관측 + Ray Sensor]
    B --> C[PPO 정책]
    C --> D[가속·감속 / 좌·우 조향]
    D --> A
    C --> E[ONNX 추론 모델]
    E --> F[AI 주행 경로 기록]
    F --> G[흰색 LineRenderer 가이드]
    G --> H[플레이어 WASD 주행 및 기록 비교]
```

## 구현 내용

### 관측과 행동

- 다음 체크포인트 상대 위치: 3
- 차량 전방 벡터: 3
- Rigidbody 속도: 3
- 차량 회전 quaternion: 4
- 별도 Ray Perception Sensor: 전방 장애물 및 노면 인식
- 이산 행동 2개: `전진/중립/후진`, `좌/중립/우회전`

### 보상 설계

- 올바른 체크포인트 통과 및 완주 보상
- 다음 체크포인트와의 거리 감소 보상
- 진행 방향 정렬 및 속도 보상
- 시간 경과, 정지, 잔디 진입 패널티
- 잘못된 체크포인트, 벽 및 장애물 충돌 패널티

### 사용자 가이드

에이전트의 위치를 `LineRenderer`에 누적해 학습된 동선을 흰색 가이드로 표시합니다. 사용자는 같은 트랙을 WASD로 주행하며 3초 카운트다운, 실시간 타이머, 완주 기록 UI를 이용합니다.

| 전체 시험 코스 | AI 주행 경로 가이드 |
|---|---|
| ![전체 시험 코스](docs/images/track-overview.jpg) | ![AI 흰색 경로 가이드](docs/images/ai-guidance-path.jpg) |

## 결과

### 학습

- PPO 최종 실행: run 91
- 최종 체크포인트: 1,000,046 steps
- 최종 기록 보상: 약 183.64
- 60만 step 전후부터 높은 보상 구간에 대체로 수렴

| 누적 보상 | Value loss |
|---|---|
| ![학습 누적 보상](docs/images/training-reward.png) | ![학습 value loss](docs/images/training-value-loss.png) |

원본 TensorBoard 이벤트와 전체 체크포인트는 용량 및 로컬 환경 정보 노출을 줄이기 위해 제외했습니다. 정제한 CSV와 실행 요약은 [`docs/data`](docs/data) 및 [`Training/run-91-summary.json`](Training/run-91-summary.json)에 있습니다.

### 사용자 실험

20대 참가자 20명이 가이드 없이 두 번 주행한 뒤, 가이드를 보며 한 번 주행했습니다.

![사용자 실험 평균 기록](docs/images/user-study-summary.svg)

- 1차 주행 평균: 57.352초
- 2차 주행 평균: 56.0875초
- 가이드 적용 주행 평균: 54.5185초
- 2차 주행 대비 평균 1.569초 단축을 관찰

실험 순서가 고정되어 있어 조작 숙련 효과와 가이드 효과를 완전히 분리할 수 없다는 한계가 있습니다. 따라서 결과는 인과관계나 통계적 유의성을 단정하지 않고 관찰 결과로 제시합니다.

## 논문

김정민·우탁, 「강화학습을 활용한 레이싱 게임에서의 동선 최적화 및 사용자 가이드라인 생성 연구」, 『디지털콘텐츠학회논문지』, 26권 1호, pp. 203–210, 2025.

- DOI: [10.9728/dcs.2025.26.1.203](https://doi.org/10.9728/dcs.2025.26.1.203)

저장소에는 심사 문서, 학번이 포함된 교내 보고서, 참가자 사진 및 논문 PDF 사본을 넣지 않았습니다. 논문은 공식 DOI에서 확인할 수 있습니다.

## 저장소 구성

```text
Assets/
  Scripts/
    RobotAgent.cs             # 관측·행동·보상·경로 기록
    PlayerController.cs       # WASD 주행·카운트다운·기록
    TopDownCameraFollow.cs    # 선택적 상단 카메라
  Scenes/Main.unity           # 연구용 메인 씬
  Basic.onnx                  # run 91 최종 추론 모델
Training/
  Basic.yaml                  # PPO 하이퍼파라미터
  run-91-summary.json         # 개인정보 없는 실행 요약
docs/
  images/                     # 논문·발표 자료에서 선별한 결과 이미지
  data/                       # 정제한 학습 및 사용자 실험 데이터
ProjectSettings/              # Unity 프로젝트 설정
Packages/manifest.json        # 재현 가능한 ML-Agents 의존성
```

세부 코드 탐색 순서는 [Code Review Guide](docs/CODE_REVIEW_GUIDE.md)를 참고하세요.

## 실행

이 사본은 타사 Asset Store 원본을 재배포하지 않기 때문에, 처음 열면 일부 mesh와 material이 Missing으로 표시될 수 있습니다. 정확한 에셋 목록과 복구 방법은 [Reproduction Guide](docs/REPRODUCTION.md) 및 [Third-Party Notices](THIRD_PARTY_NOTICES.md)에 정리했습니다.

Asset Store 에셋을 가져온 뒤:

1. Unity Hub에서 이 폴더를 Unity `2023.2.17f1`로 엽니다.
2. TextMesh Pro Essential Resources를 가져옵니다.
3. `Assets/Scenes/Main.unity`를 엽니다.
4. 기본 수동 모드에서는 Play 후 `WASD`로 주행합니다.
5. AI 추론은 수동 차량을 비활성화하고 `Robot` 오브젝트를 활성화한 뒤 실행합니다.

재학습 예시:

```powershell
mlagents-learn Training/Basic.yaml --run-id=<NEW_RUN_ID>
```

그 뒤 Unity Editor에서 Play를 누르면 학습이 시작됩니다. Python trainer `1.0.0`과 ML-Agents `release_21` 환경을 권장합니다.

## 알려진 한계

- 단일 PPO 알고리즘과 단일 트랙을 중심으로 평가했습니다.
- 사용자 실험은 20명이며 조건 순서를 무작위화하지 않았습니다.
- 현재 공개 씬은 수동 플레이가 기본이며 AI 오브젝트는 선택적으로 활성화해야 합니다.
- 최종 모델의 재현성을 위해 2024년 학습 당시의 보상·물리 계수를 유지했습니다.
- 타사 에셋을 재임포트하기 전에는 씬을 완전한 형태로 실행할 수 없습니다.

## License and asset notice

본인 작성 프로젝트 자료는 포트폴리오 평가와 기술 검토 목적으로만 공개됩니다. 복제·수정·재배포·상업적 사용 권한을 부여하지 않습니다. 자세한 범위는 [LICENSE](LICENSE)를 확인하세요.

Unity, ML-Agents, TextMesh Pro 및 Asset Store 상품에는 각각의 별도 라이선스가 적용됩니다. Asset Store 원본 파일은 이 저장소에 포함하지 않습니다. 자세한 내용은 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)를 확인하세요.


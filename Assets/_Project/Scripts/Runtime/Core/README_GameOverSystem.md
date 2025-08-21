# 게임오버 시스템 사용법

## 개요
이 시스템은 플레이어 사망 시 게임오버 처리와 재시작 기능을 제공합니다.

## 구성 요소

### 1. GameOverManager
- 플레이어 사망 감지 및 게임오버 처리
- 세션 통계 기록 (생존 시간, 도달 레벨, 처치한 적 수)
- 재시작 및 메인 메뉴 이동 기능

### 2. PauseManager
- ESC 키로 일시정지/재개
- 게임오버 시 자동 일시정지
- 일시정지 메뉴에서 재시작/메인 메뉴/게임 종료

### 3. EnemyDeathTracker
- 적 사망 시 처치 수 카운트
- 모든 적 프리팹에 자동 추가

## 설정 방법

### 1. 자동 설정 (권장)
Unity 에디터에서 다음 메뉴를 실행하세요:

1. **Tools > Setup Game Over UI**
   - Canvas, 게임오버 패널, 일시정지 패널 자동 생성
   - GameOverManager, PauseManager 컴포넌트 자동 추가
   - UI 참조 자동 연결

2. **Tools > Add EnemyDeathTracker to Enemies**
   - 씬의 모든 적에 EnemyDeathTracker 컴포넌트 추가

3. **Tools > Setup Enemy Prefabs**
   - 적 프리팹에 EnemyDeathTracker 컴포넌트 추가

### 2. 수동 설정

#### GameOverManager 설정
```csharp
// 씬에 빈 GameObject 생성 후 GameOverManager 컴포넌트 추가
var gameOverManager = gameObject.AddComponent<GameOverManager>();

// UI 참조 연결
gameOverManager.gameOverPanel = gameOverPanel;
gameOverManager.restartButton = restartButton;
gameOverManager.mainMenuButton = mainMenuButton;
gameOverManager.survivalTimeText = survivalTimeText;
gameOverManager.levelReachedText = levelReachedText;
gameOverManager.enemiesKilledText = enemiesKilledText;
```

#### PauseManager 설정
```csharp
// 씬에 빈 GameObject 생성 후 PauseManager 컴포넌트 추가
var pauseManager = gameObject.AddComponent<PauseManager>();

// UI 참조 연결
pauseManager.pausePanel = pausePanel;
pauseManager.resumeButton = resumeButton;
pauseManager.restartButton = restartButton;
pauseManager.mainMenuButton = mainMenuButton;
pauseManager.quitButton = quitButton;
```

#### EnemyDeathTracker 설정
```csharp
// 모든 적 프리팹에 EnemyDeathTracker 컴포넌트 추가
enemyPrefab.AddComponent<EnemyDeathTracker>();
```

## 기능

### 게임오버 시
- 게임 자동 일시정지
- 게임오버 UI 표시
- 세션 통계 표시:
  - 생존 시간 (분:초)
  - 도달 레벨
  - 처치한 적 수
- 재시작 버튼으로 즉시 재시작
- 메인 메뉴 버튼으로 메인 메뉴 이동

### 일시정지 시
- ESC 키로 일시정지/재개
- 일시정지 메뉴 표시
- 계속하기, 재시작, 메인 메뉴, 게임 종료 옵션

### 재시작 시
- 현재 씬 재로드
- 모든 게임 상태 초기화
- 시간 스케일 복원

## 이벤트 시스템

### GameOverManager 이벤트
```csharp
// 게임오버 시
gameOverManager.OnGameOver += () => {
    Debug.Log("Game Over!");
};

// 재시작 시
gameOverManager.OnRestart += () => {
    Debug.Log("Game Restarted!");
};
```

### PauseManager 이벤트
```csharp
// 일시정지 시
pauseManager.OnPause += () => {
    Debug.Log("Game Paused!");
};

// 재개 시
pauseManager.OnResume += () => {
    Debug.Log("Game Resumed!");
};
```

## 커스터마이징

### 게임오버 UI 스타일 변경
- `GameOverUISetupUtility.cs`의 `CreateGameOverPanel` 메서드 수정
- 색상, 폰트, 레이아웃 등 조정 가능

### 일시정지 키 변경
```csharp
pauseManager.pauseKey = KeyCode.P; // ESC 대신 P 키 사용
```

### 자동 재시작 설정
```csharp
gameOverManager.autoRestart = true;
gameOverManager.autoRestartDelay = 3f; // 3초 후 자동 재시작
```

## 주의사항

1. **씬 이름 설정**: `GameOverManager.GoToMainMenu()`에서 메인 메뉴 씬 이름을 프로젝트에 맞게 수정하세요.

2. **Canvas 설정**: UI가 제대로 표시되지 않으면 Canvas의 Render Mode와 Camera 설정을 확인하세요.

3. **프리팹 업데이트**: 새로운 적 프리팹을 만들 때 `EnemyDeathTracker` 컴포넌트를 추가하는 것을 잊지 마세요.

4. **이벤트 구독 해제**: 컴포넌트가 파괴될 때 이벤트 구독을 해제하는 것을 잊지 마세요.

## 문제 해결

### 게임오버 UI가 표시되지 않는 경우
- GameOverManager가 씬에 있는지 확인
- 플레이어의 HealthComponent에 OnDied 이벤트가 제대로 연결되었는지 확인
- Canvas와 UI 요소들이 제대로 설정되었는지 확인

### 일시정지가 작동하지 않는 경우
- PauseManager가 씬에 있는지 확인
- ESC 키가 다른 시스템에서 사용되고 있지 않은지 확인
- UI 버튼 참조가 제대로 연결되었는지 확인

### 적 처치 수가 카운트되지 않는 경우
- 적 프리팹에 EnemyDeathTracker 컴포넌트가 있는지 확인
- GameOverManager가 씬에 있는지 확인

using UnityEngine;

namespace Project.Core
{
	/// <summary>
	/// 게임에서 사용되는 모든 상수들을 관리하는 클래스
	/// </summary>
	public static class GameConstants
	{
		// === 시간 관련 상수 ===
		public const float BOSS_SPAWN_TIME = 300f; // 5분
		public const float BOSS_WARNING_DURATION = 3f;
		public const float WAVE_DURATION = 30f; // 30초
		public const float CAMERA_UPDATE_INTERVAL = 0.5f;
		public const float ENEMY_WEIGHT_UPDATE_INTERVAL = 1f;
		
		// === 거리 관련 상수 ===
		public const float PLAYER_SAFE_RADIUS = 8f;
		public const float BOOMERANG_SEARCH_RANGE = 20f;
		public const float BOOMERANG_FORWARD_DISTANCE = 15f;
		public const float BOOMERANG_BACKWARD_DISTANCE = 50f;
		public const float BOOMERANG_MAX_LIFETIME = 10f;
		
		// === 속도 관련 상수 ===
		public const float BOOMERANG_ROTATION_SPEED = 720f; // 초당 2바퀴
		public const float MIN_ENEMY_SPEED = 2f;
		public const float MIN_PROJECTILE_SPEED = 2f;
		
		// === 크기 관련 상수 ===
		public const float MIN_SIZE_MULTIPLIER = 0.5f;
		public const float BOOMERANG_MAIN_BODY_SCALE_X = 1.2f;
		public const float BOOMERANG_MAIN_BODY_SCALE_Y = 0.08f;
		public const float BOOMERANG_MAIN_BODY_SCALE_Z = 0.25f;
		public const float BOOMERANG_WING_SCALE_X = 0.25f;
		public const float BOOMERANG_WING_SCALE_Y = 0.6f;
		public const float BOOMERANG_WING_SCALE_Z = 0.25f;
		public const float BOOMERANG_WING_OFFSET = 0.5f;
		public const float BOOMERANG_COLLIDER_RADIUS = 0.5f;
		
		// === VFX 관련 상수 ===
		public const float BOOMERANG_TRAIL_TIME = 0.8f;
		public const float BOOMERANG_TRAIL_START_WIDTH = 0.25f;
		public const float HIT_SPARK_DURATION = 0.3f;
		public const float HIT_SPARK_SIZE = 0.15f;
		
		// === 색상 관련 상수 ===
		public static readonly Color BOOMERANG_MAIN_COLOR = new Color(0.8f, 0.6f, 0.2f, 1f);
		public static readonly Color BOOMERANG_WING_COLOR = new Color(0.9f, 0.7f, 0.3f, 1f);
		public static readonly Color HIT_SPARK_COLOR = new Color(0.8f, 0.6f, 0.2f, 1f);
		
		// === 쿨다운 관련 상수 ===
		public const float MIN_COOLDOWN = 0.2f;
		public const float MAX_COOLDOWN_REDUCTION = 0.9f; // 90%까지 감소 가능
		
		// === 레이어 마스크 ===
		public static readonly int ENEMY_LAYER_MASK = LayerMask.GetMask("Enemy", "Boss");
		public static readonly int PLAYER_LAYER_MASK = LayerMask.GetMask("Player");
		
		// === 풀링 관련 상수 ===
		public const int DEFAULT_POOL_SIZE = 20;
		public const int VFX_POOL_SIZE = 50;
		public const int PROJECTILE_POOL_SIZE = 30;
		
		// === 베지어 곡선 제어점 ===
		public const float BEZIER_CONTROL_HEIGHT_1 = 2f;
		public const float BEZIER_CONTROL_SIDE_1 = 3f;
		public const float BEZIER_CONTROL_HEIGHT_2 = 1f;
		public const float BEZIER_CONTROL_SIDE_2 = 3f;
		
		// === 성능 최적화 상수 ===
		public const float PHYSICS_UPDATE_INTERVAL = 0.1f;
		public const float UI_UPDATE_INTERVAL = 0.05f;
		public const int MAX_ENEMIES_ON_SCREEN = 100;
		public const int MAX_PROJECTILES_ON_SCREEN = 50;
		
		// === 게임 밸런싱 상수 ===
		public const float BASE_ENEMY_HP = 100f;
		public const float BASE_ENEMY_DAMAGE = 10f;
		public const float BASE_ENEMY_SPEED = 3f;
		public const float BOSS_HP_MULTIPLIER = 10f;
		public const float BOSS_DAMAGE_MULTIPLIER = 2f;
		
		// === UI 관련 상수 ===
		public const float UI_ANIMATION_DURATION = 0.3f;
		public const float UI_FADE_DURATION = 0.2f;
		public const float UI_SCALE_DURATION = 0.25f;
		public const float UI_PULSE_DURATION = 0.5f;
		
		// === 카메라 관련 상수 ===
		public const float CAMERA_BASE_OFFSET = 10f;
		public const float CAMERA_MAX_OFFSET = 25f;
		public const float CAMERA_OFFSET_SPEED = 0.1f;
		
		// === 오디오 관련 상수 ===
		public const float DEFAULT_VOLUME = 0.7f;
		public const float SFX_VOLUME = 0.8f;
		public const float MUSIC_VOLUME = 0.5f;
		public const float PITCH_VARIATION = 0.1f;
	}
}

using Project.Combat;
using UnityEngine;

namespace Project.Player
{
    // 임시 입력 브리지(레거시 Input). New Input System 적용 전 테스트용
    [RequireComponent(typeof(PlayerController))]
    public sealed class SimpleInputBridge : MonoBehaviour
    {
        private PlayerController _player;
        private ParryController _parry;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _parry = GetComponent<ParryController>();
        }

        private void Update()
        {
            // WASD/Arrow keys
            var x = Input.GetAxisRaw("Horizontal");
            var y = Input.GetAxisRaw("Vertical");
            _player.SetMoveInput(new Vector2(x, y));

            // Space / Right Mouse
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(1))
            {
                _parry?.RequestParry();
            }
        }
    }
}




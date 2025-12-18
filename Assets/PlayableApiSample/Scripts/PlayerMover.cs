using R3;
using UnityEngine;
using UnityEngine.Serialization;

namespace PlayableApiSample
{
    public class PlayerMover : MonoBehaviour
    {
        /// <summary>
        /// 歩行速度
        /// </summary>
        [SerializeField] private float _walkSpeed = 2f;

        /// <summary>
        /// 走行速度
        /// </summary>
        [SerializeField] private float _runSpeed = 5;

        /// <summary>
        /// 加減速に使う加速度
        /// </summary>
        [SerializeField] private float _acceleration = 8f;

        /// <summary>
        /// キャラクターの現在の移動速度
        /// </summary>
        public ReadOnlyReactiveProperty<Vector3> PlayerMoveVelocity => _playerMoveVelocity;

        public float WalkSpeed => _walkSpeed;
        public float RunSpeed => _runSpeed;

        private readonly ReactiveProperty<Vector3> _playerMoveVelocity = new();
        private PlayerInput _playerInput;
        private Rigidbody _rigidbody;

        private void Start()
        {
            _playerInput = GetComponent<PlayerInput>();
            _rigidbody = GetComponent<Rigidbody>();
            _playerMoveVelocity.AddTo(this);
        }

        private void FixedUpdate()
        {
            // 現在の入力値
            var moveDirection = _playerInput.MoveInput.CurrentValue;

            // X方向の入力
            var inputX = moveDirection.x;

            // 現在の速度
            var velocity = _rigidbody.linearVelocity;


            // キー入力があるなら目標の速さまで加速、入力が無いなら減速
            if (Mathf.Abs(inputX) > 0.01f)
            {
                // 入力があるので加速
                var targetSpeed = inputX * (_playerInput.DashInput.CurrentValue ? _runSpeed : _walkSpeed);
                var newSpeedX = Mathf.MoveTowards(
                    velocity.x,
                    targetSpeed,
                    _acceleration * Time.deltaTime
                );

                velocity = new Vector3(newSpeedX, velocity.y, velocity.z);
            }
            else
            {
                // 入力が無いときは減衰（速度0へ向かう）
                var newSpeedX = Mathf.MoveTowards(
                    velocity.x,
                    0f,
                    _acceleration * Time.deltaTime
                );

                velocity = new Vector3(newSpeedX, velocity.y, velocity.z);
            }

            _rigidbody.linearVelocity = velocity;
            _playerMoveVelocity.Value = velocity;
        }
    }
}
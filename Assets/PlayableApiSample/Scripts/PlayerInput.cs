using R3;
using R3.Triggers;
using UnityEngine;

namespace PlayableApiSample
{
    /// <summary>
    /// 入力イベントを発行する
    /// </summary>
    public class PlayerInput : MonoBehaviour
    {
        private readonly ReactiveProperty<Vector3> _moveInput = new();
        private readonly ReactiveProperty<bool> _dashInput = new();

        public ReadOnlyReactiveProperty<Vector3> MoveInput => _moveInput;
        public ReadOnlyReactiveProperty<bool> DashInput => _dashInput;

        private void Start()
        {
            _moveInput.AddTo(this);
            _dashInput.AddTo(this);

            this.UpdateAsObservable()
                .Select(_ => new Vector3(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"), 0))
                .Subscribe(x => _moveInput.Value = x);

            this.UpdateAsObservable()
                .Select(_ => Input.GetKey(KeyCode.LeftShift))
                .Subscribe(x => _dashInput.Value = x);
        }
    }
}
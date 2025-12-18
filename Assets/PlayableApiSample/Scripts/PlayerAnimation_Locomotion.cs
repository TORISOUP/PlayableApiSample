using R3;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PlayableApiSample
{
    /// <summary>
    /// Idle/Walk/Runを移動速度を元に接続してみる
    /// </summary>
    public class PlayerAnimation_Locomotion : MonoBehaviour
    {
        // 歩行アニメーションの設定値
        [SerializeField] 
        private LocomotionSettings _locomotionSettings;

        private PlayableGraph _playableGraph;
        private AnimationPlayableOutput _animationPlayableOutput;

        // LocomotionPlayableBehaviourを用いたScriptPlayable
        private ScriptPlayable<LocomotionPlayableBehaviour> _locomotionPlayable;


        private PlayerMover _playerMover;

        void Start()
        {
            _playerMover = GetComponent<PlayerMover>();

            // 振り向き処理
            SetupLookDirection();

            // アニメーション処理のセットアップ
            SetupAnimation();
        }

        /// <summary>
        /// アニメーション処理のセットアップ
        /// </summary>
        private void SetupAnimation()
        {
            var animator = GetComponent<Animator>();

            // PlayableGraph作成
            _playableGraph = PlayableGraph.Create("PlayerAnimation");

            // Animationの出力先の作成
            _animationPlayableOutput = AnimationPlayableOutput.Create(_playableGraph, "Animation", animator);

            // ScriptPlayable作成
            _locomotionPlayable = ScriptPlayable<LocomotionPlayableBehaviour>.Create(_playableGraph);

            // LocomotionPlayableBehaviour本体を取得
            var behaviour = _locomotionPlayable.GetBehaviour();

            // LocomotionPlayableBehaviourの初期化
            behaviour.Initialize(_locomotionSettings);

            // プレイヤーの現在のX方向の早さをLocomotionPlayableBehaviourに伝える
            _playerMover.PlayerMoveVelocity
                .Subscribe(v => behaviour.SetSpeed(Mathf.Abs(v.x)))
                .AddTo(this);

            // LocomotionPlayableBehaviourが内包するMixerを出力としてAnimationPlayableOutputに接続
            _animationPlayableOutput.SetSourcePlayable(behaviour.Mixer);

            // 実行開始
            _playableGraph.Play();
        }

        /// <summary>
        /// キャラクターの向きを移動方向に向ける処理
        /// </summary>
        private void SetupLookDirection()
        {
            _playerMover.PlayerMoveVelocity
                .Select(v =>
                {
                    if (v.x > 0) return 1;
                    if (v.x < 0) return -1;
                    return 0;
                })
                .DistinctUntilChanged()
                .Where(dir => dir != 0)
                .Subscribe(dir => { transform.LookAt(transform.position + Vector3.right * dir); })
                .AddTo(this);
        }

        private void OnDestroy()
        {
            if (_playableGraph.IsValid())
            {
                _playableGraph.Destroy();
            }
        }
    }
}
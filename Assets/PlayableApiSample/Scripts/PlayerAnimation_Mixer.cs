using R3;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PlayableApiSample
{
    /// <summary>
    /// Idle/Walk/Runを移動速度を元に接続してみる
    /// </summary>
    public class PlayerAnimation_Mixer : MonoBehaviour
    {
        // 各種AnimationClip
        [SerializeField] private AnimationClip _idleAnimationClip;
        [SerializeField] private AnimationClip _walkAnimationClip;
        [SerializeField] private AnimationClip _runAnimationClip;

        // 待機-歩行のしきい値
        [SerializeField] private float _idleThreshold = 0.1f;

        private PlayableGraph _playableGraph;
        private AnimationPlayableOutput _animationPlayableOutput;

        // 合成するMixer
        private AnimationMixerPlayable _walkRunAnimationMixer;

        // 各MixerごとのIndex
        private readonly int IDLE_INDEX = 0;
        private readonly int WALK_INDEX = 1;
        private readonly int RUN_INDEX = 2;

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

            // MixerPlayableの作成
            _walkRunAnimationMixer = AnimationMixerPlayable.Create(_playableGraph, 3);

            // 各種アニメーションを扱うPlayable
            var idle = AnimationClipPlayable.Create(_playableGraph, _idleAnimationClip);
            var walk = AnimationClipPlayable.Create(_playableGraph, _walkAnimationClip);
            var run = AnimationClipPlayable.Create(_playableGraph, _runAnimationClip);
            
            // MixerのInput 0~2にそれぞれのAnimationClipPlayableを接続
            _walkRunAnimationMixer.ConnectInput(IDLE_INDEX, idle, 0);
            _walkRunAnimationMixer.ConnectInput(WALK_INDEX, walk, 0);
            _walkRunAnimationMixer.ConnectInput(RUN_INDEX, run, 0);

            // キャラクターの移動速度に応じてアニメーションを切り替える
            _playerMover.PlayerMoveVelocity
                .Subscribe(v =>
                {
                    // x軸方向の絶対値のみを参照
                    var xSpeed = Mathf.Abs(v.x);

                    if (xSpeed < _idleThreshold)
                    {
                        // 移動速度が十分遅いのならIdleのウェイトを1に、それ以外を0にする
                        _walkRunAnimationMixer.SetInputWeight(IDLE_INDEX, 1);
                        _walkRunAnimationMixer.SetInputWeight(WALK_INDEX, 0);
                        _walkRunAnimationMixer.SetInputWeight(RUN_INDEX, 0);
                        return;
                    }
                    else
                    {
                        // 速度がある程度大きいなら歩行と走りモーションをいい感じにブレンドしたい
                        
                        // 移動速度がRunSpeedのときRUNが1.0
                        // そうじゃないときは線形に補間してWALKとRUNの割合を決める
                        // だがこの実装ではあまりキレイにブレンドはされない
                        var weight = Mathf.Clamp01(xSpeed / _playerMover.RunSpeed);
                        _walkRunAnimationMixer.SetInputWeight(IDLE_INDEX, 0);
                        _walkRunAnimationMixer.SetInputWeight(WALK_INDEX, 1f - weight);
                        _walkRunAnimationMixer.SetInputWeight(RUN_INDEX, weight);
                    }
                })
                .AddTo(this);

            _animationPlayableOutput.SetSourcePlayable(_walkRunAnimationMixer);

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
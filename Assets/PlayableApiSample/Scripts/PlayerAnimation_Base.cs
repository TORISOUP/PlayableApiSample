using R3;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PlayableApiSample
{
    /// <summary>
    /// Walkアニメーションをただ再生し続ける
    /// </summary>
    public class PlayerAnimation_Base : MonoBehaviour
    {
        /// <summary>
        /// Walk時に再生したいAnimationClip
        /// </summary>
        [SerializeField] private AnimationClip _walkAnimationClip;

        /// <summary>
        /// アニメーションを流し込みたいAnimator
        /// </summary>
        [SerializeField] private Animator _animator;

        private PlayableGraph _playableGraph;
        private PlayerMover _playerMover;

        void Start()
        {
            // 移動状態を取得したいのでPlayerMoverを取得
            _playerMover = GetComponent<PlayerMover>();

            // 振り向き処理の実装（PlayableAPIとは関係ない）
            SetupLookDirection();

            // --- ここからPlayable APIの処理 ---

            // PlayableGraphを作成
            _playableGraph = PlayableGraph.Create("PlayerAnimation");
            
            // AnimationPlayableOutput、PlayableAPIで生成したアニメーションの出力先を作成
            // 出力先としてAnimatorを指定
            var animationPlayableOutput = AnimationPlayableOutput.Create(_playableGraph, "Animation", _animator);

            // 歩行時に再生するAnimationClipを垂れ流すPlayableを作成
            var walkPlayable = AnimationClipPlayable.Create(_playableGraph, _walkAnimationClip);

            // OutputとPlayableを結線する
            animationPlayableOutput.SetSourcePlayable(walkPlayable);

            // PlayableGraphを起動する（毎フレーム、評価が始まる）
            _playableGraph.Play();
        }
        
        private void OnDestroy()
        {
            // Destroy時にPlayableGraphを削除する
            // このとき、登録されたPlayable/PlayableOutputも同時に削除される
            if (_playableGraph.IsValid())
            {
                _playableGraph.Destroy();
            }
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
    }
}
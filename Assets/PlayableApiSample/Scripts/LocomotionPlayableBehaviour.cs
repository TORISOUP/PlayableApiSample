using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PlayableApiSample
{
    /// <summary>
    /// プレイヤーの現在の速さから、Idle/Walk/Runの状態を決定しそのアニメーションに滑らかに切り替える
    /// </summary>
    public class LocomotionPlayableBehaviour : PlayableBehaviour
    {
        // 状態定義
        private enum LocomotionState
        {
            Idle,
            Walk,
            Run
        }

        // --- 設定値群

        /// <summary>
        /// 待機アニメーション
        /// </summary>
        private AnimationClip _idleClip;

        /// <summary>
        /// 歩行アニメーション
        /// </summary>
        private AnimationClip _walkClip;

        /// <summary>
        /// 走行アニメーション
        /// </summary>
        private AnimationClip _runClip;

        /// <summary>
        /// 待機状態との遷移のアニメーションカーブ
        /// </summary>
        private AnimationCurve _idleBlendCurve;

        /// <summary>
        /// 歩行と走行での遷移のアニメーションカーブ
        /// </summary>
        private AnimationCurve _walkRunBlendCurve;

        // 歩行と走行を切り替えるしきい値
        private float _walkThreshold;
        private float _runThreshold;

        // 各モーションに遷移するのに要する時間（ブレンドを実施する期間）
        private float _idleToMoveDuration;
        private float _moveToIdleDuration;
        private float _walkToRunDuration;
        private float _runToWalkDuration;


        // --- Playables
        private Playable _playable;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable _idlePlayable;
        private AnimationClipPlayable _walkPlayable;
        private AnimationClipPlayable _runPlayable;

        // 結果を外に出力するためにMixerを公開
        public AnimationMixerPlayable Mixer => _mixer;

        // --- 内部状態

        private LocomotionState _state = LocomotionState.Idle;
        private LocomotionState _previousState = LocomotionState.Idle;
        private bool _isInitialized;
        private float _characterSpeed;

        private double _startTime;
        private float _duration;

        private bool IsCrossFading => _duration > 0;

        private float _startWeightIdle;
        private float _startWeightWalk;
        private float _startWeightRun;

        private float _targetWeightIdle;
        private float _targetWeightWalk;
        private float _targetWeightRun;

        /// <summary>
        /// ScriptPlayable.Create のあと、必ず1回だけ呼ぶ必要がある
        /// </summary>
        public void Initialize(LocomotionSettings locomotionSettings)
        {
            if (_isInitialized) throw new InvalidOperationException("Locomotion already initialized.");
            if (!_playable.IsValid())
            {
                throw new InvalidOperationException(
                    "Initialize must be called after ScriptPlayable.Create / OnPlayableCreate.");
            }

            _idleClip = locomotionSettings.IdleClip;
            _walkClip = locomotionSettings.WalkClip;
            _runClip = locomotionSettings.RunClip;
            _idleBlendCurve = locomotionSettings.IdleBlendCurve;
            _walkRunBlendCurve = locomotionSettings.WalkRunBlendCurve;

            _walkThreshold = locomotionSettings.WalkThreshold;
            _runThreshold = locomotionSettings.RunThreshold;

            _idleToMoveDuration = locomotionSettings.IdleToMoveDuration;
            _moveToIdleDuration = locomotionSettings.MoveToIdleDuration;
            _walkToRunDuration = locomotionSettings.WalkToRunDuration;
            _runToWalkDuration = locomotionSettings.RunToWalkDuration;

            InitializeInternal();
        }

        private void InitializeInternal()
        {
            // PlayableGraphへの操作ここから

            // 自身が属するPlayableGraphを取得
            var graph = _playable.GetGraph();

            // Mixerを新規作成
            _mixer = AnimationMixerPlayable.Create(graph, 3);

            // 各AnimationClipをMixerに登録
            if (_idleClip != null)
            {
                _idlePlayable = AnimationClipPlayable.Create(graph, _idleClip);
                graph.Connect(_idlePlayable, 0, _mixer, 0);
            }

            if (_walkClip != null)
            {
                _walkPlayable = AnimationClipPlayable.Create(graph, _walkClip);
                graph.Connect(_walkPlayable, 0, _mixer, 1);
            }

            if (_runClip != null)
            {
                _runPlayable = AnimationClipPlayable.Create(graph, _runClip);
                graph.Connect(_runPlayable, 0, _mixer, 2);
            }
            
            // Idleを100%の状態にして初期設定
            _mixer.SetInputWeight(0, 1f);
            _mixer.SetInputWeight(1, 0f);
            _mixer.SetInputWeight(2, 0f);

            // ScriptPlayableを動作させるためにダミーのScriptPlayableOutputを接続
            var scriptOutput = ScriptPlayableOutput.Create(graph, nameof(LocomotionPlayableBehaviour));
            scriptOutput.SetSourcePlayable(_playable);

            _isInitialized = true;
        }

        /// <summary>
        /// 現在のプレイヤーの速さを設定する
        /// </summary>
        public void SetSpeed(float speed)
        {
            _characterSpeed = Mathf.Abs(speed);
        }

        public override void OnPlayableCreate(Playable playable)
        {
            _playable = playable;
        }

        /// <summary>
        /// 毎フレームここが実行される
        /// </summary>
        public override void PrepareFrame(Playable playable, FrameData info)
        {
            if (!_isInitialized) return;

            // Speed から目標ステート判定
            var targetState = EvaluateTargetState(_characterSpeed);

            // ステートが変わったらフェード開始
            if (targetState != _state)
            {
                StartCrossFade(targetState);
                _state = targetState;
            }

            // フェード中ならweightを補間する
            if (IsCrossFading)
            {
                var now = playable.GetTime();
                var t = Mathf.Clamp01((float)((now - _startTime) / _duration));

                var curve = (_previousState == LocomotionState.Idle || _state == LocomotionState.Idle)
                    ? _idleBlendCurve
                    : _walkRunBlendCurve;

                var curvedT = curve != null ? curve.Evaluate(t) : t;

                var wIdle = Mathf.Lerp(_startWeightIdle, _targetWeightIdle, curvedT);
                var wWalk = Mathf.Lerp(_startWeightWalk, _targetWeightWalk, curvedT);
                var wRun = Mathf.Lerp(_startWeightRun, _targetWeightRun, curvedT);

                _mixer.SetInputWeight(0, wIdle);
                _mixer.SetInputWeight(1, wWalk);
                _mixer.SetInputWeight(2, wRun);

                if (t >= 1f)
                {
                    _duration = 0f;
                }
            }
        }

        /// <summary>
        /// 速さからとるべきアニメーション状態を決定する
        /// </summary>
        /// <param name="speed"></param>
        /// <returns></returns>
        private LocomotionState EvaluateTargetState(float speed)
        {
            if (speed < _walkThreshold) return LocomotionState.Idle;
            if (speed > _runThreshold) return LocomotionState.Run;
            return LocomotionState.Walk;
        }

        /// <summary>
        /// フェード処理を開始するための初期化処理
        /// </summary>
        private void StartCrossFade(LocomotionState target)
        {
            _previousState = _state;

            var graphTime = _playable.GetTime();

            _startTime = graphTime;

            // 現在 weight を退避
            _startWeightIdle = _mixer.GetInputWeight(0);
            _startWeightWalk = _mixer.GetInputWeight(1);
            _startWeightRun = _mixer.GetInputWeight(2);

            // 目標 weight
            _targetWeightIdle = (target == LocomotionState.Idle) ? 1f : 0f;
            _targetWeightWalk = (target == LocomotionState.Walk) ? 1f : 0f;
            _targetWeightRun = (target == LocomotionState.Run) ? 1f : 0f;

            // 遷移ごとにフェード時間を変える
            _duration = GetTransitionDuration(_state, target);
        }

        /// <summary>
        /// 各アニメーション間での遷移に要する時間を取得
        /// </summary>
        private float GetTransitionDuration(LocomotionState from, LocomotionState to)
        {
            if (from == to) return 0f;

            return (from, to) switch
            {
                (LocomotionState.Idle, LocomotionState.Walk) => _idleToMoveDuration,
                (LocomotionState.Idle, LocomotionState.Run) => _idleToMoveDuration,

                (LocomotionState.Walk, LocomotionState.Idle) => _moveToIdleDuration,
                (LocomotionState.Run, LocomotionState.Idle) => _moveToIdleDuration,

                (LocomotionState.Walk, LocomotionState.Run) => _walkToRunDuration,
                (LocomotionState.Run, LocomotionState.Walk) => _runToWalkDuration,

                _ => 0.15f
            };
        }
    }
}
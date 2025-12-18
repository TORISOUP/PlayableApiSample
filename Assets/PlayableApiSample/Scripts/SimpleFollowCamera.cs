using UnityEngine;

namespace PlayableApiSample
{
    public class SimpleFollowCamera : MonoBehaviour
    {
        [SerializeField] private Vector2 _minBounds = new(-10, -10);
        [SerializeField] private Vector2 _maxBounds = new(10, 10);

        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _offset;
        
        // 追従の速さ（大きいほど素早く追いつく）
        [SerializeField] private float _followSpeed = 5f;

        float _fixedZ;

        void Start()
        {
            _fixedZ = transform.position.z;
        }

        void Update()
        {
            if (_target == null) return;

            // 目標とするカメラ位置
            var targetPos = new Vector3(
                _target.position.x,
                _target.position.y,
                _fixedZ
            ) + _offset;

            targetPos.x = Mathf.Clamp(targetPos.x, _minBounds.x, _maxBounds.x);
            targetPos.y = Mathf.Clamp(targetPos.y, _minBounds.y, _maxBounds.y);

            // フレームレート非依存の補間
            var t = 1f - Mathf.Exp(-_followSpeed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, targetPos, t);
            
        }
    }
}
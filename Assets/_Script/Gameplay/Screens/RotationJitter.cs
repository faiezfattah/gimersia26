using UnityEngine;

namespace Gimersia.Gameplay.Screen
{
    public class RotationJitter : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float interval = 0.1f;
        [SerializeField, Min(0f)] private float minRotation = 2f;
        [SerializeField, Min(0f)] private float maxRotation = 5f;

        private Quaternion _baseRotation;
        private float _timer;
        private bool _isPositive;

        private void Awake()
        {
            _baseRotation = transform.localRotation;
        }

        private void OnEnable()
        {
            _timer = 0f;
            _isPositive = Random.value >= 0.5f;
            ApplyJitter();
        }

        private void OnDisable()
        {
            transform.localRotation = _baseRotation;
        }

        private void Update()
        {
            if (interval <= 0f)
            {
                ApplyJitter();
                return;
            }

            _timer += Time.unscaledDeltaTime;
            if (_timer < interval)
            {
                return;
            }

            _timer %= interval;
            ApplyJitter();
        }

        private void ApplyJitter()
        {
            float min = Mathf.Max(0f, minRotation);
            float max = Mathf.Max(min, maxRotation);
            float angle = Random.Range(min, max);
            if (!_isPositive)
            {
                angle = -angle;
            }

            _isPositive = !_isPositive;
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}

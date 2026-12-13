
using UnityEngine;

namespace UnityFactorySceneHDRP
{
    [DefaultExecutionOrder(-100)]
    public class ArmSplineSync : MonoBehaviour
    {
        [Header("Mode")]
        [SerializeField] private bool _transferMode = true;

        [Header("References")]
        [SerializeField] private CustomSplineAnimate[] _parts;
        [SerializeField] private Transform _target;
        [SerializeField] private Transform _idlePoint;
        [SerializeField] private Transform _pickupPoint;

        [Header("Spline Working Zone")]

        [Range(0f, 1f)]
        [SerializeField] private float _approachStart = 0.5f;

        [Range(0f, 1f)]
        [SerializeField] private float _pickupStart = 0.6f;

        [Range(0f, 1f)]
        [SerializeField] private float _dropEnd = 0.95f;

        [Header("Movement Settings")]

        [Min(0.01f)]
        [SerializeField] private float _movementSpeed = 2f;

        [SerializeField] private Vector3 _gripOffset =
            new Vector3(0f, 0.1f, 0f);

        [Header("Runtime Debug")]

        [SerializeField]
        private CustomSplineAnimate _activePart;

        private void LateUpdate()
        {
            if (!_transferMode)
            {
                _activePart = null;
                return;
            }

            if (_target == null ||
                _idlePoint == null ||
                _pickupPoint == null)
                return;

            if (_activePart != null)
            {
                float time = _activePart.NormalizedTime;

                if (!_activePart.isActiveAndEnabled ||
                    time < _approachStart ||
                    time >= _dropEnd)
                {
                    _activePart = null;
                }
            }

            if (_activePart == null)
                _activePart = FindNextPart();

            if (_activePart == null)
            {
                MoveTarget(_idlePoint.position);
                return;
            }

            float progress = _activePart.NormalizedTime;

            if (progress < _pickupStart)
            {
                MoveTarget(
                    _pickupPoint.position + _gripOffset
                );

                return;
            }

            _target.position = _activePart.transform.position + _gripOffset;
        }

        private CustomSplineAnimate FindNextPart()
        {
            if (_parts == null)
                return null;

            CustomSplineAnimate result = null;
            float bestProgress = -1f;

            foreach (CustomSplineAnimate part in _parts)
            {
                if (part == null || !part.isActiveAndEnabled)
                    continue;

                float progress = part.NormalizedTime;

                if (progress < _approachStart ||
                    progress >= _dropEnd)
                    continue;

                if (progress > bestProgress)
                {
                    bestProgress = progress;
                    result = part;
                }
            }

            return result;
        }

        private void MoveTarget(Vector3 destination)
        {
            _target.position = Vector3.MoveTowards(
                _target.position,
                destination,
                _movementSpeed * Time.deltaTime
            );
        }

        private void OnValidate()
        {
            _approachStart = Mathf.Clamp01(_approachStart);

            _pickupStart = Mathf.Clamp(
                _pickupStart,
                _approachStart,
                1f
            );

            _dropEnd = Mathf.Clamp(
                _dropEnd,
                _pickupStart,
                1f
            );
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;





namespace UnityFactorySceneHDRP
{
	[ExecuteAlways]
	public class CustomSplineAnimate : MonoBehaviour
	{
		[System.Serializable]
		private struct StopPoint
		{
			public float time;
			public float duration;
			public Animation robotArmAnimation;
		}

		[System.Serializable]
		private struct SpeedZone
		{
			[Range(0f, 1f)]
			public float start;

			[Range(0f, 1f)]
			public float end;

			[Min(0.01f)]
			public float speedMultiplier;
		}

		[SerializeField] private SplineContainer _spline;
		[SerializeField] private float _duration;
		[SerializeField] private float _startOffset;
		[SerializeField] private StopPoint[] _stopPoints;
		[Header("Speed Settings")]
		[SerializeField] private SpeedZone[] _speedZones;

		[Header("Preview")]
		[SerializeField, Range(0, 1)] private float _previewTime;


		private Transform _transform;
		private float _time = 0;
		public float NormalizedTime => Mathf.Clamp01(_time);


		private float GetSpeedMultiplier(float time)
		{
			if (_speedZones == null)
				return 1f;

			foreach (SpeedZone zone in _speedZones)
			{
				if (time >= zone.start && time < zone.end)
				{
					return Mathf.Max(
						0.01f,
						zone.speedMultiplier
					);
				}
			}

			return 1f;
		}


		private void Awake()
		{
			if(Application.isPlaying)
			{
				_transform = transform;
				_time += _startOffset;
			}
		}



		private void Start()
		{
			if(Application.isPlaying)
			{
				if(_spline != null && _duration > 0)
				{
					StartCoroutine(Animate());
				}
			}
		}



		private IEnumerator Animate()
		{
			bool[] isPassed = new bool[_stopPoints.Length];
			float stopOverrun = 0;

			for(int i = 0; i < _stopPoints.Length; i++)
			{
				if(_time > _stopPoints[i].time && !isPassed[i])
				{
					isPassed[i] = true;
				}
			}

			while(true)
			{ 
				for(int i = 0; i < _stopPoints.Length; i++)
				{
					if(_time > _stopPoints[i].time && !isPassed[i])
					{
						isPassed[i] = true;
						stopOverrun = _time - _stopPoints[i].time;
						if (_stopPoints[i].robotArmAnimation != null)
    						_stopPoints[i].robotArmAnimation.Play();
						_time = _stopPoints[i].time;
						SetPositionAndRotation(_time);
						yield return new WaitForSeconds(_stopPoints[i].duration);
					}
				}

				float speedMultiplier = GetSpeedMultiplier(_time);

				_time += stopOverrun
					+ Time.deltaTime / _duration
					* speedMultiplier;
				stopOverrun = 0;
				if(_time > 1)
				{
					_time %= 1;
					for(int i = 0; i < isPassed.Length; i++)
					{
						isPassed[i] = false;
					}
				}

				SetPositionAndRotation(_time);

				yield return null;
			}
		}



		private void SetPositionAndRotation(float time)
		{
			Vector3 position = _spline.EvaluatePosition(time);
			float3  tangent = _spline.EvaluateTangent(time);

			_transform.position = position;
			_transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
		}





		#if UNITY_EDITOR
		private void Update()
		{
			if(!Application.isPlaying && _spline != null)
			{
				if(_transform == null)
				{
					_transform = transform;
				}
				SetPositionAndRotation(_previewTime);
			}
		}
		#endif
	}
}
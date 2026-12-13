using UnityEngine;

namespace UnityFactorySceneHDRP
{
    // Attach to the imported CNC_5Axis root. No manual axis references needed.
    public class CNCMachineModelDriver : MonoBehaviour
    {
        [SerializeField] private CNCDataReceiver _receiver;
        [SerializeField, Min(0.1f)] private float _response = 5f;

        private Transform _x, _y, _z, _a, _c, _spindle, _magazine;
        private Vector3 _x0, _y0, _z0;
        private Quaternion _a0, _c0, _spindle0, _magazine0;
        private float _spindleAngle;
        private bool _ready;

        private Transform FindNode(string nodeName)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == nodeName) return t;
            return null;
        }

        private void Awake()
        {
            _x = FindNode("Axis_X");
            _y = FindNode("Axis_Y");
            _z = FindNode("Axis_Z");
            _a = FindNode("Axis_A");
            _c = FindNode("Axis_C");
            _spindle = FindNode("Spindle");
            _magazine = FindNode("ToolChanger");

            if (!_x || !_y || !_z || !_a || !_c || !_spindle || !_magazine)
            {
                Debug.LogError("[CNC] Missing model nodes. Attach the driver to the imported GLB root.", this);
                return;
            }
            _x0 = _x.localPosition; _y0 = _y.localPosition; _z0 = _z.localPosition;
            _a0 = _a.localRotation; _c0 = _c.localRotation;
            _spindle0 = _spindle.localRotation; _magazine0 = _magazine.localRotation;
            _ready = true;
        }

        private void Start()
        {
            if (!_receiver) _receiver = FindObjectOfType<CNCDataReceiver>();
            if (!_receiver) Debug.LogWarning("[CNC] CNCDataReceiver not found in the scene.", this);
        }

        private static bool Finite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        // The educational model has its own travel limits, in local metres.
        private static bool Travel(CNCDataReceiver.AxisData axis, float low, float high, out float value)
        {
            value = 0f;
            if (axis == null || !Finite(axis.min_position) || !Finite(axis.max_position)
                || !Finite(axis.current_position) || axis.max_position <= axis.min_position) return false;
            double fraction = (axis.current_position - axis.min_position) / (axis.max_position - axis.min_position);
            value = Mathf.Lerp(low, high, Mathf.Clamp01((float)fraction));
            return true;
        }

        private void Update()
        {
            if (!_ready || !_receiver || _receiver.LatestData == null) return;
            var data = _receiver.LatestData;
            float k = 1f - Mathf.Exp(-Mathf.Max(0.1f, _response) * Time.deltaTime);
            var axes = data.axes;
            if (axes != null)
            {
                // Machine X/Y/Z correspond to Unity local X/Z/Y respectively.
                if (Travel(axes.x, -0.33f, 0.33f, out float x))
                    _x.localPosition = Vector3.Lerp(_x.localPosition, _x0 + Vector3.right * x, k);
                if (Travel(axes.y, -0.28f, 0.28f, out float y))
                    _y.localPosition = Vector3.Lerp(_y.localPosition, _y0 + Vector3.forward * y, k);
                if (Travel(axes.z, -0.35f, 0f, out float z))
                    _z.localPosition = Vector3.Lerp(_z.localPosition, _z0 + Vector3.up * z, k);
                if (axes.a != null && Finite(axes.a.current_position))
                {
                    float angle = (float)System.Math.Max(-75, System.Math.Min(75, axes.a.current_position));
                    _a.localRotation = Quaternion.Slerp(_a.localRotation, _a0 * Quaternion.AngleAxis(angle, Vector3.right), k);
                }
                if (axes.c != null && Finite(axes.c.current_position))
                {
                    float angle = (float)(axes.c.current_position % 360.0);
                    _c.localRotation = Quaternion.Slerp(_c.localRotation, _c0 * Quaternion.AngleAxis(angle, Vector3.up), k);
                }
            }

            if (data.spindle != null && Finite(data.spindle.speed))
            {
                float rpm = (float)System.Math.Max(-24000, System.Math.Min(24000, data.spindle.speed));
                _spindleAngle = Mathf.Repeat(_spindleAngle + rpm * 6f * Time.deltaTime, 360f);
                _spindle.localRotation = _spindle0 * Quaternion.AngleAxis(_spindleAngle, Vector3.up);
            }

            // Simple indexing of the eight-pocket magazine, not physical tool exchange.
            if (data.tool_changer != null)
            {
                int tool = data.tool_changer.current_tool;
                if (tool >= 1 && tool <= 8)
                    _magazine.localRotation = Quaternion.Slerp(_magazine.localRotation,
                        _magazine0 * Quaternion.AngleAxis((tool - 1) * 45f, Vector3.up), k);
            }
        }
    }
}

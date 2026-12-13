
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace UnityFactorySceneHDRP
{
    public class CNCDataReceiver : MonoBehaviour
    {
        [Header("Connection Settings")]
        [SerializeField] private string _url = "https://karasevv.com/test/mt_data.json";

        [Min(0.1f)]
        [SerializeField] private float _requestInterval = 5f;

        [Min(1)]
        [SerializeField] private int _timeout = 10;

        [Header("Logging Settings")]
        [SerializeField] private bool _logRawJson = false;
        [SerializeField] private bool _logParsedData = true;

        [Serializable]
        public class AxisData
        {
            public double min_position;
            public double max_position;
            public double current_position;
            public string units;
        }

        [Serializable]
        public class AxesData
        {
            public AxisData x;
            public AxisData y;
            public AxisData z;
            public AxisData a;
            public AxisData c;
        }

        [Serializable]
        public class SpindleData
        {
            public double position;
            public double speed;
            public string units;
        }

        [Serializable]
        public class ToolChangerData
        {
            public int current_tool;
            public string position;
        }

        [Serializable]
        public class WorkpieceZeroData
        {
            public double x;
            public double y;
            public double z;
        }

        [Serializable]
        public class CNCMachineData
        {
            public string machine_id;
            public string model;

            public AxesData axes;
            public SpindleData spindle;
            public ToolChangerData tool_changer;
            public WorkpieceZeroData workpiece_zero;

            public string timestamp;
            public string status;
        }

        [Serializable]
        public class ResponseData
        {
            public CNCMachineData cnc_machine;
        }

        public CNCMachineData LatestData { get; private set; }

        private Coroutine _requestCoroutine;

        private void OnEnable()
        {
            _requestCoroutine =
                StartCoroutine(RequestLoop());
        }

        private void OnDisable()
        {
            if (_requestCoroutine != null)
            {
                StopCoroutine(_requestCoroutine);
                _requestCoroutine = null;
            }
        }

        private IEnumerator RequestLoop()
        {
            while (true)
            {
                yield return RequestData();

                yield return new WaitForSecondsRealtime(
                    Mathf.Max(0.1f, _requestInterval)
                );
            }
        }

        private IEnumerator RequestData()
        {
            using (UnityWebRequest request =
                   UnityWebRequest.Get(_url))
            {
                request.timeout = _timeout;

                request.SetRequestHeader(
                    "Accept", "application/json"
                );

                yield return request.SendWebRequest();

                if (request.result !=
                    UnityWebRequest.Result.Success)
                {
                    Debug.LogError(
                        $"Ошибка получения данных: " +
                        $"{request.error}. " +
                        $"HTTP: {request.responseCode}"
                    );

                    yield break;
                }

                string json = request.downloadHandler.text;

                if (_logRawJson)
                {
                    Debug.Log($"JSON:\n{json}");
                }

                ParseData(json);
            }
        }

        // Десериализация JSON.
        private void ParseData(string json)
        {
            try
            {
                ResponseData response =
                    JsonUtility.FromJson<ResponseData>(json);

                if (response == null ||
                    response.cnc_machine == null)
                {
                    Debug.LogError(
                        "Некорректная структура JSON"
                    );

                    return;
                }

                LatestData = response.cnc_machine;

                if (_logParsedData)
                {
                    PrintData(LatestData);
                }
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"Ошибка парсинга: " +
                    exception.Message
                );
            }
        }

        // Формирование сообщения для Console.
        private void PrintData(CNCMachineData data)
        {
            StringBuilder log = new StringBuilder();

            log.AppendLine("========== DATA ==========");
            log.AppendLine(
                $"Время получения: {DateTime.Now:HH:mm:ss}"
            );

            log.AppendLine($"ID станка: {data.machine_id}");
            log.AppendLine($"Модель: {data.model}");
            log.AppendLine($"Статус: {data.status}");
            log.AppendLine($"Время сервера: {data.timestamp}");

            log.AppendLine();
            log.AppendLine("--- ОСИ ---");

            if (data.axes != null)
            {
                PrintAxis(log, "X", data.axes.x);
                PrintAxis(log, "Y", data.axes.y);
                PrintAxis(log, "Z", data.axes.z);
                PrintAxis(log, "A", data.axes.a);
                PrintAxis(log, "C", data.axes.c);
            }

            if (data.spindle != null)
            {
                log.AppendLine();
                log.AppendLine("--- ШПИНДЕЛЬ ---");

                log.AppendLine(
                    $"Положение: {data.spindle.position}"
                );

                log.AppendLine(
                    $"Скорость: {data.spindle.speed} " +
                    $"{data.spindle.units}"
                );
            }

            if (data.tool_changer != null)
            {
                log.AppendLine();
                log.AppendLine("--- ИНСТРУМЕНТ ---");

                log.AppendLine(
                    $"Номер: {data.tool_changer.current_tool}"
                );

                log.AppendLine(
                    $"Состояние: {data.tool_changer.position}"
                );
            }

            if (data.workpiece_zero != null)
            {
                log.AppendLine();
                log.AppendLine("--- НУЛЕВАЯ ТОЧКА ---");

                log.AppendLine(
                    $"X: {data.workpiece_zero.x}"
                );

                log.AppendLine(
                    $"Y: {data.workpiece_zero.y}"
                );

                log.AppendLine(
                    $"Z: {data.workpiece_zero.z}"
                );
            }

            log.AppendLine("==============================");

            Debug.Log(log.ToString());
        }

        private void PrintAxis(
            StringBuilder log,
            string name,
            AxisData axis)
        {
            if (axis == null)
                return;

            log.AppendLine(
                $"{name}: {axis.current_position} " +
                $"{axis.units} " +
                $"(min: {axis.min_position}, " +
                $"max: {axis.max_position})"
            );
        }
    }
}

using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public enum NetworkRequestState
{
    Idle,
    Loading,
    Success,
    Error
}

[Serializable]
public class WorkshopTelemetryResponse
{
    public string stationName;
    public int co2Ppm;
    public float voltageV;
    public float temperatureC;
    public int loadPercent;
    public string status;
    public string timestamp;
}

[Serializable]
public class WizardTelemetryReport
{
    public string sessionId;
    public float durationSeconds;
    public int errorCount;
    public int powerPercent;
    public bool safetyEnabled;
    public bool autoCalibration;
    public string completedAtUtc;
}

[Serializable]
public class ReportSubmitResponse
{
    public string reportId;
    public string verdict;
    public string message;
}

public class WorkshopApiClient : MonoBehaviour
{
    [SerializeField] private string baseUrl = "http://127.0.0.1:8080";
    [SerializeField] private string telemetryEndpoint = "/api/workshop/telemetry";
    [SerializeField] private string reportEndpoint = "/api/workshop/reports";
    [SerializeField] private int requestTimeoutSeconds = 5;

    public event Action<NetworkRequestState, string> WhenStatusChanged;

    public NetworkRequestState CurrentState { get; private set; } = NetworkRequestState.Idle;
    public string LastStatusMessage { get; private set; } = "Очікування запиту";

    public void RequestTelemetry(Action<WorkshopTelemetryResponse> onSuccess, Action<string> onError = null)
    {
        StartCoroutine(GetTelemetryCoroutine(onSuccess, onError));
    }

    public void SendWizardReport(WizardTelemetryReport report, Action<ReportSubmitResponse> onSuccess, Action<string> onError = null)
    {
        StartCoroutine(PostReportCoroutine(report, onSuccess, onError));
    }

    private IEnumerator GetTelemetryCoroutine(Action<WorkshopTelemetryResponse> onSuccess, Action<string> onError)
    {
        string url = BuildUrl(telemetryEndpoint);
        NotifyStatus(NetworkRequestState.Loading, "Завантаження телеметрії (GET)...");

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = requestTimeoutSeconds;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                string err = FormatError(request);
                NotifyStatus(NetworkRequestState.Error, err);
                onError?.Invoke(err);
                yield break;
            }

            try
            {
                string json = request.downloadHandler.text;
                WorkshopTelemetryResponse data = JsonUtility.FromJson<WorkshopTelemetryResponse>(json);
                NotifyStatus(NetworkRequestState.Success, $"Дані отримано (HTTP {request.responseCode})");
                onSuccess?.Invoke(data);
            }
            catch (Exception ex)
            {
                string err = $"Помилка JSON: {ex.Message}";
                NotifyStatus(NetworkRequestState.Error, err);
                onError?.Invoke(err);
            }
        }
    }

    private IEnumerator PostReportCoroutine(WizardTelemetryReport report, Action<ReportSubmitResponse> onSuccess, Action<string> onError)
    {
        string url = BuildUrl(reportEndpoint);
        string jsonPayload = JsonUtility.ToJson(report);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);

        NotifyStatus(NetworkRequestState.Loading, "Надсилання звіту (POST)...");

        using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = requestTimeoutSeconds;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                string err = FormatError(request);
                NotifyStatus(NetworkRequestState.Error, err);
                onError?.Invoke(err);
                yield break;
            }

            try
            {
                string responseJson = request.downloadHandler.text;
                ReportSubmitResponse response = JsonUtility.FromJson<ReportSubmitResponse>(responseJson);
                string idLabel = response != null && !string.IsNullOrEmpty(response.reportId)
                    ? response.reportId
                    : $"HTTP {request.responseCode}";
                NotifyStatus(NetworkRequestState.Success, $"Звіт збережено ({idLabel})");
                onSuccess?.Invoke(response);
            }
            catch (Exception ex)
            {
                string err = $"Помилка відповіді: {ex.Message}";
                NotifyStatus(NetworkRequestState.Error, err);
                onError?.Invoke(err);
            }
        }
    }

    private string BuildUrl(string endpoint)
    {
        return baseUrl.TrimEnd('/') + "/" + endpoint.TrimStart('/');
    }

    private string FormatError(UnityWebRequest request)
    {
        if (request.result == UnityWebRequest.Result.ConnectionError)
        {
            return "Помилка з'єднання із сервером";
        }

        return $"Помилка HTTP {request.responseCode}: {request.error}";
    }

    private void NotifyStatus(NetworkRequestState state, string message)
    {
        CurrentState = state;
        LastStatusMessage = message;
        WhenStatusChanged?.Invoke(state, message);
    }
}

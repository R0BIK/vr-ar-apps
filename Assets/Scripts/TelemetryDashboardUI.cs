using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TelemetryDashboardUI : MonoBehaviour
{
    [SerializeField] private WorkshopApiClient apiClient;
    [SerializeField] private StepWizard stepWizard;
    [SerializeField] private TextMeshProUGUI telemetryDataText;
    [SerializeField] private TextMeshProUGUI reportStatusText;
    [SerializeField] private TextMeshProUGUI networkStatusText;
    [SerializeField] private Image statusBadgeImage;
    [SerializeField] private Button refreshButton;
    [SerializeField] private Button resendReportButton;
    [SerializeField] private bool fetchOnStart = true;
    [SerializeField] private bool autoRefresh;
    [SerializeField] private float autoRefreshInterval = 10f;

    private bool _hasApiClient;
    private bool _hasWizard;
    private bool _hasTelemetryText;
    private bool _hasReportText;
    private bool _hasStatusText;
    private bool _hasStatusBadge;
    private bool _hasRefreshButton;
    private bool _hasResendButton;
    private float _autoRefreshTimer;

    private static readonly Color IdleColor = new Color(0.32f, 0.36f, 0.42f, 1f);
    private static readonly Color LoadingColor = new Color(0.88f, 0.65f, 0.12f, 1f);
    private static readonly Color SuccessColor = new Color(0.14f, 0.72f, 0.36f, 1f);
    private static readonly Color ErrorColor = new Color(0.82f, 0.20f, 0.22f, 1f);

    private void Awake()
    {
        if (apiClient == null)
        {
            apiClient = GetComponent<WorkshopApiClient>() ?? FindFirstObjectByType<WorkshopApiClient>();
        }

        if (stepWizard == null)
        {
            stepWizard = FindFirstObjectByType<StepWizard>();
        }

        _hasApiClient = apiClient != null;
        _hasWizard = stepWizard != null;
        _hasTelemetryText = telemetryDataText != null;
        _hasReportText = reportStatusText != null;
        _hasStatusText = networkStatusText != null;
        _hasStatusBadge = statusBadgeImage != null;
        _hasRefreshButton = refreshButton != null;
        _hasResendButton = resendReportButton != null;
    }

    private void OnEnable()
    {
        if (_hasApiClient)
        {
            apiClient.WhenStatusChanged += HandleNetworkStatusChanged;
            HandleNetworkStatusChanged(apiClient.CurrentState, apiClient.LastStatusMessage);
        }

        if (_hasRefreshButton)
        {
            refreshButton.onClick.AddListener(RefreshTelemetry);
        }

        if (_hasResendButton)
        {
            resendReportButton.onClick.AddListener(ResendLastWizardReport);
        }
    }

    private void OnDisable()
    {
        if (_hasApiClient)
        {
            apiClient.WhenStatusChanged -= HandleNetworkStatusChanged;
        }

        if (_hasRefreshButton)
        {
            refreshButton.onClick.RemoveListener(RefreshTelemetry);
        }

        if (_hasResendButton)
        {
            resendReportButton.onClick.RemoveListener(ResendLastWizardReport);
        }
    }

    private void Start()
    {
        if (fetchOnStart)
        {
            RefreshTelemetry();
        }
    }

    private void Update()
    {
        if (!autoRefresh || !_hasApiClient)
        {
            return;
        }

        _autoRefreshTimer += Time.deltaTime;
        if (_autoRefreshTimer >= autoRefreshInterval)
        {
            _autoRefreshTimer = 0f;
            RefreshTelemetry();
        }
    }

    public void RefreshTelemetry()
    {
        if (!_hasApiClient)
        {
            return;
        }

        apiClient.RequestTelemetry(OnTelemetryReceived, OnTelemetryError);
    }

    public void ResendLastWizardReport()
    {
        if (_hasWizard)
        {
            stepWizard.ResendLastReport();
        }
    }

    public void UpdateLastReportSummary(WizardTelemetryReport report, ReportSubmitResponse response, string errorMessage)
    {
        if (!_hasReportText)
        {
            return;
        }

        if (report == null)
        {
            reportStatusText.text = "<b>ЗВІТ ВІЗАРДУ (POST)</b>\n\nПройдіть покроковий візард на планшеті, щоб надіслати телеметрію.";
            return;
        }

        string safetyText = report.safetyEnabled ? "УВІМК" : "ВИМК";
        string serverLine;

        if (!string.IsNullOrEmpty(errorMessage))
        {
            serverLine = $"<color=#ff6b6b>Помилка: {errorMessage}</color>";
        }
        else if (response != null)
        {
            string verdictColor = response.verdict == "ACCEPTED" ? "#4ade80" : "#facc15";
            serverLine = $"<color={verdictColor}>Прийнято: {response.reportId} ({response.verdict})</color>";
        }
        else
        {
            serverLine = "<color=#facc15>Надсилання на сервер...</color>";
        }

        reportStatusText.text =
            $"<b>ЗВІТ ВІЗАРДУ (POST)</b>\n\n" +
            $"ID сесії: <b>{report.sessionId}</b>\n" +
            $"Час проходження: <b>{report.durationSeconds:F1} с</b>\n" +
            $"Кількість помилок: <b>{report.errorCount}</b>\n" +
            $"Потужність: <b>{report.powerPercent}%</b> | Безпека: <b>{safetyText}</b>\n\n" +
            $"{serverLine}";
    }

    private void OnTelemetryReceived(WorkshopTelemetryResponse data)
    {
        if (!_hasTelemetryText || data == null)
        {
            return;
        }

        string statusColor = data.status == "NORMAL" ? "#4ade80" : "#facc15";
        telemetryDataText.text =
            $"<b>ДАТЧИКИ ЦЕХУ (GET)</b>\n\n" +
            $"Станція: <b>{data.stationName}</b>\n" +
            $"Рівень CO2: <b>{data.co2Ppm} ppm</b>\n" +
            $"Напруга мережі: <b>{data.voltageV:F1} V</b>\n" +
            $"Температура: <b>{data.temperatureC:F1} °C</b>\n" +
            $"Навантаження: <b>{data.loadPercent}%</b>\n" +
            $"Статус: <color={statusColor}><b>{data.status}</b></color> ({data.timestamp})";
    }

    private void OnTelemetryError(string errorMessage)
    {
        if (!_hasTelemetryText)
        {
            return;
        }

        telemetryDataText.text =
            $"<b>ДАТЧИКИ ЦЕХУ (GET)</b>\n\n" +
            $"<color=#ff6b6b>Не вдалося отримати дані із сервера.</color>\n" +
            $"{errorMessage}\n\n" +
            $"Запустіть Server/mock_server.py та натисніть «Оновити».";
    }

    private void HandleNetworkStatusChanged(NetworkRequestState state, string message)
    {
        if (_hasStatusText)
        {
            networkStatusText.text = message;
        }

        if (_hasStatusBadge)
        {
            switch (state)
            {
                case NetworkRequestState.Loading:
                    statusBadgeImage.color = LoadingColor;
                    break;
                case NetworkRequestState.Success:
                    statusBadgeImage.color = SuccessColor;
                    break;
                case NetworkRequestState.Error:
                    statusBadgeImage.color = ErrorColor;
                    break;
                default:
                    statusBadgeImage.color = IdleColor;
                    break;
            }
        }
    }
}

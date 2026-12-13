using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class StepWizard : MonoBehaviour
{
    [Header("Головна панель планшета")]
    [SerializeField] private GameObject tabletRoot;

    [Header("Екрани візарда (Кроки)")]
    [SerializeField] private GameObject step1InstructionPanel;
    [SerializeField] private GameObject step2FormPanel;
    [SerializeField] private GameObject step3ResultPanel;

    [Header("Елементи форми (Крок 2)")]
    [SerializeField] private Slider powerSlider;
    [SerializeField] private TextMeshProUGUI powerValueText;
    [SerializeField] private Toggle safetyToggle;
    [SerializeField] private Toggle autoCalibrationToggle;

    [Header("Текст результату (Крок 3)")]
    [SerializeField] private TextMeshProUGUI summaryResultText;

    [Header("Телеметрія (REST API)")]
    [SerializeField] private WorkshopApiClient apiClient;
    [SerializeField] private TelemetryDashboardUI dashboardUI;

    private bool _hasTablet;
    private bool _hasStep1;
    private bool _hasStep2;
    private bool _hasStep3;
    private bool _hasSlider;
    private bool _hasPowerText;
    private bool _hasSafetyToggle;
    private bool _hasAutoToggle;
    private bool _hasSummaryText;
    private bool _hasApiClient;
    private bool _hasDashboardUI;

    private float _savedPower = 50f;
    private bool _savedSafety = true;
    private bool _savedAutoCalibration = false;

    private int _currentStep = 1;
    private string _sessionId;
    private float _wizardStartTime;
    private int _errorCount;
    private string _baseSummaryText;
    private WizardTelemetryReport _lastReport;

    private Canvas _canvas;
    private bool _hasCanvas;

    private void Awake()
    {
        _canvas = GetComponent<Canvas>();
        _hasCanvas = _canvas != null;
        _hasTablet = tabletRoot != null;
        _hasStep1 = step1InstructionPanel != null;
        _hasStep2 = step2FormPanel != null;
        _hasStep3 = step3ResultPanel != null;
        _hasSlider = powerSlider != null;
        _hasPowerText = powerValueText != null;
        _hasSafetyToggle = safetyToggle != null;
        _hasAutoToggle = autoCalibrationToggle != null;
        _hasSummaryText = summaryResultText != null;

        if (apiClient == null)
        {
            apiClient = FindFirstObjectByType<WorkshopApiClient>();
        }

        if (dashboardUI == null)
        {
            dashboardUI = FindFirstObjectByType<TelemetryDashboardUI>();
        }

        _hasApiClient = apiClient != null;
        _hasDashboardUI = dashboardUI != null;
    }

    private void Start()
    {
        if (_hasSlider)
        {
            powerSlider.minValue = 0f;
            powerSlider.maxValue = 100f;
            powerSlider.value = _savedPower;
            powerSlider.onValueChanged.AddListener(OnPowerSliderChanged);
            UpdatePowerText(_savedPower);
        }

        if (_hasSafetyToggle) safetyToggle.isOn = _savedSafety;
        if (_hasAutoToggle) autoCalibrationToggle.isOn = _savedAutoCalibration;

        GoToStep(1);
    }

    private void Update()
    {
        bool toggleRequested = false;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
        {
            toggleRequested = true;
        }

        if (OVRInput.GetDown(OVRInput.Button.Start) || OVRInput.GetDown(OVRInput.Button.Four))
        {
            toggleRequested = true;
        }

        if (toggleRequested)
        {
            ToggleTablet();
        }
    }

    public void ToggleTablet()
    {
        if (_hasCanvas)
        {
            _canvas.enabled = !_canvas.enabled;
        }
    }

    public void GoToStep(int step)
    {
        _currentStep = Mathf.Clamp(step, 1, 3);

        if (_hasStep1) step1InstructionPanel.SetActive(_currentStep == 1);
        if (_hasStep2) step2FormPanel.SetActive(_currentStep == 2);
        if (_hasStep3) step3ResultPanel.SetActive(_currentStep == 3);

        if (_currentStep == 1)
        {
            StartNewSession();
        }
        else if (_currentStep == 3)
        {
            GenerateSummary();
        }
    }

    public void NextStep() => GoToStep(_currentStep + 1);
    public void PrevStep() => GoToStep(_currentStep - 1);

    private void OnPowerSliderChanged(float value)
    {
        UpdatePowerText(value);
    }

    private void UpdatePowerText(float value)
    {
        if (_hasPowerText)
        {
            powerValueText.text = $"{Mathf.RoundToInt(value)} %";
        }
    }

    public void SaveFormValues()
    {
        if (_hasSlider) _savedPower = powerSlider.value;
        if (_hasSafetyToggle) _savedSafety = safetyToggle.isOn;
        if (_hasAutoToggle) _savedAutoCalibration = autoCalibrationToggle.isOn;

        if (!_savedSafety)
        {
            _errorCount++;
        }

        if (_savedPower < 10f || _savedPower > 90f)
        {
            _errorCount++;
        }

        Debug.Log($"[StepWizard] Збережено: Потужність={_savedPower}%, Безпека={_savedSafety}, Автокалібрування={_savedAutoCalibration}, Помилки={_errorCount}");
        NextStep();
    }

    public void ResetFormValues()
    {
        _errorCount++;
        _savedPower = 50f;
        _savedSafety = true;
        _savedAutoCalibration = false;

        if (_hasSlider) powerSlider.value = _savedPower;
        if (_hasSafetyToggle) safetyToggle.isOn = _savedSafety;
        if (_hasAutoToggle) autoCalibrationToggle.isOn = _savedAutoCalibration;

        UpdatePowerText(_savedPower);
        Debug.Log("[StepWizard] Значення скинуто.");
    }

    public void ResendLastReport()
    {
        if (_lastReport == null)
        {
            BuildReport();
        }

        SendCurrentReport();
    }

    private void StartNewSession()
    {
        _sessionId = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        _wizardStartTime = Time.realtimeSinceStartup;
        _errorCount = 0;
    }

    private void BuildReport()
    {
        if (string.IsNullOrEmpty(_sessionId))
        {
            StartNewSession();
        }

        float elapsed = Mathf.Max(0.1f, Time.realtimeSinceStartup - _wizardStartTime);
        _lastReport = new WizardTelemetryReport
        {
            sessionId = _sessionId,
            durationSeconds = Mathf.Round(elapsed * 10f) / 10f,
            errorCount = _errorCount,
            powerPercent = Mathf.RoundToInt(_savedPower),
            safetyEnabled = _savedSafety,
            autoCalibration = _savedAutoCalibration,
            completedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
        };
    }

    private void GenerateSummary()
    {
        BuildReport();

        string safetyStr = _savedSafety ? "<color=green>УВІМКНЕНО</color>" : "<color=red>ВИМКНЕНО</color>";
        string autoStr = _savedAutoCalibration ? "<color=green>АКТИВНА</color>" : "<color=yellow>РУЧНА</color>";

        _baseSummaryText =
            $"<b>ПІДСУМОК НАЛАШТУВАННЯ:</b>\n" +
            $"• ID сесії: <b>{_lastReport.sessionId}</b> | Час: <b>{_lastReport.durationSeconds:F1} с</b> | Помилок: <b>{_lastReport.errorCount}</b>\n" +
            $"• Рівень потужності: <b>{_lastReport.powerPercent}%</b>\n" +
            $"• Контур безпеки: {safetyStr} | Автокалібр.: {autoStr}\n";

        SendCurrentReport();
    }

    private void SendCurrentReport()
    {
        if (_hasSummaryText && !string.IsNullOrEmpty(_baseSummaryText))
        {
            summaryResultText.text = _baseSummaryText + "\n<color=#facc15>Сервер: Надсилання звіту (POST)...</color>";
        }

        if (_hasDashboardUI)
        {
            dashboardUI.UpdateLastReportSummary(_lastReport, null, null);
        }

        if (!_hasApiClient)
        {
            if (_hasSummaryText && !string.IsNullOrEmpty(_baseSummaryText))
            {
                summaryResultText.text = _baseSummaryText + "\n<color=#ff6b6b>Сервер: WorkshopApiClient не знайдено</color>";
            }
            return;
        }

        apiClient.SendWizardReport(_lastReport, OnReportSentSuccess, OnReportSentError);
    }

    private void OnReportSentSuccess(ReportSubmitResponse response)
    {
        string reportId = response != null ? response.reportId : "OK";
        string verdict = response != null ? response.verdict : "ACCEPTED";

        if (_hasSummaryText && !string.IsNullOrEmpty(_baseSummaryText))
        {
            summaryResultText.text = _baseSummaryText + $"\n<color=#00ffc8>Сервер: Звіт збережено ({reportId} | {verdict})</color>";
        }

        if (_hasDashboardUI)
        {
            dashboardUI.UpdateLastReportSummary(_lastReport, response, null);
        }
    }

    private void OnReportSentError(string errorMessage)
    {
        if (_hasSummaryText && !string.IsNullOrEmpty(_baseSummaryText))
        {
            summaryResultText.text = _baseSummaryText + $"\n<color=#ff6b6b>Сервер: {errorMessage}</color>";
        }

        if (_hasDashboardUI)
        {
            dashboardUI.UpdateLastReportSummary(_lastReport, null, errorMessage);
        }
    }
}
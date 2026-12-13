using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Oculus.Interaction;

[InitializeOnLoad]
public static class Lab5SceneBuilder
{
    private const string RayCanvasPrefabGuid = "8369d93f7b6b99742bbea0649a41b7b1";
    private const string PokeCanvasPrefabGuid = "4db41829582c7d24f80ee9603868dd67";

    static Lab5SceneBuilder()
    {
        EditorApplication.delayCall += TryAutoCreateOnce;
    }

    private static void TryAutoCreateOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (SceneManager.GetActiveScene().name != "SampleScene")
        {
            return;
        }

        if (GameObject.Find("Lab5_TelemetryDashboard") != null)
        {
            return;
        }

        BuildTelemetryDashboard();
    }

    [MenuItem("Tools/Lab 5/Create REST Telemetry Dashboard")]
    public static void BuildTelemetryDashboard()
    {
        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;

        GameObject existing = GameObject.Find("Lab5_TelemetryDashboard");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        GameObject root = new GameObject("Lab5_TelemetryDashboard");
        Undo.RegisterCreatedObjectUndo(root, "Create Lab5 Telemetry Dashboard");

        root.transform.position = new Vector3(-0.98f, 1.52f, 2.05f);
        root.transform.rotation = Quaternion.Euler(0f, -22f, 0f);
        root.transform.localScale = Vector3.one * 0.0012f;

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        root.AddComponent<CanvasScaler>();
        root.AddComponent<GraphicRaycaster>();

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(920f, 600f);

        CreatePanel(root.transform, "Background",
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
            new Color(0.08f, 0.10f, 0.14f, 0.95f));

        GameObject header = CreatePanel(root.transform, "Header",
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -92f), new Vector2(-20f, -18f),
            new Color(0.13f, 0.17f, 0.24f, 1f));

        CreateText(header.transform, "Title",
            new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(20f, 8f), new Vector2(-10f, -8f),
            "<b>ТЕЛЕМЕТРІЯ ЦЕХУ (REST API)</b>", 28f, TextAlignmentOptions.MidlineLeft, Color.white);

        GameObject statusBadge = CreatePanel(header.transform, "StatusBadge",
            new Vector2(0.56f, 0.14f), new Vector2(0.98f, 0.86f), Vector2.zero, Vector2.zero,
            new Color(0.32f, 0.36f, 0.42f, 1f));

        TextMeshProUGUI networkStatusText = CreateText(statusBadge.transform, "NetworkStatusText",
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 4f), new Vector2(-12f, -4f),
            "Очікування запиту", 20f, TextAlignmentOptions.Center, Color.white);

        GameObject leftCard = CreatePanel(root.transform, "TelemetryCard",
            new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(20f, 110f), new Vector2(-10f, -110f),
            new Color(0.12f, 0.15f, 0.20f, 0.98f));

        TextMeshProUGUI telemetryDataText = CreateText(leftCard.transform, "TelemetryDataText",
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(22f, 18f), new Vector2(-22f, -18f),
            "<b>ДАТЧИКИ ЦЕХУ (GET)</b>\n\nЗавантаження даних...", 23f, TextAlignmentOptions.TopLeft, Color.white);

        GameObject rightCard = CreatePanel(root.transform, "ReportCard",
            new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(10f, 110f), new Vector2(-20f, -110f),
            new Color(0.12f, 0.15f, 0.20f, 0.98f));

        TextMeshProUGUI reportStatusText = CreateText(rightCard.transform, "ReportStatusText",
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(22f, 18f), new Vector2(-22f, -18f),
            "<b>ЗВІТ ВІЗАРДУ (POST)</b>\n\nПройдіть покроковий візард на планшеті, щоб надіслати телеметрію.", 23f, TextAlignmentOptions.TopLeft, Color.white);

        Button refreshBtn = CreateButton(root.transform, "RefreshButton",
            new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(20f, 22f), new Vector2(-10f, 90f),
            "ОНОВИТИ ДАНІ (GET)", new Color(0.16f, 0.50f, 0.85f, 1f));

        Button resendBtn = CreateButton(root.transform, "ResendReportButton",
            new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(10f, 22f), new Vector2(-20f, 90f),
            "НАДІСЛАТИ ЗВІТ (POST)", new Color(0.16f, 0.64f, 0.44f, 1f));

        AttachCanvasInteraction(root.transform, canvas, RayCanvasPrefabGuid, "ISDK_RayCanvasInteraction");
        AttachCanvasInteraction(root.transform, canvas, PokeCanvasPrefabGuid, "ISDK_PokeCanvasInteraction");

        WorkshopApiClient apiClient = root.AddComponent<WorkshopApiClient>();
        TelemetryDashboardUI dashboardUI = root.AddComponent<TelemetryDashboardUI>();

        StepWizard wizard = Object.FindFirstObjectByType<StepWizard>();

        SerializedObject dashSo = new SerializedObject(dashboardUI);
        dashSo.FindProperty("apiClient").objectReferenceValue = apiClient;
        dashSo.FindProperty("stepWizard").objectReferenceValue = wizard;
        dashSo.FindProperty("telemetryDataText").objectReferenceValue = telemetryDataText;
        dashSo.FindProperty("reportStatusText").objectReferenceValue = reportStatusText;
        dashSo.FindProperty("networkStatusText").objectReferenceValue = networkStatusText;
        dashSo.FindProperty("statusBadgeImage").objectReferenceValue = statusBadge.GetComponent<Image>();
        dashSo.FindProperty("refreshButton").objectReferenceValue = refreshBtn;
        dashSo.FindProperty("resendReportButton").objectReferenceValue = resendBtn;
        dashSo.ApplyModifiedPropertiesWithoutUndo();

        if (wizard != null)
        {
            SerializedObject wizSo = new SerializedObject(wizard);
            wizSo.FindProperty("apiClient").objectReferenceValue = apiClient;
            wizSo.FindProperty("dashboardUI").objectReferenceValue = dashboardUI;
            wizSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(wizard);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root;
    }

    private static void AttachCanvasInteraction(Transform canvasRoot, Canvas canvas, string prefabGuid, string name)
    {
        string path = AssetDatabase.GUIDToAssetPath(prefabGuid);
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            return;
        }

        GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvasRoot);
        obj.name = name;

        RectTransform rt = obj.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localPosition = Vector3.zero;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
        }

        PointableCanvas pointable = obj.GetComponent<PointableCanvas>();
        if (pointable != null)
        {
            pointable.InjectCanvas(canvas);
            EditorUtility.SetDirty(pointable);
        }
    }

    private static GameObject CreatePanel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.color = color;
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return obj;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
        string content, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        RectTransform rt = tmp.rectTransform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return tmp;
    }

    private static Button CreateButton(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
        string label, Color bgColor)
    {
        GameObject obj = CreatePanel(parent, name, anchorMin, anchorMax, offsetMin, offsetMax, bgColor);
        Button btn = obj.AddComponent<Button>();
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.88f, 0.94f, 1f, 1f);
        colors.pressedColor = new Color(0.70f, 0.80f, 0.90f, 1f);
        btn.colors = colors;

        CreateText(obj.transform, "Label",
            Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f),
            $"<b>{label}</b>", 24f, TextAlignmentOptions.Center, Color.white);

        return btn;
    }
}

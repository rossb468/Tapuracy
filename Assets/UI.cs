using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Timers;
using System.Threading.Tasks;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections;

public class UI : MonoBehaviour
{
    public TMP_Text ScoreLabel;
    public TMP_Text MissLabel;
    public TMP_Text TimerLabel;
    public Button startButton;
    [SerializeField]
    private float activeDuration = 20f;
    private float elapsedTime;
    private Timer timer;
    private bool timerRunning = false;
    private GameObject dimOverlay;
    private TextMeshProUGUI instructionText;
    private GameObject summaryPanel;
    private TextMeshProUGUI scoreSummaryText;
    private TextMeshProUGUI missesSummaryText;
    private TextMeshProUGUI avgSummaryText;
    private TextMeshProUGUI accSummaryText;
    private HelloWord hello;
    private GameObject shapeInputContainer;  // Container for shape size input
    private TMP_InputField shapeInputField;   // Input field for shape size
    // styling defaults for a more "gamey" look
    private readonly Color buttonColor = new Color(1f, 0.45f, 0f);
    private readonly Color buttonHighlight = new Color(1f, 0.6f, 0.2f);
    private readonly Color scoreColor = new Color(1f, 0.85f, 0f);
    private readonly Color timerColor = new Color(0.4f, 0.9f, 1f);

    private Canvas canvas;
    void Start()
    {
        ScoreLabel.text = "Score: 0";
        // enforce 20s runtime duration (overrides any serialized Inspector value)
        activeDuration = 20f;
        // initial timer display
        if (TimerLabel != null)
            TimerLabel.text = "00:00.000";

        // Style score and timer labels to feel more game-like
        if (ScoreLabel != null)
        {
            ScoreLabel.fontSize = 36;
            ScoreLabel.color = scoreColor;
            if (ScoreLabel.gameObject.GetComponent<UnityEngine.UI.Outline>() == null)
                ScoreLabel.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;
            if (ScoreLabel.gameObject.GetComponent<UnityEngine.UI.Shadow>() == null)
                ScoreLabel.gameObject.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0f,0f,0f,0.6f);
        }

        if (TimerLabel != null)
        {
            TimerLabel.fontSize = 32;
            TimerLabel.color = timerColor;
            if (TimerLabel.gameObject.GetComponent<UnityEngine.UI.Outline>() == null)
                TimerLabel.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;
            if (TimerLabel.gameObject.GetComponent<UnityEngine.UI.Shadow>() == null)
                TimerLabel.gameObject.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0f,0f,0f,0.6f);
        }

        // Create MissLabel to the right of ScoreLabel if missing
        if (MissLabel == null && ScoreLabel != null)
        {
            var scoreRect = ScoreLabel.GetComponent<RectTransform>();
            var missGO = new GameObject("MissLabel");
            missGO.transform.SetParent(scoreRect.parent, false);
            var missRect = missGO.AddComponent<RectTransform>();
            missRect.anchorMin = scoreRect.anchorMin;
            missRect.anchorMax = scoreRect.anchorMax;
            missRect.pivot = scoreRect.pivot;
            // position to the right of ScoreLabel
            var xOffset = scoreRect.sizeDelta.x + 24f;
            missRect.anchoredPosition = scoreRect.anchoredPosition + new Vector2(xOffset, 0f);
            missRect.sizeDelta = scoreRect.sizeDelta;

            var missTmp = missGO.AddComponent<TextMeshProUGUI>();
            missTmp.text = "Miss: 0";
            missTmp.alignment = ScoreLabel.alignment;
            missTmp.fontSize = ScoreLabel.fontSize;
            missTmp.color = ScoreLabel.color;
            if (missGO.GetComponent<UnityEngine.UI.Outline>() == null)
                missGO.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;
            if (missGO.GetComponent<UnityEngine.UI.Shadow>() == null)
                missGO.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0f,0f,0f,0.6f);

            MissLabel = missTmp;
        }

        if (startButton == null)
        {
            CreateStartButton();
        }

        // find HelloWord instance for registering misses and stats
        hello = Object.FindFirstObjectByType<HelloWord>();
    }

    // Component that updates input background when the TMP_InputField receives/drops focus
    private class InputFocusHandler : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerClickHandler
    {
        public Image targetImage;
        public Color normalColor = Color.white;
        public Color focusColor = new Color(0.9f, 0.95f, 1f, 1f);

        public void OnSelect(BaseEventData eventData)
        {
            if (targetImage != null) targetImage.color = focusColor;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (targetImage != null) targetImage.color = normalColor;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // when clicked, ensure the TMP_InputField becomes active so caret appears
            var input = GetComponent<TMP_InputField>();
            if (input != null)
            {
                input.ActivateInputField();
                // also set selection to ensure OnSelect is called
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
        }
    }

    void Update()
    {
        if (timerRunning)
        {
            elapsedTime += Time.deltaTime;
            // format as MM:SS.milliseconds (updates each frame)
            TimerLabel.text = $"{(int)(elapsedTime / 60):00}:{(int)(elapsedTime % 60):00}.{(int)((elapsedTime * 1000) % 1000):000}";

            // detect clicks on empty space and register a miss
            bool clicked = false;
            Vector2 screenPos = Vector2.zero;
            if (Mouse.current != null)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    clicked = true;
                    var v = Mouse.current.position.ReadValue();
                    screenPos = new Vector2(v.x, v.y);
                }
            }
            else if (Input.GetMouseButtonDown(0))
            {
                clicked = true;
                screenPos = Input.mousePosition;
            }

            if (clicked)
            {
                var mouseWorld = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
                var mouse2D = new Vector2(mouseWorld.x, mouseWorld.y);
                var hit = Physics2D.Raycast(mouse2D, Vector2.zero);
                if (hit.collider == null)
                {
                    if (hello == null) hello = Object.FindFirstObjectByType<HelloWord>();
                    if (hello != null) hello.RegisterMiss();
                }
            }
        }
    }

    private Task HandleTimer()
    {
        // Debug.Log("Timer expired");
        // timer.Stop();

        // startButton.interactable = true;
        // startButton.GetComponent<Image>().enabled = true;
        // startButton.GetComponentInChildren<TMPro.TMP_Text>().enabled = true;

        return null;
    }

    IEnumerator ReenableStartButtonAfterSeconds(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (startButton != null)
        {
            startButton.gameObject.SetActive(true);
            // stop the timer and disable shapes when the button returns
            timerRunning = false;
            elapsedTime = 0f;
            TimerLabel.text = $"00:00.000";
            EnableAllShapes(false);
            // re-enable dim overlay and instruction when session ends
            if (dimOverlay != null) dimOverlay.SetActive(true);
            if (instructionText != null) instructionText.gameObject.SetActive(true);
            
            // show summary with stats
                        // re-enable shape size input
                        if (shapeInputContainer != null) shapeInputContainer.SetActive(true);
            if (hello == null) hello = Object.FindFirstObjectByType<HelloWord>();
            if (hello != null)
            {
                var score = hello.GetScore();
                var misses = hello.GetMissCount();
                var avg = hello.GetAverageSuccessInterval();
                var acc = hello.GetAccuracyPercent();
                
                if (scoreSummaryText != null) scoreSummaryText.text = $"Score: {score}";
                if (missesSummaryText != null) missesSummaryText.text = $"Misses: {misses}";
                if (avgSummaryText != null) avgSummaryText.text = $"Average time to click: {avg:F3}s";
                if (accSummaryText != null) accSummaryText.text = $"Accuracy: {acc:F1}%\nShape size: {hello.GetShapeSizeInches():F2}\" x {hello.GetShapeSizeInches():F2}\"";
                if (summaryPanel != null) summaryPanel.SetActive(true);
            }
        }
    }

    public void OnButtonPressed()
    {
        Debug.Log("Button clicked!");
        OnStartButtonPressed();
    }

    private void OnStartButtonPressed()
    {
        if (startButton != null)
        {
            // start the session: hide the button, start timer, enable shapes
            startButton.gameObject.SetActive(false);
            // hide dim overlay and instruction so scene is bright
                        // hide shape size input during gameplay
                        if (shapeInputContainer != null) shapeInputContainer.SetActive(false);
            if (dimOverlay != null) dimOverlay.SetActive(false);
            if (instructionText != null) instructionText.gameObject.SetActive(false);
            // hide summary panel if visible
            if (summaryPanel != null) summaryPanel.SetActive(false);
            // reset counters in HelloWord
            if (hello == null) hello = Object.FindFirstObjectByType<HelloWord>();
            if (hello != null) hello.ResetCounts();
            elapsedTime = 0f;
            timerRunning = true;
            TimerLabel.text = $"00:00.000";
            EnableAllShapes(true);
            StartCoroutine(ReenableStartButtonAfterSeconds(activeDuration));
        }
    }

    private void EnableAllShapes(bool enable)
    {
        var shapes = Object.FindObjectsByType<ClickableShape>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var s in shapes)
        {
            s.enabled = enable;
        }
    }

    private void CreateStartButton()
    {
        // Ensure there's a Canvas
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            var canvasGO = new GameObject("Canvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
        }

        // Ensure there's an EventSystem
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // Create dim overlay (covers everything but won't block clicks)
        dimOverlay = new GameObject("DimOverlay");
        dimOverlay.transform.SetParent(canvas.transform, false);
        var overlayRect = dimOverlay.AddComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        var overlayImage = dimOverlay.AddComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.65f);
        // don't block raycasts so the button remains clickable through the overlay
        overlayImage.raycastTarget = false;

        // Create Button (Start)
        var buttonGO = new GameObject("StartButton");
        buttonGO.transform.SetParent(canvas.transform, false);

        var rect = buttonGO.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(300f, 110f);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;

        var image = buttonGO.AddComponent<Image>();
        image.color = buttonColor;
        if (buttonGO.GetComponent<UnityEngine.UI.Outline>() == null)
            buttonGO.AddComponent<UnityEngine.UI.Outline>().effectColor = new Color(0f,0f,0f,0.6f);

        var button = buttonGO.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = buttonColor;
        colors.highlightedColor = buttonHighlight;
        colors.pressedColor = new Color(0.85f, 0.35f, 0f);
        colors.selectedColor = buttonHighlight;
        button.colors = colors;

        // Text (TextMeshPro) for button
        var textGO = new GameObject("Text");
        textGO.transform.SetParent(buttonGO.transform, false);
        var textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text = "Go!";
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 48;
        tmp.color = Color.white;
        tmp.fontStyle = FontStyles.Bold;
        if (textGO.GetComponent<UnityEngine.UI.Outline>() == null)
            textGO.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;
        if (textGO.GetComponent<UnityEngine.UI.Shadow>() == null)
            textGO.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0f,0f,0f,0.6f);

        // Hook up
        startButton = button;
        startButton.onClick.AddListener(OnStartButtonPressed);
        startButton.gameObject.SetActive(true);

        // Instruction text above the button
        var instrGO = new GameObject("InstructionText");
        instrGO.transform.SetParent(canvas.transform, false);
        var instrRect = instrGO.AddComponent<RectTransform>();
        instrRect.sizeDelta = new Vector2(600f, 60f);
        instrRect.anchorMin = new Vector2(0.5f, 0.5f);
        instrRect.anchorMax = new Vector2(0.5f, 0.5f);
        instrRect.anchoredPosition = new Vector2(0f, 160f);
        instructionText = instrGO.AddComponent<TextMeshProUGUI>();
        instructionText.text = "Click the red square as many times as you can in 20 seconds!";
        instructionText.alignment = TextAlignmentOptions.Center;
        instructionText.fontSize = 32;
        instructionText.color = Color.white;
        instructionText.fontStyle = FontStyles.Bold;
        if (instructionText.gameObject.GetComponent<UnityEngine.UI.Outline>() == null)
            instructionText.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;
        if (instructionText.gameObject.GetComponent<UnityEngine.UI.Shadow>() == null)
            instructionText.gameObject.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0f,0f,0f,0.6f);
        // Create shape size input container (bigger for readability)
        shapeInputContainer = new GameObject("ShapeInputContainer");
        shapeInputContainer.transform.SetParent(canvas.transform, false);
        var inputContainerRect = shapeInputContainer.AddComponent<RectTransform>();
        inputContainerRect.sizeDelta = new Vector2(360f, 80f);
        inputContainerRect.anchorMin = new Vector2(0.5f, 0.5f);
        inputContainerRect.anchorMax = new Vector2(0.5f, 0.5f);
        inputContainerRect.anchoredPosition = new Vector2(0f, -150f);  // Below the Go button

        var inputBg = shapeInputContainer.AddComponent<Image>();
        inputBg.color = new Color(0.12f, 0.12f, 0.12f, 0.85f);

        // Label for input field (now "Square Size:")
        var labelGO = new GameObject("ShapeInputLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGO.transform.SetParent(shapeInputContainer.transform, false);
        var labelRect = labelGO.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0.5f);
        labelRect.anchorMax = new Vector2(0, 0.5f);
        labelRect.pivot = new Vector2(0, 0.5f);
        labelRect.anchoredPosition = new Vector2(12f, 0f);
        labelRect.sizeDelta = new Vector2(150f, 40f);
        var labelText = labelGO.GetComponent<TextMeshProUGUI>();
        labelText.text = "Square Size:";
        labelText.fontSize = 28;
        labelText.color = Color.white;
        labelText.alignment = TextAlignmentOptions.MidlineLeft;
        if (labelGO.GetComponent<UnityEngine.UI.Outline>() == null)
            labelGO.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;

        // Input field for shape size value (larger)
        var inputGO = new GameObject("ShapeInputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        inputGO.transform.SetParent(shapeInputContainer.transform, false);
        var inputRect = inputGO.GetComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0.5f, 0.5f);
        inputRect.anchorMax = new Vector2(0.5f, 0.5f);
        inputRect.pivot = new Vector2(0.5f, 0.5f);
        inputRect.anchoredPosition = new Vector2(90f, 0f);
        inputRect.sizeDelta = new Vector2(180f, 56f);

        var inputImageComponent = inputGO.GetComponent<Image>();
        inputImageComponent.color = Color.white;

        shapeInputField = inputGO.GetComponent<TMP_InputField>();
        shapeInputField.textViewport = inputRect;

        // Text component for input field
        var textInputGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textInputGO.transform.SetParent(inputGO.transform, false);
        var textInputRect = textInputGO.GetComponent<RectTransform>();
        textInputRect.anchorMin = Vector2.zero;
        textInputRect.anchorMax = Vector2.one;
        textInputRect.offsetMin = new Vector2(8f, 8f);
        textInputRect.offsetMax = new Vector2(-8f, -8f);
        var textInputComponent = textInputGO.GetComponent<TextMeshProUGUI>();
        textInputComponent.fontSize = 26;
        textInputComponent.color = Color.black;
        textInputComponent.alignment = TextAlignmentOptions.MidlineLeft;

        shapeInputField.textComponent = textInputComponent;
        shapeInputField.text = "0.33";  // Default to 1/3 inch
        // Use ContentType.DecimalNumber for decimal input in TextMeshPro
        shapeInputField.contentType = TMP_InputField.ContentType.DecimalNumber;
        shapeInputField.lineType = TMP_InputField.LineType.SingleLine;
        shapeInputField.interactable = true;
        shapeInputField.enabled = true;

        // Add a placeholder so it's clear the field is editable
        var placeholderGO = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
        placeholderGO.transform.SetParent(inputGO.transform, false);
        var placeholderRect = placeholderGO.GetComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = new Vector2(8f, 8f);
        placeholderRect.offsetMax = new Vector2(-8f, -8f);
        var placeholderText = placeholderGO.GetComponent<TextMeshProUGUI>();
        placeholderText.text = "0.33";
        placeholderText.fontSize = 26;
        placeholderText.color = new Color(0.5f, 0.5f, 0.5f);
        placeholderText.alignment = TextAlignmentOptions.MidlineLeft;
        shapeInputField.placeholder = placeholderText;

        // Make caret and selection visible
        shapeInputField.caretColor = Color.black;
        shapeInputField.selectionColor = new Color(0.8f, 0.85f, 1f, 0.5f);

        // Add a small focus handler to change background color when selected
        var focusHandler = inputGO.AddComponent<InputFocusHandler>();
        focusHandler.targetImage = inputImageComponent;
        focusHandler.normalColor = inputImageComponent.color;
        focusHandler.focusColor = new Color(0.9f, 0.95f, 1f, 1f);

        // Register callback to update shape size when input changes
        shapeInputField.onEndEdit.AddListener(OnShapeInputChanged);

        shapeInputContainer.transform.SetAsLastSibling();

        // Ensure rendering order: overlay behind, button and instruction above
        dimOverlay.transform.SetAsFirstSibling();
        buttonGO.transform.SetAsLastSibling();
        instrGO.transform.SetAsLastSibling();

        
        // Create size label at top-right corner
        var sizeLabel = new GameObject("SizeLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        sizeLabel.transform.SetParent(canvas.transform, false);
        var sizeLabelRect = sizeLabel.GetComponent<RectTransform>();
        sizeLabelRect.anchorMin = Vector2.one;  // top-right
        sizeLabelRect.anchorMax = Vector2.one;  // top-right
        sizeLabelRect.pivot = Vector2.one;      // pivot at top-right
        sizeLabelRect.anchoredPosition = new Vector2(-120, -20);  // offset from corner to prevent wrapping
        sizeLabelRect.sizeDelta = new Vector2(250, 40);
        
        var sizeLabelText = sizeLabel.GetComponent<TextMeshProUGUI>();
        if (hello == null) hello = Object.FindFirstObjectByType<HelloWord>();
        var shapeSize = hello != null ? hello.GetShapeSizeInches() : 0f;
        sizeLabelText.text = $"Shape size: {shapeSize:F2}\" x {shapeSize:F2}\"";
        sizeLabelText.fontSize = 36;
        sizeLabelText.color = Color.white;
        sizeLabelText.alignment = TextAlignmentOptions.TopRight;
        sizeLabelText.textWrappingMode = TextWrappingModes.NoWrap;
        
        var sizeLabelOutline = sizeLabel.AddComponent<Outline>();
        sizeLabelOutline.effectColor = Color.black;
        sizeLabelOutline.effectDistance = new Vector2(2, 2);
        sizeLabel.transform.SetAsLastSibling();

        // Summary panel below the button (hidden until session end)
        summaryPanel = new GameObject("SummaryPanel");
        summaryPanel.transform.SetParent(canvas.transform, false);
        var sumRect = summaryPanel.AddComponent<RectTransform>();
        sumRect.sizeDelta = new Vector2(680f, 380f);
        sumRect.anchorMin = new Vector2(0.5f, 0.5f);
        sumRect.anchorMax = new Vector2(0.5f, 0.5f);
        // place below the button (moved down slightly to avoid clipping with the Go button)
        sumRect.anchoredPosition = new Vector2(0f, -260f);
        // background for contrast
        var bg = summaryPanel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.9f);

        // Title
        var titleGO = new GameObject("SummaryTitle");
        titleGO.transform.SetParent(summaryPanel.transform, false);
        var titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -16f);
        titleRect.sizeDelta = new Vector2(640f, 56f);
        var titleText = titleGO.AddComponent<TextMeshProUGUI>();
        titleText.text = "Session Summary";
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.fontSize = 40;
        titleText.color = Color.white;
        titleText.fontStyle = FontStyles.Bold;
        if (titleGO.GetComponent<UnityEngine.UI.Outline>() == null)
            titleGO.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;

        // Score field
        var scoreGO = new GameObject("SummaryScore");
        scoreGO.transform.SetParent(summaryPanel.transform, false);
        var scoreRect = scoreGO.AddComponent<RectTransform>();
        scoreRect.anchorMin = new Vector2(0.5f, 1f);
        scoreRect.anchorMax = new Vector2(0.5f, 1f);
        scoreRect.pivot = new Vector2(0.5f, 1f);
        scoreRect.anchoredPosition = new Vector2(0f, -80f);
        scoreRect.sizeDelta = new Vector2(640f, 48f);
        scoreSummaryText = scoreGO.AddComponent<TextMeshProUGUI>();
        scoreSummaryText.text = "Score: 0";
        scoreSummaryText.alignment = TextAlignmentOptions.Center;
        scoreSummaryText.fontSize = 34;
        scoreSummaryText.color = scoreColor;
        scoreSummaryText.fontStyle = FontStyles.Bold;
        if (scoreGO.GetComponent<UnityEngine.UI.Outline>() == null)
            scoreGO.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;

        // Misses field
        var missGO2 = new GameObject("SummaryMisses");
        missGO2.transform.SetParent(summaryPanel.transform, false);
        var missRect2 = missGO2.AddComponent<RectTransform>();
        missRect2.anchorMin = new Vector2(0.5f, 1f);
        missRect2.anchorMax = new Vector2(0.5f, 1f);
        missRect2.pivot = new Vector2(0.5f, 1f);
        missRect2.anchoredPosition = new Vector2(0f, -132f);
        missRect2.sizeDelta = new Vector2(640f, 40f);
        missesSummaryText = missGO2.AddComponent<TextMeshProUGUI>();
        missesSummaryText.text = "Misses: 0";
        missesSummaryText.alignment = TextAlignmentOptions.Center;
        missesSummaryText.fontSize = 30;
        missesSummaryText.color = new Color(1f, 0.55f, 0.3f);
        missesSummaryText.fontStyle = FontStyles.Bold;
        if (missGO2.GetComponent<UnityEngine.UI.Outline>() == null)
            missGO2.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;

        // Average time field
        var avgGO = new GameObject("SummaryAvg");
        avgGO.transform.SetParent(summaryPanel.transform, false);
        var avgRect = avgGO.AddComponent<RectTransform>();
        avgRect.anchorMin = new Vector2(0.5f, 1f);
        avgRect.anchorMax = new Vector2(0.5f, 1f);
        avgRect.pivot = new Vector2(0.5f, 1f);
        avgRect.anchoredPosition = new Vector2(0f, -184f);
        avgRect.sizeDelta = new Vector2(640f, 40f);
        avgSummaryText = avgGO.AddComponent<TextMeshProUGUI>();
        avgSummaryText.text = "Average time to click: 0.000s";
        avgSummaryText.alignment = TextAlignmentOptions.Center;
        avgSummaryText.fontSize = 28;
        avgSummaryText.color = Color.white;
        if (avgGO.GetComponent<UnityEngine.UI.Outline>() == null)
            avgGO.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;

        // Accuracy field
        var accGO = new GameObject("SummaryAccuracy");
        accGO.transform.SetParent(summaryPanel.transform, false);
        var accRect = accGO.AddComponent<RectTransform>();
        accRect.anchorMin = new Vector2(0.5f, 1f);
        accRect.anchorMax = new Vector2(0.5f, 1f);
        accRect.pivot = new Vector2(0.5f, 1f);
        accRect.anchoredPosition = new Vector2(0f, -236f);
        accRect.sizeDelta = new Vector2(640f, 80f);  // Increased height for two lines
        accSummaryText = accGO.AddComponent<TextMeshProUGUI>();
        accSummaryText.text = "Accuracy: 0.0%";
        accSummaryText.alignment = TextAlignmentOptions.Center;
        accSummaryText.fontSize = 28;
        accSummaryText.color = new Color(0.6f, 1f, 0.6f);
        if (accGO.GetComponent<UnityEngine.UI.Outline>() == null)
            accGO.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;

        summaryPanel.SetActive(false);
        summaryPanel.transform.SetAsLastSibling();
    }

    private void OnShapeInputChanged(string value)
    {
        if (float.TryParse(value, out float inches) && inches > 0f)
        {
            if (hello == null) hello = Object.FindFirstObjectByType<HelloWord>();
            if (hello != null)
            {
                hello.SetShapeSizeInchesAndRegenerateGrid(inches);
                // Update the size label at top-right to reflect new size
                UpdateSizeLabelDisplay();
            }
        }
    }

    private void UpdateSizeLabelDisplay()
    {
        // Find and update the size label in the canvas
        if (canvas == null) canvas = Object.FindFirstObjectByType<Canvas>();
        var sizeLabel = canvas != null ? canvas.transform.Find("SizeLabel") : null;
        if (sizeLabel != null)
        {
            var sizeLabelText = sizeLabel.GetComponent<TextMeshProUGUI>();
            if (sizeLabelText != null && hello != null)
            {
                var shapeSize = hello.GetShapeSizeInches();
                sizeLabelText.text = $"Shape size: {shapeSize:F2}\" x {shapeSize:F2}\"";
            }
        }
    }

}

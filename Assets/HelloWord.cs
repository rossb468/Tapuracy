using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

public class HelloWord : MonoBehaviour
{
    //private GameObject square;
    private float lastClickTime;
    private List<ClickableShape> shapeList;
    private System.Random rand = new System.Random();
    public UI ui;
    private int clickCount = 0;
    private int missCount = 0;
    private float lastSuccessClickTime = 0f;
    private float sumSuccessIntervals = 0f;
    private int successIntervalCount = 0;

    void Start()
    {
        ui.ScoreLabel.text = "Score: 0";
        if (ui != null && ui.MissLabel != null)
            ui.MissLabel.text = "Miss: 0";
        // reset tracking
        missCount = 0;
        lastSuccessClickTime = 0f;
        sumSuccessIntervals = 0f;
        successIntervalCount = 0;
        shapeList = new List<ClickableShape>();

        // compute desired physical size (in inches) and convert to pixels and world units
        // target physical size for each square: one third of an inch
        float desiredInches = 1f / 3f;
        float dpi = Screen.dpi;
        if (dpi <= 0f) dpi = 96f; // fallback
        int pixelSize = Mathf.Max(2, Mathf.RoundToInt(desiredInches * dpi));

        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("Camera.main not found; using default world size of 1 unit for shapes.");
        }

        float worldUnitsPerPixel = (cam != null) ? (cam.orthographicSize * 2f) / Screen.height : 1f;
        float worldSize = pixelSize * worldUnitsPerPixel; // desired world size to equal 1 inch
        var width = worldSize;
        var height = worldSize;
        var spacing = worldSize * 0.25;

        var screenBounds = GetCameraBounds();

        Debug.Log(screenBounds.x); //-8.8
        Debug.Log(screenBounds.y); //5
        Debug.Log(screenBounds.width); //8.8
        Debug.Log(screenBounds.height); //-5

        Debug.Log($"{screenBounds.x}, {screenBounds.y}, {screenBounds.width}, {screenBounds.height}");

        // Center the grid: compute how many cols/rows fit and start positions so grid is centered
        float left = screenBounds.x;
        float right = screenBounds.width; // note: GetCameraBounds stores right in width
        float top = screenBounds.y;
        float bottom = screenBounds.height; // and bottom in height

        float availableWidth = right - left;
        float availableHeight = top - bottom;

        // Add padding above the grid for UI text (Score, Miss, Timer)
        float topPadding = worldSize * 1.5f;
        float availableHeightForGrid = availableHeight - topPadding;

        int cols = Mathf.FloorToInt((float)(availableWidth + spacing) / (float)(worldSize + spacing));
        int rows = Mathf.FloorToInt((float)(availableHeightForGrid + spacing) / (float)(worldSize + spacing));

        if (cols < 1) cols = 1;
        if (rows < 1) rows = 1;

        double totalGridWidth = cols * worldSize + (cols - 1) * spacing;
        double totalGridHeight = rows * worldSize + (rows - 1) * spacing;

        double startX = left + (availableWidth - totalGridWidth) / 2f + worldSize / 2f;
        double startY = bottom + (availableHeightForGrid - totalGridHeight) / 2f + worldSize / 2f;

        for (int cx = 0; cx < cols; cx++)
        {
            for (int ry = 0; ry < rows; ry++)
            {
                double x = startX + cx * (worldSize + spacing);
                double y = startY + ry * (worldSize + spacing);
                shapeList.Add(CreateShapeAtPos((double)x, (double)y, (double)worldSize, pixelSize, $"{cx},{ry}"));
            }
        }

        var target = rand.Next(0,shapeList.Count - 1);
        shapeList[target].IsTarget = true;
        Debug.Log(target);

        // store the computed size for UI display
        SetShapeSizeInches(desiredInches);

        // calculate and log physical sizes (in inches) of created shapes
        CalculateShapeSizesInInches();

        // var square = new GameObject("Square");
        // var renderer = square.AddComponent<SpriteRenderer>();

        // var texture = new Texture2D(2, 2);
        // texture.SetPixel(0, 0, Color.white);
        // texture.Apply();

        // var sprite = Sprite.Create(
        //     texture,
        //     new Rect(0, 0, 2, 2),
        //     new Vector2(0.5f, 0.5f),
        //     1f
        // );

        // renderer.sprite = sprite;
        // renderer.color = Color.green;

        // square.transform.position = Vector3.zero;

        // square.AddComponent<BoxCollider2D>();
        // var clickable = square.AddComponent<ClickableShape>();
        // clickable.OnShapeClicked += HandleShapeClicked;
        // lastClickTime = Time.time;
    }

    private ClickableShape CreateShapeAtPos(double x, double y, double worldSize, int pixelSize, string label)
    {
        var square = new GameObject("Square");
        var renderer = square.AddComponent<SpriteRenderer>();
        // create a square texture of pixelSize x pixelSize (representing 1 inch)
        int px = Mathf.Max(2, pixelSize);
        var texture = new Texture2D(px, px);
        // fill texture white
        var cols = new Color[px * px];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        texture.SetPixels(cols);
        texture.Apply();

        Camera cam = Camera.main;
        float pixelsPerUnit = (cam != null) ? (Screen.height / (cam.orthographicSize * 2f)) : 100f;

        var sprite = Sprite.Create(
            texture,
            new Rect(0, 0, px, px),
            new Vector2(0.5f, 0.5f),
            pixelsPerUnit
        );

        renderer.sprite = sprite;
        renderer.color = Color.green;

        square.transform.position = new Vector3((float)x, (float)y, 0);

        // add collider sized to sprite bounds
        var collider = square.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(sprite.bounds.size.x, sprite.bounds.size.y);

        var clickable = square.AddComponent<ClickableShape>();
        // start disabled until the UI start button is pressed
        clickable.enabled = false;
        clickable.OnShapeClicked += HandleShapeClicked;
        lastClickTime = Time.time;

        return clickable;
    }

    private void HandleShapeClicked(ClickableShape shape)
    {
        Debug.Log($"Clicked Shape: {shapeList.IndexOf(shape)}");
        if(shape.IsTarget)
        {
            // spawn a short particle explosion at the target's position
            var psGO = new GameObject("ExplosionEffect");
            // place slightly in front on Z so it doesn't get occluded by sprites
            var sp = shape.transform.position;
            psGO.transform.position = new Vector3(sp.x, sp.y, sp.z - 0.1f);
            var ps = psGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = 0.6f;
            // increase speed and size so particles spread faster and feel punchier
            main.startSpeed = 12f;
            main.startSize = 0.45f;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.red);
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            // larger burst count for a stronger explosion
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 45) });

            var shapeModule = ps.shape;
            shapeModule.shapeType = ParticleSystemShapeType.Circle;
            // slightly larger emission radius so particles originate a bit wider
            shapeModule.radius = 0.35f;

            // Ensure particles render above the green sprites by using a Sprite material and high sorting order
            var psRenderer = psGO.GetComponent<ParticleSystemRenderer>();
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            var spriteMat = new Material(Shader.Find("Sprites/Default"));
            if (spriteMat != null)
            {
                spriteMat.SetColor("_Color", Color.red);
                psRenderer.material = spriteMat;
            }
            // put on top sorting order
            psRenderer.sortingOrder = 1000;

            ps.Play();
            Destroy(psGO, 2f);

            var nextShape = shapeList.Where(x => !x.IsTarget).ToList()[rand.Next(shapeList.Count - 2)];
            Debug.Log($"Next Shape Index: {shapeList.IndexOf(nextShape)}");
            nextShape.IsTarget = true;
            shape.IsTarget = false;
            clickCount++;
            // update success-interval tracking
            if (lastSuccessClickTime > 0f)
            {
                var interval = Time.time - lastSuccessClickTime;
                sumSuccessIntervals += interval;
                successIntervalCount++;
            }
            lastSuccessClickTime = Time.time;
            ui.ScoreLabel.text = $"Score: {clickCount}";
        }
        else
        {
            // clicked a non-target shape -> count as a miss
            missCount++;
            if (ui != null && ui.MissLabel != null)
                ui.MissLabel.text = $"Miss: {missCount}";
        }

        Rect cameraRect = GetCameraBounds();

        // var randX = Random.Range(cameraRect.x, cameraRect.width);
        // var randY = Random.Range(cameraRect.y, cameraRect.height);
        
        // shape.transform.position = new Vector3(randX, randY, 1f);

        var clickTime = lastClickTime - Time.time;
        lastClickTime = Time.time;
        Debug.Log(clickTime);
    }

    // Register a miss coming from UI (e.g. empty-space clicks)
    public void RegisterMiss()
    {
        missCount++;
        if (ui != null && ui.MissLabel != null)
            ui.MissLabel.text = $"Miss: {missCount}";
    }

    public void ResetCounts()
    {
        clickCount = 0;
        missCount = 0;
        lastSuccessClickTime = 0f;
        sumSuccessIntervals = 0f;
        successIntervalCount = 0;
        if (ui != null)
        {
            if (ui.ScoreLabel != null) ui.ScoreLabel.text = "Score: 0";
            if (ui.MissLabel != null) ui.MissLabel.text = "Miss: 0";
        }
    }

    public int GetScore() => clickCount;

    public int GetMissCount() => missCount;

    public float GetAverageSuccessInterval()
    {
        if (successIntervalCount == 0) return 0f;
        return sumSuccessIntervals / successIntervalCount;
    }

    public float GetAccuracyPercent()
    {
        var total = clickCount + missCount;
        if (total == 0) return 0f;
        return (float)clickCount / (float)total * 100f;
    }

    // Shape size storage and accessors for UI display
    private float shapeInches = 1f / 3f;

    public float GetShapeSizeInches() => shapeInches;

    public void SetShapeSizeInches(float inches) => shapeInches = inches;

    public void SetShapeSizeInchesAndRegenerateGrid(float inches)
    {
        SetShapeSizeInches(inches);
        // Clear existing shapes
        foreach (var shape in shapeList)
        {
            if (shape != null)
                Destroy(shape.gameObject);
        }
        shapeList.Clear();
        // Recreate grid with new size
        CreateGridWithSize(inches);
    }

    private void CreateGridWithSize(float desiredInches)
    {
        float dpi = Screen.dpi;
        if (dpi <= 0f) dpi = 96f; // fallback
        int pixelSize = Mathf.Max(2, Mathf.RoundToInt(desiredInches * dpi));

        Camera cam = Camera.main;
        float worldUnitsPerPixel = (cam != null) ? (cam.orthographicSize * 2f) / Screen.height : 1f;
        float worldSize = pixelSize * worldUnitsPerPixel;
        var spacing = worldSize * 0.25f;

        var screenBounds = GetCameraBounds();
        float left = screenBounds.x;
        float right = screenBounds.width;
        float top = screenBounds.y;
        float bottom = screenBounds.height;

        float availableWidth = right - left;
        float availableHeight = top - bottom;
        float topPadding = worldSize * 1.5f;
        float availableHeightForGrid = availableHeight - topPadding;

        int cols = Mathf.FloorToInt((float)(availableWidth + spacing) / (float)(worldSize + spacing));
        int rows = Mathf.FloorToInt((float)(availableHeightForGrid + spacing) / (float)(worldSize + spacing));

        if (cols < 1) cols = 1;
        if (rows < 1) rows = 1;

        double totalGridWidth = cols * worldSize + (cols - 1) * spacing;
        double totalGridHeight = rows * worldSize + (rows - 1) * spacing;

        double startX = left + (availableWidth - totalGridWidth) / 2f + worldSize / 2f;
        double startY = bottom + (availableHeightForGrid - totalGridHeight) / 2f + worldSize / 2f;

        for (int cx = 0; cx < cols; cx++)
        {
            for (int ry = 0; ry < rows; ry++)
            {
                double x = startX + cx * (worldSize + spacing);
                double y = startY + ry * (worldSize + spacing);
                shapeList.Add(CreateShapeAtPos((double)x, (double)y, (double)worldSize, pixelSize, $"{cx},{ry}"));
            }
        }

        if (shapeList.Count > 0)
        {
            var target = rand.Next(0, shapeList.Count - 1);
            shapeList[target].IsTarget = true;
        }
    }
    // Calculate screen DPI and compute each shape's physical size in inches.
    // Uses Camera.main to convert world units to screen pixels.
    private void CalculateShapeSizesInInches()
    {
        float reportedDpi = Screen.dpi;
        bool usedFallback = false;
        if (reportedDpi <= 0f)
        {
            // common fallback for desktop displays
            reportedDpi = 96f;
            usedFallback = true;
            Debug.LogWarning("Screen.dpi unavailable or 0; using fallback DPI = 96");
        }

        Debug.Log($"Screen DPI: {reportedDpi}{(usedFallback ? " (fallback)" : "")}");

        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("Camera.main not found; cannot compute screen-space sizes.");
            return;
        }

        for (int i = 0; i < shapeList.Count; i++)
        {
            var s = shapeList[i];
            if (s == null) continue;
            var sr = s.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                Debug.LogWarning($"Shape {i} missing SpriteRenderer; skipping size calc.");
                continue;
            }

            // world size in units
            Vector3 worldSize = sr.bounds.size;

            // convert two world points separated by the world width/height to screen pixels
            Vector3 leftWorld = s.transform.position + new Vector3(-worldSize.x / 2f, 0f, 0f);
            Vector3 rightWorld = s.transform.position + new Vector3(worldSize.x / 2f, 0f, 0f);
            Vector3 bottomWorld = s.transform.position + new Vector3(0f, -worldSize.y / 2f, 0f);
            Vector3 topWorld = s.transform.position + new Vector3(0f, worldSize.y / 2f, 0f);

            Vector3 spLeft = cam.WorldToScreenPoint(leftWorld);
            Vector3 spRight = cam.WorldToScreenPoint(rightWorld);
            Vector3 spBottom = cam.WorldToScreenPoint(bottomWorld);
            Vector3 spTop = cam.WorldToScreenPoint(topWorld);

            float pixelWidth = Mathf.Abs(spRight.x - spLeft.x);
            float pixelHeight = Mathf.Abs(spTop.y - spBottom.y);

            float widthInches = pixelWidth / reportedDpi;
            float heightInches = pixelHeight / reportedDpi;

            Debug.Log($"Shape {i}: world size = ({worldSize.x:F3}, {worldSize.y:F3}) units, " +
                      $"pixels = ({pixelWidth:F1}px, {pixelHeight:F1}px), " +
                      $"physical = ({widthInches:F3}" + " in, " + $"{heightInches:F3} in)");
        }
    }

    private Rect GetCameraBounds()
    {
        Camera cam = Camera.main;

        // Half-height of the camera view in world units
        float halfHeight = cam.orthographicSize;
        // Half-width depends on aspect ratio
        float halfWidth = halfHeight * cam.aspect;

        // The camera's center in world space
        Vector3 camPos = cam.transform.position;

        // Now compute edges:
        float left = camPos.x - halfWidth;
        float right = camPos.x + halfWidth;
        float top = camPos.y + halfHeight;
        float bottom = camPos.y - halfHeight;

        return new Rect(left, top, right, bottom);
    }
    
}

using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class ClickableShape : MonoBehaviour
{
    private SpriteRenderer spriteRenderer; 
    private bool isTarget = false;
    public bool IsTarget { 
        get => isTarget;
        set {
            spriteRenderer ??= GetComponent<SpriteRenderer>();

            if(value)
            {
                spriteRenderer.color = Color.red;
            }
            if(!value)
            {
                spriteRenderer.color = Color.green;
            }

            isTarget = value;
        } 
     }
     
    public event Action<ClickableShape> OnShapeClicked;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Debug.Log("ClickableShape");
        if(spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if(WasClickedThisFrame())
        {
            OnShapeClicked?.Invoke(this);
        }
    }

    bool WasClickedThisFrame()
    {
        // check left mouse click with new Input System
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            // get mouse position (screen space)
            var screenPos = Mouse.current.position.ReadValue();

            // convert to world space
            var mouseWorld = Camera.main.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, 0f)
            );
            var mouse2D = new Vector2(mouseWorld.x, mouseWorld.y);

            // 2D raycast at mouse point
            var hit = Physics2D.Raycast(mouse2D, Vector2.zero);

            if (hit.collider != null && hit.collider.gameObject == gameObject)
            {
                return true;
            }
        }

        return false;
    }
}

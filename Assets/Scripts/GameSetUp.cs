using UnityEngine;

public class GameSetUp : MonoBehaviour
{
    [SerializeField] private Texture2D cursorSprite;

    public void SetCursor()
    {
        if (cursorSprite == null)
        {
            return;
        }

        Vector2 hotspot = new Vector2(
            cursorSprite.width * 0.5f,
            cursorSprite.height * 0.5f
        );

        Cursor.SetCursor(cursorSprite, hotspot, CursorMode.Auto);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.lockState = CursorLockMode.None;

        Cursor.visible = true;
    }
}
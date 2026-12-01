using UnityEngine;
using UnityEngine.InputSystem;

public partial class CoreLoopDebugUI
{
    int focusedControl;
    int controlsDrawn;
    int controlCount;
    bool revealControl;

    void ResetPanelNavigation()
    {
        focusedControl = 0;
        controlCount = 0;
        revealControl = false;
    }

    void ReadPanelNavigation(Keyboard keyboard, bool readingLog = false)
    {
        if (keyboard == null || keyboard.escapeKey.wasPressedThisFrame) return;

        if (keyboard.pageUpKey.wasPressedThisFrame || keyboard.pageDownKey.wasPressedThisFrame)
        {
            var offset = new Vector2(0f, keyboard.pageUpKey.wasPressedThisFrame ? -160f : 160f);
            if (readingLog) logScroll += offset;
            else scrollPos += offset;
        }

        if (controlCount == 0) return;
        bool tab = keyboard.tabKey.wasPressedThisFrame;
        bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame || (tab && shift))
        {
            focusedControl = (focusedControl + controlCount - 1) % controlCount;
            revealControl = true;
        }
        else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame || tab)
        {
            focusedControl = (focusedControl + 1) % controlCount;
            revealControl = true;
        }
    }

    bool PanelButton(string label, GUIStyle style, params GUILayoutOption[] options)
    {
        bool clicked = GUILayout.Button(label, style, options);
        return UsePanelKeyboard(GUILayoutUtility.GetLastRect()) || clicked;
    }

    bool PanelButton(Rect rect, string label, GUIStyle style)
    {
        bool clicked = GUI.Button(rect, label, style);
        return UsePanelKeyboard(rect) || clicked;
    }

    bool PanelButton(Rect rect, GUIContent label, GUIStyle style)
    {
        bool clicked = GUI.Button(rect, label, style);
        return UsePanelKeyboard(rect) || clicked;
    }

    bool PanelToggle(bool value, string label, GUIStyle style)
    {
        bool changed = GUILayout.Toggle(value, label, style);
        return UsePanelKeyboard(GUILayoutUtility.GetLastRect()) ? !value : changed;
    }

    bool UsePanelKeyboard(Rect rect)
    {
        if (!GUI.enabled || dialogue != null)
            return false;

        var current = Event.current;
        bool repaint = current.type == EventType.Repaint;
        bool submit = IsPanelSubmit(current);
        if (!repaint && !submit) return false;
        if (controlsDrawn++ != focusedControl) return false;

        if (submit)
        {
            current.Use();
            SFXManager.instance?.PlayUIClick();
            return true;
        }

        if (revealControl)
        {
            GUI.ScrollTo(rect);
            revealControl = false;
        }

        const float thickness = 2f;
        var focusColor = new Color(0.16f, 0.46f, 0.76f);
        DeviceFill(new Rect(rect.x, rect.y, rect.width, thickness), focusColor);
        DeviceFill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), focusColor);
        DeviceFill(new Rect(rect.x, rect.y, thickness, rect.height), focusColor);
        DeviceFill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), focusColor);

        return false;
    }

    static bool IsPanelSubmit(Event current)
    {
        return current.type == EventType.KeyDown &&
               (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter || current.keyCode == KeyCode.Space);
    }
}

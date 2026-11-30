using System;
using UnityEditor;
using UnityEngine;

// Unity 6.4 has no true fullscreen Game view, so this opens a borderless Game view over the whole main
// display for recording gameplay, at the display's own resolution. F11 (or Window > Fullscreen Game View)
// opens it and closes it again.
public static class FullscreenGameView
{
    private const string Title = "Fullscreen Game View";
    private static readonly Type GameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");

    [MenuItem("Window/Fullscreen Game View _F11")]
    private static void Toggle()
    {
        // Found by title rather than kept in a field, so a script reload cannot leave one open and untracked.
        bool closed = false;
        foreach (EditorWindow open in Resources.FindObjectsOfTypeAll(GameViewType))
        {
            if (open.titleContent.text != Title) continue;
            // A window that never opened has no host to close it through, so it is destroyed instead.
            try { open.Close(); }
            catch (NullReferenceException) { UnityEngine.Object.DestroyImmediate(open); continue; }
            closed = true;
        }
        if (closed) return;

        var window = (EditorWindow)ScriptableObject.CreateInstance(GameViewType);
        window.titleContent = new GUIContent(Title);

        // Editor windows are placed in points, so the display's pixels are divided by the UI scale.
        Resolution display = Screen.currentResolution;
        float scale = EditorGUIUtility.pixelsPerPoint;
        var rect = new Rect(0f, 0f, display.width / scale, display.height / scale);
        // A popup keeps its default size unless its size limits allow the new one; they are set after it
        // is shown, because setting them first stops the popup from opening.
        window.ShowPopup();
        // The view options also need a shown window; set before it opens, the popup stays closed.
        SetProperty(window, "showToolbar", false);
        SetProperty(window, "showGizmos", false);
        SetProperty(window, "vSyncEnabled", true);
        window.minSize = rect.size;
        window.maxSize = rect.size;
        window.position = rect;
        window.Focus();
    }

    private const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Instance
        | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

    private static void SetProperty(EditorWindow window, string name, object value) =>
        GameViewType.GetProperty(name, Flags)?.SetValue(window, value);
}

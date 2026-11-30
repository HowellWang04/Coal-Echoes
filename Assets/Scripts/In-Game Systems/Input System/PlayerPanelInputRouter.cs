using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class PlayerPanelInputRouter : MonoBehaviour
{
    [Header("Object Refs")]
    [SerializeField] private PlayerInputProvider inputProvider;
    [SerializeField] private CameraSystemManager cameraSystemManager;
    [SerializeField] private PlayerPanelUIManager playerPanel;

    private InputAction playerPanelToggle;
    private InputAction previousPage;
    private InputAction nextPage;

    private void OnEnable()
    {
        if (inputProvider == null) return;
        if (playerPanel == null) return;
        if (cameraSystemManager == null) return;

        var gameplay = inputProvider.Controls.Gameplay;

        playerPanelToggle = gameplay.PlayerPanelToggle;
        previousPage = gameplay.PanelPreviousPage;
        nextPage = gameplay.PanelNextPage;

        playerPanelToggle.performed += OnPanelToggle;
        previousPage.performed += OnPreviousPage;
        nextPage.performed += OnNextPage;
    }

    private void OnDisable()
    {
        if (playerPanelToggle != null) playerPanelToggle.performed -= OnPanelToggle;
        if (previousPage != null) previousPage.performed -= OnPreviousPage;
        if (nextPage != null) nextPage.performed -= OnNextPage;
    }

    private void OnPanelToggle(InputAction.CallbackContext ctx)
    {
        if (playerPanel == null) return;
        if (!CanTogglePlayerPanel()) return;

        playerPanel.Toggle();
    }

    private void OnPreviousPage(InputAction.CallbackContext ctx) => TurnPage(-1);
    private void OnNextPage(InputAction.CallbackContext ctx) => TurnPage(1);

    // A, D and the arrows also edit scrapbook text boxes, so pages stay put while one is being typed in.
    private void TurnPage(int direction)
    {
        if (playerPanel == null || !playerPanel.IsOpen) return;

        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selected != null && selected.TryGetComponent(out TMP_InputField field) && field.isFocused) return;

        playerPanel.TurnPage(direction);
    }

    // The PlayerPanel can only be toggled when not in the middle of capturing or reviewing photos.
    private bool CanTogglePlayerPanel()
    {
        if (cameraSystemManager == null) return true;

        return cameraSystemManager.CurrentState == CameraModeState.Disabled;
    }
}

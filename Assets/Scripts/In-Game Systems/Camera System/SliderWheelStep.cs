using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One wheel notch over a slider moves it by one step; the owner decides what a step is.
[RequireComponent(typeof(Slider))]
public sealed class SliderWheelStep : MonoBehaviour, IScrollHandler
{
    private Slider slider;

    // Takes the slider value and a direction (+1 or -1) and returns the value one step away.
    public Func<float, int, float> Step { get; set; }

    public void OnScroll(PointerEventData eventData)
    {
        // Added at runtime, sometimes while its tab is hidden, so the slider is fetched on first use.
        if (slider == null) slider = GetComponent<Slider>();
        if (Step == null || !slider.IsInteractable()) return;
        int direction = eventData.scrollDelta.y > 0f ? 1 : eventData.scrollDelta.y < 0f ? -1 : 0;
        if (direction == 0) return;
        slider.value = Mathf.Clamp(Step(slider.value, direction), slider.minValue, slider.maxValue);
    }
}

namespace Game.UI
{
using UnityEngine;
using UnityEngine.EventSystems;

public class CardHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform rectTransform;
    private Vector2 basePosition;
    private bool isHovered;
    private bool isSelected;
    private Vector3 currentScale = Vector3.one;

    public void Configure(Vector2 position)
    {
        rectTransform = transform as RectTransform;
        basePosition = position;
        rectTransform.anchoredPosition = position;
        currentScale = Vector3.one;
        rectTransform.localScale = currentScale;
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (selected)
            transform.SetAsLastSibling();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        transform.SetAsLastSibling();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }

    void Update()
    {
        if (rectTransform == null) return;

        float targetScale = isSelected ? 1.16f : isHovered ? 1.07f : 1f;
        float targetY = basePosition.y + (isSelected ? 18f : isHovered ? 11f : 0f);
        Vector3 desiredScale = Vector3.one * targetScale;
        currentScale = Vector3.Lerp(currentScale, desiredScale, 12f * Time.unscaledDeltaTime);
        rectTransform.localScale = currentScale;

        Vector2 desiredPosition = new Vector2(basePosition.x, targetY);
        rectTransform.anchoredPosition = Vector2.Lerp(
            rectTransform.anchoredPosition,
            desiredPosition,
            12f * Time.unscaledDeltaTime);
    }
}
}

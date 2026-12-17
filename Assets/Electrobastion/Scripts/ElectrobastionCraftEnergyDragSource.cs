using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ElectrobastionCraftEnergyDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private ElectrobastionCanvasUIController _controller;
    private RectTransform _dragVisual;

    public void Initialize(ElectrobastionCanvasUIController controller)
    {
        _controller = controller;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        _dragVisual = null;

        if (_controller == null)
        {
            return;
        }

        _dragVisual = _controller.BeginCraftEnergyDrag(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_controller == null || _dragVisual == null)
        {
            return;
        }

        _controller.MoveRectToScreenPosition(_dragVisual, eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_controller == null || _dragVisual == null)
        {
            return;
        }

        _controller.EndCraftEnergyDrag(_dragVisual, eventData.position);
        _dragVisual = null;
    }
}

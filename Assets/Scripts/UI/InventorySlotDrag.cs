using UnityEngine;
using UnityEngine.EventSystems;

public class InventorySlotDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public GameHud Hud;
    public bool Hotbar;
    public int Index;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Hud == null || !Hud.TryBeginSlotDrag(Hotbar, Index, eventData))
            eventData.pointerDrag = null;
    }

    public void OnDrag(PointerEventData eventData)
    {
        Hud?.DragSlot(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        Hud?.EndSlotDrag();
    }

    public void OnDrop(PointerEventData eventData)
    {
        Hud?.DropOnSlot(Hotbar, Index);
    }
}

// A card in the battle hand (the web version's drag.js, per card): passes the pointer to
// the BattleView. Hovering lifts it and previews its damage; a left click (without
// dragging) zooms it; a right click adds it to (or takes it out of) the play sequence;
// dragging lifts a copy that follows the pointer (BattleView decides where it lands).
// The drag starts once the pointer has moved the EventSystem's drag threshold.

using UnityEngine;
using UnityEngine.EventSystems;

public sealed class HandCard : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public BattleView View;
    public int Uid; // the card it shows (0: none)

    public void OnPointerEnter(PointerEventData e) { if (Uid != 0) View.HoverCard(Uid, true); }
    public void OnPointerExit(PointerEventData e) { if (Uid != 0) View.HoverCard(Uid, false); }

    public void OnPointerClick(PointerEventData e)
    {
        if (Uid == 0 || e.dragging) return;
        if (e.button == PointerEventData.InputButton.Left) View.ZoomCard(Uid);
        else if (e.button == PointerEventData.InputButton.Right) View.ToggleCard(Uid);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (Uid != 0 && e.button == PointerEventData.InputButton.Left) View.BeginDrag(Uid, e.pressPosition, e.position);
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) View.Drag(e.position);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) View.EndDrag(e.position);
    }
}

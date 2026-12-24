using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>A button that is also selected when the mouse is over it, so there is only ever one that lights up.</summary>
    public class MenuButton : Button
    {
        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (IsInteractable()) Select();
        }
    }
}

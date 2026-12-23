using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>마우스로 가리킨 것을 키보드 선택으로도 삼아, 강조 표시가 두 군데에 뜨지 않게 한다.</summary>
    [RequireComponent(typeof(Selectable))]
    public class SelectOnHover : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (GetComponent<Selectable>().IsInteractable())
                EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}

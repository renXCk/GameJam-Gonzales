using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RudolphGame
{
    /// <summary>Hover / keyboard-selection scale feedback and a click sound for menu buttons.</summary>
    [RequireComponent(typeof(Selectable))]
    public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private float highlightScale = 1.06f;
        [SerializeField] private float speed = 14f;

        private bool highlighted;
        private Vector3 baseScale = Vector3.one;

        private void Awake()
        {
            baseScale = transform.localScale;
            if (TryGetComponent(out Button button)) button.onClick.AddListener(PlayClick);
        }

        private void OnDisable()
        {
            highlighted = false;
            transform.localScale = baseScale;
        }

        private static void PlayClick() => AudioManager.Play(SfxId.Click, 0.8f);

        private void Update()
        {
            Vector3 target = highlighted ? baseScale * highlightScale : baseScale;
            transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        }

        public void OnPointerEnter(PointerEventData eventData) => highlighted = true;
        public void OnPointerExit(PointerEventData eventData) => highlighted = false;
        public void OnSelect(BaseEventData eventData) => highlighted = true;
        public void OnDeselect(BaseEventData eventData) => highlighted = false;
    }
}

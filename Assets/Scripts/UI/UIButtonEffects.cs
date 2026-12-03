using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    public class UIButtonEffects : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerClickHandler
    {
        [Header("Images")]
        [Tooltip("Картинка, которая появляется поверх основной при наведении")]
        [SerializeField] private Image hoverImage;

        [Header("Audio")]
        [SerializeField] private AudioClip hoverSound;
        [SerializeField] private AudioClip clickSound;

        [Range(0f, 1f)]
        [SerializeField] private float hoverVolume = 1f;

        [Range(0f, 1f)]
        [SerializeField] private float clickVolume = 1f;
        
        private Coroutine _hoverCoroutine;
        private Button _button;

        private void Awake()
        {

            if (hoverImage != null)
                hoverImage.gameObject.SetActive(false);
            _button = GetComponent<Button>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            if (hoverImage != null)
                _hoverCoroutine = StartCoroutine(HoverCoroutine());
            if (hoverSound != null)
                UISoundsManager.Instance.audioSource.PlayOneShot(hoverSound, hoverVolume);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_hoverCoroutine != null)
                StopCoroutine(_hoverCoroutine);
            if (hoverImage != null)
                hoverImage.gameObject.SetActive(false);
        }

        private IEnumerator HoverCoroutine()
        {
            hoverImage.gameObject.SetActive(true);
            yield return new WaitForSeconds(0.05f);
            
            hoverImage.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.05f);
            
            hoverImage.gameObject.SetActive(true);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            if (clickSound != null)
                UISoundsManager.Instance.audioSource.PlayOneShot(clickSound, clickVolume);
        }

    }
}

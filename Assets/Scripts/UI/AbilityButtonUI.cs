using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AbilityDescUI : MonoBehaviour,
            IPointerEnterHandler,
            IPointerExitHandler
    {
        [Header("Images")]
        [SerializeField] private Image hoverImage;
        [SerializeField] private Image abilityImage;
        [Header("Hover Image Params")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text energyCostText;
        [Header("Audio")]
        [SerializeField] private AudioClip hoverSound;
        
        private Coroutine _hoverCoroutine;
        
        private AbilityData currentAbility;
        
        private void Awake()
        {
            if (hoverImage != null)
                hoverImage.gameObject.SetActive(false);
        }
        
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (hoverImage != null)
            {
                titleText.text = LocalizationManager.Instance.GetText($"{currentAbility.localizationKey}.name");
                descriptionText.text = LocalizationManager.Instance.GetText($"{currentAbility.localizationKey}.desc");
                energyCostText.text = 
                    $"{LocalizationManager.Instance.GetText($"title.energy")}: {currentAbility.abilityCost.ToString()}";
                if (hoverImage != null)
                    _hoverCoroutine = StartCoroutine(HoverCoroutine());
            }
            if (hoverSound != null)
                UISoundsManager.Instance.audioSource.PlayOneShot(hoverSound);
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
        
        public void SetAbility(AbilityData ability)
        {
            currentAbility = ability;
            abilityImage.sprite = ability.icon;
        }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBar : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text nameText;

    private Transform target;
    private Camera cam;

    private float hideTimer;

    private void Awake()
    {
        cam = Camera.main;
        Hide();
    }

    public void SetTarget(Transform newTarget, string eName)
    {
        target = newTarget;
        nameText.text = LocalizationManager.Instance.GetText(eName);
    }

    public void SetHealth(float current, float max)
    {
        if (max <= 0f)
        {
            fill.fillAmount = 0f;
            return;
        }

        fill.fillAmount = Mathf.Clamp01(current / max);
    }

    public void Show(float duration)
    {
        if (root != null)
            root.SetActive(true);

        hideTimer = duration;
    }

    public void Hide()
    {
        hideTimer = 0f;

        if (root != null)
            root.SetActive(false);
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        if (cam == null)
            cam = Camera.main;

        transform.position = target.position;

        // World Space Canvas смотрит на камеру
        transform.rotation = Quaternion.LookRotation(
            transform.position - cam.transform.position
        );

        if (hideTimer > 0f)
        {
            hideTimer -= Time.deltaTime;

            if (hideTimer <= 0f)
                Hide();
        }
    }
}
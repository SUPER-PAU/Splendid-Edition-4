using TMPro;
using UnityEngine;

public class DamageNumber : MonoBehaviour
{
    public TMP_Text text;

    float life = 0.8f;
    Vector2 direction;
    float speed;

    public void Init(int damage)
    {
        text.text = damage.ToString();

        // случайное направление из круга
        direction = Random.insideUnitCircle.normalized;

        speed = Random.Range(80f, 140f);
    }

    void Update()
    {
        transform.Translate(direction * speed * Time.deltaTime);

        life -= Time.deltaTime;

        if (life <= 0)
            Destroy(gameObject);
    }
}
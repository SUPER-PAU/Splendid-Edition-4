using System.Collections.Generic;
using Enemy;
using Unity.Netcode;
using UnityEngine;

public class ShockWave : NetworkBehaviour
{
    [SerializeField] private float maxRadius = 20f;     // максимальный радиус
    [SerializeField] private float speed = 15f;         // скорость расширения
    [SerializeField] private float height = 0.3f;       // высота волны (легко перепрыгнуть)
    [SerializeField] private float lifetime = 2f;       // через сколько удалить
    [SerializeField] private float damage = 30f;
    
    private HashSet<GameObject> alreadyHit = new HashSet<GameObject>();

    private float currentRadius = 0f;

    private void Start()
    {
        transform.localScale = new Vector3(0.1f, height, 0.1f);

        if (IsServer)
            Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (!IsServer) return;

        currentRadius += speed * Time.deltaTime;
        currentRadius = Mathf.Min(currentRadius, maxRadius);

        transform.localScale = new Vector3(currentRadius, height, currentRadius);
    }

    public void OnTriggerEnter(Collider other)
    {
        TryDealDamage(other);
    }

    private void TryDealDamage(Collider col)
    {
        IDamagable dmg = col.GetComponentInParent<IDamagable>();

        if (dmg == null) return;
        if (!alreadyHit.Contains(dmg.GetGameObject()))
        {
            alreadyHit.Add(dmg.GetGameObject());
            if (dmg.GetGameObject().CompareTag("Player"))
                dmg.TakeDamage(damage);   // если возвращает bool — можешь сохранить
        }
    }
}
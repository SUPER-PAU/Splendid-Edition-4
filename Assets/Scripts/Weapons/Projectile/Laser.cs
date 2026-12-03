using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class Laser : MonoBehaviour
{
    [SerializeField] private BoxCollider _collider;   // важно: box collider
    private HashSet<GameObject> alreadyHit = new HashSet<GameObject>();

    [SerializeField] private bool isContinuous = false;

    [SerializeField] private float baseDamage = 10f;

    private void Start()
    {
        if (!NetworkManager.Singleton.IsServer) return;
        DealInitialDamage();
        if (!isContinuous)
            StartCoroutine(StartDestroy());
    }

    void OnTriggerEnter(Collider other)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (other.CompareTag("Player"))
            TryDealDamage(other);

    }
    
    private void DealInitialDamage()
    {
        Vector3 center = _collider.bounds.center;
        Vector3 halfExtents = _collider.bounds.extents;
        Quaternion rotation = transform.rotation;

        Collider[] hits = Physics.OverlapBox(center, halfExtents, rotation);

        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player"))
                TryDealDamage(hit);
        }
    }

    private IEnumerator StartDestroy()
    {
        yield return new WaitForSeconds(1.5f);
        gameObject.GetComponent<NetworkObject>().Despawn();
    }

    private void TryDealDamage(Collider col)
    {

        IDamagable dmg = col.GetComponentInParent<IDamagable>();

        if (dmg != null && dmg.IsAlive() && !alreadyHit.Contains(dmg.GetGameObject()))
        {
            dmg.TakeDamage(baseDamage);   // если возвращает bool — можешь сохранить
            alreadyHit.Add(dmg.GetGameObject());
            if (isContinuous)
                StartCoroutine(ClearObject(dmg.GetGameObject()));
        }
    }

    // полезно — видеть бокс лазера в сцене
    private void OnDrawGizmosSelected()
    {
        if (_collider == null) return;

        Gizmos.color = Color.red;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(_collider.center, _collider.size);
    }

    private IEnumerator ClearObject(GameObject obj)
    {
        yield return new WaitForSeconds(1f);
        if (obj != null && alreadyHit.Contains(obj))
        {
            Debug.Log("cleared");
            alreadyHit.Remove(obj);
        }
    }

    public void ClearAllObjects()
    {
        alreadyHit.Clear();
    }
}
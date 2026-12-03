using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class DelayedExplosion : NetworkBehaviour
{
    [Header("Explosion Settings")]
    [SerializeField] private float radius = 5f;
    private GameObject _followTarget;
    
    [Header("Area Indicator")]
    [SerializeField] private Transform areaIndicator;
    [SerializeField] private float indicatorGrowTime = 1.5f;

    [Header("Visuals")]
    [SerializeField] private GameObject explosionPrefab;

    private void Start()
    {
        if (IsServer)
            StartCoroutine(ExplosionRoutine());
    }

    public void Update()
    {
        if (!IsServer) return;
        if (_followTarget == null) return;
        transform.position = _followTarget.transform.position;
    }

    private IEnumerator ExplosionRoutine()
    {
        // показать индикатор всем
        ShowIndicatorClientRpc();

        float timer = 0f;

        while (timer < indicatorGrowTime)
        {
            float t = timer / indicatorGrowTime;
            float scale = Mathf.Lerp(0.1f, radius * 2f, t);

            UpdateIndicatorScaleClientRpc(scale);

            timer += Time.deltaTime;
            yield return null;
        }
    
        // взрыв
        Explode();

        yield return new WaitForSeconds(0.2f);

        GetComponent<NetworkObject>().Despawn();
    }

    private void Explode()
    {
        var e = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        e.GetComponent<NetworkObject>().Spawn(true);
    }

    // ================= RPC =================

    [Rpc(SendTo.Everyone)]
    private void ShowIndicatorClientRpc()
    {
        if (areaIndicator != null)
            areaIndicator.gameObject.SetActive(true);
    }

    [Rpc(SendTo.Everyone)]
    private void UpdateIndicatorScaleClientRpc(float scale)
    {
        if (areaIndicator != null)
            areaIndicator.localScale = new Vector3(scale, 1f, scale);
    }

    public void FollowTarget(GameObject t)
    {
        _followTarget = t;
    }

}

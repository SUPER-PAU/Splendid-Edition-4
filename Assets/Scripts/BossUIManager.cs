using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class BossUIManager : NetworkBehaviour
{
    public static BossUIManager Instance;
    
    [Header("UI Settings")]
    public Transform bossBarParent;
    public GameObject bossBarPrefab;
    
    private Dictionary<ulong, BossHPBar> activeBars = new();
    
    private Camera playerCamera;

    public void Init()
    {
        Instance = this;
    }
    
    public void SetPlayerCamera(Camera cam)
    {
        foreach (BossHPBar bar in activeBars.Values)
        {
            bar.gameObject.GetComponent<HUDCameraFollow>().SetCamera(cam);
        }
        playerCamera = cam;
    }
    

    [Rpc(SendTo.Everyone)]
    public void SpawnBossBarRpc(ulong bossId, float maxHp, string bossName)
    {
        if (activeBars.ContainsKey(bossId)) return;

        GameObject barObj = Instantiate(bossBarPrefab, bossBarParent);
        BossHPBar bar = barObj.GetComponent<BossHPBar>();
        bar.SetMaxHP(maxHp);
        bar.SetBossName(LocalizationManager.Instance.GetText(bossName));
        
        if (playerCamera != null)
            bar.GetComponent<HUDCameraFollow>().SetCamera(playerCamera);
        
        activeBars.Add(bossId, bar);
    }

    [Rpc(SendTo.Everyone)]
    public void UpdateBossHPClientRpc(ulong bossId, float hp)
    {
        if (activeBars.TryGetValue(bossId, out BossHPBar bar))
            bar.SetHP(hp);
    }

    [Rpc(SendTo.Everyone)]
    public void RemoveBossBarClientRpc(ulong bossId)
    {
        if (activeBars.TryGetValue(bossId, out BossHPBar bar))
        {
            Destroy(bar.gameObject);
            activeBars.Remove(bossId);
        }
    }
}
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class AllyUIManager : NetworkBehaviour
{
    public static AllyUIManager Instance;

    [SerializeField] private Transform allyPanelParent;
    [SerializeField] private GameObject allyHpBarPrefab;
    
    private Dictionary<ulong, AllyHPBar> allyBars = new();

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            Instance = this;
    }

    public override void OnNetworkDespawn()
    {
        if (Instance == this)
            Instance = null;
    }
    
    public void SpawnBar(ulong id, string playerName, float hp, float maxHp, float energy, float energyMax)
    {
        if (allyBars.ContainsKey(id)) return;

        GameObject obj = Instantiate(allyHpBarPrefab, allyPanelParent);
        var bar = obj.GetComponent<AllyHPBar>();
        
        bar.SetName(playerName);
        bar.SetValue(hp, maxHp);
        bar.SetValueEnergy(energy, energyMax);

        allyBars.Add(id, bar);
    }

    public void UpdateHpBar(ulong id, float hp, float maxHp)
    {
        if (allyBars.TryGetValue(id, out var bar))
            bar.SetValue(hp, maxHp);
    }
    
    public void UpdateEnergyBar(ulong id, float energy, float maxEnergy)
    {
        if (allyBars.TryGetValue(id, out var bar))
            bar.SetValueEnergy(energy, maxEnergy);
    }
    
    public void RemoveBar(ulong id)
    {
        if (allyBars.TryGetValue(id, out var bar))
        {
            Destroy(bar.gameObject);
            allyBars.Remove(id);
        }
    }
}
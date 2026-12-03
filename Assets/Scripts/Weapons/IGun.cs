using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public interface IGun
{
    public float GetBaseDamage();
    public float GetBaseFireRate();
    public int GetBaseClipSize();
    
    public void Shoot(Vector3 mouseWorldPosition);
    
    public bool Reload();
    
    public float GetReloadTime();
    
    public bool IsReloading();

    public int GetClipSize();

    public int GetCurrentClip();

    public Image GetReloadPanel();
    
    public void SetReloadPanel(List<Image> panel);

    public int GetGunAnimationIndex();
    
    public GameObject GetGameObject();

    public void InterruptReload();
    
    public GameObject GetBulletPrefab();

    public void ApplyPermanentUpgrades(int level);
    public void SetStats();
    
    public Transform GetBulletSpawnPosition();
    
    public void PlayEffects();

    public void SpawnTracer(Vector3 origin, Vector3 dir);

    public void SpawnHitEffect(Vector3 pos, Vector3 normal, bool isDamagable);

    public void StartDoubleDamage();

    public void StopDoubleDamage();

    public bool HasScope();

    public WeaponMagazine GetMagazineObject();

    public WeaponMagazine InstantiateMagazineAtPoint(Transform point = null);
}

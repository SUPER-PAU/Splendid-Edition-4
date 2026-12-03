using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Mime;
using Unity.Netcode;
using Unity.VisualScripting.Dependencies.NCalc;
using UnityEngine;
using UnityEngine.UI;

namespace Weapons
{
    public class GrenadeAbility : MonoBehaviour, IGun
    {
        public GameObject grenadePrefab;
        private NetworkPlayerObj _playerClass;
        private bool _isMultiplayerOwner;
        [SerializeField] private float damage;
        private float rangeMult = 1f;
        
        public void Awake()
        {
            _playerClass = GetComponentInParent<NetworkPlayerObj>();
            _isMultiplayerOwner = _playerClass.IsOwner;
        }

        
        
        public void Shoot(Vector3 mouseWorldPosition)
        {
            Vector3 aimDir = (mouseWorldPosition - transform.position).normalized;
            // StartCoroutine(AbilityTimer(mouseWorldPosition));
            _playerClass.GrenadeServerRpc(transform.position, aimDir, damage, rangeMult);
        }


        public void SetStats()
        {
            damage *= _playerClass.playerStats.abilityDamageMultiplier;
            rangeMult = _playerClass.playerStats.abilityRangeMultiplier;
        }


        public void PlayEffects()
        {
            return;
        }
        
        public bool Reload()
        {
            return false;
        }

        public bool IsReloading()
        {
            return false;
        }

        public int GetClipSize()
        {
            return 0;
        }

        public int GetCurrentClip()
        {
            return 0;
        }

        public Image GetReloadPanel()
        {
            return null;
        }

        public void SetReloadPanel(List<Image> panel)
        {
            
        }

        public int GetGunAnimationIndex()
        {
            return 1;
        }

        public GameObject GetGameObject()
        {
            return null;
        }

        public void InterruptReload()
        {
            
        }

        public GameObject GetBulletPrefab()
        {
            return grenadePrefab;
        }

        public void SetRecoil(float value)
        {
            return;
        }

        public Transform GetBulletSpawnPosition()
        {
            return null;
        }

        public void ApplyPermanentUpgrades(int weaponLevel)
        {
            return;
        }
        
        public float GetBaseDamage() => damage;
        public float GetBaseFireRate() => 1f;
        public int GetBaseClipSize() => 1;

        public void SpawnTracer(Vector3 origin, Vector3 dir)
        {
            return;
        }

        public void SpawnHitEffect(Vector3 pos, Vector3 normal, bool isDamagable)
        {
            return;
        }

        public void StartDoubleDamage()
        {
            throw new NotImplementedException();
        }

        public void StopDoubleDamage()
        {
            throw new NotImplementedException();
        }

        public float GetReloadTime()
        {
            throw new NotImplementedException();
        }

        public bool HasScope()
        {
            return false;
        }

        public WeaponMagazine GetMagazineObject()
        {
            return null;
        }

        public WeaponMagazine InstantiateMagazineAtPoint(Transform point)
        {
            return null;
        }
    }
}
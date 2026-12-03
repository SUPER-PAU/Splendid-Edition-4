using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine.Serialization;

public class TurretController : NetworkBehaviour
{

    [Header("Rotation Settings")]
    [Tooltip("Скорость поворота турели")]
    public float rotationSpeed = 5f;

    [FormerlySerializedAs("bulletPrefab")] [Header("Shooting Settings")]
    public GameObject bullet;
    [Tooltip("Точка спавна пуль")]
    public Transform firePoint1;
    public Transform firePoint2;

    public float bulletDamage = 2f;
    [Tooltip("Интервал между выстрелами, сек")]
    public float fireRate = 5f;

    [FormerlySerializedAs("aimedShootSpeed")] [Tooltip("Задержка в прицеле")] 
    public float aimedShootTimer = 1.2f;
    
    public int magazineSize = 16;
    public float reloadTime = 20f;
    private int currentMagazineSize = 0;

    [SerializeField] protected float attackRange = 70f;

    protected float fireTimer = 0f;

    protected bool _enabled;
    protected Transform target;
    
    protected Coroutine fireCoroutine;
    
    protected AudioSource audioSource;
    
    [SerializeField] protected List<AudioClip> bulletSounds;
    [SerializeField] protected List<ParticleSystem> bulletEffect;
    
    
    // private SoundEffects soundEffects;

    void Start()
    {
        audioSource = GetComponentInParent<AudioSource>();
        _enabled = true;
        currentMagazineSize = magazineSize;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    void Update()
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (fireCoroutine != null) return;
         
        if (!target || !_enabled) return;
        
        float dist = Vector3.Distance(transform.position, target.position);
        if (dist > attackRange) return;
        // 1. Вращаемся к игроку
        Vector3 dir = target.position - (transform.position + new Vector3(0f, -1f, 0f));
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRot,
                rotationSpeed * Time.deltaTime
            );
        }

        // 2. Стреляем с заданным интервалом
        if (currentMagazineSize > 0)
        {
            fireTimer += Time.deltaTime;
            if (fireTimer >= fireRate)
            {
                fireCoroutine = StartCoroutine(StartShootCourutine(firePoint1));
                if (firePoint2)
                    Shoot(firePoint2);
                fireTimer = 0f;
                currentMagazineSize--;
                // soundEffects.PlayAttack();
            }
        }
        else
        {
            StartCoroutine(Reload());
        }
        
    }

    public void ForceReload()
    {
        currentMagazineSize = 0;
        StartCoroutine(Reload());
    }

    private IEnumerator Reload()
    {
        yield return new WaitForSeconds(reloadTime);
        currentMagazineSize = magazineSize;
    }

    private IEnumerator StartShootCourutine(Transform firePoint)
    {
        yield return new WaitForSeconds(aimedShootTimer);
        Shoot(firePoint);
    }
    
    // [ServerRpc]
    private void Shoot(Transform firePoint)
    {
        if (!IsServer) return;
        if (!this.bullet || !firePoint) return;
        fireCoroutine = null;
        // Создаём пулю
        GameObject bullet = Instantiate(this.bullet, firePoint.position, transform.rotation);
        bullet.GetComponent<BulletProjectile>().SetDamage(bulletDamage);
        bullet.GetComponent<NetworkObject>().Spawn();
        PlayBulletEffectsRpc();
    }

    [Rpc(SendTo.Everyone)]
    protected void PlayBulletEffectsRpc()
    {
        PlayShootSound();
        if (bulletEffect.Count > 0)
        {
            foreach (var e in bulletEffect)
            {
                e.Play();
            }
        } 
            
    }
    
    public void Enable()
    {
        _enabled = true;
    }

    public void Disable()
    {
        _enabled = false;
    }
    
    protected void PlayShootSound()
    {
        if (bulletSounds.Count == 0)
        {
            return;
        }

        int index = Random.Range(0, bulletSounds.Count);
        audioSource.PlayOneShot(bulletSounds[index]);
    }
}
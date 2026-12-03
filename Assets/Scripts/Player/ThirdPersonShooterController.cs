using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Mime;
using UnityEngine;
using Cinemachine;
using Enemy;
using Items;
using StarterAssets;
using TMPro;
using Unity.Burst.CompilerServices;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine.UI;
using UnityEngine.Animations.Rigging;
using UnityEngine.Serialization;

public class ThirdPersonShooterController : MonoBehaviour, IDamagable
{
    [Header("Camera & Sensetivity")]
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private CinemachineVirtualCamera aimCam;
    [SerializeField] private CinemachineVirtualCamera aimScopeCam;
    [SerializeField] private CinemachineVirtualCamera distantCam;
    [SerializeField] private float normalSensitivity = 1.0f;
    [SerializeField] private float aimSensitivity = 0.7f;
    [SerializeField] private float aimScopeSensitivity = 0.25f;
    [SerializeField] private Vector3 mouseWorldPosition;
    
    [Header("Aim Settings")]
    [SerializeField] private LayerMask aimColliderLayerMask = new LayerMask();
    [SerializeField] private Transform trackTransform;
    [SerializeField] private GameObject debugTransform;
    
    // Components
    private ThirdPersonController _thirdPersonController;
    public AbilityController abilityController;
    public NetworkPlayerObj npo;
    public PlayerHealth playerHealth;
    private StarterAssetsInputs _starterAssets;
    private EnemyHealthBarManager _enemyHealthBarManager;
    
    private AudioSource _audioSource;
    private Animator _animator;
    private RigBuilder _rigBuilder;
    private Rig _aimRig;
    
    [Header("Refs")]
    [SerializeField] private List<TMP_Text> ammoText;
    [SerializeField] private List<Image> reloadPanels;
    [SerializeField] private Image hitmarkIcon;
    [SerializeField] private Image deathHitmarkIcon;
    
    [SerializeField] private RectTransform minimapRoot;
    [SerializeField] private RectTransform moduleRoot;
    [SerializeField] private RectTransform playerIcon;
    [SerializeField] private RectTransform otherPlayerRoot;
    
    [SerializeField] private MissionUIManager missionUIManager;
    
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip reloadSoundStart;
    [SerializeField] private AudioClip reloadSoundMiddle;
    [SerializeField] private AudioClip reloadSoundEnd;
    
    [SerializeField] private SkinnedMeshRenderer meshRenderer;
    
    [SerializeField] private RectTransform  damageNumberContainer;
    [SerializeField] private GameObject damageTextPrefab;

    [SerializeField] private GameObject lightningParticles;
    
    [SerializeField] private GameObject sniperScopeImage;
    
    private static readonly int EmissionColorID =
        Shader.PropertyToID("_EmissionColor");
    
    Coroutine hitmarkCoroutine;
    
    [Header("Interact")]
    [SerializeField] private Image interactIcon;
    public PlayerHealth playerToRevive = null;
    private Collider[] reviveHits = new Collider[5];
    private float reviveCheckTimer;
    private float useHoldTimer;
    [SerializeField] private LayerMask interactLayerMask;
    private IInteractable interactableInRange = null;
    
    [Header("Guns")]
    // Guns
    [SerializeField] private List<GameObject> equippedGuns = new List<GameObject>();
    [HideInInspector] public List<IGun> gunInstances = new List<IGun>();
    [SerializeField] private Transform gunEquipPoint;
    [SerializeField] private Transform reloadMagazinePoint;
    public IGun CurrentGun;
    public bool canControllWeapon = false;
    [SerializeField] private float reloadAnimationLength = 2.2f;
    
    [Header("Abilities")]
    [SerializeField] private ParticleSystem healParticles;
    [SerializeField] private ParticleSystem damageBoostParticles;
    [SerializeField] private ParticleSystem slideSparkleParticles;
    
    [SerializeField] private List<GameObject> abilities = new List<GameObject>();
    public List<IGun> abilityInstances = new List<IGun>();
    
    [Header("Audio Detection")]
    public float enemyCheckRadius = 50f;
    [SerializeField] private LayerMask enemyLayer;
    private float checkInterval = 2f;
    
    
    public void Awake()
    {
        if (meshRenderer == null) meshRenderer = GetComponent<SkinnedMeshRenderer>();

        _starterAssets = GetComponent<StarterAssetsInputs>();
        _animator = GetComponent<Animator>();
        _thirdPersonController = GetComponent<ThirdPersonController>();
        _rigBuilder = GetComponentInParent<RigBuilder>();
        abilityController = GetComponentInParent<AbilityController>();
        distantCam.gameObject.SetActive(false);
        _enemyHealthBarManager = GetComponent<EnemyHealthBarManager>();
    }
    
    public void Init()
    {
        playerHealth = GetComponentInParent<PlayerHealth>();
        npo = GetComponentInParent<NetworkPlayerObj>();
        _audioSource = GetComponent<AudioSource>();
        
        GetComponent<CharacterSkinManager>().Init(npo.LinkedPlayerManager);
        
        canControllWeapon = true;
        
        _aimRig = _rigBuilder.layers[0].rig;
        
        InitializeWeapons();
        InitializeAbilities();
        
        // ============================ UI =============================
        if (CurrentGun != null)
        {
            CurrentGun.SetReloadPanel(reloadPanels);
        }
        else
        {
            foreach (var panel in reloadPanels)
            {
                panel.fillAmount = 0f;
            }
        }
        hitmarkIcon.gameObject.SetActive(false);
        deathHitmarkIcon.gameObject.SetActive(false);
        
        interactIcon.gameObject.SetActive(false);
        interactIcon.fillAmount = 0f;
        
        // ============================ SETUP STATS ===========================
        
        playerHealth.ResetHealthToMax();
        
        if (npo.IsOwner)
        {
            StartCoroutine(CheckEnemiesRoutine());
            StartCoroutine(WaitForPlayerControl());
            
            npo.gameObject.GetComponent<BossUIManager>().SetPlayerCamera(_thirdPersonController.GetCamera());
            if (MinimapManager.Instance != null)
            {
                MinimapManager.Instance.Setup(minimapRoot, moduleRoot, playerIcon, otherPlayerRoot);
                MinimapManager.Instance.SetPlayerTransform(this.transform);
            }
            missionUIManager.Initialize();
            
        }

        UpdateClipSize();
    }
   // */
   
// Update is called once per frame
    void Update()
    {
        if (SettingsManager.SettingsOpen) return;
        if (!npo.IsOwner || !npo.isActive || CurrentLocationManager.Instance.playingCutscene) return;
        if (!IsAlive()) return;
        mouseWorldPosition = DoScreenPointCalculation();


        HandleReviveAndUse();
        
        if (!canControllWeapon)
        {
            EndAiming();
            if (_starterAssets.useAbility1 || _starterAssets.useAbility2 || _starterAssets.useAbility3 || _starterAssets.useAbility4)
            {
                LerpToView();
            }
            return;
        }
        
        if (_starterAssets.switchWeapons)
        {
            _starterAssets.switchWeapons = false;
            SwitchWeapon();
        }

        if (CurrentGun.IsReloading()) return;
        if (_thirdPersonController.Rolling) return;

        if (_starterAssets.useAbility1)
        {
            StartAbilityUse(0);
            return;
        }

        if (_starterAssets.useAbility2)
        {
            StartAbilityUse(1);
            return;
        }

        if (_starterAssets.useAbility3)
        {
            StartAbilityUse(2);
            return;
        }

        if (_starterAssets.useAbility4)
        {
            _starterAssets.useAbility4 = false;
        }
        
        // aiming
        if (_starterAssets.aim || _starterAssets.shoot)
        {
            if (_aimRig)
                _aimRig.weight = 1f;

            LerpToView();
            _animator.SetBool("Aiming", true);

            if (_starterAssets.aim)
            {
                
                if (CurrentGun.HasScope())
                {
                    aimScopeCam.gameObject.SetActive(true);
                    sniperScopeImage.gameObject.SetActive(true);
                    _thirdPersonController.SetSensitivity(aimScopeSensitivity);
                }
                else
                {
                    aimCam.gameObject.SetActive(true);
                    _thirdPersonController.SetSensitivity(aimSensitivity);
                }
                
            }

            if (_starterAssets.shoot)
            {
                CurrentGun.Shoot(mouseWorldPosition);
                
            }
        }
        else
        {
            EndAiming();
        }

        if (_starterAssets.reload)
        {
            _starterAssets.reload = false;
            CurrentGun.Reload();
        }
    }
    
    private IEnumerator WaitForPlayerControl()
    {
        while (!npo.isActive || CurrentLocationManager.Instance.playingCutscene)
        {
            yield return new WaitForSeconds(0.5f);
        }

        if (gunInstances.Count > 1)
        {
            HintManager.Instance.ShowHint(HintManager.HintType.ChangeWeapon);
        }
    }
    
    // ============================================ WEAPONS ==================================================
    public void EndReload()
    {
        _starterAssets.switchWeapons = false;
        _starterAssets.aim = false;
        _starterAssets.reload = false;
        
        _animator.SetBool("Reload", false);
        
        if (CurrentGun.GetMagazineObject() == null)
            CurrentGun.InstantiateMagazineAtPoint().ResetWorldScale();
    }
    
    public void StartReload()
    {
        SetReloadAnimationSpeed(CurrentGun.GetReloadTime());
        _animator.SetBool("Reload", true);
        aimCam.gameObject.SetActive(false);
        aimScopeCam.gameObject.SetActive(false);
        sniperScopeImage.gameObject.SetActive(false);
        _thirdPersonController.SetRotationOnMove(true);
        _thirdPersonController.SetSensitivity(normalSensitivity);
        _animator.SetBool("Aiming", false);
        _aimRig.weight = 0f;
    }

    public void DropMagazine()
    {
        if (!npo.IsOwner || !npo.isActive) return;
        var mag = CurrentGun.GetMagazineObject();
        if (mag == null) return;
        
        mag.transform.SetParent(reloadMagazinePoint, false);
        
        mag.transform.localPosition = Vector3.zero;
        mag.transform.localRotation = Quaternion.identity;
        mag.transform.localScale = Vector3.one;
        
        mag.EnablePhysics();
        mag.ApplyWorldScale();
        mag.transform.SetParent(null, true);
        Destroy(mag.gameObject, 15f);
    }

    public void InstantiateMagazineAtHand()
    {
        if (!npo.IsOwner || !npo.isActive) return;
        CurrentGun.InstantiateMagazineAtPoint(reloadMagazinePoint).ApplyWorldScale();
    }

    public void SnapMagazineToGun()
    {
        if (!npo.IsOwner || !npo.isActive) return;
        DeleteMagAtHand();
        var m = CurrentGun.InstantiateMagazineAtPoint();
        m.ResetWorldScale();
    }

    public void DeleteMagAtHand()
    {
        var mag = reloadMagazinePoint.GetComponentInChildren<WeaponMagazine>();
        if (mag != null)
            Destroy(mag.gameObject);
    }

    public void StopGunGrip()
    {
        _aimRig.weight = 0f;
        _animator.SetLayerWeight(CurrentGun.GetGunAnimationIndex(), 0f);
        CurrentGun.InterruptReload();
    }

    public void EnableGunGrip()
    {
        _aimRig.weight = 1f;
        _animator.SetLayerWeight(CurrentGun.GetGunAnimationIndex(), 1f);
        CurrentGun.InterruptReload();
        _animator.SetBool("PullOut", false);
    }
    
    private void InitializeWeapons()
    {
        gunInstances = new List<IGun>();

        foreach (var weaponID in npo.LinkedPlayerManager.PlayerEquipment.AmmuinitionSlots)
        {
            if (weaponID == -1) continue;
            var weapon = UpgradeDatabase.Instance.GetById(weaponID);
            
            GameObject gunObj = Instantiate(
                equippedGuns[(int)Math.Round(weapon.valueIncrease)],
                gunEquipPoint.position,
                gunEquipPoint.rotation,
                gunEquipPoint
            );
            
            gunObj.SetActive(false); // спрятать пока что

            IGun gun = gunObj.GetComponent<IGun>();
            
            gun.SetReloadPanel(reloadPanels);
            
            int level = SaveDatabase.GetWeaponLevel((int)Math.Round(weapon.valueIncrease));

            gun.ApplyPermanentUpgrades(level);
            
            gun.SetStats();
            
            gunInstances.Add(gun);
        }
        if (npo.IsOwner)
            npo.weaponIndex.Value = 0;
        EquipWeapon();
    }

    private void InitializeAbilities()
    {
        abilityInstances = new List<IGun>();
        for (int i = 0; i < abilities.Count; i++)
        {
            GameObject abObj = Instantiate(
                abilities[i],
                gunEquipPoint.position,
                gunEquipPoint.rotation,
                gunEquipPoint
            );

            IGun ability = abObj.GetComponent<IGun>();
            ability.SetStats();
            abilityInstances.Add(ability);
        }
    }
    
    
    private void SwitchWeapon()
    {
        if (gunInstances.Count <= 1) return;

        int index = npo.weaponIndex.Value;

        index++;
        if (index >= gunInstances.Count)
            index = 0;

        if (CurrentGun != null)
        {
            _aimRig.weight = 0f;
            CurrentGun.InterruptReload();
            _animator.SetLayerWeight(CurrentGun.GetGunAnimationIndex(), 0f);
        }
        
        npo.weaponIndex.Value = index;
        
        DisableAbilityButtons();
        EndReload();
    }

    public void OnWeaponChanged()
    {
        EquipWeapon();
    }

    private void EquipWeapon()
    {
        if (CurrentGun != null)
            CurrentGun.GetGameObject().SetActive(false);
        // включить новое оружие
        int index = npo.weaponIndex.Value;
        CurrentGun = gunInstances[index];
        
        CurrentGun.GetGameObject().SetActive(true);
        
        _animator.SetBool("PullOut", true);
        _animator.SetLayerWeight(CurrentGun.GetGunAnimationIndex(), 1f);
        
        _aimRig = _rigBuilder.layers[CurrentGun.GetGunAnimationIndex() - 1].rig;
        
        
        canControllWeapon = false;
        EndAiming();
        
        UpdateClipSize();
        
        StartCoroutine(StartReloadAnimationCountdown());
    }

    public void EndWeaponSwitch()
    {
        _animator.SetBool("PullOut", false);
        canControllWeapon = true;
    }

    public IEnumerator StartReloadAnimationCountdown()
    {
        yield return new WaitForSeconds(0.6f);
        EndWeaponSwitch();
    }
    
    public void SetReloadAnimationSpeed(float reloadTime)
    {
        if (reloadTime <= 0f)
            return;

        float animationSpeed = reloadAnimationLength / reloadTime;

        _animator.SetFloat("ReloadSpeed", animationSpeed);
    }
    
    public void EndAiming()
    {
        aimCam.gameObject.SetActive(false);
        aimScopeCam.gameObject.SetActive(false);
        sniperScopeImage.gameObject.SetActive(false);
        _thirdPersonController.SetRotationOnMove(true);
        if (_aimRig)
            _aimRig.weight = 0f;
        _thirdPersonController.SetSensitivity(normalSensitivity);
        //animator.SetLayerWeight(2, 0f);
        _animator.SetBool("Aiming", false);
    }
    
    public void UpdateClipSize()
    {
        if (CurrentGun == null)
        {
            foreach (var txt in ammoText)
            {
                txt.text = "";
            }
            return;
        }
        foreach (var txt in ammoText)
        {
            txt.text = $"{CurrentGun.GetCurrentClip()}/{CurrentGun.GetClipSize()}";
        }
    }
    
    //  =================================== Damage Effects ======================================
    
    public void DoHitMark(bool isDead)
    {
        if (isDead)
            PlayDeathHitMark();
        else
        {
            PlayHitMark();
        }
    }
    
    public void PlayHitMark()
    {
        if (!npo.IsOwner) return;
        if (hitmarkCoroutine != null)
            StopCoroutine(hitmarkCoroutine);
        hitmarkCoroutine = StartCoroutine(StartHitmarkAnimation());
    }

    private IEnumerator StartHitmarkAnimation()
    {
        hitmarkIcon.gameObject.SetActive(true);
        yield return null;
        PlayHitmarkSound();
        yield return new WaitForSeconds(0.12f);
        hitmarkIcon.gameObject.SetActive(false);
    }
    
    public void PlayDeathHitMark()
    {
        if (!npo.IsOwner || !isActiveAndEnabled) return;
        StartCoroutine(StartDeathHitmarkAnimation());
    }

    private IEnumerator StartDeathHitmarkAnimation()
    {
        deathHitmarkIcon.gameObject.SetActive(true);
        yield return null;
        PlayHitmarkSound();
        yield return new WaitForSeconds(0.12f);
        deathHitmarkIcon.gameObject.SetActive(false);
    }

    private void PlayHitmarkSound()
    {
        _audioSource.PlayOneShot(hitSound);
    }

    public void PlayReloadSound(int id)
    {
        switch (id)
        {
            case 0: _audioSource.PlayOneShot(reloadSoundStart);
                break;
            case 1: _audioSource.PlayOneShot(reloadSoundMiddle);
                break;
            case 2: _audioSource.PlayOneShot(reloadSoundEnd);
                break;
        }
    }
    
    public void SpawnDamage(float damage)
    {
        GameObject obj = Instantiate(damageTextPrefab, damageNumberContainer);
        obj.GetComponent<DamageNumber>().Init(Mathf.RoundToInt(damage));
    }
    
    // ============================================== ABILITY ================================================
    void StartAbilityUse(int ability)
    {
        if (!canControllWeapon) return;
        bool successful = abilityController.UseAbility(ability);
        
        if (!successful)
        {
            _starterAssets.useAbility1 = false;
            _starterAssets.useAbility2 = false;
            _starterAssets.useAbility3 = false;
            _starterAssets.useAbility4 = false;
        }
    }

    public void StartAbilityAnimation(int animationIndex = 1, int layerId = 4, bool showWeapon=false)
    {
        _aimRig.weight = 0f;
        
        if (CurrentGun != null)
        {
            EndReload();
            CurrentGun.InterruptReload();
            if (!showWeapon)
            {
                _animator.SetLayerWeight(CurrentGun.GetGunAnimationIndex(), 0f);
                CurrentGun.GetGameObject().SetActive(false);
            }
            
        }
        
        canControllWeapon = false;
        
        _animator.SetLayerWeight(layerId, 1f);
        _animator.SetInteger("Ability", animationIndex);
    }
    
    public void StopAbilityUse()
    {
        DisableDistantCam();
        CurrentGun.GetGameObject().SetActive(true);
        _thirdPersonController.SetRotationOnMove(true);
        if (CurrentGun != null)
        {
            _animator.SetLayerWeight(CurrentGun.GetGunAnimationIndex(), 1f);
        }
        canControllWeapon = true;
        _animator.SetLayerWeight(4, 0f);
        _animator.SetLayerWeight(5, 0f);
        _animator.SetInteger("Ability", 0);
        distantCam.gameObject.SetActive(false);
        _starterAssets.useAbility1 = false;
        _starterAssets.useAbility2 = false;
        _starterAssets.useAbility3 = false;
        _starterAssets.useAbility4 = false;
    }

    public void ShootCurrentAbility()
    {
        if (!npo.IsOwner) return;
        
        int id = _animator.GetInteger("Ability");
        abilityInstances[id - 1].Shoot(mouseWorldPosition);
    }

    public void EnableDistantCam()
    {
        if (!npo.IsOwner) return;
        distantCam.gameObject.SetActive(true);
    }

    public void DisableDistantCam()
    {
        if (!npo.IsOwner) return;
        distantCam.gameObject.SetActive(false);
    }

    public void StartHealingContinious()
    {
        if (!npo.IsOwner) return;
        abilityController.HealAbilityContiniousRpc();
    }
    
    public void StartDashAttackMove()
    {
        if (!npo.IsOwner) return;
        distantCam.gameObject.SetActive(true);
        Vector3 dir = transform.forward;
        _thirdPersonController.StartAbilityMove(dir, 20f);
    }

    public void StartDashJumpAttackMove()
    {
        if (!npo.IsOwner) return;
        distantCam.gameObject.SetActive(true);
        _starterAssets.jump = true;
        Vector3 dir = transform.forward;
        _thirdPersonController.StartAbilityMove(dir, 20f);
    }

    public void StopDashAttackMove(int attackId)
    {
        if (!npo.IsOwner) return;
        _thirdPersonController.StopAbilityMove();
    }

    public void DoClawAttack(int attackId)
    {
        if (!npo.IsOwner) return;
        abilityController.SpawnJumpClawAttackServerRpc(transform.position, attackId);
    }

    public void SpeedAuraAbility()
    {
        if (!npo.IsOwner) return;
        abilityController.SpeedAuraAbilityRpc();
    }

    public void PlaySlideSparcles()
    {
        if (slideSparkleParticles == null) return;
        slideSparkleParticles.Play();
    }

    public void PlayElectricityParticles()
    {
        lightningParticles.gameObject.SetActive(true);
    }

    public void StopElectricityParticles()
    {
        lightningParticles.gameObject.SetActive(false);
    }

    public void StartEnergyRegenAbility()
    {
        if (!npo.IsOwner) return;
        abilityController.EnergyRegenAbility();
    }

    public void StartZapChainAbility()
    {
        if (!npo.IsOwner) return;
        abilityController.ShockChainAbility(mouseWorldPosition);
    }

    public void StartShockwaveAbility()
    {
        if (!npo.IsOwner) return;
        abilityController.ShockwaveAbility();
    }
    
    public void DisableAbilityButtons()
    {
        _starterAssets.useAbility1 = false;
        _starterAssets.useAbility2 = false;
        _starterAssets.useAbility3 = false;
        _starterAssets.useAbility4 = false;
    }

    
    // ========================================== CALCULATIONS =========================================
    private IEnumerator CheckEnemiesRoutine()
    {
        if (MusicManager.Instance == null) yield return null;
        while (true)
        {
            CheckForEnemies();
            yield return new WaitForSeconds(checkInterval);
        }
    }
    
    void CheckForEnemies()
    {
        Collider[] results = new Collider[10];
        var size = Physics.OverlapSphereNonAlloc(transform.position, enemyCheckRadius, results, enemyLayer);
        
        if (size > 0)
        {
            // враги рядом — можно переключить музыку на Action
            MusicManager.Instance.PlayPhase(MusicManager.Phase.Action);
        }
        else
        {
            MusicManager.Instance.PlayPhase(MusicManager.Phase.Ambient);
        }
    }
    
    Vector3 DoScreenPointCalculation()
    {
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

        Ray aimRay = Camera.main.ScreenPointToRay(screenCenter);
        
        if (Physics.Raycast(aimRay, out RaycastHit raycastHit, 500f, aimColliderLayerMask))
        {
            trackTransform.position = raycastHit.point;
            mouseWorldPosition = raycastHit.point;
            
            IEnemy enemy = raycastHit.collider
                .GetComponentInParent<IEnemy>();

            if (enemy != null && enemy.IsAlive())
            {
                _enemyHealthBarManager.ShowFromAim(enemy);
            }
        }
        else
        {
            mouseWorldPosition = aimRay.GetPoint(10);
        }
        return mouseWorldPosition;
    }

    void LerpToView()
    {
        _thirdPersonController.SetRotationOnMove(false);
        Vector3 worldAimTarget = mouseWorldPosition;
        worldAimTarget.y = transform.position.y;
        Vector3 aimDirection = (worldAimTarget - transform.position).normalized;

        transform.forward = Vector3.Lerp(transform.forward, aimDirection, Time.deltaTime * 20f);
    }

    public void ShowEnemyHealthBar(ulong targetId)
    {
        if (!npo.IsOwner)
            return;

        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects
                .TryGetValue(targetId, out NetworkObject target))
            return;

        IEnemy enemy = GetEnemy(target);

        if (enemy == null)
            return;

        if (!enemy.IsAlive())
            return;

        _enemyHealthBarManager.ShowFromDamage(enemy);
    }
    
    private IEnemy GetEnemy(NetworkObject obj)
    {
        IEnemy enemy = obj.GetComponent<IEnemy>();

        if (enemy == null)
            enemy = obj.GetComponentInChildren<IEnemy>();

        return enemy;
    }
    
    // ============================================ HEALTH =================================================
    public bool TakeDamage(float damage, bool armorBreak = false)
    {
        return playerHealth.TakeDamage(damage);
    }

    public bool IsAlive()
    {
        return playerHealth.IsAlive();
    }

    public GameObject GetGameObject()
    {
        return this.gameObject;
    }
    
    public ulong GetNetworkId() => npo.NetworkObjectId;
    
    // ============================================ REVIVE ==================================================
    
    void HandleReviveAndUse()
    {
        reviveCheckTimer += Time.deltaTime;

        if (reviveCheckTimer >= 0.15f)
        {
            reviveCheckTimer = 0f;
            CheckForReviveTarget();
        }
        if (playerToRevive != null || interactableInRange != null)
        {
            interactIcon.gameObject.SetActive(true);

            if (_starterAssets.interact)
            {
                
                useHoldTimer += Time.deltaTime;

                interactIcon.fillAmount = useHoldTimer / (playerHealth.reviveDuration / npo.playerStats.interactSpeedMultiplier);
                
                if (useHoldTimer >= (playerHealth.reviveDuration / npo.playerStats.interactSpeedMultiplier))
                {
                    if (playerToRevive != null)
                        playerToRevive.RequestReviveServerRpc();
                    if (interactableInRange != null)
                        interactableInRange.InteractRpc();
                    ResetReviveUI();
                }
            }
            else
            {
                useHoldTimer = 0f;
                interactIcon.fillAmount = 0f;
            }
            
        }
        else
        {
            ResetReviveUI();
        }
    }
    
    void ResetReviveUI()
    {
        _starterAssets.interact = false;
        useHoldTimer = 0f;
        interactIcon.fillAmount = 0f;
        interactIcon.gameObject.SetActive(false);
    }

    void CheckForReviveTarget()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position,
            3f,
            reviveHits,
            interactLayerMask
        );

        for (int i = 0; i < count; i++)
        {
            PlayerHealth ph = reviveHits[i].GetComponentInParent<PlayerHealth>();

            if (ph != null && !ph.IsAlive())
            {
                playerToRevive = ph;
                return;
            }
            IInteractable interactable = reviveHits[i].GetComponent<IInteractable>();
            if (interactable != null && interactable.IsUsed() == false)
            {
                interactableInRange = interactable;
                return;
            }
                
        }
        
        playerToRevive = null;
        interactableInRange = null;
    }
    
}

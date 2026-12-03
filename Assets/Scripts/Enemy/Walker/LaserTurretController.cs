using UnityEngine;
using Unity.Netcode;
using System.Collections;

public class LaserTurretController : TurretController
{
    [Header("Laser")]
    [SerializeField] private Transform laserBeam;

    [SerializeField] private float laserMaxDistance = 100f;
    [SerializeField] private float laserDuration = 2f;

    private LayerMask laserMask;

    private NetworkVariable<bool> laserActive = new(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private Coroutine laserCoroutine;

    private void Start()
    {
        audioSource = GetComponentInParent<AudioSource>();

        laserMask = LayerMask.GetMask("Default");

        if (laserBeam != null)
        {
            laserBeam.gameObject.SetActive(false);
        }
        _enabled = true;
    }

    private void Update()
    {
        if (!IsServer)
            return;

        if (!target || !_enabled)
        {
            fireTimer = 0f;
            return;
        }

        float distance = Vector3.Distance(
            transform.position,
            target.position
        );

        if (distance > attackRange)
        {
            fireTimer = 0f;
            return;
        }

        RotateTowardsTarget();

        if (laserCoroutine != null)
            return;

        fireTimer += Time.deltaTime;

        if (fireTimer >= fireRate)
        {
            fireTimer = 0f;
            laserCoroutine = StartCoroutine(FireLaserCoroutine());
        }
    }

    private void LateUpdate()
    {
        if (laserActive.Value)
            UpdateLaserGeometry();
    }

    private void RotateTowardsTarget()
    {
        Vector3 targetPos =  target.position;
        targetPos.y = transform.position.y - 2f;
        
        Vector3 direction = targetPos - firePoint1.position;
        
        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(
            direction.normalized,
            Vector3.up
        );

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private IEnumerator FireLaserCoroutine()
    {
        yield return new WaitForSeconds(aimedShootTimer);

        if (!target || !_enabled ||
            Vector3.Distance(transform.position, target.position)
            > attackRange)
        {
            laserCoroutine = null;
            yield break;
        }

        laserActive.Value = true;

        // Включаем коллайдер и визуал на сервере.
        SetLaserEnabledRpc(true);
        PlayBulletEffectsRpc();
        PlayShootSound();
        UpdateLaserGeometry();

        yield return new WaitForSeconds(laserDuration);

        laserActive.Value = false;
        SetLaserEnabledRpc(false);

        laserCoroutine = null;
    }

    private void UpdateLaserGeometry()
    {
        if (laserBeam == null || firePoint1 == null)
            return;

        Vector3 origin = firePoint1.position;
        Vector3 direction = firePoint1.forward;

        float distance = laserMaxDistance;

        if (Physics.Raycast(
            origin,
            direction,
            out RaycastHit hit,
            laserMaxDistance,
            laserMask,
            QueryTriggerInteraction.Ignore))
        {
            distance = hit.distance;
        }

        distance = Mathf.Max(0.01f, distance);

        // Куб по умолчанию вытянут вдоль локальной оси Z.
        laserBeam.SetPositionAndRotation(
            origin + direction * (distance * 0.5f),
            Quaternion.LookRotation(direction)
        );

        laserBeam.localScale = new Vector3(
            laserBeam.localScale.x,
            laserBeam.localScale.y,
            distance
        );
    }

    [Rpc(SendTo.Everyone)]
    private void SetLaserEnabledRpc(bool value)
    {
        if (laserBeam != null)
            laserBeam.gameObject.SetActive(value);

        if (laserBeam.gameObject != null)
            laserBeam.gameObject.SetActive(value);
    }

    private void OnDisable()
    {
        if (laserCoroutine != null)
        {
            StopCoroutine(laserCoroutine);
            laserCoroutine = null;
        }

        if (laserBeam != null)
            laserBeam.gameObject.SetActive(false);
    }
}
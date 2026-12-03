using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class LisaController : BossMelee
{
    [SerializeField] private GameObject SmokeBombPrefab;

    [Header("SlashAttack")]
    [SerializeField] private GameObject bulletSlashPrefab;

    [SerializeField] private float bulletSlashDamage;

    [Header("Teleport Settings")] [SerializeField]
    private LayerMask groundMask;

    [SerializeField] private bool snapToGround = true;
    [SerializeField] private float teleportRadius;
    [SerializeField] private float heightOffset = 0f;

    [Header("Cooldown")] [SerializeField] private float cooldown = 3f;

    private float lastTeleportTime = 0f;
    private bool teloportedRecently = false;


    protected override void Start()
    {
        DefaultSetup();
        ragdoll = GetComponent<RagdollController>();
        StartCoroutine(StartRagdoll());
        TeleportEffectClientRpc(transform.position);
    }

    // ================ Attack Settings ===============
    public override void EndAttack()
    {
        isAttacking = false;
        SetMovement(true);

        // после атаки выбираем нового случайного игрока
        PickRandomTarget();
        if (isSecondPhase)
        {
            TeleportNearTarget();
        }

        animator.SetBool("Attack", false);
    }

    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;

        attackCooldown /= 1.5f;
        if (IsServer)
        {
            teloportedRecently = false;
            StartCoroutine(CheckRegularTeleport());
        }
    }

    public void SpawnSlashes()
    {
        if (!IsServer) return;
        foreach (var player in bossRoom.GetPlayersInZone())
        {
            Vector3 dir = (player.position - transform.position).normalized;
            Quaternion baseRot = Quaternion.LookRotation(dir, Vector3.up);

            baseRot.x = 0;
            baseRot.z = 0;

            SpawnSlash(baseRot); // центр

        }
    }

    private void SpawnSlash(Quaternion rot)
    {
        GameObject bullet = Instantiate(
            bulletSlashPrefab,
            transform.position,
            rot
        );

        SlashBullet projectile = bullet.GetComponent<SlashBullet>();
        projectile.SetDamage(bulletSlashDamage);

        NetworkObject netObj = bullet.GetComponent<NetworkObject>();
        netObj.Spawn(true);
    }
    
    

    // ================= TELEPORT ==================

    public void TeleportNearTarget()
    {
        if (!IsServer) return;
        if (currentTarget == null) return;
        if (Time.time < lastTeleportTime + cooldown) return;


        TeleportEffectClientRpc(transform.position);

        Vector3 targetPos = currentTarget.position;
        Vector3 teleportPos = GetRandomPointOnCircle(targetPos, teleportRadius);

        if (snapToGround)
            teleportPos = SnapToGround(teleportPos);

        transform.position = teleportPos;
        transform.LookAt(new Vector3(targetPos.x, targetPos.y + 0.5f, targetPos.z));

        lastTeleportTime = Time.time;
        
        TeleportEffectClientRpc(teleportPos);
        teloportedRecently = true;
    }

    // ================= HELPERS =================

    private IEnumerator CheckRegularTeleport()
    {
        while (alive.Value)
        {
            if (isSecondPhase)
            {
                if (!teloportedRecently)
                {
                    TeleportNearTarget();
                }
                teloportedRecently = false;
            }
            yield return new WaitForSeconds(6f);
        }
    }

    private Vector3 GetRandomPointOnCircle(Vector3 center, float radius)
    {
        Vector2 rand = Random.insideUnitCircle.normalized;
        return center + new Vector3(rand.x, 0f, rand.y) * radius;
    }

    private Vector3 SnapToGround(Vector3 pos)
    {
        if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, groundMask))
        {
            pos.y = hit.point.y + heightOffset;
        }
        return pos;
    }

    // ================= VISUAL =================

    [Rpc(SendTo.Everyone)]
    private void TeleportEffectClientRpc(Vector3 pos)
    {
        GameObject bomb = Instantiate(SmokeBombPrefab, pos, Quaternion.identity);
        Destroy(bomb, 2f);
    }
}

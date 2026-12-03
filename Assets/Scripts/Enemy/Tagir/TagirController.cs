using Unity.Netcode;
using UnityEngine;

namespace Enemy.Tagir
{
    public class TagirController : BossMelee
    {
        [SerializeField] GameObject brickObject;
        [SerializeField] GameObject butterflyObject;
        [SerializeField] ParticleSystem butterflyParticles;
        
        [SerializeField] GameObject brickProjectilePrefab;
        [SerializeField] GameObject butterflyProjectilePrefab;
        
        
        // ======================= Attacks =============================

        public void DisableBrickAndThrow()
        {
            DisableBrick();
            ThrowBrickProjectile();
        }
        
        public void ThrowBrickProjectile()
        {
            if (!IsServer) return;
            if (!brickProjectilePrefab || !brickObject) return;
            // Создаём пулю
            GameObject bullet = Instantiate(brickProjectilePrefab, brickObject.transform.position, transform.rotation);
            bullet.GetComponent<NetworkObject>().Spawn();
            // PlayBulletEffectsRpc();
        }

        public void DisableButterflyAndAttack()
        {
            DisableButterfly();
            DoButterflyAttack();
        }

        public void DoButterflyAttack()
        {
            if (!IsServer) return;
            foreach (var player in bossRoom.GetPlayersInZone())
            {
                SpawnButterflyProjectile(player.transform);
            }
        }

        private void SpawnButterflyProjectile(Transform targetPlayer)
        {
            if (!IsServer) return;

            GameObject obj = Instantiate(
                butterflyProjectilePrefab,
                butterflyObject.transform.position,
                Quaternion.identity
            );

            HomingProjectile proj = obj.GetComponent<HomingProjectile>();
            proj.Init(targetPlayer);

            obj.GetComponent<NetworkObject>().Spawn();
        }

        public void StartDashSpeedUp()
        {
            SetMovement(true);
            moveSpeed *= 5f;
        }
        
        public void EndDashSpeedUp()
        {
            SetMovement(false);
            moveSpeed /= 5f;
        }
        
        [Rpc(SendTo.Everyone)]
        protected override void StartSecondPhaseRpc()
        {
            isSecondPhase = true;

            // исчезаем при входе в фазу
            DisappearRpc();
            // можно увеличить скорость атаки / движения
            moveSpeed *= 1.4f;
            attackCooldown /= 2f;
            animator.SetFloat("Speed", 1.4f);
        }
        
        // ==================== For Animations ========================
        public void EnableBrick()
        {
            if (brickObject)
                brickObject.SetActive(true);
        }
        
        public void DisableBrick()
        {
            if (brickObject)
                brickObject.SetActive(false);
        }
        
        public void EnableButterfly()
        {
            if (butterflyObject)
                butterflyObject.SetActive(true);
        }
        
        public void DisableButterfly()
        {
            if (butterflyObject)
                butterflyObject.SetActive(false);
        }

        public void EnableButterflyParticles()
        {
            if (butterflyParticles)
                butterflyParticles.Play();
        }
    }
}
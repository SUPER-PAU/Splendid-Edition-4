using Unity.Netcode;
using UnityEngine;

namespace Enemy.Bulat
{
    public class BulatController : BossMelee, IDamagable
    {
        [SerializeField] GameObject delayedExplosionPrefab;
        [SerializeField] GameObject slashBulletPrefab;
        [SerializeField] float slashBulletDamage = 25f;
        [SerializeField] float spreadAngle = 8f;
        
        protected override void StartAttack()
        {
            if (isSecondPhase)
            {
                AppearRpc();
            }
            isAttacking = true;
            attackTimer = attackCooldown;

            SetMovement(false); // стопаем движение

            int attackType = Random.Range(1, 4); // Explosion, Waves, Dash
            animator.SetInteger("AttackId", attackType);
            animator.SetBool("Attack", true);
        }

        public void SpawnExplosions()
        {
            if (!IsServer) return;
            if (!isSecondPhase)
            {
                var e = Instantiate(delayedExplosionPrefab, currentTarget.transform.position, Quaternion.identity);
                e.GetComponent<NetworkObject>().Spawn(true);
                return;
            }
            foreach (var player in bossRoom.GetPlayersInZone())
            {
                var e = Instantiate(delayedExplosionPrefab, player.transform.position, Quaternion.identity);
                e.GetComponent<NetworkObject>().Spawn(true);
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
                if (!isSecondPhase) continue;
                SpawnSlash(baseRot * Quaternion.AngleAxis(-spreadAngle, Vector3.up)); // влево
                SpawnSlash(baseRot * Quaternion.AngleAxis( spreadAngle, Vector3.up)); // вправо
                
            }
        }
        
        private void SpawnSlash(Quaternion rot)
        {
            GameObject bullet = Instantiate(
                slashBulletPrefab,
                transform.position,
                rot
            );

            SlashBullet projectile = bullet.GetComponent<SlashBullet>();
            projectile.SetDamage(slashBulletDamage);

            NetworkObject netObj = bullet.GetComponent<NetworkObject>();
            netObj.Spawn(true);
        }
        
        public override void StartDash()
        {
            moveSpeed *= 6f;
            SetMovement(true);
        }

        public override void EndDash()
        {
            moveSpeed /= 6f;
            SetMovement(false);
        }
    }
}
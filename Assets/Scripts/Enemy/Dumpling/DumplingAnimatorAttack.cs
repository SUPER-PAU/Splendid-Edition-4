using UnityEngine;

public class DumplingAnimatorAttack : MonoBehaviour
{
    DumplingController controller;
    void Start()
    {
        controller = GetComponentInParent<DumplingController>();
    }

    public void ShootBullet()
    {
        controller.ShootBullet();
    }

    public void Shockwave()
    {
        controller.ShootShockWave();
    }

    public void EndAttack()
    {
        controller.EndAttack();
    }
}

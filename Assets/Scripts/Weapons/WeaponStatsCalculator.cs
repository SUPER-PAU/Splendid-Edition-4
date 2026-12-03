using TMPro;
using UnityEngine;
using UnityEngine.UI;

public struct WeaponStats
{
    public float damage;
    public float fireRate;
    public int clipSize;
}


public static class WeaponStatsCalculator
{
    public static WeaponStats GetStats(IGun baseWeapon, int level)
    {
        WeaponStats stats = new WeaponStats
        {
            damage = baseWeapon.GetBaseDamage(),
            fireRate = baseWeapon.GetBaseFireRate(),
            clipSize = baseWeapon.GetBaseClipSize()
        };

        int lvl = Mathf.Min(level, 12);
        
        for (int i = 1; i <= lvl; i++)
        {
            var type = SaveDatabase.GetUpgradeType(i);

            switch (type)
            {
                case SaveDatabase.WeaponUpgradeType.Damage:
                    stats.damage *= 1.1f;
                    break;

                case SaveDatabase.WeaponUpgradeType.FireRate:
                    stats.fireRate *= 0.9f;
                    break;

                case SaveDatabase.WeaponUpgradeType.ClipSize:
                    stats.clipSize = Mathf.CeilToInt(stats.clipSize * 1.1f);
                    break;
            }
        }

        return stats;
    }
}
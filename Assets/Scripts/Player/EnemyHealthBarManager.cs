using Enemy;
using UnityEngine;

public class EnemyHealthBarManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealthBar healthBar;

    [Header("Settings")]
    [SerializeField] private float aimShowDuration = 1.5f;
    [SerializeField] private float damageShowDuration = 2f;

    private IEnemy currentEnemy;

    public void ShowFromAim(IEnemy enemy)
    {
        Show(enemy, aimShowDuration);
    }

    public void ShowFromDamage(IEnemy enemy)
    {
        Show(enemy, damageShowDuration);
    }

    private void Show(IEnemy enemy, float duration)
    {
        if (enemy == null || !enemy.IsAlive())
            return;

        currentEnemy = enemy;

        healthBar.SetTarget(
            enemy.GetHeadTransform(),
            enemy.GetName()
        );

        UpdateHealth();

        healthBar.Show(duration);
    }

    private void FixedUpdate()
    {
        if (currentEnemy == null)
            return;

        if (!currentEnemy.IsAlive())
        {
            Hide();
            return;
        }

        UpdateHealth();
    }

    private void UpdateHealth()
    {
        healthBar.SetHealth(
            currentEnemy.GetHealth(),
            currentEnemy.GetMaxHealth()
        );
    }

    public void Hide()
    {
        currentEnemy = null;
        healthBar.Hide();
    }
}
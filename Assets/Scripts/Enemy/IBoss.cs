namespace Enemy
{
    public interface IBoss
    {
        public void SetZone(BossRoomController bossRoomController);

        public void OnHealthChanged(float oldValue, float newValue);
        
        public void ActivateShield();
    }
}
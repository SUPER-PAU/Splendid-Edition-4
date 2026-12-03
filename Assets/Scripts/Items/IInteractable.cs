namespace Items
{
    public interface IInteractable
    {
        public void InteractRpc();
        
        public bool IsUsed();
        
        public void SetModuleData(ModuleData moduleData);
    }
}
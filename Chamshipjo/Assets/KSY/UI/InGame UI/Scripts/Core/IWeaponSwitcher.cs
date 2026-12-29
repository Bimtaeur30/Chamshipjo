namespace KSY.InGame
{
    public interface IWeaponSwitcher
    {
        /// <summary>다음 무기로 바꾼다. 마지막 무기 다음은 첫 무기다.</summary>
        void SwitchNext();
    }
}

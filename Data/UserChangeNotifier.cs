namespace SIMS.Data
{
    public class UserChangeNotifier
    {
        public event Action? UsersChanged;

        public void NotifyUsersChanged()
        {
            UsersChanged?.Invoke();
        }
    }
}

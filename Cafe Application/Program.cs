using CafeApplication.Data;
using CafeApplication.Forms;

namespace CafeApplication
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            ICafeRepository repository = new SqlCafeRepository();
            repository.EnsureDatabaseReady();

            using var loginForm = new LoginForm(repository);
            if (loginForm.ShowDialog() == DialogResult.OK)
            {
                Application.Run(new MainForm(loginForm.AuthenticatedUser, repository));
            }
        }
    }
}

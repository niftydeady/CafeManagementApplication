using CafeApplication.Data;
using CafeApplication.Forms;
using CafeApplication.UI;

namespace CafeApplication
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            var wheelFilter = new AppMouseWheelFilter();
            Application.AddMessageFilter(wheelFilter);
            try
            {
                ICafeRepository repository = new MySqlCafeRepository();
                repository.EnsureDatabaseReady();

                using var loginForm = new LoginForm(repository);
                if (loginForm.ShowDialog() == DialogResult.OK)
                {
                    Application.Run(new MainForm(loginForm.AuthenticatedUser, repository));
                }
            }
            finally
            {
                Application.RemoveMessageFilter(wheelFilter);
            }
        }
    }
}

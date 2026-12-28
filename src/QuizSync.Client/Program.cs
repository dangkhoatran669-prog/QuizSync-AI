using System.Windows.Forms;
using QuizSync.Client.Networking;
using QuizSync.Client.UI;

namespace QuizSync.Client;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var settings = ConnectionSettings.Default;
        while (true)
        {
            using var login = new LoginForm(settings);
            if (login.ShowDialog() != DialogResult.OK || login.Connection is null) return;

            settings = login.CurrentSettings ?? settings;
            using var game = new GameForm(login.Connection);
            Application.Run(game);
            if (!game.BackToLoginRequested) return;
        }
    }
}

using System.Windows.Forms;
internal static class Program
{
    [System.STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new Form { Text = "QuizSync AI | Client setup" });
    }
}

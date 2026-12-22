namespace ChudoObuv;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        // Любая непредвиденная ошибка показывается сообщением, приложение не закрывается
        Application.ThreadException += (sender, e) => Messages.Error("Произошла ошибка: " + e.Exception.Message + "\nПовторите действие или перезапустите приложение.");
        Application.Run(new LoginForm());
    }
}

namespace ChudoObuv;

public static class Messages
{
    public static void Error(string text)
    {
        MessageBox.Show(text, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static void Warning(string text)
    {
        MessageBox.Show(text, "Предупреждение", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    public static void Information(string text)
    {
        MessageBox.Show(text, "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static bool Confirm(string text)
    {
        DialogResult result = MessageBox.Show(text, "Предупреждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        return result == DialogResult.Yes;
    }
}

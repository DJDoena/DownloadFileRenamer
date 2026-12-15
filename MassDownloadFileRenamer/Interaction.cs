using DoenaSoft.AbstractionLayer.UI.Contracts;

namespace DoenaSoft.MassDownloadFileRenamer;

internal sealed class Interaction : IInteraction
{
    public (char key, KeyModifiers modifiers) ReadKey(bool intercept = false)
    {
        var keyInfo = Console.ReadKey(intercept);

        return (keyInfo.KeyChar, (KeyModifiers)keyInfo.Modifiers);
    }

    public string ReadLine()
        => Console.ReadLine();

    public void Write(string message)
        => Console.Write(message);

    public void WriteLine(string message = null)
        => Console.WriteLine(message);
}

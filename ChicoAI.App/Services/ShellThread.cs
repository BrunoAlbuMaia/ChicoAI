namespace ChicoAI.App.Services;

/// <summary>Faz um trabalho do Windows Explorer fora da thread da tela.</summary>
/// <remarks>Essas partes do Windows pedem uma thread do tipo STA, e as do .NET não são. Cada uma existe só até o trabalho acabar.</remarks>
internal static class ShellThread
{
    public static Task<T> RunAsync<T>(Func<T> work)
    {
        // Sem esta opção, quem espera continuaria nesta thread, que está para acabar.
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                result.SetResult(work());
            }
            catch (Exception error)
            {
                // Quem espera a resposta recebe o erro.
                result.SetException(error);
            }
        })
        {
            IsBackground = true,
            Name = "Chico: apps"
        };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task;
    }
}

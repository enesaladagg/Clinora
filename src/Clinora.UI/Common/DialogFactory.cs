using Microsoft.Extensions.DependencyInjection;

namespace Clinora.UI.Common;

/// <summary>Creates windows with their services injected. The caller disposes them.</summary>
public interface IDialogFactory
{
    TForm Create<TForm>(params object[] arguments)
        where TForm : Form;
}

internal sealed class DialogFactory : IDialogFactory
{
    private readonly IServiceProvider _services;

    public DialogFactory(IServiceProvider services) => _services = services;

    public TForm Create<TForm>(params object[] arguments)
        where TForm : Form
        => ActivatorUtilities.CreateInstance<TForm>(_services, arguments);
}

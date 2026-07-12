using System.Runtime.CompilerServices;
using ReactiveUI.Builder;

namespace Product.UnitTests;

public static class ReactiveUiTestBootstrap
{
    [ModuleInitializer]
    public static void Initialize() => RxAppBuilder.CreateReactiveUIBuilder()
        .WithCoreServices()
        .BuildApp();
}

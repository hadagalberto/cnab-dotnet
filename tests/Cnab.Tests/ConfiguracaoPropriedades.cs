namespace Cnab.Tests;

using FsCheck;
using Microsoft.FSharp.Core;

internal static class ConfiguracaoPropriedades
{
    private static readonly Config Configuracao = Config.QuickThrowOnFailure
        .WithMaxTest(100)
        .WithReplay(FSharpOption<Replay>.Some(new Replay(new Rnd(20261206UL, 913UL), null)));

    internal static void VerificarComSementeFixa(this Property propriedade) => Check.One(Configuracao, propriedade);
}
